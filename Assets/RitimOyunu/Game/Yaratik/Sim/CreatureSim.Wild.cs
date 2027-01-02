using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Haritada gezen yaratıkların dövüşü. Her tür kendi huyuyla başlar (Nöbetçi sen bakmazken yaklaşır, Sürünen topraktan çıkar,
    /// Koca Boynuz önce kükrer); ondan sonrası kamptakilerle aynı kurallardır (CreatureSim.Fight.cs).
    /// </summary>
    public sealed partial class CreatureSim
    {
        private static bool IsWild(Creature c) => !c.IsCamp && !c.IsGuard && !c.IsTrial && !c.IsShow;

        private float TierOf(float[] table, Clan clan) => table[Math.Max(0, Math.Min(table.Length - 1, clan.Tier - 1))];

        /// <returns>Dövüşüyorsa doğru: türün kendi davranışı bu tikte çalışmaz.</returns>
        private bool StepWild(Creature c)
        {
            if (!c.IsFighting)
            {
                if (WantsFight(c)) StartFight(c, false);
                else { Recover(c); return false; }
            }
            c.Sink = Math.Max(0, c.Sink - _step / 0.5f);
            bool busy = c.Attack != null || c.Mood == Mood.Stunned;
            if (!busy && IsTooFar(c)) { StopFight(c, true); return false; }
            int seen = FoeTarget(c);
            if (c.Species != Species.Digger && seen >= 0) c.FightUntil = Tick + Ticks(_set.WildForget);
            if (!busy && Tick >= c.FightUntil) { StopFight(c, false); return false; }
            StepFoe(c);
            if (c.Watching < 0) c.Watching = seen; // Saldırırken de gördüğü bilinsin
            return true;
        }

        /// <summary>Kampından peşini bırakacak kadar uzakta. Baskındakiler yolun sonuna kadar gider.</summary>
        private bool IsTooFar(Creature c) => c.Clan.Raid == RaidState.None && FromHome(c) > _set.Leash + 10;

        /// <summary>Kendiliğinden saldırma anı, türün huyuna göre. Yavru, Dikenli ve Fenerci yalnız vurulunca ya da ailesi vurulunca dövüşür.</summary>
        private bool WantsFight(Creature c)
        {
            if (Tick < c.NextFight || !CanFight(c) || c.Mood == Mood.Return || c.Mood == Mood.Roar) return false;
            int t = c.Watching;
            if (t < 0) return false;
            float gap = To(c, t) - c.Radius;
            if (c.Clan.Raid != RaidState.None) return c.Clan.Raid != RaidState.Gathering && c.Species != Species.Scout && gap < _set.RaidAggro;
            switch (c.Species)
            {
                case Species.Rammer: return gap < _set.RamRange && FromHome(c) < _set.Leash;
                case Species.GreatHorn: return Tick < c.Cooldown;                      // Önce kükrer
                case Species.Crawler: return c.Mood == Mood.Hunt;                      // Çıktıktan sonra
                case Species.Sentry: return c.Mood == Mood.Stalk && gap < _set.SentryStop + 0.3f;
                case Species.Caller: return Tick < c.Cooldown && gap < _set.CallerWake + 3; // Önce Sürünenleri çağırır
                case Species.Pebble: return c.Mood == Mood.Scattered && Tick - c.MoodStart > Ticks(1) && gap < _set.PebbleReturn;
                case Species.Carved: return gap < _set.CarvedAggro;
                case Species.Digger: return c.Mood == Mood.Guard;                      // Fırlayınca
                case Species.Hearth: return gap < _set.HearthAggro;
                default: return false;
            }
        }

        /// <summary>Gömülü, yığın hâlinde ya da haber götüren yaratık dövüşe giremez.</summary>
        private static bool CanFight(Creature c)
        {
            if (!c.IsAlive || !IsWild(c) || c.MaxHealth <= 0) return false;
            switch (c.Mood)
            {
                case Mood.Report: case Mood.Found: case Mood.Pile: case Mood.Roll:
                case Mood.Buried: case Mood.Bury: case Mood.Dig: case Mood.Rumble: case Mood.Emerge: return false;
                default: return true;
            }
        }

        /// <summary>Vurulan dövüşür, yakınındaki ailesi yardıma gelir.</summary>
        private void Provoke(Creature c)
        {
            foreach (Creature o in c.Clan.List)
                if (CanFight(o) && !IsTooFar(o) && (o == c || Distance(o.X, o.Y, c.X, c.Y) < _set.HelpRange))
                    if (o.IsFighting) o.IsProvoked = true; else StartFight(o, true);
        }

        private void StartFight(Creature c, bool provoked)
        {
            bool erupted = c.Species == Species.Digger && c.Mood == Mood.Guard;
            Calm(c);
            c.IsFighting = true; c.IsProvoked = provoked;
            c.FightUntil = Tick + Ticks(c.Species == Species.Digger ? _set.DiggerUp : _set.WildForget);
            if (!provoked && !erupted) c.Cooldown = Tick + Ticks(_set.WildPause); // Fark edilmeye zaman tanır
        }

        /// <param name="gaveUp">Kampından çok uzaklaştı: canı dolar ki sınırda durup avlanılmasın.</param>
        private void StopFight(Creature c, bool gaveUp)
        {
            Calm(c);
            c.IsFighting = c.IsProvoked = false;
            c.NextFight = Tick + Ticks(_set.WildRest);
            if (gaveUp) c.Health = c.MaxHealth;
            if (c.Clan.Raid != RaidState.None) { Set(c, Mood.Raid); if (c.Clan.Path != null) c.PathAt = NearestOn(c.Clan.Path, c); }
            else if (c.Species == Species.Digger) { c.Cooldown = Tick + Ticks(_set.DiggerCooldown); Set(c, Mood.Bury, 0.8f); }
            else if (c.Species == Species.Crawler) { c.Target = -1; Set(c, Mood.Return); }
            else if (c.Family == Family.Horned && FromHome(c) > _set.Leash) Set(c, Mood.Return);
            else if (c.Species == Species.GreatHorn || c.Species == Species.Caller) c.Cooldown = Tick + Ticks(_set.WildRest); // Yeniden kükreyecek
        }

        /// <summary>Dövüş bitince biraz bekler, sonra yavaş yavaş iyileşir.</summary>
        private void Recover(Creature c)
        {
            if (c.Health < c.MaxHealth && Tick >= c.HurtAt + Ticks(_set.RecoverDelay)) c.Health = Math.Min(c.MaxHealth, c.Health + c.MaxHealth * _set.RecoverShare * _step);
        }

        /// <summary>Koca Boynuz kampını bırakmaz; uzaktakine gök taşı düşürür.</summary>
        private bool IsTethered(Creature c, float x, float y) =>
            IsWild(c) && c.Species == Species.GreatHorn && c.Clan.Raid == RaidState.None
            && Distance(x, y, c.Clan.X, c.Clan.Y) > _set.LeaderReach && Distance(x, y, c.Clan.X, c.Clan.Y) > FromHome(c);
    }
}
