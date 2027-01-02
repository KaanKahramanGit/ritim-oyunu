using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Deneme kampı: canı olan, itilen, zehirlenen ve yavaşlatılan yaratıklar. Kamplara ve baskına karışmazlar;
    /// oyuncuya yalnız düğmesi açıkken saldırırlar (CreatureSim.Fight.cs).
    /// Ölen, kamp yenilenene kadar yerde kalır.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private readonly List<Creature> _trials = new List<Creature>();

        public IReadOnlyList<Creature> Trials => _trials;

        public Creature AddTrial(Species species, float x, float y, float radius)
        {
            Clan clan = AddClan((Family)((int)species / 4), x, y, true);
            clan.IsShow = true; // baskına ve haberleşmeye katılmaz
            var c = new Creature { Id = _creatures.Count, Clan = clan, Species = species, X = x, Y = y, PrevX = x, PrevY = y, Radius = radius, SpotX = x, SpotY = y, IsTrial = true };
            _creatures.Add(c);
            clan.List.Add(c);
            _trials.Add(c);
            ResetTrial(c);
            return c;
        }

        /// <summary>Kampı bu aileyle baştan kurar: herkes yerinde, canı dolu, üstünde etki yok. Öteki aileler ortadan kalkar.</summary>
        public void ShowTrials(Family family)
        {
            foreach (Creature c in _trials)
                if (c.Family == family) ResetTrial(c); else Hide(c);
        }

        private void ResetTrial(Creature c) { Settle(c, _set.TrialHealth[(int)c.Species]); SetMods(c, TrialMods); }

        private const float TrialRoam = 9;
        /// <summary>Kampın yeri öteki yaratıklara kapalıdır; kamptakiler de yerlerinden çok uzağa itilmez. Saldıran daha geniş dolaşır.</summary>
        private bool Fits(Creature c, float x, float y) =>
            c.IsCamp ? c.Clan.Area.Contains(x, y, Math.Min(2, c.Radius)) && c.Clan.Free(x, y, Math.Min(Body, c.Radius))
            : c.IsGuard ? c.Clan.Area.Contains(x, y) && _world.CanStand(x, y, Body)
            : c.IsTrial ? _world.IsGround(x, y) && Distance(x, y, c.SpotX, c.SpotY) < (TrialsFight ? _set.TrialSight + 6 : TrialRoam) : _world.CanStand(x, y, Body);

        private void StepTrial(Creature c)
        {
            c.Watching = -1;
            if (!c.IsAlive) return;
            StepPush(c);
            int near = NearestTarget(c);
            float speed = _set.WalkSpeed * 1.6f * Pace(c);
            if (Tick >= c.PushEnd && Distance(c.X, c.Y, c.SpotX, c.SpotY) > 1.2f) c.HasGoal = true; // itildiği yerden kendi yerine döner
            if (c.HasGoal && Tick >= c.PushEnd) { if (MoveTo(c, c.SpotX, c.SpotY, speed, 0.4f) || c.Blocked > 60) { c.HasGoal = false; c.Blocked = 0; } }
            else if (near >= 0) FaceTarget(c, near);
        }

        private int NearestTarget(Creature c)
        {
            int best = -1; float gap = _set.SightDay * 2;
            for (int i = 0; i < _targets.Count; i++)
                if (!_targets[i].IsIgnored && !_targets[i].IsHidden && To(c, i) < gap) { best = i; gap = To(c, i); }
            return best;
        }

        // ---- Zehir ve yavaşlatma ----

        /// <summary>Canı olan bir yaratığa süren etki bırakır. Aynı ad üst üste binmez, süresi yenilenir.</summary>
        /// <param name="perSecond">Saniyedeki hasar.</param>
        /// <param name="pace">Hareket hızının çarpanı.</param>
        /// <param name="stacks">1'den büyükse hasar, tek darbeninkinin bu katına kadar birikir.</param>
        public void Afflict(Creature c, string name, float perSecond, float pace, float seconds, float stacks = 1, float might = 1, int source = -1)
        {
            if (!c.IsSolid || c.MaxHealth <= 0 || seconds <= 0 || perSecond <= 0 && pace >= 1 && might >= 1) return;
            Affliction a = c.AfflictionList.Find(o => o.Name == name);
            if (a == null) c.AfflictionList.Add(a = new Affliction { Name = name });
            a.PerSecond = stacks > 1 ? Math.Min(a.PerSecond + perSecond, Math.Max(a.PerSecond, perSecond * stacks)) : perSecond;
            a.Source = source; a.Pace = pace; a.Might = might; a.EndTick = Tick + Ticks(seconds);
        }

        private void StepAfflictions(Creature c)
        {
            for (int i = c.AfflictionList.Count - 1; i >= 0 && c.IsAlive; i--)
            {
                Affliction a = c.AfflictionList[i];
                if (Tick >= a.EndTick) { c.AfflictionList.RemoveAt(i); continue; }
                if (a.PerSecond > 0) Hurt(c, a.PerSecond * _step, a.Source);
            }
            if (!c.IsAlive) c.AfflictionList.Clear();
        }

        private static float Pace(Creature c)
        {
            float pace = 1;
            foreach (Affliction a in c.AfflictionList) pace = Math.Min(pace, a.Pace);
            return pace;
        }

        /// <summary>Canını düşürür; bitince öldürür.</summary>
        private void Hurt(Creature c, float damage, int source = -1)
        {
            float held = Math.Min(c.Shield, damage);
            c.Taken += held + Math.Min(damage - held, c.Health); c.HurtAt = Tick;
            if (c.HeldLightly && damage > 0) c.HeldEnd = 0;
            c.Shield -= held; damage -= held;
            c.Health -= damage;
            if (c.Health > 0) return;
            c.Health = 0;
            Set(c, Mood.Dead); c.Attack = null; c.IsFighting = c.IsProvoked = false; DropZones(c);
            c.DeadDay = c.IsTrial || c.IsCamp || c.IsGuard ? int.MaxValue : Day;
            _events.Add(new CreatureEvent(CreatureEventKind.Died, c, c.X, c.Y, source));
            EliteDeath(c);
        }
    }
}
