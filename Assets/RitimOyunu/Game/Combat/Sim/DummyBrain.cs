using System;

namespace RitimOyunu.Game.Combat.Sim
{
    [Serializable]
    public sealed class DummySettings
    {
        /// <summary>0 = hep gerçek saldırı, 1 = hep feint.</summary>
        public double FeintChance = 0.35;
        public double MinWait = 0.8;
        public double MaxWait = 2;
        /// <summary>Feint, darbeden en çok bu kadar önce iptal edilir.</summary>
        public double LatestCancel = 0.18;
        /// <summary>Rakibin açık kaldığını fark etme süresi.</summary>
        public double Reaction = 0.25;
        /// <summary>Bunun altında dinlenir.</summary>
        public double RestBelow = 30;
        /// <summary>Bu uzaklıktan saldırıya başlar, metre.</summary>
        public double AttackFrom = 2;
        /// <summary>Oyuncuyu bu uzaklıkta fark eder, metre.</summary>
        public double NoticeFrom = 5.5;
        /// <summary>Oyuncu bu kadar uzaklaşınca peşini bırakır, metre.</summary>
        public double GiveUpFrom = 12;
        /// <summary>Ölenin yeniden kalkma süresi.</summary>
        public double RespawnTime = 3;
        /// <summary>Gördüğü saldırıyı son anda savuşturmayı deneme olasılığı. Feint'e de kanabilir.</summary>
        public double DeflectChance = 0.4;
        /// <summary>Savuşturunca hemen karşı saldırma olasılığı.</summary>
        public double RiposteChance = 0.6;
        /// <summary>Saldırının ağır olma olasılığı.</summary>
        public double HeavyChance = 0.2;
    }

    /// <summary>Bazen vuran, bazen feint atan, bazen savuşturan deneme rakibi. Oyuncuyla aynı komutları kullanır, hile yapmaz.</summary>
    public sealed class DummyBrain
    {
        private readonly CombatSim _sim;
        private readonly Fighter _self;
        private readonly Fighter _target;
        private readonly DummySettings _settings; // Oynarken değiştirilebilsin diye kopyalanmaz
        private uint _random;
        private int _nextAttack;
        private int _cancelAt = Fighter.Never;
        private int _sawOpenAt = Fighter.Never;
        private int _seenWindup = Fighter.Never;
        private int _blockAt = Fighter.Never;
        private int _blockUntil = Fighter.Never;

        public DummyBrain(CombatSim sim, int self, int target, DummySettings settings, uint seed)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _self = sim.Fighters[self];
            _target = sim.Fighters[target];
            _random = seed == 0 ? 1 : seed; // xorshift sıfırdan çıkamaz
            _nextAttack = sim.Tick + Wait();
        }

        /// <summary>Her Step'ten önce bir kez çağrılır.</summary>
        public void Think()
        {
            if (!_self.IsAlive || !_target.IsAlive) return;
            int tick = _sim.Tick;
            double dx = _target.X - _self.X, dz = _target.Z - _self.Z;
            double aim = Math.Atan2(dx, dz) * 180 / Math.PI;
            bool near = dx * dx + dz * dz <= _settings.AttackFrom * _settings.AttackFrom;
            if (Defend(tick, aim, near)) return;

            if (_self.Phase == FighterPhase.Windup)
            {
                _sim.Submit(new CombatCommand(tick, _self.Id, CombatAction.Aim, aim));
                if (tick == _cancelAt) _sim.Submit(new CombatCommand(tick, _self.Id, CombatAction.Cancel));
                return;
            }

            if (_target.Phase != FighterPhase.Open) _sawOpenAt = Fighter.Never;
            else if (_sawOpenAt == Fighter.Never) _sawOpenAt = tick;
            if (_self.Phase != FighterPhase.Free) return;

            bool punish = _sawOpenAt != Fighter.Never && tick - _sawOpenAt == CombatSim.ToTicks(_settings.Reaction);
            if (!near) { if (_nextAttack < tick) _nextAttack = tick; return; }
            if (!punish && (tick < _nextAttack || _self.Stamina < _settings.RestBelow)) return;

            _cancelAt = Fighter.Never;
            if (!punish && Next() < _settings.FeintChance)
            {
                // Hazırlık bu adımda başlar; iptal darbeden önceki son ana denk gelir
                int early = 1 + (int)(Next() * CombatSim.ToTicks(_settings.LatestCancel));
                _cancelAt = tick + Math.Max(1, _sim.WindupTicksOf(_self.Id) - early);
            }
            bool heavy = !punish && _cancelAt == Fighter.Never && Next() < _settings.HeavyChance;
            _sim.Submit(new CombatCommand(tick, _self.Id, heavy ? CombatAction.AttackHold : CombatAction.Attack, aim));
            _nextAttack = tick + _sim.WindupTicksOf(_self.Id) + Wait();
        }

        /// <summary>Hazırlığı görünce karar verir, darbeden hemen önce basar. Savunuyorsa true.</summary>
        private bool Defend(int tick, double aim, bool near)
        {
            if (_target.Phase == FighterPhase.Windup && _target.PhaseEnd != _seenWindup) // Ağırlaşınca bitişi değişir, yeniden karar verir
            {
                _seenWindup = _target.PhaseEnd;
                _blockAt = near && Next() < _settings.DeflectChance ? _target.PhaseEnd - 2 - (int)(Next() * 8) : Fighter.Never;
            }
            if (tick == _blockAt && _target.Phase == FighterPhase.Windup && _self.Phase == FighterPhase.Free)
            {
                _sim.Submit(new CombatCommand(tick, _self.Id, CombatAction.BlockDown, aim));
                _blockUntil = tick + CombatSim.ToTicks(0.25);
                return true;
            }
            if (_blockUntil == Fighter.Never) return false;
            foreach (CombatEvent happened in _sim.Events)
                if (happened.Kind == CombatEventKind.Deflected && happened.Target == _self.Id)
                {
                    _blockUntil = tick;
                    if (Next() < _settings.RiposteChance) _nextAttack = tick;
                }
            if (tick < _blockUntil) return true;
            _blockUntil = Fighter.Never;
            _sim.Submit(new CombatCommand(tick, _self.Id, CombatAction.BlockUp));
            return false;
        }

        private int Wait() => CombatSim.ToTicks(_settings.MinWait + Next() * (_settings.MaxWait - _settings.MinWait));

        private double Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / 4294967296.0;
        }
    }
}
