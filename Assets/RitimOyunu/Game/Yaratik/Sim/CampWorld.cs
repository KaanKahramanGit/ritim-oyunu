using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Haritadaki bir kampın yeri ve kimliği.</summary>
    public readonly struct CampSite
    {
        public readonly float GateX, GateY;
        public readonly Family Family;
        /// <summary>1-5: bölgenin zorluğu.</summary>
        public readonly int Tier;
        public CampSite(float gateX, float gateY, Family family, int tier) { GateX = gateX; GateY = gateY; Family = family; Tier = tier; }
    }

    /// <summary>Haritadaki bütün dalgalı kamplar ve yerdeki tecrübe topları. Her kampın kendi savaşı ayrıdır (CampSim).</summary>
    public sealed class CampWorld
    {
        /// <summary>Bitenler ağdan tek sayıyla gider.</summary>
        public const int MaxCamps = 32;

        private readonly CreatureSim _sim;
        private readonly CreatureSettings _set;
        private readonly List<CampSim> _camps = new List<CampSim>();
        private readonly List<CampEvent> _events = new List<CampEvent>();

        public IReadOnlyList<CampSim> Camps => _camps;
        public XpOrbs Orbs { get; }
        /// <summary>Son ClearEvents çağrısından beri bütün kamplarda olanlar. Hangi kamp olduğu yerinden bulunur (Nearest).</summary>
        public IReadOnlyList<CampEvent> Events => _events;

        /// <param name="size">Türün gövde yarıçapı.</param>
        public CampWorld(CreatureSim sim, CreatureSettings settings, ICreatureWorld world, IReadOnlyList<CampSite> sites, Func<Species, float> size, uint seed)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _set = settings ?? throw new ArgumentNullException(nameof(settings));
            if (sites.Count > MaxCamps) throw new ArgumentException("Kamp sayısı en çok " + MaxCamps, nameof(sites));
            Orbs = new XpOrbs(sim, settings.Camp, (x, y, body) => world.IsGround(x, y) && !IsBlocked(x, y, body), seed);
            foreach (CampSite s in sites) _camps.Add(new CampSim(sim, settings, world, new CampPlan(s.GateX, s.GateY), size, Orbs, s.Family, s.Tier));
        }

        /// <summary>Alanı bu noktaya en yakın kamp; hiç kamp yoksa null.</summary>
        public CampSim Nearest(float x, float y, Predicate<CampSim> only = null)
        {
            CampSim best = null; float gap = float.MaxValue;
            foreach (CampSim c in _camps)
            {
                Box b = c.Plan.All;
                float dx = Math.Max(0, Math.Max(b.MinX - x, x - b.MaxX)), dy = Math.Max(0, Math.Max(b.MinY - y, y - b.MaxY)), d = dx * dx + dy * dy;
                if (d >= gap || only != null && !only(c)) continue;
                best = c; gap = d;
            }
            return best;
        }

        /// <summary>Çitinin içinde durulan kamp, yoksa null.</summary>
        public CampSim Inside(float x, float y)
        {
            foreach (CampSim c in _camps) if (c.Plan.All.Contains(x, y)) return c;
            return null;
        }

        public bool OpenGate(int player, IReadOnlyList<CreatureTarget> targets)
        {
            foreach (CampSim c in _camps) if (c.OpenGate(player, targets)) { Collect(c); return true; }
            return false;
        }

        /// <param name="reward">Sandıktan çıkanın numarası; kampın zorluğuna göre sorulur.</param>
        public bool OpenChest(int player, IReadOnlyList<CreatureTarget> targets, Func<CampSim, int> reward = null)
        {
            foreach (CampSim c in _camps) if (c.OpenChest(player, targets, reward)) { Collect(c); return true; }
            return false;
        }

        public bool Break(CampSim camp, int crate, int player)
        {
            bool broke = camp.Break(crate, player);
            Collect(camp);
            return broke;
        }

        /// <summary>Kampın yaratığına ve boss'a yalnız kendi alanının içinden vurulur: dışarıdan güvenle avlanılmaz.</summary>
        public bool CanHurt(Creature c, float x, float y) => !c.IsCamp || c.Clan.Sees(x, y, 1);

        public float Push(ref float x, ref float y, float body)
        {
            foreach (CampSim c in _camps) if (c.Plan.All.Contains(x, y, -4)) return c.Push(ref x, ref y, body);
            return 0;
        }

        public bool IsBlocked(float x, float y, float body)
        {
            foreach (CampSim c in _camps) if (c.Plan.All.Contains(x, y, -4)) return c.IsBlocked(x, y, body);
            return false;
        }

        /// <summary>CreatureSim'den hemen sonra, onun olayları silinmeden.</summary>
        public void Step(IReadOnlyList<CreatureTarget> targets)
        {
            foreach (CreatureEvent e in _sim.Events)
                if (e.Kind == CreatureEventKind.Died && !e.Creature.IsShow)
                {
                    Orbs.Drop(_set.Camp.Xp[(int)e.Creature.Species], e.X, e.Y, e.Creature.Radius);
                    Orbs.DropGold(_set.Camp.Gold[(int)e.Creature.Species], e.X, e.Y, e.Creature.Radius * 0.5f);
                }
            Orbs.Step(targets, (who, o) => _events.Add(new CampEvent(o.IsGold ? CampEventKind.GoldTaken : CampEventKind.OrbTaken, who, o.Amount, o.X, o.Y)));
            foreach (CampSim c in _camps) { c.Step(targets); Collect(c); }
        }

        public void ClearEvents() => _events.Clear();

        /// <summary>Yeni maç: biten kamplar da yeniden kapanır, yerde bir şey kalmaz.</summary>
        public void Restart()
        {
            Orbs.Clear(); _events.Clear();
            foreach (CampSim c in _camps) c.Restart();
        }

        // ---- Ağ ----

        /// <summary>Oyuncuya en yakın kampın bütün hâli, ötekilerin yalnız bitip bitmediği.</summary>
        public void Capture(CampState s, float x, float y)
        {
            Orbs.Capture(s.Orbs, x, y); s.Opened = 0;
            for (int i = 0; i < _camps.Count; i++) if (_camps[i].Stage == CampStage.Open) s.Opened |= 1 << i;
            CampSim near = Nearest(x, y);
            s.Number = near == null ? 0 : _camps.IndexOf(near);
            near?.Capture(s);
        }

        public void Mirror(CampState s)
        {
            Orbs.Mirror(s.Orbs);
            for (int i = 0; i < _camps.Count; i++) if ((s.Opened & 1 << i) != 0) _camps[i].MirrorOpen();
            if (s.Number < _camps.Count) _camps[s.Number].Mirror(s);
        }

        public void MirrorEvent(CampEvent e) => _events.Add(e);

        private void Collect(CampSim c)
        {
            foreach (CampEvent e in c.Events) _events.Add(e);
            c.ClearEvents();
        }
    }
}
