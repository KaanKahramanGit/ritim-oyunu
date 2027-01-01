using System;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Eldeki bir silahın dövüş sayıları. Süreler saniye, uzunluklar metre, açılar derece. Burada olmayan her şey
    /// (darbe süresi, sendeletme, blok bedelleri) CombatSettings'ten gelir ve bütün silahlarda aynıdır.
    /// </summary>
    [Serializable]
    public sealed partial class WeaponSettings
    {
        public double Damage = 12;
        /// <summary>Hazırlık. CombatSettings.Windup'tan kısa olamaz.</summary>
        public double Windup = 0.5;
        public double Recovery = 0.4;
        public double Range = 2;
        public double Arc = 90;
        public double Cost = 20;
        public double HeavyDamage = 25;
        public double HeavyRecovery = 0.6;
        public double HeavyCost = 35;

        // Kın
        /// <summary>Bu kadar vurmayınca kın dolar. 0: silahın kını yok.</summary>
        public double SheathTime;
        /// <summary>Kından çıkan ilk darbe ve karşı vuruş.</summary>
        public double DrawDamage;
        public double DrawRange;
        public double DrawArc = 60;

        // Fırlatma: ağır saldırı silahı bumerang gibi atar
        /// <summary>Gittiği uzaklık. 0: silah fırlatılmaz.</summary>
        public double ThrowDistance;
        /// <summary>Metre/saniye, gidişte de dönüşte de.</summary>
        public double ThrowSpeed;
        /// <summary>Gidişte bir, dönüşte bir kez.</summary>
        public double ThrowDamage;
        public double ThrowRadius = 0.8;
        /// <summary>Fırlatılan silah değdiğini sahibine doğru bu kadar çeker. 0: çekmez.</summary>
        public double ThrowPull;
        /// <summary>Çeken silah gidişte ilk değdiğini yakalar ve onunla döner. Kapalıysa gidişte kimseye değmez, dönüşte vurur ve ilkini çeker.</summary>
        public bool ThrowCatches;

        // Isı: bloklayınca dolar; doluyken ağır saldırı çevresine patlar
        /// <summary>Dolması için gereken ısı. 0: silah ısınmaz.</summary>
        public int HeatMax;
        public int HeatPerBlock = 1;
        public int HeatPerDeflect = 2;
        /// <summary>Bu kadar temassız kalınca bir ısı söner.</summary>
        public double HeatCoolTime = 4;
        /// <summary>Bu silahla karşılanan darbenin stamina bedeli bununla çarpılır.</summary>
        public double BlockedScale = 1;
        public double BlastDamage;
        public double BlastRadius;
        /// <summary>Patlamanın yerde bıraktığı kor: süresi ve her PoisonInterval'daki hasarı. 0: bırakmaz.</summary>
        public double EmberTime;
        public double EmberDamage;

        // Atılma: ağır saldırı sahibini ileri çeker, yolundakine çarpar
        /// <summary>0: silah atılmaz.</summary>
        public double LeapDistance;
        public double LeapTime = 0.35;
        public double LeapDamage;
        public double LeapRange = 1.5;
        public double LeapPush = 1;
        /// <summary>Beklerken ağır saldırı yerinde vurur.</summary>
        public double LeapCooldown = 8;

        // Mıknatıs: darbe işaretler, ağır saldırı işaretlileri çeker (MagnetMarks)
        /// <summary>İşaretin ömrü. 0: işaretlemez.</summary>
        public double MarkTime;
        /// <summary>Bu uzaklıktaki işaretliler çekilir.</summary>
        public double PulseRange = 6;
        /// <summary>Birbirine ya da sabit bir şeye çarpanın hasarı.</summary>
        public double PulseDamage;
        /// <summary>Tek işaretli sahibine bu kadar çekilir.</summary>
        public double PulsePull = 3;
        /// <summary>Ağaç, kaya ve bina da işaretlenir.</summary>
        public bool MarksWorld;

        // Seri: üst üste isabet sayılır, sonuncusu ağır vurur
        /// <summary>Kaçıncı isabet ağır? 0: silahın serisi yok. Bloklanan ya da boşa giden darbe seriyi siler.</summary>
        public int ComboHits;
        /// <summary>İki isabet arasında en çok bu kadar beklenir.</summary>
        public double ComboTime = 5;
        public double ComboDamage;
        /// <summary>Hedef değişince seri sürer.</summary>
        public bool ComboAnyTarget;

        public bool HasCombo => ComboHits > 1;
        public bool HasSheath => SheathTime > 0;
        public bool IsThrown => ThrowDistance > 0 && ThrowSpeed > 0;
        public bool Heats => HeatMax > 0;
        public bool Leaps => LeapDistance > 0;
        public bool Marks => MarkTime > 0;

        public WeaponSettings Clone() => (WeaponSettings)MemberwiseClone();
    }
}
