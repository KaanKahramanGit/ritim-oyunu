using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Online: odaya girip çıkma, durumu alıp geri koyma ve misafir tarafı. Sonuçlara yalnız odayı kuranın simülasyonu karar
    /// verir. Misafir aynı kuralları kendi dövüşçüsü için beklemeden işletir; darbelerin sonucu oda sahibinden gelir.
    /// </summary>
    public sealed partial class CombatSim
    {
        /// <summary>Bundan eski tikler "hiç olmadı" sayılır.</summary>
        private const int LongAgo = Fighter.Never / 2;

        /// <summary>Misafir tarafı: darbe çözmez, kimseye zarar veremez.</summary>
        public bool IsMirror { get; set; }

        /// <summary>Darbelerin bıraktığı zehir; paketleyen onu yeteneklerin etkilerinden ayırt edebilsin diye.</summary>
        public AbilityEffect Venom => _venom;
        /// <summary>Simyacının düz vuruşunun bıraktığı zehir.</summary>
        public AbilityEffect Brew => _brew;
        public const string BrewName = "Zehirli Şişe";

        /// <summary>Odaya giren, boş yeri doldurur: canı dolu başlar, beklemesi yoktur.</summary>
        public void Join(int id, double x, double z, double facing, bool ranged)
        {
            Fighter fighter = _fighters[id];
            fighter.IsPresent = true;
            ResetFlasks(id);
            fighter.Equipment = 0;
            fighter.ShootsBare = ranged;
            fighter.Weapons[0] = fighter.Weapons[1] = null;
            fighter.Hand = 0;
            fighter.X = x;
            fighter.Z = z;
            fighter.Facing = Normalize(facing);
            fighter.Cooldowns.Clear();
            Revive(id);
        }

        /// <summary>Yeri boşalır; ölmüş sayılmaz, olay çıkmaz.</summary>
        public void Leave(int id)
        {
            Fighter fighter = _fighters[id];
            fighter.IsPresent = false;
            fighter.EffectList.Clear();
            fighter.Gas.Clear();
            Combine(fighter);
            fighter.AttackHeld = fighter.BlockHeld = fighter.FaceHeld = fighter.InFight = fighter.IsHidden = false;
            fighter.PressTick = Fighter.Never;
            Enter(fighter, FighterPhase.Dead, 0);
        }

        // ---- misafir

        /// <summary>Yalnız bu dövüşçüyü ilerletir. Ötekiler Restore ile gelir.</summary>
        public void StepMirror(int id)
        {
            _events.Clear();
            StepAlone(_fighters[id]);
            _commands.Clear();
            _ranged.Clear();
            Tick++;
        }

        /// <summary>Oda sahibinden gelen eski durumun üstüne, onun henüz görmediği bir tiki yeniden oynar. Olay çıkarmaz.</summary>
        /// <param name="hands">O tikte eline aldıkları; ellerine dokunmadıysa null.</param>
        public void Replay(int id, int tick, IReadOnlyList<CombatCommand> commands, double facing, bool ran, (WeaponSettings First, WeaponSettings Second)? hands = null)
        {
            Fighter fighter = _fighters[id];
            int now = Tick, events = _events.Count, waiting = _commands.Count;
            Tick = tick;
            if (hands != null) SetWeapons(id, hands.Value.First, hands.Value.Second);
            if (ran) TryRun(id);
            Place(id, fighter.X, fighter.Z, facing);
            var kept = waiting > 0 ? _commands.ToArray() : null; // sıradaki tik için basılmış olanlar
            _commands.Clear();
            if (commands != null) _commands.AddRange(commands);
            StepAlone(fighter);
            _commands.Clear();
            if (kept != null) _commands.AddRange(kept);
            _events.RemoveRange(events, _events.Count - events);
            Tick = now;
        }

        private void StepAlone(Fighter fighter)
        {
            foreach (CombatCommand command in _commands)
                if (command.Fighter == fighter.Id && command.Action != CombatAction.Cancel) Read(command);
            ResolveCancels();
            AdvanceEffects(fighter);
            Advance(fighter);
            Finish(fighter);
        }

        // ---- durum

        public void Capture(int id, FighterState state)
        {
            Fighter f = _fighters[id];
            state.IsPresent = f.IsPresent; state.ShootsBare = f.ShootsBare; state.Team = f.Team;
            for (int i = 0; i < HandCount; i++) state.Weapons[i] = f.Weapons[i];
            state.Hand = f.Hand; state.IsWeaponAway = f.IsWeaponAway; state.IsSwapping = f.IsSwapping; state.IsDrawing = f.IsDrawing; state.IsThrowing = f.IsThrowing; state.IsBlasting = f.IsBlasting; state.IsLeaping = f.IsLeaping; state.Heat = f.Heat; state.ComboCount = f.ComboCount; state.Charge = f.Charge;
            state.IsLunging = f.IsLunging; state.IsQuick = f.IsQuick; state.IsShooting = f.IsShooting; state.IsConing = f.IsConing; state.IsActing = f.IsActing; state.IsHolding = f.IsHolding; state.IsAsleep = f.IsAsleep; state.IsPlanted = f.IsPlanted;
            state.Page = f.Page; state.PlantX = f.PlantX; state.PlantZ = f.PlantZ; state.ShotTension = f.ShotTension; state.ShotElement = f.ShotElement;
            for (int i = 0; i < HandCount; i++) state.Ammo[i] = f.AmmoOf[i];
            state.WantsLunge = f.WantsLunge; state.HasDiscount = f.HasDiscount; state.LoadTicks = f.LoadTicks; state.QuickEnd = f.QuickEnd; state.HoldTick = f.HoldTick; state.DashLockEnd = f.DashLockEnd; state.TaxEnd = f.TaxEnd; state.StuckEnd = f.StuckEnd; state.StuckTarget = f.StuckTarget;
            state.BlockTax = f.BlockTax; state.TetherEnd = f.TetherEnd; state.TetherX = f.TetherX; state.TetherZ = f.TetherZ; state.TetherLength = f.TetherLength; state.Heads = f.Heads;
            state.IsCounterReady = f.IsCounterReady; state.SwapEnd = f.SwapEnd; state.SheathReadyTick = f.SheathReadyTick; state.HeatTick = f.HeatTick; state.LeapReadyTick = f.LeapReadyTick;
            state.X = f.X; state.Z = f.Z; state.Facing = f.Facing; state.ActionDirection = f.ActionDirection; state.Aim = f.Aim; state.AimDistance = f.AimDistance;
            state.Form = f.Form; state.FormEnd = f.FormEnd; state.Balance = f.Balance; state.Shield = f.Shield; state.ShieldEnd = f.ShieldEnd;
            state.Bonds.Clear(); state.Bonds.AddRange(f.BondList);
            state.Cage = f.HasCage(Tick) ? f.Cage : null; state.CageX = f.CageX; state.CageZ = f.CageZ; state.CageRadius = f.CageRadius; state.CageStart = f.CageStart; state.CageEnd = f.CageEnd;
            state.Equipment = f.Equipment;
            state.HealthFlask = f.HealthFlask; state.ManaFlask = f.ManaFlask;
            state.Health = f.Health; state.Stamina = f.Stamina; state.Mana = f.Mana;
            state.ExtraHealth = f.Stats.ExtraHealth; state.ExtraStamina = f.Stats.ExtraStamina; state.AreaSize = f.Stats.AreaSize;
            state.Phase = f.Phase; state.PhaseStart = f.PhaseStart; state.PhaseEnd = f.PhaseEnd;
            state.IsBlocking = f.IsBlocking; state.IsTurningBack = f.IsTurningBack; state.IsHeavy = f.IsHeavy; state.IsDashing = f.IsDashing; state.IsChannelling = f.IsChannelling;
            state.InFight = f.InFight; state.InCover = f.InCover; state.IsHidden = f.IsHidden; state.IsResting = f.IsResting;
            state.Casting = f.Casting; state.CastingSlot = f.CastingSlot; state.CastingPower = f.CastingPower; state.CastingKey = f.CastingKey; state.CastingRecharge = f.CastingRecharge; state.HitIndex = f.HitIndex;
            state.AttackHeld = f.AttackHeld; state.BlockHeld = f.BlockHeld; state.BlockPaid = f.BlockPaid; state.BlockMet = f.BlockMet; state.FaceHeld = f.FaceHeld;
            state.Pressed = f.Pressed; state.PressSlot = f.PressSlot; state.PressAim = f.PressAim; state.PushDirection = f.PushDirection; state.PushDistance = f.PushDistance;
            state.PressTick = f.PressTick; state.FaceHoldEnd = f.FaceHoldEnd; state.BlockPressTick = f.BlockPressTick; state.BlockReadyTick = f.BlockReadyTick; state.BackTurnEnd = f.BackTurnEnd;
            state.LastHarmTick = f.LastHarmTick; state.LastSpendTick = f.LastSpendTick; state.LastFightTick = f.LastFightTick; state.RunReadyTick = f.RunReadyTick; state.RevealTick = f.RevealTick;
            state.Effects.Clear();
            foreach (ActiveEffect e in f.EffectList)
                state.Effects.Add(new FighterState.Effect { Settings = e.Effect, Name = e.Name, Source = e.Source, StartTick = e.StartTick, EndTick = e.EndTick, Scale = e.Scale, Power = e.Power });
            state.Cooldowns.Clear();
            foreach (KeyValuePair<object, (int Start, int End)> c in f.Cooldowns)
                if (c.Value.End > Tick) state.Cooldowns.Add(new FighterState.Cooldown { Key = c.Key, StartTick = c.Value.Start, EndTick = c.Value.End });
        }

        /// <summary>
        /// Durumu olduğu gibi yerine koyar. shift: durumun tiklerine eklenecek fark. own doğruysa kendi dövüşçümüzdür: konumu,
        /// yönü ve kalıcı güçlendirmeleri bizde doğrudur, onlara dokunulmaz.
        /// </summary>
        public void Restore(int id, FighterState state, int shift, bool own)
        {
            Fighter f = _fighters[id];
            int At(int tick) => tick <= LongAgo ? Fighter.Never : tick + shift;
            f.IsPresent = state.IsPresent; f.Team = state.Team;
            f.Facing = state.Facing; f.ActionDirection = state.ActionDirection; f.Aim = state.Aim; f.AimDistance = state.AimDistance;
            f.Form = state.Form; f.FormEnd = At(state.FormEnd); f.Balance = state.Balance; f.Shield = state.Shield; f.ShieldEnd = At(state.ShieldEnd);
            f.BondList.Clear(); f.BondList.AddRange(state.Bonds);
            f.Cage = state.Cage; f.CageX = state.CageX; f.CageZ = state.CageZ; f.CageRadius = state.CageRadius; f.CageStart = At(state.CageStart); f.CageEnd = state.Cage == null ? Fighter.Never : At(state.CageEnd);
            f.Equipment = state.Equipment;
            if (own) { f.HealthFlask = state.HealthFlask; f.ManaFlask = state.ManaFlask; }
            f.Health = state.Health; f.Stamina = state.Stamina; f.Mana = state.Mana;
            f.Phase = state.Phase; f.PhaseStart = At(state.PhaseStart); f.PhaseEnd = At(state.PhaseEnd);
            f.IsBlocking = state.IsBlocking; f.IsTurningBack = state.IsTurningBack; f.IsHeavy = state.IsHeavy; f.IsDashing = state.IsDashing; f.IsChannelling = state.IsChannelling;
            f.InFight = state.InFight; f.IsHidden = state.IsHidden; f.IsResting = state.IsResting;
            f.Casting = state.Casting; f.CastingSlot = state.CastingSlot; f.CastingPower = state.CastingPower;
            for (int i = 0; i < HandCount; i++) f.Weapons[i] = state.Weapons[i];
            f.Hand = state.Hand; f.IsWeaponAway = state.IsWeaponAway; f.IsSwapping = state.IsSwapping; f.IsDrawing = state.IsDrawing; f.IsThrowing = state.IsThrowing; f.IsBlasting = state.IsBlasting; f.IsLeaping = state.IsLeaping; f.Heat = state.Heat; f.ComboCount = state.ComboCount; f.Charge = state.Charge;
            f.IsLunging = state.IsLunging; f.IsQuick = state.IsQuick; f.IsShooting = state.IsShooting; f.IsConing = state.IsConing; f.IsActing = state.IsActing; f.IsHolding = state.IsHolding; f.IsAsleep = state.IsAsleep; f.IsPlanted = state.IsPlanted;
            f.Page = state.Page; f.PlantX = state.PlantX; f.PlantZ = state.PlantZ; f.ShotTension = state.ShotTension; f.ShotElement = state.ShotElement;
            for (int i = 0; i < HandCount; i++) f.AmmoOf[i] = state.Ammo[i];
            f.EffectList.Clear();
            foreach (FighterState.Effect e in state.Effects)
                f.EffectList.Add(new ActiveEffect(e.Settings, e.Name, e.Source) { StartTick = At(e.StartTick), EndTick = At(e.EndTick), Scale = e.Scale, Power = e.Power });
            if (!own)
            {
                f.X = state.X; f.Z = state.Z; f.ShootsBare = state.ShootsBare; f.InCover = state.InCover;
                f.Stats = f.BaseStats = new FighterStats { ExtraHealth = state.ExtraHealth, ExtraStamina = state.ExtraStamina, AreaSize = state.AreaSize };
                return;
            }
            Combine(f);
            f.IsCounterReady = state.IsCounterReady; f.SwapEnd = At(state.SwapEnd); f.SheathReadyTick = At(state.SheathReadyTick); f.HeatTick = At(state.HeatTick); f.LeapReadyTick = At(state.LeapReadyTick);
            f.CastingKey = state.CastingKey; f.CastingRecharge = state.CastingRecharge; f.HitIndex = state.HitIndex;
            f.WantsLunge = state.WantsLunge; f.HasDiscount = state.HasDiscount; f.LoadTicks = state.LoadTicks; f.QuickEnd = At(state.QuickEnd); f.HoldTick = At(state.HoldTick); f.DashLockEnd = At(state.DashLockEnd); f.TaxEnd = At(state.TaxEnd); f.StuckEnd = At(state.StuckEnd); f.StuckTarget = state.StuckTarget;
            f.BlockTax = state.BlockTax; f.TetherEnd = At(state.TetherEnd); f.TetherX = state.TetherX; f.TetherZ = state.TetherZ; f.TetherLength = state.TetherLength; f.Heads = state.Heads;
            f.AttackHeld = state.AttackHeld; f.BlockHeld = state.BlockHeld; f.BlockPaid = state.BlockPaid; f.BlockMet = state.BlockMet; f.FaceHeld = state.FaceHeld;
            f.Pressed = state.Pressed; f.PressSlot = state.PressSlot; f.PressAim = state.PressAim; f.PushDirection = state.PushDirection; f.PushDistance = state.PushDistance;
            f.PressTick = At(state.PressTick); f.FaceHoldEnd = At(state.FaceHoldEnd); f.BlockPressTick = At(state.BlockPressTick); f.BlockReadyTick = At(state.BlockReadyTick); f.BackTurnEnd = At(state.BackTurnEnd);
            f.LastHarmTick = At(state.LastHarmTick); f.LastSpendTick = At(state.LastSpendTick); f.LastFightTick = At(state.LastFightTick); f.RunReadyTick = At(state.RunReadyTick); f.RevealTick = At(state.RevealTick);
            f.Cooldowns.Clear();
            foreach (FighterState.Cooldown c in state.Cooldowns) f.Cooldowns[c.Key] = (At(c.StartTick), At(c.EndTick));
        }
    }
}
