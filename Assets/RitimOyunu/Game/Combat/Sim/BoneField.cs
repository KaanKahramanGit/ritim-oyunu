using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Süren bağlar, kafesler ve ölenden sıçrayan kıymıklar. CombatSim'in Step'inden sonra her tikte bir kez Step çağrılır.
    /// Dövüşçülere işleyeni CombatSim'e, yaratıklara, taretlere ve yapılara işleyeni Hits ile haritaya bildirir. Misafirde çalışmaz: durum oda
    /// sahibinden gelir.
    /// </summary>
    public sealed class BoneField
    {
        /// <summary>Kafesin sahibine verdiği hız bu aralıkla yenilenir.</summary>
        private const int EmboldenEvery = 12;

        private sealed class Bond
        {
            public int Owner, Start;
            public readonly List<int> Targets = new List<int>();
            /// <summary>İmlecin gösterdiği; ötekiler kafesin ek hedefleridir.</summary>
            public int Main;
        }

        private sealed class Crossing { public int Start; public readonly Dictionary<int, (bool Inside, int Ready)> Seen = new Dictionary<int, (bool, int)>(); }

        private readonly CombatSim _sim;
        private readonly IFieldWorld _world;
        private readonly Func<int, bool> _isFallen;
        private readonly List<Bond> _bonds = new List<Bond>();
        private readonly List<BoneHit> _hits = new List<BoneHit>();
        private readonly Dictionary<int, Crossing> _cages = new Dictionary<int, Crossing>();
        private readonly Dictionary<int, (double X, double Z, FieldKind Kind)> _places = new Dictionary<int, (double, double, FieldKind)>();
        private readonly List<(int Owner, int Target)> _splintered = new List<(int, int)>();

        /// <param name="world">Yalnız canı olan, ayaktaki yaratıkları, taretleri ve yapıları vermeli.</param>
        /// <param name="isFallen">Listeden düşen yaratık (~Id) öldü mü? null ise listede olmayan ölmüş sayılır.</param>
        public BoneField(CombatSim sim, IFieldWorld world, Func<int, bool> isFallen = null)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _isFallen = isFallen;
        }

        /// <summary>Son adımda yaratıklara, taretlere ve yapılara işleyenler.</summary>
        public IReadOnlyList<BoneHit> Hits => _hits;

        public void Step()
        {
            _hits.Clear();
            if (_sim.IsMirror) return;
            ScatterFallen();
            for (int i = _bonds.Count - 1; i >= 0; i--)
            {
                Fighter f = _sim.Fighters[_bonds[i].Owner];
                if (f.BondTick != _bonds[i].Start || f.Phase != FighterPhase.Strike || f.Casting == null || f.Casting.Bond.Kind == BondKind.None) _bonds.RemoveAt(i);
            }
            foreach (Fighter f in _sim.Fighters)
                if (f.Phase == FighterPhase.Strike && f.Casting != null && f.Casting.Bond.Kind != BondKind.None && f.BondTick != Fighter.Never && !_bonds.Exists(b => b.Owner == f.Id)) Attach(f);
            foreach (Bond bond in _bonds) Pull(bond);
            foreach (Fighter f in _sim.Fighters) Enclose(f);
        }

        // ---- hedefler

        /// <summary>Hedefin yeri ve gövdesinin yarıçapı; ölmüş ya da yoksa false.</summary>
        private bool Find(int target, out double x, out double z, out double radius)
        {
            x = z = radius = 0;
            if (target >= 0)
            {
                Fighter f = _sim.Fighters[target];
                x = f.X;
                z = f.Z;
                return f.IsAlive && f.IsPresent;
            }
            foreach (FieldCreature c in _world.Creatures)
            {
                if (c.Id != target) continue;
                x = c.X;
                z = c.Z;
                radius = c.Radius;
                return true;
            }
            return false;
        }

        private FieldKind KindOf(int target)
        {
            if (target < 0) foreach (FieldCreature c in _world.Creatures) if (c.Id == target) return c.Kind;
            return FieldKind.Creature;
        }

        private bool IsFoe(int owner, in FieldCreature target) => target.Owner < 0 || _sim.CanHarm(owner, target.Owner);

        private static double Distance(double x, double z, double X, double Z) => Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z));

        /// <summary>owner'ın vurabileceği herkesten, (x, z)'ye en yakın olanı. Sahibinden range'den uzaktakiler ve taken'dakiler sayılmaz.
        /// Sur ve bina ancak başka hedef yoksa seçilir.</summary>
        /// <param name="measure">Yakınlığın ölçüldüğü yer.</param>
        private int Nearest(int owner, double x, double z, double range, (double X, double Z) measure, ICollection<int> taken, bool structures = true)
        {
            int best = CombatSim.NoTarget;
            double least = double.MaxValue;
            void Try(int id, double X, double Z, double radius)
            {
                if (Distance(x, z, X, Z) - radius > range || taken.Contains(id)) return;
                double d = Math.Max(0, Distance(measure.X, measure.Z, X, Z) - radius);
                if (d >= least) return;
                least = d;
                best = id;
            }
            foreach (Fighter f in _sim.Fighters)
                if (_sim.CanHarm(owner, f.Id) && f.IsAlive && f.IsPresent && !f.IsHidden) Try(f.Id, f.X, f.Z, 0);
            foreach (FieldCreature c in _world.Creatures) if (c.Kind != FieldKind.Structure && IsFoe(owner, c)) Try(c.Id, c.X, c.Z, c.Radius);
            if (best != CombatSim.NoTarget || !structures) return best;
            foreach (FieldCreature c in _world.Creatures) if (c.Kind == FieldKind.Structure && IsFoe(owner, c)) Try(c.Id, c.X, c.Z, c.Radius);
            return best;
        }

        /// <summary>Ruh Çekimi'nin şu an bağlanacağı hedef; yoksa CombatSim.NoTarget.</summary>
        public int Aimed(int owner, double range, double direction, double distance)
        {
            Fighter f = _sim.Fighters[owner];
            double a = direction * Math.PI / 180, d = Math.Min(distance, range);
            return Nearest(owner, f.X, f.Z, range, (f.X + Math.Sin(a) * d, f.Z + Math.Cos(a) * d), Array.Empty<int>());
        }

        // ---- bağ

        private void Attach(Fighter f)
        {
            AbilitySettings ability = f.Casting;
            var bond = new Bond { Owner = f.Id, Start = f.BondTick, Main = Aimed(f.Id, ability.Range, f.ActionDirection, f.AimDistance) };
            _bonds.Add(bond);
            var tried = new List<int>();
            int links = _sim.InCage(f.Id, f.X, f.Z) ? Math.Max(1, f.Cage.Cage.Links) : 1;
            for (int target = bond.Main; target != CombatSim.NoTarget && tried.Count < links; target = Nearest(f.Id, f.X, f.Z, ability.Range, (f.X, f.Z), tried))
            {
                tried.Add(target);
                if (_sim.Latch(f.Id, target)) bond.Targets.Add(target);
            }
            if (ability.Bond.Kind == BondKind.Rip)
            {
                foreach (int target in bond.Targets)
                {
                    int splinters = _sim.Splinters(f.Id, target);
                    Sap(bond, target, splinters, 0);
                    _sim.DropSplinters(f.Id, target);
                }
                bond.Targets.Clear();
                return; // kısa darbesi kendiliğinden biter
            }
            foreach (int target in bond.Targets) Slow(bond, target);
            _sim.SetBonds(f.Id, bond.Targets);
            if (bond.Targets.Count == 0) _sim.EndBond(f.Id);
        }

        private void Pull(Bond bond)
        {
            if (bond.Targets.Count == 0) return;
            Fighter f = _sim.Fighters[bond.Owner];
            AbilitySettings ability = f.Casting;
            BondSettings set = ability.Bond;
            int gone = _sim.Tick - bond.Start, beat = CombatSim.ToTicks(ability.Interval);
            for (int i = bond.Targets.Count - 1; i >= 0; i--)
            {
                int target = bond.Targets[i];
                if (!Find(target, out double x, out double z, out double radius) || target >= 0 && !_sim.CanHarm(f.Id, target) || Distance(f.X, f.Z, x, z) - radius > set.BreakRange)
                {
                    bond.Targets.RemoveAt(i); // kopunca kıymıklar kalan süreleri kadar durur
                    continue;
                }
                _sim.HoldSplinters(f.Id, target);
                if (target == bond.Main) _sim.Face(f.Id, x, z);
                if (gone % beat != 0) continue;
                int splinters = _sim.Splinters(f.Id, target);
                bool last = set.Kind == BondKind.Drain && gone >= CombatSim.ToTicks(ability.Strike);
                Sap(bond, target, splinters, last ? 0 : splinters); // yavaşlatma bağla birlikte biter
                if (set.Kind == BondKind.Feast && gone % CombatSim.ToTicks(set.EatTime) == 0)
                {
                    _sim.DropSplinters(f.Id, target, 1);
                    if (splinters <= 1) bond.Targets.RemoveAt(i);
                }
                else if (last) _sim.DropSplinters(f.Id, target);
            }
            _sim.SetBonds(f.Id, bond.Targets);
            if (bond.Targets.Count == 0) _sim.EndBond(f.Id);
        }

        private void Sap(Bond bond, int target, int splinters, int slow)
        {
            Fighter f = _sim.Fighters[bond.Owner];
            BondSettings set = f.Casting.Bond;
            double heal = KindOf(target) != FieldKind.Creature ? 0 : (set.Heal + set.HealPerSplinter * splinters) * (target < 0 ? set.CreatureHeal : 1) * (target != bond.Main ? set.ExtraHeal : 1);
            Send(new BoneHit(f.Id, target, f.Casting, _sim.BoneDamage(f.Id, set.Damage + set.DamagePerSplinter * splinters, f.CastingPower), heal, 0, slow));
        }

        /// <summary>Bağ kurulur kurulmaz yavaşlatır; sonra her vuruşta yenilenir.</summary>
        private void Slow(Bond bond, int target)
        {
            int splinters = _sim.Splinters(bond.Owner, target);
            if (splinters > 0) Send(new BoneHit(bond.Owner, target, _sim.Fighters[bond.Owner].Casting, 0, 0, 0, splinters));
        }

        private void Send(BoneHit hit)
        {
            if (hit.Target < 0) _hits.Add(hit);
            else _sim.Report(hit);
        }

        // ---- kafes

        private void Enclose(Fighter f)
        {
            if (!f.HasCage(_sim.Tick - 1)) // kapanma darbesi, kafesin bittiği tikte iner
            {
                _cages.Remove(f.Id);
                return;
            }
            if (!_cages.TryGetValue(f.Id, out Crossing crossing) || crossing.Start != f.CageStart) _cages[f.Id] = crossing = new Crossing { Start = f.CageStart };
            CageSettings set = f.Cage.Cage;
            int gone = _sim.Tick - f.CageStart;
            bool beats = gone % CombatSim.ToTicks(set.Interval) == 0, closes = _sim.Tick >= f.CageEnd;
            if (gone % EmboldenEvery == 0 && !closes && Distance(f.X, f.Z, f.CageX, f.CageZ) <= f.CageRadius) _sim.Embolden(f.Id);
            foreach (Fighter foe in _sim.Fighters)
            {
                if (foe.IsAlive && foe.IsPresent && _sim.CanHarm(f.Id, foe.Id)) Hold(foe.Id, foe.X, foe.Z, 0, true);
                else crossing.Seen.Remove(foe.Id); // ölüp başka yerde kalkan kenarı geçmiş sayılmaz
            }
            foreach (FieldCreature c in _world.Creatures) if (IsFoe(f.Id, c)) Hold(c.Id, c.X, c.Z, c.Kind == FieldKind.Structure ? c.Radius : 0, c.Kind != FieldKind.Structure); // binanın kenarı girince yeter

            void Hold(int id, double x, double z, double radius, bool sticks)
            {
                bool inside = Distance(x, z, f.CageX, f.CageZ) - radius <= f.CageRadius, known = crossing.Seen.TryGetValue(id, out (bool Inside, int Ready) was);
                int ready = known ? was.Ready : 0;
                if (known && was.Inside != inside && _sim.Tick >= ready)
                {
                    ready = _sim.Tick + CombatSim.ToTicks(set.EdgeWait);
                    Strike(id, set.EdgeDamage, sticks ? set.EdgeSplinters : 0, 1);
                }
                crossing.Seen[id] = (inside, ready);
                if (!inside) return;
                int splinters = _sim.Splinters(f.Id, id);
                if (beats)
                {
                    Strike(id, set.Damage, sticks ? set.Splinters : 0, 0);
                    if (sticks) splinters = Math.Min(f.Trait.SplinterMax, splinters + set.Splinters); // son saplanan da kapanışta sayılır
                }
                if (closes && splinters > 0) Strike(id, set.CloseDamage * splinters, 0, 0);
            }

            void Strike(int id, double damage, int splinters, double effect) =>
                Send(new BoneHit(f.Id, id, f.Cage, _sim.BoneDamage(f.Id, damage, f.CagePower), 0, splinters, effect));
        }

        // ---- ölenden sıçrayan kıymıklar

        private void ScatterFallen()
        {
            foreach (CombatEvent e in _sim.Events)
            {
                if (e.Kind != CombatEventKind.Died) continue;
                Fighter dead = _sim.Fighters[e.Actor];
                foreach (Fighter owner in _sim.Fighters)
                {
                    int splinters = owner.Trait.Kind == TraitKind.Bones ? _sim.Splinters(owner.Id, dead.Id) : 0;
                    if (splinters == 0) continue;
                    _sim.DropSplinters(owner.Id, dead.Id);
                    Scatter(owner, dead.Id, dead.X, dead.Z, splinters);
                }
            }
            _sim.ListSplintered(_splintered);
            foreach ((int Owner, int Target) s in _splintered)
            {
                if (Find(s.Target, out _, out _, out _) || _isFallen != null && !_isFallen(s.Target)) continue;
                int splinters = _sim.Splinters(s.Owner, s.Target);
                _sim.DropSplinters(s.Owner, s.Target);
                if (_places.TryGetValue(s.Target, out (double X, double Z, FieldKind Kind) at) && at.Kind == FieldKind.Creature) Scatter(_sim.Fighters[s.Owner], s.Target, at.X, at.Z, splinters);
            }
            _places.Clear();
            foreach (Fighter f in _sim.Fighters)
            {
                if (f.Trait.Kind != TraitKind.Bones) continue;
                foreach (FieldCreature c in _world.Creatures) _places[c.Id] = (c.X, c.Z, c.Kind); // ilk kıymıkla öleni de bulabilmek için
                break;
            }
        }

        private void Scatter(Fighter owner, int dead, double x, double z, int splinters)
        {
            if (!owner.IsPresent) return;
            int next = Nearest(owner.Id, x, z, owner.Trait.JumpRange, (x, z), new[] { dead }, false);
            if (next != CombatSim.NoTarget) _sim.AddSplinters(owner.Id, next, Math.Min(owner.Trait.JumpMax, splinters));
        }
    }
}
