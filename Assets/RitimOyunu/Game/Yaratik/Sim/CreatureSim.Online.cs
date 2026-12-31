namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Bir yaratığın ekranda görünen durumu; oda sahibinden misafirlere gider.</summary>
    public struct CreatureState
    {
        public int Id;
        public float X, Y, FaceX, FaceY, Sink, Health, MaxHealth, Taken;
        public Mood Mood;
        public bool IsMoving, IsStirring, IsAfflicted;
        public int Watching;
    }

    /// <summary>Online, misafir tarafı: yaratıklar burada düşünmez, oda sahibinden gelen durum gösterilir.</summary>
    public sealed partial class CreatureSim
    {
        /// <summary>Etkilerin adı ve gücü taşınmaz; can çubuğunun rengi için bir tanesi yeter.</summary>
        private static readonly Affliction Shown = new Affliction { Name = "" };

        public static CreatureState Capture(Creature c) => new CreatureState
        {
            Id = c.Id, X = c.X, Y = c.Y, FaceX = c.FaceX, FaceY = c.FaceY, Sink = c.Sink, Health = c.Health, MaxHealth = c.MaxHealth, Taken = c.Taken,
            Mood = c.Mood, IsMoving = c.IsMoving, IsStirring = c.IsStirring, IsAfflicted = c.AfflictionList.Count > 0, Watching = c.Watching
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
            c.IsMoving = s.IsMoving; c.IsStirring = s.IsStirring; c.Watching = s.Watching;
            if (s.IsAfflicted == c.AfflictionList.Count > 0) return;
            c.AfflictionList.Clear();
            if (s.IsAfflicted) c.AfflictionList.Add(Shown);
        }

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
