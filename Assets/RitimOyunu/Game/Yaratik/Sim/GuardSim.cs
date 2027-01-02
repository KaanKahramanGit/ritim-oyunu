using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Base'in koruyucusu: bir boss ve 2. seviyeden sonra küçük yardımcıları. Yalnız savunur, base'inden ayrılmaz; sahibine ve
    /// takımına dokunmaz. Ölünce bir süre sonra geri gelir. CreatureSim'den hemen sonra ilerler.
    /// </summary>
    public sealed class GuardSim
    {
        private const float SpotGap = 8.5f; // Boss'un ana binanın ortasına uzaklığı

        private readonly CreatureSim _sim;
        private readonly CreatureSettings _set;
        private readonly Clan _clan;
        private readonly List<Creature> _helpers = new List<Creature>();
        private readonly long[] _helperBack;
        private long _back = -1;

        public Creature Boss { get; }
        /// <summary>En üst seviyedekiler kadar; seviyesi gelmeyen ortada yoktur.</summary>
        public IReadOnlyList<Creature> Helpers => _helpers;
        public int Level { get; private set; }
        public GuardLevel Now => _set.Guard.Levels[Level];
        /// <summary>Boss ölüyse geri gelmesine kalan saniye, yoksa 0.</summary>
        public float SecondsToReturn => Boss.IsAlive || _back < 0 ? 0 : Math.Max(0, _back - _sim.Tick) / (float)WorldClock.TicksPerSecond;
        public bool IsOwn(Creature c) => c.Clan == _clan;

        /// <param name="x">Ana binanın ortası.</param>
        /// <param name="size">Türün gövde yarıçapı.</param>
        /// <param name="isFoe">Hedef listesindeki bu sıra base'in düşmanı mı?</param>
        public GuardSim(CreatureSim sim, CreatureSettings settings, Family family, float x, float y, Func<Species, float> size, Func<int, bool> isFoe)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _set = settings ?? throw new ArgumentNullException(nameof(settings));
            GuardSettings g = settings.Guard;
            _clan = sim.AddGuardClan(family, new Box(x - g.Roam, y - g.Roam, x + g.Roam, y + g.Roam), new Box(x - g.Sight, y - g.Sight, x + g.Sight, y + g.Sight), isFoe ?? throw new ArgumentNullException(nameof(isFoe)));
            var boss = (Species)((int)family * 4 + 3);
            Boss = sim.AddGuard(_clan, boss, size(boss) * BossSize);
            int most = 0;
            foreach (GuardLevel l in g.Levels) most = Math.Max(most, l.Helpers);
            for (int i = 0; i < most; i++) _helpers.Add(sim.AddGuard(_clan, (Species)((int)family * 4), size((Species)((int)family * 4))));
            _helperBack = new long[most];
            Apply();
            Return();
        }

        /// <summary>Türdeşlerinden biraz iridir; kampın boss'undan küçük kalır.</summary>
        public const float BossSize = 1.15f;

        /// <summary>Base seviye atladı: yeni yeteneği açılır. Canı dolmaz, yalnız aradaki fark eklenir.</summary>
        public void SetLevel(int level)
        {
            if (level == Level || IsRuin) return;
            Level = Math.Max(0, Math.Min(_set.Guard.Levels.Length - 1, level));
            Apply();
            if (!Boss.IsAlive) return;
            Boss.Health = Math.Max(1, Math.Min(Now.Health, Boss.Health + Now.Health - Boss.MaxHealth));
            Boss.MaxHealth = Now.Health;
            for (int i = 0; i < Now.Helpers; i++) if (!_helpers[i].IsAlive) Bring(i);
        }

        /// <summary>Base yıkıldı, yeri zindan oldu: boss daha güçlü kalkar ve ölünce bir daha gelmez.</summary>
        public bool IsRuin { get; private set; }
        /// <summary>Zindanın boss'u öldü.</summary>
        public bool IsCleared { get; private set; }

        /// <summary>Base yıkıldı. Boss ölü olsa da bir süre sonra zindanın boss'u olarak kalkar; kimin düşman olduğunu isFoe söylemeyi sürdürür.</summary>
        public void Fall()
        {
            if (IsRuin) return;
            Dismiss();
            IsRuin = true;
            Boss.OpenAttacks = 2 + Now.Skills; // Bir yeteneği fazla; olmayanı saymaz
            Boss.Rages = true;
            _back = _sim.Tick + Ticks(_set.Guard.RuinWait);
        }

        private void StepRuin()
        {
            if (IsCleared) return;
            if (_back < 0) { IsCleared = !Boss.IsAlive; return; }
            if (_sim.Tick < _back) return;
            _back = -1;
            _sim.PlaceGuard(Boss, 0, 0);
            _sim.Spawn(Boss, Now.Health * _set.Guard.RuinHealth / _set.TrialHealth[(int)Boss.Species]);
            for (int i = 0; i < Math.Min(_helpers.Count, Now.Helpers + _set.Guard.RuinHelpers); i++) Bring(i);
        }

        /// <summary>Base kalktı: koruyucular da gider.</summary>
        public void Dismiss()
        {
            _back = -1;
            _sim.Hide(Boss);
            foreach (Creature h in _helpers) _sim.Hide(h);
        }

        public void Step()
        {
            if (IsRuin) { StepRuin(); return; }
            if (!Boss.IsAlive)
            {
                if (_back < 0) _back = _sim.Tick + Ticks(Now.Respawn);
                else if (_sim.Tick >= _back) Return();
                return;
            }
            for (int i = 0; i < Now.Helpers; i++)
            {
                if (_helpers[i].IsAlive) { _helperBack[i] = -1; continue; }
                if (_helperBack[i] < 0) _helperBack[i] = _sim.Tick + Ticks(_set.Guard.HelperRespawn);
                else if (_sim.Tick >= _helperBack[i]) Bring(i);
            }
        }

        private void Apply()
        {
            Boss.OpenAttacks = 1 + Now.Skills;
            Boss.Rages = Now.Rages;
        }

        private void Return()
        {
            _back = -1;
            _sim.PlaceGuard(Boss, SpotGap, 0.4f);
            _sim.Spawn(Boss, Now.Health / _set.TrialHealth[(int)Boss.Species]);
            for (int i = 0; i < Now.Helpers; i++) if (!_helpers[i].IsAlive) Bring(i);
        }

        private void Bring(int i)
        {
            _helperBack[i] = -1;
            _sim.PlaceGuard(_helpers[i], SpotGap + 1, 0.4f + (i + 1) * 2 * MathF.PI / (_helpers.Count + 1));
            _sim.Spawn(_helpers[i], 1);
        }

        private static int Ticks(float seconds) => (int)MathF.Round(seconds * WorldClock.TicksPerSecond);
    }
}
