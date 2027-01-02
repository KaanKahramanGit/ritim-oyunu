using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Dövüş kuralları. Dünya saatinin her tikinde bir kez Step çağrılır; aynı komutlar her zaman aynı sonucu verir.
    /// Sıra: komutlar, iptaller, süren etkiler, evreler ve dönüş, darbeler, stamina, dinlenme. Aynı tikteki darbeler birlikte
    /// uygulanır; dövüşçünün numarası kimseye üstünlük vermez.
    /// </summary>
    public sealed partial class CombatSim
    {
        /// <summary>WorldClock ile aynı olmalı.</summary>
        public const int TicksPerSecond = 60;
        /// <summary>Saldırı hızı ne olursa olsun toparlanma bundan kısa olmaz; saldıran hep biraz açık kalır.</summary>
        public const double MinRecovery = 0.1;

        private enum Outcome { Hit, Blocked, Deflected, Guarded }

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
        private AbilityEffect _venom, _brew;

        public CombatSim(CombatSettings settings) { Apply(settings); }

        /// <summary>Sıradaki adımın numarası.</summary>
        public int Tick { get; private set; }
        public int WindupTicks => ToTicks(_settings.Windup);
        internal CombatSettings Rules => _settings;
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
            if (_venom == null || _venom.Duration != settings.VenomTime) _venom = new AbilityEffect { Duration = settings.VenomTime, DamagePerSecond = 1 };
            if (_brew == null || _brew.Duration != settings.BrewTime || _brew.DamagePerSecond != settings.BrewDamage) _brew = new AbilityEffect { Duration = settings.BrewTime, DamagePerSecond = settings.BrewDamage };
        }

        public static int ToTicks(double seconds) =>
            Math.Max(1, (int)Math.Round(seconds * TicksPerSecond, MidpointRounding.AwayFromZero));

        public Fighter Add(double x, double z, double facing, bool ranged = false)
        {
            var fighter = new Fighter(_fighters.Count) { X = x, Z = z, Facing = Normalize(facing), ShootsBare = ranged, Team = _fighters.Count };
            _fighters.Add(fighter);
            Revive(fighter.Id);
            return fighter;
        }

        public void SetRanged(int id, bool ranged) => _fighters[id].ShootsBare = ranged;

        public void SetTeam(int id, int team) => _fighters[id].Team = team;
        public void SetArena(int id, int arena) => _fighters[id].Arena = arena;

        /// <summary>Dost: aynı takımda ve aynı PvP alanında değil. Kendisi her zaman dostudur.</summary>
        private static bool AreFriends(Fighter a, Fighter b) => a == b || a.Team == b.Team && (a.Arena == 0 || a.Arena != b.Arena);

        /// <summary>Bu dövüşçünün darbesi ötekine işler mi? Dostun içinden geçer. Devrilen ağaç dost tanımaz.</summary>
        public bool CanHarm(int attacker, int target) => attacker != target && !AreFriends(_fighters[attacker], _fighters[target]);

        public double MaxHealth(int id) => Math.Max(1, _settings.MaxHealth + _fighters[id].Stats.ExtraHealth);
        public double MaxStamina(int id) => Math.Max(1, _settings.MaxStamina + _fighters[id].Stats.ExtraStamina);
        public double MaxMana(int id) => Math.Max(1, _settings.MaxMana + _fighters[id].Stats.ExtraMana);

        /// <summary>Dövüşçünün güçlendirmelerini değiştirir. Can, stamina ve mananın doluluk oranı aynı kalır; tak çıkar yaparak can dolmaz.</summary>
        public void SetStats(int id, FighterStats stats)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            Fighter fighter = _fighters[id];
            double health = fighter.Health / MaxHealth(id), stamina = fighter.Stamina / MaxStamina(id), mana = fighter.Mana / MaxMana(id);
            fighter.BaseStats = stats.Clone();
            Combine(fighter);
            fighter.Health = health * MaxHealth(id);
            fighter.Stamina = stamina * MaxStamina(id);
            fighter.Mana = mana * MaxMana(id);
        }

        /// <summary>Canı, staminayı ve manayı doldurur, süren her şeyi bitirir.</summary>
        public void Revive(int id)
        {
            Fighter fighter = _fighters[id];
            fighter.EffectList.Clear();
            fighter.Gas.Clear();
            ResetTrait(fighter);
            Combine(fighter);
            fighter.Health = MaxHealth(id);
            fighter.Stamina = MaxStamina(id);
            fighter.Mana = MaxMana(id);
            fighter.HealthFlask = new FlaskState(fighter.HealthFlask.Charge);
            fighter.ManaFlask = new FlaskState(fighter.ManaFlask.Charge);
            fighter.ActionDirection = fighter.Aim = fighter.Facing;
            fighter.AttackHeld = fighter.BlockHeld = fighter.FaceHeld = fighter.InFight = fighter.IsHidden = false;
            fighter.IsWeaponAway = fighter.IsSwapping = false;
            ResetArsenal(fighter);
            fighter.LeapReadyTick = Fighter.Never;
            TakeInHand(fighter);
            fighter.PressTick = fighter.LastFightTick = fighter.LastHarmTick = fighter.RunReadyTick = fighter.FaceHoldEnd = fighter.RevealTick = Fighter.Never;
            Enter(fighter, FighterPhase.Free, 0);
        }

        /// <summary>Yürüyüş sistemi konumu buradan bildirir. Yön yalnız dövüş boştayken uygulanır.</summary>
        public void Place(int id, double x, double z, double facing)
        {
            Fighter fighter = _fighters[id];
            if (Math.Abs(fighter.X - x) + Math.Abs(fighter.Z - z) > 1e-4) fighter.MovedTick = Tick;
            fighter.X = x;
            fighter.Z = z;
            if (!fighter.CombatOwnsFacing) fighter.Facing = fighter.ActionDirection = Normalize(facing);
        }

        /// <summary>Dövüşçü çalının içinde mi? Gizli olup olmadığına Step karar verir.</summary>
        public void SetCover(int id, bool inCover) => _fighters[id].InCover = inCover;

        /// <summary>Yürüyüş hızının çarpanı. Saldırırken (hazırlık, basılı tutma, toparlanma) tuşla yürünmez: 0. Yay ve eldiven istisnadır.</summary>
        public double MoveScale(int id)
        {
            Fighter fighter = _fighters[id];
            switch (fighter.Phase)
            {
                case FighterPhase.Free: return (fighter.IsBlocking ? _settings.BlockMoveScale : 1) * fighter.Stats.MoveSpeed * (fighter.InFight ? 1 : fighter.Stats.TravelSpeed);
                case FighterPhase.Open:
                case FighterPhase.Exhausted: return _settings.SlowMoveScale * fighter.Stats.MoveSpeed;
                case FighterPhase.Strike when fighter.Casting != null: return fighter.Casting.MoveScale * fighter.Stats.MoveSpeed;
                case FighterPhase.Windup:
                case FighterPhase.Strike:
                case FighterPhase.Recovery: return WeaponMoveScale(fighter) * fighter.Stats.MoveSpeed;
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
                return Tick - fighter.PhaseStart <= moving ? _settings.DodgeDistance * fighter.Stats.DodgeDistance * TicksPerSecond / moving : 0;
            }
            double distance = fighter.Phase == FighterPhase.Staggered ? fighter.PushDistance
                : fighter.Phase != FighterPhase.Strike ? 0
                : fighter.Casting != null ? Math.Abs(fighter.Casting.Dash) : Lunge(fighter);
            return distance == 0 ? 0 : distance * TicksPerSecond / Math.Max(1, fighter.PhaseEnd - fighter.PhaseStart);
        }

        public double ForcedDirection(int id)
        {
            Fighter fighter = _fighters[id];
            if (fighter.Phase == FighterPhase.Staggered) return fighter.PushDirection;
            bool back = fighter.Phase == FighterPhase.Strike && (fighter.Casting != null ? fighter.Casting.Dash < 0 : !fighter.IsDashing && Recoils(fighter));
            return back ? Normalize(fighter.ActionDirection + 180) : fighter.ActionDirection;
        }

        private double Lunge(Fighter fighter) =>
            fighter.IsDashing ? _settings.DashDistance
            : fighter.IsLeaping && fighter.Weapon != null ? fighter.LeapLength
            : Recoils(fighter) ? fighter.Weapon.Recoil
            : fighter.Ranged || fighter.IsShooting || fighter.IsConing || fighter.IsActing || fighter.IsThrowing || fighter.IsBlasting || fighter.IsPulsing ? 0
            : fighter.IsHeavy ? _settings.HeavyLunge : _settings.LungeDistance;

        /// <summary>Saldırı hızı bütün saldırının süresini değiştirir ama farkı yalnız toparlanma öder.</summary>
        private int RecoveryTicks(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            double recovery = ability != null ? ability.Recovery : RecoveryTime(fighter);
            double rate = fighter.Stats.AttackRate * (ability != null ? fighter.Stats.CastRate : 1);
            if (rate == 1 || rate <= 0) return ToTicks(recovery);
            double whole = recovery + (ability != null ? ability.Windup + ability.Strike
                : WindupTime(fighter) + (fighter.IsHeavy ? _settings.HeavyCharge : 0) + (fighter.IsDashing ? _settings.DashStrike : StrikeTime(fighter)));
            return ToTicks(Math.Max(Math.Min(MinRecovery, recovery), recovery + whole / rate - whole));
        }

        /// <summary>
        /// Koşmak isteyen her tikte bir kez sorar. Savaşta koşulmaz; RunInFight açıksa stamina harcatır, bitince yalnız koşu kesilir.
        /// </summary>
        public bool TryRun(int id)
        {
            Fighter fighter = _fighters[id];
            if (fighter.Phase != FighterPhase.Free || fighter.IsBlocking || Tick < fighter.RunReadyTick) return false;
            if (!fighter.InFight) return true;
            if (!_settings.RunInFight) return false;
            double cost = _settings.RunCostPerSecond / TicksPerSecond;
            if (fighter.Stamina <= cost)
            {
                fighter.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
                return false;
            }
            Spend(fighter, cost);
            return true;
        }

        /// <summary>Dövüşçü olmayan bir hedefe (yaratık) yakından vurdu: onun için de savaş başlar ya da uzar.</summary>
        public void EnterFight(int id) => _fighters[id].LastFightTick = Tick;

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
            if (double.IsNaN(command.Distance) || double.IsInfinity(command.Distance)) return false;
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
            _reflections.Clear();
            foreach (CombatCommand command in _commands)
                if (command.Action != CombatAction.Cancel) Read(command);
            ResolveCancels();
            _commands.Clear();
            foreach (Fighter fighter in _fighters) AdvanceEffects(fighter);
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
                case CombatAction.DrinkHealth:
                case CombatAction.DrinkMana:
                    Drink(fighter, command.Action == CombatAction.DrinkMana);
                    break;
                case CombatAction.Aim:
                    fighter.Aim = aim;
                    fighter.AimDistance = Math.Max(0, command.Distance);
                    break;
                case CombatAction.Attack:
                case CombatAction.AttackHold:
                case CombatAction.Ability:
                case CombatAction.Dodge:
                    if (command.Action == CombatAction.Ability)
                    {
                        if (fighter.IsChannelling)
                        {
                            bool same = command.Slot == fighter.CastingSlot;
                            if (same || fighter.Casting.Pulse && IsReady(fighter.Id, command.Slot)) fighter.IsChannelling = false;
                            if (same || !fighter.Casting.Pulse) break;
                        }
                        fighter.PressSlot = command.Slot;
                    }
                    if (command.Action == CombatAction.Dodge && fighter.IsChannelling && fighter.Casting.Pulse) fighter.IsChannelling = false;
                    if (command.Action != CombatAction.Dodge)
                    {
                        fighter.AttackHeld = command.Action == CombatAction.AttackHold;
                        fighter.AimDistance = Math.Max(0, command.Distance);
                    }
                    if (PressTogether(fighter, command.Action)) break;
                    fighter.Pressed = command.Action;
                    fighter.PressTick = Tick;
                    fighter.PressAim = aim;
                    break;
                case CombatAction.SwapWeapon:
                    StartSwap(fighter);
                    break;
                case CombatAction.AttackRelease:
                    fighter.AttackHeld = false;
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
                if (fighter.Phase != FighterPhase.Windup || fighter.Stamina <= 0 || !CanFeint(fighter)) continue;

                Feint(fighter);
                Emit(CombatEventKind.Cancelled, fighter);
                foreach (Fighter target in _fighters)
                {
                    if (IsMirror || !CanHarm(fighter.Id, target.Id) || !target.IsBlocking || !Reaches(fighter, target, fighter.IsLunging ? _settings.DashDistance : _settings.LungeDistance)) continue;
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
            AdvanceChannel(fighter);
            AdvanceSwap(fighter);
            CoolDown(fighter);
            AdvanceArsenal(fighter);
            if (fighter.Phase != FighterPhase.Free && Tick >= fighter.PhaseEnd)
            {
                switch (fighter.Phase)
                {
                    case FighterPhase.Windup:
                        if (fighter.Casting != null)
                        {
                            Cast(fighter);
                            break;
                        }
                        if (!KeepsCharging(fighter)) StartStrike(fighter);
                        break;
                    case FighterPhase.Strike when fighter.IsJumping:
                        LandJump(fighter);
                        break;
                    case FighterPhase.Strike:
                        if (fighter.Casting != null && fighter.Casting.Channel) StartCooldown(fighter);
                        Enter(fighter, FighterPhase.Recovery, RecoveryTicks(fighter));
                        break;
                    default:
                        Enter(fighter, FighterPhase.Free, 0);
                        break;
                }
            }

            if (fighter.Phase == FighterPhase.Free && fighter.Stamina > 0)
            {
                if (Tick - fighter.PressTick <= ToTicks(_settings.InputMemory) && !WaitsForSwap(fighter)) StartPressed(fighter);
                else TryRaiseBlock(fighter);
            }
            if (Tick >= fighter.FaceHoldEnd) fighter.FaceHeld = false;
            AdvanceBurst(fighter);
            if (fighter.IsBlocking) HoldStance(fighter);
            else if (fighter.Phase == FighterPhase.Windup && (fighter.Casting == null || fighter.Casting.IsAimed)) TrackAim(fighter);
        }

        private void StartPressed(Fighter fighter)
        {
            fighter.PressTick = Fighter.Never;
            if (fighter.Pressed == CombatAction.Dodge)
            {
                if (Tick < fighter.DashLockEnd) return;
                Spend(fighter, _settings.DodgeCost * fighter.Stats.DodgeCost * (BreakTether(fighter) ? 2 : 1));
                fighter.ActionDirection = fighter.PressAim;
                Enter(fighter, FighterPhase.Dodge, ToTicks(_settings.DodgeTime));
                Emit(CombatEventKind.DodgeStarted, fighter);
                return;
            }
            if (fighter.Pressed == CombatAction.Ability)
            {
                StartAbility(fighter);
                return;
            }
            fighter.Aim = fighter.PressAim;
            fighter.ActionDirection = ChooseDirection(fighter);
            // Mermi tam imlece gider: çaprazların dışındaki imlece önce gövde döner
            bool behind = IsBehind(fighter, AimsFreely(fighter) ? 0 : StrikeArc(fighter)), lunge = fighter.WantsLunge, quick = !lunge && fighter.Phase == FighterPhase.Dodge;
            // Dönüş hazırlığa eklenir: elle dönüp vuran her zaman daha hızlıdır
            Enter(fighter, FighterPhase.Windup, ToTicks(quick ? QuickTime(fighter) : WindupTime(fighter)) + (behind ? ToTicks(_settings.BackTurnTime) : 0));
            fighter.IsLunging = lunge;
            fighter.IsQuick = quick;
            fighter.WantsLunge = false;
            if (behind) StartTurningBack(fighter);
            Emit(CombatEventKind.WindupStarted, fighter);
        }

        private void TryRaiseBlock(Fighter fighter)
        {
            if (!fighter.BlockHeld || fighter.IsBlocking || fighter.Phase != FighterPhase.Free) return;
            if (fighter.Stamina <= 0 || Tick < fighter.BlockReadyTick) return;
            if (fighter.IsWeaponAway && fighter.Weapon != null && fighter.Weapon.JumpsToThrown) return; // kalkanı elinde değil
            fighter.IsBlocking = true;
            fighter.BlockMet = false;
            fighter.ActionDirection = ChooseDirection(fighter);
            if (IsBehind(fighter, _settings.BlockArc)) StartTurningBack(fighter);
            PrepareCounter(fighter);
            if (fighter.BlockPaid) return; // Aynı basış ikinci kez ödetmez
            fighter.BlockPaid = true;
            Spend(fighter, _settings.BlockPressCost + Tax(fighter));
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

        private static void LowerBlock(Fighter fighter) => fighter.IsBlocking = fighter.IsTurningBack = fighter.IsCounterReady = false;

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
            double step = _settings.DirectionChangeSpeed / TicksPerSecond;
            if (AimsFreely(fighter))
            {
                // Nişan imlecin tam üstündedir; çaprazları aşan kısım için gövde de döner
                double offset = Difference(fighter.Facing, fighter.Aim);
                fighter.Facing = Normalize(fighter.Facing + Clamp(offset - Clamp(offset, _settings.DiagonalAngle), step));
                fighter.ActionDirection = ChooseDirection(fighter);
                return;
            }
            double now = Difference(fighter.Facing, fighter.ActionDirection);
            double wanted = Difference(fighter.Facing, ChooseDirection(fighter));
            fighter.ActionDirection = Normalize(fighter.Facing + now + Clamp(wanted - now, step));
        }

        /// <summary>
        /// Fareye en yakın yön: ön, sağ çapraz ya da sol çapraz. Fare arkadaysa yakın çapraz seçilir.
        /// Uzaktan saldıran ve silahını fırlatacak olan çaprazların arasında istediği yere nişan alır.
        /// </summary>
        private double ChooseDirection(Fighter fighter)
        {
            double offset = Difference(fighter.Facing, fighter.Aim);
            if (AimsFreely(fighter) && !fighter.IsBlocking) return Normalize(fighter.Facing + Clamp(offset, _settings.DiagonalAngle));
            if (Math.Abs(offset) <= _settings.DiagonalAngle / 2) return fighter.Facing;
            return Normalize(fighter.Facing + Math.Sign(offset) * _settings.DiagonalAngle);
        }

        /// <summary>Mermi, yetenek, fırlatma ve atılma üç yöne bağlı değildir, imlece gider.</summary>
        private bool AimsFreely(Fighter fighter) =>
            fighter.Ranged || fighter.Casting != null || fighter.IsHeavy && (CanThrow(fighter) || CanLeap(fighter)) || WeaponAimsFreely(fighter);

        private void ResolveStrikes()
        {
            _contacts.Clear();
            foreach (Fighter attacker in _fighters)
            {
                if (attacker.Phase != FighterPhase.Strike) continue;
                if (attacker.Casting != null)
                {
                    StrikeAbility(attacker);
                    continue;
                }
                if (attacker.Ranged || attacker.IsThrowing || attacker.IsPulsing || attacker.IsShooting || attacker.IsActing || attacker.IsJumping) continue;
                RepeatStrike(attacker);
                foreach (Fighter target in _fighters)
                {
                    if (!CanHarm(attacker.Id, target.Id) || !target.IsAlive || attacker.Struck.Contains(target.Id)) continue;
                    if (IsSafe(target) || !Reaches(attacker, target, 0)) continue;
                    attacker.Struck.Add(target.Id);
                    Outcome outcome = Judge(target, attacker.X, attacker.Z);
                    // Son an bloğu çift vuruşun yalnız birincisini savuşturur
                    if (outcome == Outcome.Deflected && attacker.HitIndex > 0) outcome = Outcome.Blocked;
                    _contacts.Add(new Contact(attacker, target, outcome));
                }
            }

            _rangedOutcomes.Clear();
            foreach (RangedHit hit in _ranged)
                _rangedOutcomes.Add((hit.Ability != null ? hit.Ability.CanBeBlocked : Settings(hit.Kind).CanBeBlocked) ? Judge(_fighters[hit.Target], hit.FromX, hit.FromZ) : Outcome.Hit);

            foreach (Contact contact in _contacts)
            {
                contact.Attacker.LastFightTick = contact.Target.LastFightTick = Tick;
                contact.Attacker.LastHarmTick = contact.Target.LastHarmTick = Tick;
                switch (contact.Outcome)
                {
                    case Outcome.Hit:
                        Hurt(contact.Attacker, contact.Target);
                        break;
                    case Outcome.Guarded:
                        contact.Target.GuardUsed = true;
                        Emit(CombatEventKind.Blocked, contact.Attacker, contact.Target);
                        break;
                    case Outcome.Blocked:
                        contact.Target.BlockMet = true;
                        Spend(contact.Target, ((contact.Attacker.IsHeavy ? _settings.HeavyBlockedCost : _settings.BlockedHitCost) + (InHand(contact.Attacker)?.BlockedExtra ?? 0)) *
                            contact.Attacker.Stats.StaminaDamage * contact.Target.Stats.BlockedCost * BlockedScale(contact.Target));
                        HeatUp(contact.Target, false);
                        Absorb(contact.Target, contact.Attacker, StrikeDamage(contact.Attacker.Id, contact.Target.Id), false, true);
                        Emit(CombatEventKind.Blocked, contact.Attacker, contact.Target);
                        break;
                    case Outcome.Deflected:
                        contact.Target.BlockMet = true;
                        HeatUp(contact.Target, true);
                        Absorb(contact.Target, contact.Attacker, StrikeDamage(contact.Attacker.Id, contact.Target.Id), true, true);
                        if (contact.Target.IsCounterReady) _counters.Add((contact.Target, contact.Attacker));
                        Spend(contact.Attacker, _settings.DeflectDamage * contact.Target.Stats.StaminaDamage);
                        if (contact.Attacker.Phase == FighterPhase.Strike && HitCount(contact.Attacker) < 2)
                            Enter(contact.Attacker, FighterPhase.Recovery, RecoveryTicks(contact.Attacker));
                        AfterDeflect(contact.Target, contact.Attacker);
                        Emit(CombatEventKind.Deflected, contact.Attacker, contact.Target);
                        break;
                }
            }

            ResolveRanged();
            ResolveCounters();

            foreach (Fighter fighter in _fighters)
            {
                if (!fighter.IsAlive || fighter.Health > 0) continue;
                fighter.BlockHeld = false;
                Enter(fighter, FighterPhase.Dead, 0);
                Emit(CombatEventKind.Died, fighter);
                CreditKill(fighter);
            }
        }

        private void ResolveRanged()
        {
            for (int i = 0; i < _ranged.Count; i++)
            {
                RangedHit hit = _ranged[i];
                Fighter attacker = _fighters[hit.Attacker], target = _fighters[hit.Target];
                if (!CanBeHit(target.Id) || !IsNature(hit.Kind) && !CanHarm(attacker.Id, target.Id)) continue;
                attacker.LastHarmTick = target.LastHarmTick = Tick;
                if (hit.Ability != null)
                {
                    ResolveAbility(hit, _rangedOutcomes[i]);
                    continue;
                }
                if (_rangedOutcomes[i] == Outcome.Guarded)
                {
                    target.GuardUsed = true;
                    Emit(CombatEventKind.Blocked, attacker, target);
                    continue;
                }
                if (hit.Weapon != null)
                {
                    ResolveShot(hit, _rangedOutcomes[i]);
                    continue;
                }
                RangedSettings settings = Settings(hit.Kind);
                if (settings.StartsFight) attacker.LastFightTick = target.LastFightTick = Tick;
                if (_rangedOutcomes[i] != Outcome.Hit)
                {
                    target.BlockMet = true;
                    if (_rangedOutcomes[i] == Outcome.Blocked && !((hit.Kind == RangedKind.Arrow || hit.Kind == RangedKind.HeavyArrow) && (InHand(target)?.DropsArrows ?? false))) Spend(target, settings.BlockedCost * (IsNature(hit.Kind) ? 1 : attacker.Stats.StaminaDamage) * target.Stats.BlockedCost * BlockedScale(target));
                    HeatUp(target, _rangedOutcomes[i] == Outcome.Deflected);
                    Absorb(target, null, (hit.Damage > 0 ? hit.Damage : settings.Damage) * DamageScale(hit.Kind, attacker), _rangedOutcomes[i] == Outcome.Deflected, hit.Source != NoTarget, hit.Source);
                    if (_rangedOutcomes[i] == Outcome.Deflected) GrantDiscount(target);
                    Emit(_rangedOutcomes[i] == Outcome.Blocked ? CombatEventKind.Blocked : CombatEventKind.Deflected, attacker, target);
                    continue;
                }
                double damage = (hit.Damage > 0 ? hit.Damage : settings.Damage) * DamageScale(hit.Kind, attacker);
                bool ember = hit.Kind == RangedKind.Ember;
                if (!IsNature(hit.Kind))
                {
                    if (target.Phase == FighterPhase.Exhausted) damage *= attacker.Stats.ExhaustedDamage;
                    if (hit.Kind == RangedKind.Poison || hit.Kind == RangedKind.HeavyPoison)
                    {
                        Breathe(attacker, target, null, damage, _settings.PoisonInterval);
                        AddEffect(target, _brew, BrewName, attacker.Id, 1, attacker.Stats.PoisonDamage);
                        continue;
                    }
                    if (!ember) AddVenom(attacker, target, damage);
                }
                damage = Harm(target, damage * target.Stats.DamageTaken * Taken(hit.Element != DamageElement.None ? hit.Element : settings.Element, target));
                CountHarm(IsNature(hit.Kind) ? null : attacker, target);
                if (!IsNature(hit.Kind)) Dealt(attacker.Id, target.Id, damage, null);
                if (settings.StaminaDamage > 0) Spend(target, settings.StaminaDamage * attacker.Stats.StaminaDamage);
                Emit(ember ? CombatEventKind.Burned : CombatEventKind.Hit, attacker, target);
                if (settings.Stagger <= 0) continue;
                Stagger(target, settings.Stagger);
                if (hit.Pull > 0) Drag(target, settings.Stagger, hit.Pull, hit.PullDirection);
                else PushAway(target, settings.Push, hit);
            }
            _ranged.Clear();
        }

        /// <summary>Vuran bir oyuncu değildir: takım, oyuncunun gücü ve zehri karışmaz. Vuran yerine hedefin kendisi yazılabilir.</summary>
        private static bool IsNature(RangedKind kind) => kind == RangedKind.FallingTree || kind == RangedKind.Creature || kind == RangedKind.CreatureSkill || kind == RangedKind.Ground;

        private static double DamageScale(RangedKind kind, Fighter attacker)
        {
            switch (kind)
            {
                case RangedKind.Arrow:
                case RangedKind.HeavyArrow: return attacker.Stats.ProjectileDamage * (kind == RangedKind.HeavyArrow ? attacker.Stats.HeavyDamage : 1);
                case RangedKind.Poison:
                case RangedKind.HeavyPoison: return attacker.Stats.PoisonDamage;
                case RangedKind.Turret: // hasarı kurulurken belli olur
                case RangedKind.FallingTree: // ağaç, kesenin gücüyle vurmaz
                case RangedKind.Creature:
                case RangedKind.Ground:
                case RangedKind.CreatureSkill: return 1;
                case RangedKind.Magnet:
                case RangedKind.Ember:
                case RangedKind.ThrownWeapon: return attacker.Stats.MeleeDamage * (kind == RangedKind.ThrownWeapon ? attacker.Stats.HeavyDamage : 1);
                default: return attacker.Stats.SpellDamage;
            }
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
                case RangedKind.ThrownWeapon: return _settings.ThrownWeapon;
                case RangedKind.Magnet: return _settings.Magnet;
                case RangedKind.Ember: return _settings.Ember;
                case RangedKind.Weapon: return _settings.WeaponShot;
                case RangedKind.Minion: return _settings.Minion;
                case RangedKind.Turret: return _settings.Turret;
                case RangedKind.Creature: return _settings.Creature;
                case RangedKind.CreatureSkill: return _settings.CreatureSkill;
                case RangedKind.Ground: return _settings.Ground;
                default: return _settings.Poison;
            }
        }

        private void Hurt(Fighter attacker, Fighter target)
        {
            bool finisher = target.Phase == FighterPhase.Exhausted;
            WeaponTouch touch = Touch(attacker, View(target), InHand(attacker), StrikeDamage(attacker.Id, target.Id), false, ElementOf(attacker));
            double damage = touch.Damage;
            Landed(attacker.Id, target.Id);
            if (finisher) damage = Math.Max(damage, _settings.FinisherDamage * attacker.Stats.FinisherDamage);
            AddVenom(attacker, target, damage);
            damage = Harm(target, damage * target.Stats.DamageTaken * Taken(touch.Element, target));
            CountHarm(attacker, target);
            Dealt(attacker.Id, target.Id, damage, null);
            target.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
            Emit(finisher ? CombatEventKind.Finisher : CombatEventKind.Hit, attacker, target);
            Stagger(target, touch.Stagger > 0 ? touch.Stagger : attacker.IsHeavy ? _settings.HeavyStagger : _settings.StaggerTime);
            if (attacker.IsLeaping && attacker.Weapon != null && target.Phase == FighterPhase.Staggered && target.PhaseStart == Tick)
            {
                target.PushDistance = attacker.Weapon.LeapPush;
                target.PushDirection = attacker.ActionDirection;
            }
            AfterTouch(attacker, target, InHand(attacker), touch);
        }

        private void Stagger(Fighter target, double seconds)
        {
            target.LoadTicks = 0; // darbe yiyen kurmaya baştan başlar
            if (IsUnstoppable(target) || StaysSteady(target, seconds)) return;
            if (target.IsAsleep) Enter(target, FighterPhase.Free, 0); // hasar uyandırır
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
            Enter(target, FighterPhase.Staggered, ToTicks(seconds * target.Stats.StaggerTaken));
            target.PushDistance = 0;
        }

        private Outcome Judge(Fighter target, double fromX, double fromZ)
        {
            if (GuardsWhileLoading(target) && Within(target, fromX, fromZ, _settings.BlockArc)) return Outcome.Guarded;
            if (!target.IsBlocking || target.IsTurningBack || !Within(target, fromX, fromZ, _settings.BlockArc)) return Outcome.Hit;
            return PressedAtLastMoment(target) ? Outcome.Deflected : Outcome.Blocked;
        }

        private bool IsSafe(Fighter fighter) =>
            fighter.Phase == FighterPhase.Dodge && Tick - fighter.PhaseStart < ToTicks(_settings.DodgeSafeTime) ||
            fighter.Phase == FighterPhase.Strike && fighter.Casting != null && fighter.Casting.Safe;

        private void Finish(Fighter fighter)
        {
            fighter.InFight = fighter.IsAlive && Tick - fighter.LastFightTick < ToTicks(_settings.FightTime);
            FinishArsenal(fighter);
            fighter.IsHidden = fighter.IsAlive && Tick >= fighter.RevealedEnd && (IsVanished(fighter) || fighter.InCover && !fighter.InFight && Tick - fighter.RevealTick >= ToTicks(_settings.RevealTime));
            if (!fighter.IsAlive) return;
            Rest(fighter);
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
            double perTick = _settings.RegenPerSecond / TicksPerSecond * fighter.Stats.StaminaRegen;
            if (fighter.IsBlocking) perTick *= _settings.BlockRegenScale;
            fighter.Stamina = Math.Min(MaxStamina(fighter.Id), fighter.Stamina + perTick);
        }

        /// <summary>Gizleyen bir etkinin altında ve etki başladığından beri ne saldırdı ne darbe yedi.</summary>
        private static bool IsVanished(Fighter fighter)
        {
            foreach (ActiveEffect active in fighter.EffectList)
                if (active.Effect.Hidden && fighter.RevealTick <= active.StartTick) return true;
            return false;
        }

        private bool PressedAtLastMoment(Fighter fighter) =>
            Tick - fighter.BlockPressTick <= ToTicks(_settings.LastMomentWindow);

        internal bool Covers(int id, double x, double z)
        {
            Fighter fighter = _fighters[id];
            double dx = x - fighter.X, dz = z - fighter.Z, range = StrikeRange(fighter);
            return dx * dx + dz * dz <= range * range && Within(fighter, x, z, StrikeArc(fighter));
        }

        private bool Reaches(Fighter attacker, Fighter target, double extra)
        {
            double dx = target.X - attacker.X, dz = target.Z - attacker.Z, range = StrikeRange(attacker) + extra;
            return dx * dx + dz * dz <= range * range && Within(attacker, target.X, target.Z, StrikeArc(attacker));
        }

        /// <summary>Nokta, from'un hamle yönündeki toplam arc derecelik dilimde mi?</summary>
        private static bool Within(Fighter from, double x, double z, double arc) => Within(from.X, from.Z, from.ActionDirection, x, z, arc);

        private static bool Within(double fromX, double fromZ, double facing, double x, double z, double arc)
        {
            double dx = x - fromX, dz = z - fromZ;
            if (dx == 0 && dz == 0) return true;
            double direction = Math.Atan2(dx, dz) * 180 / Math.PI;
            return Math.Abs(Difference(facing, direction)) <= arc / 2 + 1e-6;
        }

        private void Enter(Fighter fighter, FighterPhase phase, int ticks)
        {
            if (fighter.Phase == FighterPhase.Strike && fighter.Casting == null) CountCombo(fighter);
            if (fighter.Phase == FighterPhase.Strike && CastsFromPlant(fighter)) Unplant(fighter);
            fighter.Phase = phase;
            if (phase != FighterPhase.Strike && phase != FighterPhase.Recovery)
            {
                fighter.IsHeavy = false;
                fighter.Casting = null;
                fighter.IsChannelling = false;
            }
            fighter.IsDashing = fighter.IsDrawing = fighter.IsThrowing = fighter.IsBlasting = fighter.IsLeaping = fighter.IsPulsing = false;
            fighter.IsLunging = fighter.IsQuick = fighter.IsShooting = fighter.IsConing = fighter.IsActing = fighter.IsHolding = fighter.IsAsleep = false;
            fighter.PhaseStart = Tick;
            fighter.PhaseEnd = Tick + ticks;
            if (phase == FighterPhase.Strike) fighter.HitIndex = 0;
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
                case CombatEventKind.AbilityStarted:
                    if (actor.Casting.Damage > 0) actor.RevealTick = Tick; // iyileştirmek ve güçlenmek çalıdan çıkarmaz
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

        internal static double Normalize(double angle)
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
