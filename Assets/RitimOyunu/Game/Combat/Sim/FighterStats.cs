namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Bir dövüşçünün ayarlardan farkı: pasif ağaç, ileride eşya. Başlangıç değerleri hiçbir şeyi değiştirmez.
    /// Çarpanlarda 1 değişiklik yok demektir. Hazırlık süresi bilerek yoktur: rakibin tepki payı kısalmaz.
    /// </summary>
    public sealed class FighterStats
    {
        /// <summary>Ayardaki cana eklenir.</summary>
        public double ExtraHealth;
        /// <summary>Ayardaki staminaya eklenir.</summary>
        public double ExtraStamina;
        /// <summary>Mana havuzuna eklenen, puan.</summary>
        public double ExtraMana;
        public double StaminaRegen = 1;
        /// <summary>Saniyedeki saldırı sayısının çarpanı. Yalnız toparlanmayı kısaltır ya da uzatır.</summary>
        public double AttackRate = 1;
        public double MoveSpeed = 1;
        public double MeleeDamage = 1;
        /// <summary>Ok.</summary>
        public double ProjectileDamage = 1;
        /// <summary>Büyü topu ve davul dalgası.</summary>
        public double SpellDamage = 1;
        public double PoisonDamage = 1;
        public double FinisherDamage = 1;
        /// <summary>Rakibe harcattığı stamina.</summary>
        public double StaminaDamage = 1;
        /// <summary>Patlama, dalga ve gazın yarıçapı.</summary>
        public double AreaSize = 1;
        /// <summary>Kırılmış rakibe değen ok, büyü ve zehrin çarpanı. Yakın dövüşünki FinisherDamage'dır.</summary>
        public double ExhaustedDamage = 1;
        /// <summary>Zehirli olmayan her darbenin hasarının bu payı, ayrıca zehir olarak zamanla işler.</summary>
        public double VenomShare;
        /// <summary>Zehir dışındaki hasarı alırken.</summary>
        public double DamageTaken = 1;
        public double PoisonTaken = 1;
        /// <summary>Ateşli darbede DamageTaken ile çarpılır.</summary>
        public double FireTaken = 1;
        public double ColdTaken = 1;
        public double LightningTaken = 1;
        /// <summary>Normal blokta karşıladığı darbenin kendisine harcattığı stamina.</summary>
        public double BlockedCost = 1;
        public double DodgeDistance = 1;
        /// <summary>Yeteneklerin verdiği can.</summary>
        public double HealPower = 1;
        /// <summary>Yeteneklerin verdiği güçlendirmenin etkisi: +%20 veren, 1,5 ile +%30 verir.</summary>
        public double BuffPower = 1;

        public FighterStats Clone() => (FighterStats)MemberwiseClone();
    }
}
