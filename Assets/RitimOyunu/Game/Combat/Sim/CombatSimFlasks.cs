using System;

namespace RitimOyunu.Game.Combat.Sim
{
    public readonly struct FlaskState
    {
        public readonly int Charge, Left;
        public readonly double Rate;

        public FlaskState(int charge, int left = 0, double rate = 0)
        {
            Charge = Math.Max(0, Math.Min(100, charge));
            Left = Math.Max(0, left);
            Rate = rate;
        }

        internal FlaskState Refill(int percent) => new FlaskState(Charge + percent, Left, Rate);
        internal FlaskState Advance() => new FlaskState(Charge, Left - 1, Left > 1 ? Rate : 0);
    }

    public enum DrinkResult { Ready, Missing, Active, Empty, Full, Dead }

    public sealed partial class CombatSim
    {
        // One reservoir per hero and type. Removing or exchanging a bottle cannot refill it.
        public const int HealthBottle = 1, ManaBottle = 2;
        public void SetEquipment(int id, int mask) => _fighters[id].Equipment = mask;
        public void SetHeroLevel(int id, int level) => _fighters[id].HeroLevel = Math.Max(1, level);
        public double FlaskAmount(int id) => (_settings.FlaskBase + (_fighters[id].HeroLevel - 1) * _settings.FlaskPerLevel) * _fighters[id].Stats.FlaskPower;

        public void ResetFlasks(int id)
        {
            _fighters[id].HealthFlask = _fighters[id].ManaFlask = new FlaskState(100);
        }

        public void RefillFlasks(int id, int percent)
        {
            if (id < 0 || id >= _fighters.Count || percent <= 0) return;
            Fighter f = _fighters[id];
            if (!f.IsPresent) return;
            percent = (int)Math.Round(percent * f.Stats.FlaskCharge, MidpointRounding.AwayFromZero);
            f.HealthFlask = f.HealthFlask.Refill(percent);
            f.ManaFlask = f.ManaFlask.Refill(percent);
        }

        public DrinkResult CanDrink(int id, bool mana)
        {
            Fighter f = _fighters[id];
            if (!f.IsAlive) return DrinkResult.Dead;
            if ((f.Equipment & (mana ? ManaBottle : HealthBottle)) == 0) return DrinkResult.Missing;
            FlaskState state = mana ? f.ManaFlask : f.HealthFlask;
            if (state.Left > 0) return DrinkResult.Active;
            if (state.Charge < _settings.FlaskCost) return DrinkResult.Empty;
            if (mana ? f.Mana >= MaxMana(id) : f.Health >= MaxHealth(id)) return DrinkResult.Full;
            return DrinkResult.Ready;
        }

        private void Drink(Fighter f, bool mana)
        {
            if (CanDrink(f.Id, mana) != DrinkResult.Ready) return;
            int ticks = ToTicks(_settings.FlaskSeconds);
            int charge = (mana ? f.ManaFlask : f.HealthFlask).Charge;
            var next = new FlaskState(charge - _settings.FlaskCost, ticks, FlaskAmount(f.Id) / ticks);
            if (mana) f.ManaFlask = next;
            else f.HealthFlask = next;
        }

        private void AdvanceFlasks(Fighter f)
        {
            if (!f.IsAlive) return;
            if (f.HealthFlask.Left > 0)
            {
                f.Health = Math.Min(MaxHealth(f.Id), f.Health + f.HealthFlask.Rate);
                f.HealthFlask = f.HealthFlask.Advance();
            }
            if (f.ManaFlask.Left > 0)
            {
                f.Mana = Math.Min(MaxMana(f.Id), f.Mana + f.ManaFlask.Rate);
                f.ManaFlask = f.ManaFlask.Advance();
            }
        }
    }
}
