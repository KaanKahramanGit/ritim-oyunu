using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Bir yaratığın ekranda görünen durumu; oda sahibinden misafirlere gider.</summary>
    public struct CreatureState
    {
        public int Id;
        public float X, Y, FaceX, FaceY, Sink, Health, MaxHealth, Taken;
        public Mood Mood;
        public bool IsMoving, IsStirring, IsAfflicted;
        /// <summary>Üstünde birikmiş zehir sayısı.</summary>
        public int Poisons;
        public int Watching;
        public CreatureMods Mods;
        public float Shield;
        public int Souls;
    }

    /// <summary>Yerdeki bir tehlikenin ağdan geçen hâli. Tikler, durumun çekildiği tike göredir.</summary>
    public struct DangerState
    {
        public int Id, Creature, Attack, Start, Hit;
        public float X, Y, DirX, DirY, Radius;
    }

    /// <summary>Online, misafir tarafı: yaratıklar burada düşünmez, oda sahibinden gelen durum gösterilir.</summary>
    public sealed partial class CreatureSim
    {
        /// <summary>Etkilerin adı ve gücü taşınmaz; can çubuğunun rengi ve yanındaki sayı için bu kadarı yeter.</summary>
        private static readonly Affliction Shown = new Affliction { Name = "" }, ShownPoison = new Affliction { Name = "", PerSecond = 1 };

        public static int PoisonStacks(Creature c)
        {
            int count = 0;
            foreach (Affliction a in c.AfflictionList) if (a.PerSecond > 0) count++;
            return count;
        }

        public static CreatureState Capture(Creature c) => new CreatureState
        {
            Id = c.Id, X = c.X, Y = c.Y, FaceX = c.FaceX, FaceY = c.FaceY, Sink = c.Sink, Health = c.Health, MaxHealth = c.MaxHealth, Taken = c.Taken,
            Mood = c.Mood, IsMoving = c.IsMoving, IsStirring = c.IsStirring, IsAfflicted = c.AfflictionList.Count > 0, Poisons = PoisonStacks(c), Watching = c.Watching,
            Mods = c.Mods, Shield = c.Shield, Souls = c.Souls
        };

        /// <summary>Saati ilerletir; sonra gelen yerler Mirror ile konur.</summary>
        public void StepMirror(float hour, int day)
        {
            Tick++;
            Day = day; IsNight = _set.IsNight(hour);
            foreach (Creature c in _creatures) { c.PrevX = c.X; c.PrevY = c.Y; }
        }

        public void Mirror(Creature c, in CreatureState s)
        {
            if (c.Mood != s.Mood) Set(c, s.Mood);
            c.FaceX = s.FaceX; c.FaceY = s.FaceY; c.Sink = s.Sink; c.Health = s.Health; c.MaxHealth = s.MaxHealth; c.Taken = s.Taken;
            c.IsMoving = s.IsMoving; c.IsStirring = s.IsStirring; c.Watching = s.Watching; c.Mods = s.Mods; c.Shield = s.Shield; c.Souls = s.Souls;
            if (s.IsAfflicted == c.AfflictionList.Count > 0 && s.Poisons == PoisonStacks(c)) return;
            c.AfflictionList.Clear();
            for (int i = 0; i < s.Poisons; i++) c.AfflictionList.Add(ShownPoison);
            if (s.IsAfflicted && s.Poisons == 0) c.AfflictionList.Add(Shown);
        }

        public void CaptureZones(List<DangerState> to)
        {
            to.Clear();
            foreach (DangerZone z in _zones)
                to.Add(new DangerState { Id = z.Id, Creature = z.Creature.Id, Attack = AttackNumber(z.Creature, z.Attack), Start = (int)(z.StartTick - Tick), Hit = (int)(z.HitTick - Tick), X = z.X, Y = z.Y, DirX = z.DirX, DirY = z.DirY, Radius = z.Radius });
        }

        /// <param name="late">Durum bu kadar tik geriden gelir.</param>
        public void MirrorZones(IReadOnlyList<DangerState> from, int late = 0)
        {
            _zones.RemoveAll(z => { foreach (DangerState s in from) if (s.Id == z.Id) return false; return true; });
            foreach (DangerState s in from)
            {
                if (s.Creature < 0 || s.Creature >= _creatures.Count || _zones.Exists(z => z.Id == s.Id)) continue;
                CreatureAttack attack = AttackOf(_creatures[s.Creature], s.Attack);
                if (attack == null) continue;
                _zones.Add(new DangerZone { Id = s.Id, Creature = _creatures[s.Creature], Attack = attack, X = s.X, Y = s.Y, DirX = s.DirX, DirY = s.DirY, Radius = s.Radius, StartTick = Tick + s.Start - late, HitTick = Tick + s.Hit - late });
            }
        }

        public void MirrorTrialsFight(bool on) => TrialsFight = on;

        /// <param name="jump">Kampın yenilenmesi gibi: arada kaymaz.</param>
        public void MirrorPlace(Creature c, float x, float y, bool jump)
        {
            c.X = x; c.Y = y;
            if (jump) { c.PrevX = x; c.PrevY = y; }
        }

        /// <summary>Oda sahibinde olmuş bir olayı burada da duyurur.</summary>
        public void MirrorEvent(CreatureEventKind kind, Creature c, float x, float y) => _events.Add(new CreatureEvent(kind, c, x, y));
    }
}
