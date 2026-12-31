using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Dövüş kuralları. Dünya saatinin her tikinde bir kez Step çağrılır; aynı komutlar her zaman aynı sonucu verir.
    /// Sıra: komutlar, iptaller, evreler ve dönüş, darbeler, stamina. Aynı tikteki darbeler birlikte
    /// uygulanır; dövüşçünün numarası kimseye üstünlük vermez.
    /// </summary>
    public sealed class CombatSim
    {
        /// <summary>WorldClock ile aynı olmalı.</summary>
        public const int TicksPerSecond = 60;

        private enum Outcome { Hit, Blocked, Deflected }

        private readonly struct Contact
        {
            public readonly Fighter Attacker;
            public readonly Fighter Target;
            public readonly Outcome Outcome;

            public Contact(Fighter attacker, Fighter target, Outcome outcome)
            {
                Attacker = attacker;
                Target = target;
                Outcome = outcome;
            }
        }

        private readonly List<Fighter> _fighters = new List<Fighter>();
        private readonly List<CombatCommand> _commands = new List<CombatCommand>();
        private readonly List<CombatEvent> _events = new List<CombatEvent>();
        private readonly List<Contact> _contacts = new List<Contact>();
        private readonly List<RangedHit> _ranged = new List<RangedHit>();
        private readonly List<Outcome> _rangedOutcomes = new List<Outcome>();
        private readonly List<Fighter> _baited = new List<Fighter>();
        private CombatSettings _settings;

        public CombatSim(CombatSettings settings) { Apply(settings); }

        /// <summary>Sıradaki adımın numarası.</summary>
        public int Tick { get; private set; }
        public int WindupTicks => ToTicks(_settings.Windup);
        public IReadOnlyList<Fighter> Fighters => _fighters;
        /// <summary>Son adımda olanlar.</summary>
        public IReadOnlyList<CombatEvent> Events => _events;

        /// <summary>Ayarları değiştirir. Başlamış evreler eski süresiyle biter.</summary>
        public void Apply(CombatSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.MaxHealth <= 0 || settings.MaxStamina <= 0)
                throw new ArgumentException("Can ve stamina sıfırdan büyük olmalı.", nameof(settings));
            _settings = settings.Clone();
        }

        public static int ToTicks(double seconds) =>
            Math.Max(1, (int)Math.Round(seconds * TicksPerSecond, MidpointRounding.AwayFromZero));

        public Fighter Add(double x, double z, double facing, bool ranged = false)
        {
            var fighter = new Fighter(_fighters.Count) { X = x, Z = z, Facing = Normalize(facing), Ranged = ranged };
            _fighters.Add(fighter);
            Revive(fighter.Id);
            return fighter;
        }

        public void SetRanged(int id, bool ranged) => _fighters[id].Ranged = ranged;

        /// <summary>Canı ve staminayı doldurur, süren her şeyi bitirir.</summary>
        public void Revive(int id)
        {
            Fighter fighter = _fighters[id];
            fighter.Health = _settings.MaxHealth;
            fighter.Stamina = _settings.MaxStamina;
            fighter.ActionDirection = fighter.Aim = fighter.Facing;
            fighter.AttackHeld = fighter.DashHeld = fighter.BlockHeld = fighter.FaceHeld = fighter.InFight = fighter.IsHidden = false;
            fighter.PressTick = fighter.LastFightTick = fighter.RunReadyTick = fighter.FaceHoldEnd = fighter.RevealTick = Fighter.Never;
            Enter(fighter, FighterPhase.Free, 0);
        }

        /// <summary>Yürüyüş sistemi konumu buradan bildirir. Yön yalnız dövüş boştayken uygulanır.</summary>
        public void Place(int id, double x, double z, double facing)
        {
            Fighter fighter = _fighters[id];
            fighter.X = x;
            fighter.Z = z;
            if (!fighter.CombatOwnsFacing) fighter.Facing = fighter.ActionDirection = Normalize(facing);
        }

        /// <summary>Dövüşçü çalının içinde mi? Gizli olup olmadığına Step karar verir.</summary>
        public void SetCover(int id, bool inCover) => _fighters[id].InCover = inCover;

        /// <summary>Yürüyüş hızının çarpanı. Saldırırken (hazırlık, basılı tutma, toparlanma) tuşla yürünmez: 0.</summary>
        public double MoveScale(int id)
        {
            Fighter fighter = _fighters[id];
            switch (fighter.Phase)
            {
                case FighterPhase.Free: return fighter.IsBlocking ? _settings.BlockMoveScale : 1;
                case FighterPhase.Open:
                case FighterPhase.Exhausted: return _settings.SlowMoveScale;
                default: return 0;
            }
        }

        /// <summary>Hamlenin ya da itilmenin hareketi, ForcedDirection yönünde metre/saniye. Yürüyüşün yerine geçer.</summary>
        public double ForcedSpeed(int id)
        {
            Fighter fighter = _fighters[id];
            if (fighter.Phase == FighterPhase.Dodge)
            {
                int moving = Math.Min(ToTicks(_settings.DodgeMoveTime), fighter.PhaseEnd - fighter.PhaseStart);
                // Evre Tick'in bir önceki adımında başladı: ilk hareket PhaseStart + 1'dedir
                return Tick - fighter.PhaseStart <= moving ? _settings.DodgeDistance * TicksPerSecond / moving : 0;
            }
            double distance = fighter.Phase == FighterPhase.Staggered ? fighter.PushDistance
                : fighter.Phase == FighterPhase.Strike ? Lunge(fighter) : 0;
            return distance == 0 ? 0 : distance * TicksPerSecond / Math.Max(1, fighter.PhaseEnd - fighter.PhaseStart);
        }

        public double ForcedDirection(int id) =>
            _fighters[id].Phase == FighterPhase.Staggered ? _fighters[id].PushDirection : _fighters[id].ActionDirection;

        private double Lunge(Fighter fighter) =>
            fighter.IsDashing ? _settings.DashDistance
            : fighter.Ranged ? 0
            : fighter.IsHeavy ? _settings.HeavyLunge : _settings.LungeDistance;

        /// <summary>Hazırlık bu tikte bitse atılarak mı vurur? Ağırlaşmış saldırı artık atılmaya dönmez.</summary>
        private static bool WillDash(Fighter fighter) => fighter.AttackHeld && fighter.DashHeld && !fighter.IsHeavy;
        private int RecoveryTicks(Fighter fighter) => ToTicks(fighter.IsHeavy ? _settings.HeavyRecovery : _settings.Recovery);

        /// <summary>
        /// Koşmak isteyen her tikte bir kez sorar. Savaşta stamina harcatır; bitince kırılmaz, yalnız koşu kesilir.
        /// </summary>
        public bool TryRun(int id)
        {
            Fighter fighter = _fighters[id];
            if (fighter.Phase != FighterPhase.Free || fighter.IsBlocking || Tick < fighter.RunReadyTick) return false;
            if (!fighter.InFight) return true;
            double cost = _settings.RunCostPerSecond / TicksPerSecond;
            if (fighter.Stamina <= cost)
            {
                fighter.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
                return false;
            }
            Spend(fighter, cost);
            return true;
        }

        /// <summary>Elinde iş görebilir mi (ağaç kesmek gibi)? Hamle, blok ve sendeleme sürerken göremez.</summary>
        public bool CanWork(int id) => _fighters[id].Phase == FighterPhase.Free && !_fighters[id].IsBlocking;

        /// <summary>İşin bedelini öder. Çalıda gizli iş görülmez: çalışan görünür olur.</summary>
        public void Work(int id, double cost)
        {
            Spend(_fighters[id], cost);
            _fighters[id].RevealTick = Tick;
        }

        /// <summary>Komutu sıradaki adıma ekler. Geçmiş ya da gelecek adımın komutu kabul edilmez.</summary>
        public bool Submit(CombatCommand command)
        {
            if (command.Tick != Tick || command.Fighter < 0 || command.Fighter >= _fighters.Count) return false;
            if (double.IsNaN(command.Aim) || double.IsInfinity(command.Aim)) return false;
            _commands.Add(command);
            return true;
        }

        /// <summary>Mermi bu dövüşçüye değer mi? Dodge'un güvenli anında ve ölüyken içinden geçer.</summary>
        public bool CanBeHit(int id) => _fighters[id].IsAlive && !IsSafe(_fighters[id]);

        /// <summary>Uzak bir etkinin değdiğini bildirir; sıradaki adımda yakın darbelerle birlikte çözülür.</summary>
        public void Report(RangedHit hit) => _ranged.Add(hit);

        public void Step()
        {
            _events.Clear();
            foreach (CombatCommand command in _commands)
                if (command.Action != CombatAction.Cancel) Read(command);
            ResolveCancels();
            _commands.Clear();
            foreach (Fighter fighter in _fighters) Advance(fighter);
            ResolveStrikes();
            foreach (Fighter fighter in _fighters) Finish(fighter);
            Tick++;
        }

        private void Read(CombatCommand command)
        {
            Fighter fighter = _fighters[command.Fighter];
            if (!fighter.IsAlive) return;
            double aim = Normalize(command.Aim);
            switch (command.Action)
            {
                case CombatAction.Aim:
                    fighter.Aim = aim;
                    break;
                case CombatAction.Attack:
                case CombatAction.AttackHold:
                case CombatAction.Dodge:
                    if (command.Action != CombatAction.Dodge) fighter.AttackHeld = command.Action == CombatAction.AttackHold;
                    fighter.Pressed = command.Action;
                    fighter.PressTick = Tick;
                    fighter.PressAim = aim;
                    break;
                case CombatAction.AttackRelease:
                    fighter.AttackHeld = false;
                    break;
                case CombatAction.DashHold:
                case CombatAction.DashRelease:
                    fighter.DashHeld = command.Action == CombatAction.DashHold;
                    break;
                case CombatAction.BlockDown:
                    if (fighter.BlockHeld) break;
                    fighter.BlockHeld = true;
                    fighter.BlockPaid = false;
                    fighter.BlockPressTick = Tick;
                    fighter.Aim = aim;
                    TryRaiseBlock(fighter);
                    break;
                case CombatAction.BlockUp:
                    if (fighter.IsBlocking)
                    {
                        if (!fighter.BlockMet) DelayBlock(fighter, _settings.BlockCooldown);
                        fighter.FaceHeld = true;
                        fighter.FaceHoldEnd = Tick + ToTicks(_settings.FaceHoldTime);
                    }
                    fighter.BlockHeld = false;
                    LowerBlock(fighter);
                    break;
            }
        }

        /// <summary>İptaller bütün basışlardan sonra çözülür ki aynı adımda basan da kanmış sayılsın.</summary>
        private void ResolveCancels()
        {
            _baited.Clear();
            foreach (CombatCommand command in _commands)
            {
                if (command.Action != CombatAction.Cancel) continue;
                Fighter fighter = _fighters[command.Fighter];
                if (fighter.Phase != FighterPhase.Windup || fighter.Stamina <= 0) continue;

                Spend(fighter, _settings.CancelCost);
                Emit(CombatEventKind.Cancelled, fighter);
                foreach (Fighter target in _fighters)
                {
                    if (target == fighter || !target.IsBlocking || !Reaches(fighter, target, WillDash(fighter) ? _settings.DashDistance : _settings.LungeDistance)) continue;
                    if (target.BlockPressTick < fighter.PhaseStart || !PressedAtLastMoment(target)) continue;
                    Emit(CombatEventKind.Baited, fighter, target);
                    _baited.Add(target);
                }
                fighter.PressTick = Fighter.Never;
                DelayBlock(fighter, _settings.CancelBlockDelay);
                Enter(fighter, FighterPhase.Free, 0);
            }
            foreach (Fighter target in _baited) Enter(target, FighterPhase.Open, ToTicks(_settings.BaitedTime));
        }

        private void Advance(Fighter fighter)
        {
            if (!fighter.IsAlive) return;
            if (fighter.Phase != FighterPhase.Free && Tick >= fighter.PhaseEnd)
            {
                switch (fighter.Phase)
                {
                    case FighterPhase.Windup:
                        bool dash = WillDash(fighter);
                        if (fighter.AttackHeld && !fighter.IsHeavy && !dash)
                        {
                            // Artık bırakmak ağır saldırıyı hafifletmez; yalnız iptal edilebilir
                            fighter.IsHeavy = true;
                            fighter.PhaseEnd = Tick + ToTicks(_settings.HeavyCharge);
                            Emit(CombatEventKind.ChargeStarted, fighter);
                            break;
                        }
                        Spend(fighter, dash ? _settings.DashCost : fighter.IsHeavy ? _settings.HeavyCost : _settings.AttackCost);
                        fighter.Struck.Clear();
                        Enter(fighter, FighterPhase.Strike, ToTicks(dash ? _settings.DashStrike : _settings.Strike));
                        fighter.IsDashing = dash;
                        Emit(CombatEventKind.StrikeStarted, fighter);
                        break;
                    case FighterPhase.Strike:
                        Enter(fighter, FighterPhase.Recovery, RecoveryTicks(fighter));
                        break;
                    default:
                        Enter(fighter, FighterPhase.Free, 0);
                        break;
                }
            }

            if (fighter.Phase == FighterPhase.Free && fighter.Stamina > 0)
            {
                if (Tick - fighter.PressTick <= ToTicks(_settings.InputMemory)) StartPressed(fighter);
                else TryRaiseBlock(fighter);
            }
            if (Tick >= fighter.FaceHoldEnd) fighter.FaceHeld = false;
            if (fighter.IsBlocking) HoldStance(fighter);
            else if (fighter.Phase == FighterPhase.Windup) TrackAim(fighter);
        }

        private void StartPressed(Fighter fighter)
        {
            fighter.PressTick = Fighter.Never;
            if (fighter.Pressed == CombatAction.Dodge)
            {
                Spend(fighter, _settings.DodgeCost);
                fighter.ActionDirection = fighter.PressAim;
                Enter(fighter, FighterPhase.Dodge, ToTicks(_settings.DodgeTime));
                Emit(CombatEventKind.DodgeStarted, fighter);
                return;
            }
            fighter.Aim = fighter.PressAim;
            fighter.ActionDirection = ChooseDirection(fighter);
            bool behind = IsBehind(fighter, _settings.AttackArc);
            // Dönüş hazırlığa eklenir: elle dönüp vuran her zaman daha hızlıdır
            Enter(fighter, FighterPhase.Windup, ToTicks(_settings.Windup) + (behind ? ToTicks(_settings.BackTurnTime) : 0));
            if (behind) StartTurningBack(fighter);
            Emit(CombatEventKind.WindupStarted, fighter);
        }

        private void TryRaiseBlock(Fighter fighter)
        {
            if (!fighter.BlockHeld || fighter.IsBlocking || fighter.Phase != FighterPhase.Free) return;
            if (fighter.Stamina <= 0 || Tick < fighter.BlockReadyTick) return;
            fighter.IsBlocking = true;
            fighter.BlockMet = false;
            fighter.ActionDirection = ChooseDirection(fighter);
            if (IsBehind(fighter, _settings.BlockArc)) StartTurningBack(fighter);
            if (fighter.BlockPaid) return; // Aynı basış ikinci kez ödetmez
            fighter.BlockPaid = true;
            Spend(fighter, _settings.BlockPressCost);
            Emit(CombatEventKind.BlockRaised, fighter);
        }

        /// <summary>Fare, çaprazların bile yetişemediği yerde mi?</summary>
        private bool IsBehind(Fighter fighter, double arc) =>
            Math.Abs(Difference(fighter.Facing, fighter.Aim)) > _settings.DiagonalAngle + arc / 2 + 1e-6;

        /// <summary>Arkaya basılan blok ve saldırı gövdeyi oraya döndürür.</summary>
        private void StartTurningBack(Fighter fighter)
        {
            fighter.IsTurningBack = true;
            fighter.BackTurnEnd = Tick + ToTicks(_settings.BackTurnTime);
            fighter.ActionDirection = fighter.Facing;
        }

        private void TurnBack(Fighter fighter)
        {
            // Süre açıya bağlı değildir; yoksa elle dönmekten hızlı olabilirdi. İlk adımda bile gözle görülür.
            if (Tick >= fighter.BackTurnEnd)
            {
                fighter.Facing = fighter.Aim;
                fighter.IsTurningBack = false;
            }
            else fighter.Facing = Normalize(fighter.Facing + Difference(fighter.Facing, fighter.Aim) / (fighter.BackTurnEnd - Tick + 1));
            fighter.ActionDirection = fighter.Facing;
        }

        private void DelayBlock(Fighter fighter, double seconds) =>
            fighter.BlockReadyTick = Math.Max(fighter.BlockReadyTick, Tick + ToTicks(seconds));

        private static void LowerBlock(Fighter fighter) => fighter.IsBlocking = fighter.IsTurningBack = false;

        /// <summary>Savaş duruşu: gövde ve kalkan fareyi sınırlı hızla izler; kalkan gövdenin önünden ayrılmaz.</summary>
        private void HoldStance(Fighter fighter)
        {
            double turn = Difference(fighter.Facing, fighter.Aim);
            if (fighter.IsTurningBack)
            {
                TurnBack(fighter); // Kalkan ancak dönüş bitince korur
                return;
            }
            double step = _settings.StanceTurnSpeed / TicksPerSecond;
            double shield = Difference(fighter.Facing, fighter.ActionDirection);
            double body = Clamp(turn, step);
            fighter.Facing = Normalize(fighter.Facing + body);
            shield -= body;
            shield += Clamp(Clamp(turn - body, _settings.DiagonalAngle) - shield, step);
            fighter.ActionDirection = Normalize(fighter.Facing + Clamp(shield, _settings.DiagonalAngle));
        }

        /// <summary>Hazırlıkta yön, gövde dönmeden ön ile çaprazlar arasında değişebilir. Arkaya basıldıysa önce dönüş biter.</summary>
        private void TrackAim(Fighter fighter)
        {
            if (fighter.IsTurningBack)
            {
                TurnBack(fighter);
                return;
            }
            double now = Difference(fighter.Facing, fighter.ActionDirection);
            double wanted = Difference(fighter.Facing, ChooseDirection(fighter));
            double step = _settings.DirectionChangeSpeed / TicksPerSecond;
            fighter.ActionDirection = Normalize(fighter.Facing + now + Clamp(wanted - now, step));
        }

        /// <summary>
        /// Fareye en yakın yön: ön, sağ çapraz ya da sol çapraz. Fare arkadaysa yakın çapraz seçilir.
        /// Uzaktan saldıran çaprazların arasında istediği yere nişan alır.
        /// </summary>
        private double ChooseDirection(Fighter fighter)
        {
            double offset = Difference(fighter.Facing, fighter.Aim);
            if (fighter.Ranged && !fighter.IsBlocking) return Normalize(fighter.Facing + Clamp(offset, _settings.DiagonalAngle));
            if (Math.Abs(offset) <= _settings.DiagonalAngle / 2) return fighter.Facing;
            return Normalize(fighter.Facing + Math.Sign(offset) * _settings.DiagonalAngle);
        }

        private void ResolveStrikes()
        {
            _contacts.Clear();
            foreach (Fighter attacker in _fighters)
            {
                if (attacker.Phase != FighterPhase.Strike || attacker.Ranged) continue;
                foreach (Fighter target in _fighters)
                {
                    if (target == attacker || !target.IsAlive || attacker.Struck.Contains(target.Id)) continue;
                    if (IsSafe(target) || !Reaches(attacker, target, 0)) continue;
                    attacker.Struck.Add(target.Id);
                    _contacts.Add(new Contact(attacker, target, Judge(target, attacker.X, attacker.Z)));
                }
            }

            _rangedOutcomes.Clear();
            foreach (RangedHit hit in _ranged)
                _rangedOutcomes.Add(Settings(hit.Kind).CanBeBlocked ? Judge(_fighters[hit.Target], hit.FromX, hit.FromZ) : Outcome.Hit);

            foreach (Contact contact in _contacts)
            {
                contact.Attacker.LastFightTick = contact.Target.LastFightTick = Tick;
                switch (contact.Outcome)
                {
                    case Outcome.Hit:
                        Hurt(contact.Attacker, contact.Target);
                        break;
                    case Outcome.Blocked:
                        contact.Target.BlockMet = true;
                        Spend(contact.Target, contact.Attacker.IsHeavy ? _settings.HeavyBlockedCost : _settings.BlockedHitCost);
                        Emit(CombatEventKind.Blocked, contact.Attacker, contact.Target);
                        break;
                    case Outcome.Deflected:
                        contact.Target.BlockMet = true;
                        Spend(contact.Attacker, _settings.DeflectDamage);
                        if (contact.Attacker.Phase == FighterPhase.Strike)
                            Enter(contact.Attacker, FighterPhase.Recovery, RecoveryTicks(contact.Attacker));
                        Emit(CombatEventKind.Deflected, contact.Attacker, contact.Target);
                        break;
                }
            }

            ResolveRanged();

            foreach (Fighter fighter in _fighters)
            {
                if (!fighter.IsAlive || fighter.Health > 0) continue;
                fighter.BlockHeld = false;
                Enter(fighter, FighterPhase.Dead, 0);
                Emit(CombatEventKind.Died, fighter);
            }
        }

        private void ResolveRanged()
        {
            for (int i = 0; i < _ranged.Count; i++)
            {
                RangedHit hit = _ranged[i];
                Fighter attacker = _fighters[hit.Attacker], target = _fighters[hit.Target];
                if (!CanBeHit(target.Id)) continue;
                RangedSettings settings = Settings(hit.Kind);
                if (settings.StartsFight) attacker.LastFightTick = target.LastFightTick = Tick;
                if (_rangedOutcomes[i] != Outcome.Hit)
                {
                    target.BlockMet = true;
                    if (_rangedOutcomes[i] == Outcome.Blocked) Spend(target, settings.BlockedCost);
                    Emit(_rangedOutcomes[i] == Outcome.Blocked ? CombatEventKind.Blocked : CombatEventKind.Deflected, attacker, target);
                    continue;
                }
                target.Health = Math.Max(0, target.Health - (hit.Damage > 0 ? hit.Damage : settings.Damage));
                if (settings.StaminaDamage > 0) Spend(target, settings.StaminaDamage);
                Emit(hit.Kind == RangedKind.Poison || hit.Kind == RangedKind.HeavyPoison ? CombatEventKind.Poisoned : CombatEventKind.Hit, attacker, target);
                if (settings.Stagger <= 0) continue;
                Stagger(target, settings.Stagger);
                if (target.Phase != FighterPhase.Staggered || target.PhaseStart != Tick) continue;
                target.PushDistance = settings.Push;
                target.PushDirection = Normalize(Math.Atan2(target.X - hit.FromX, target.Z - hit.FromZ) * 180 / Math.PI);
            }
            _ranged.Clear();
        }

        private RangedSettings Settings(RangedKind kind)
        {
            switch (kind)
            {
                case RangedKind.Arrow: return _settings.Arrow;
                case RangedKind.Magic: return _settings.Magic;
                case RangedKind.Drum: return _settings.Drum;
                case RangedKind.HeavyArrow: return _settings.HeavyArrow;
                case RangedKind.HeavyMagic: return _settings.HeavyMagic;
                case RangedKind.HeavyDrum: return _settings.HeavyDrum;
                case RangedKind.HeavyPoison: return _settings.HeavyPoison;
                case RangedKind.FallingTree: return _settings.FallingTree;
                default: return _settings.Poison;
            }
        }

        private void Hurt(Fighter attacker, Fighter target)
        {
            bool finisher = target.Phase == FighterPhase.Exhausted;
            double damage = attacker.IsHeavy ? _settings.HeavyDamage : _settings.AttackDamage;
            target.Health = Math.Max(0, target.Health - (finisher ? Math.Max(damage, _settings.FinisherDamage) : damage));
            target.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
            Emit(finisher ? CombatEventKind.Finisher : CombatEventKind.Hit, attacker, target);
            Stagger(target, attacker.IsHeavy ? _settings.HeavyStagger : _settings.StaggerTime);
        }

        private void Stagger(Fighter target, double seconds)
        {
            switch (target.Phase)
            {
                case FighterPhase.Windup:
                    Spend(target, _settings.CancelCost); // Yarıda kalan hamle de bedava değildir
                    break;
                case FighterPhase.Free:
                case FighterPhase.Recovery:
                case FighterPhase.Dodge:
                    break;
                default:
                    return; // Çıkmış darbe kesilmez; sendeleyen, açık kalan ve kırılanın süresi uzamaz
            }
            target.PressTick = Fighter.Never;
            Enter(target, FighterPhase.Staggered, ToTicks(seconds));
            target.PushDistance = 0;
        }

        private Outcome Judge(Fighter target, double fromX, double fromZ)
        {
            if (!target.IsBlocking || target.IsTurningBack || !Within(target, fromX, fromZ, _settings.BlockArc)) return Outcome.Hit;
            return PressedAtLastMoment(target) ? Outcome.Deflected : Outcome.Blocked;
        }

        private bool IsSafe(Fighter fighter) =>
            fighter.Phase == FighterPhase.Dodge && Tick - fighter.PhaseStart < ToTicks(_settings.DodgeSafeTime);

        private void Finish(Fighter fighter)
        {
            fighter.InFight = fighter.IsAlive && Tick - fighter.LastFightTick < ToTicks(_settings.FightTime);
            fighter.IsHidden = fighter.InCover && fighter.IsAlive && !fighter.InFight && Tick - fighter.RevealTick >= ToTicks(_settings.RevealTime);
            if (!fighter.IsAlive) return;
            // Son staminayla basılan blok, son an penceresi bitene kadar korur
            bool lastBlock = fighter.IsBlocking && PressedAtLastMoment(fighter);
            if (fighter.Stamina <= 0 && fighter.Phase == FighterPhase.Free && !lastBlock)
            {
                Enter(fighter, FighterPhase.Exhausted, ToTicks(_settings.ExhaustedTime));
                Emit(CombatEventKind.Exhausted, fighter);
            }

            bool resting = fighter.Phase == FighterPhase.Free || fighter.Phase == FighterPhase.Exhausted;
            // Biten stamina önce kırılmayı başlatmalı; yoksa ceza hiç gelmez
            if (!resting || lastBlock || Tick - fighter.LastSpendTick < ToTicks(_settings.RegenDelay)) return;
            double perTick = _settings.RegenPerSecond / TicksPerSecond;
            if (fighter.IsBlocking) perTick *= _settings.BlockRegenScale;
            fighter.Stamina = Math.Min(_settings.MaxStamina, fighter.Stamina + perTick);
        }

        private bool PressedAtLastMoment(Fighter fighter) =>
            Tick - fighter.BlockPressTick <= ToTicks(_settings.LastMomentWindow);

        private bool Reaches(Fighter attacker, Fighter target, double extra)
        {
            double dx = target.X - attacker.X, dz = target.Z - attacker.Z, range = _settings.AttackRange + extra;
            return dx * dx + dz * dz <= range * range && Within(attacker, target.X, target.Z, _settings.AttackArc);
        }

        /// <summary>Nokta, from'un hamle yönündeki toplam arc derecelik dilimde mi?</summary>
        private static bool Within(Fighter from, double x, double z, double arc)
        {
            double dx = x - from.X, dz = z - from.Z;
            if (dx == 0 && dz == 0) return true;
            double direction = Math.Atan2(dx, dz) * 180 / Math.PI;
            return Math.Abs(Difference(from.ActionDirection, direction)) <= arc / 2 + 1e-6;
        }

        private void Enter(Fighter fighter, FighterPhase phase, int ticks)
        {
            fighter.Phase = phase;
            if (phase != FighterPhase.Strike && phase != FighterPhase.Recovery) fighter.IsHeavy = false;
            fighter.IsDashing = false;
            fighter.PhaseStart = Tick;
            fighter.PhaseEnd = Tick + ticks;
            LowerBlock(fighter);
        }

        private void Spend(Fighter fighter, double cost)
        {
            fighter.Stamina = Math.Max(0, fighter.Stamina - cost);
            fighter.LastSpendTick = Tick;
        }

        private void Emit(CombatEventKind kind, Fighter actor, Fighter target = null)
        {
            _events.Add(new CombatEvent(Tick, kind, actor.Id, target == null ? -1 : target.Id));
            switch (kind)
            {
                case CombatEventKind.WindupStarted:
                case CombatEventKind.ChargeStarted:
                case CombatEventKind.StrikeStarted:
                    actor.RevealTick = Tick;
                    break;
                case CombatEventKind.Hit:
                case CombatEventKind.Poisoned:
                case CombatEventKind.Finisher:
                case CombatEventKind.Blocked:
                case CombatEventKind.Deflected:
                    target.RevealTick = Tick;
                    break;
            }
        }

        private static double Clamp(double value, double limit) => Math.Max(-limit, Math.Min(limit, value));

        private static double Normalize(double angle)
        {
            angle %= 360;
            if (angle < 0) angle += 360;
            return angle >= 360 ? 0 : angle; // Çok küçük eksi sayılar yuvarlanınca tam 360 olur
        }

        /// <summary>from'dan to'ya en kısa dönüş, -180 ile 180 arası.</summary>
        private static double Difference(double from, double to)
        {
            double difference = Normalize(to - from);
            return difference > 180 ? difference - 360 : difference;
        }
    }
}
