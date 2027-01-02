using System;

namespace RitimOyunu.Game.Combat.Sim
{
    public enum TraitKind
    {
        None,
        /// <summary>Canı azaldıkça yetenekleri sertleşir.</summary>
        BloodDebt,
        /// <summary>İki ucu olan bir terazi taşır; ucundayken o uca dönüşebilir.</summary>
        Scales,
        /// <summary>Hedefte kemik kıymıkları biriktirir; taşıyan ölünce kıymıklar yakınındakine sıçrar.</summary>
        Bones
    }

    /// <summary>Terazinin dönüştürdüğü bedenler.</summary>
    public enum BodyForm { Human, Devil, Angel }

    /// <summary>Karakterin hep işleyen özelliği. Sayıları ayar dosyasındadır.</summary>
    [Serializable]
    public sealed class TraitSettings
    {
        public TraitKind Kind;
        /// <summary>Canın tamamı gitse yeteneklerin kazanacağı güç payı.</summary>
        public double PowerPerMissing;
        /// <summary>Terazinin ucunda kazanılan pay: şeytana doğru saldırı, meleğe doğru yetenek gücü.</summary>
        public double BalancePower;
        /// <summary>Savaş dışında terazinin ortaya dönüşü, puan/saniye.</summary>
        public double BalanceRest;
        /// <summary>Son kaymadan sonra dönüşün beklediği süre; dolan terazi Hüküm'e basılmadan boşalmasın.</summary>
        public double BalanceWait;
        /// <summary>İsabet eden silah darbesinin, o an ağır basan uca verdiği puan. Tam ortadayken kaydırmaz.</summary>
        public double BalanceStrike;
        public AbilityEffect Devil = new AbilityEffect();
        public AbilityEffect Angel = new AbilityEffect();
        /// <summary>Şeytanken her kaçıncı silah vuruşu sertleşir ve ne kadar.</summary>
        public int ClawEvery;
        public double ClawBonus;
        /// <summary>Kan izi taşıyana verilen hasarın can olarak dönen payı.</summary>
        public double BloodShare;
        /// <summary>Melekken yetenek hasarının kalkana dönen payı, kalkanın üst sınırı ve vurmadan dayandığı süre.</summary>
        public double ShieldShare, ShieldMax, ShieldTime;
        /// <summary>Melekken her yetenekten sonraki ilk silah vuruşuna eklenen hasar.</summary>
        public double Burst;
        /// <summary>Hedefe saplanan kıymık; her yenisi süresini yeniler. Duration'ı kalış süresidir.</summary>
        public AbilityEffect Splinter = new AbilityEffect();
        /// <summary>Bir hedefte birikebilen kıymık; ölenden en yakındakine sıçrayan kıymık ve sıçradığı uzaklık, metre.</summary>
        public int SplinterMax, JumpMax;
        public double JumpRange;
    }

    public enum SummonKind
    {
        None,
        /// <summary>Çıktığı yerde durur, menziline girene vurur.</summary>
        Tentacle,
        /// <summary>En yakın düşmanı ağır ağır izleyen kol.</summary>
        Walker,
        /// <summary>Koşup ısıran küçükler.</summary>
        Swarm,
        /// <summary>Girdabın ortasındaki büyük yaratık; kimseye değemezse son darbesi çağırana iner.</summary>
        Sleeper
    }

    /// <summary>Yerdeki yeteneğin ilk vuruşundan sonra orada kalan yaratık. Kind None ise kimse kalmaz.</summary>
    [Serializable]
    public sealed class SummonSettings
    {
        public SummonKind Kind;
        public double Time;
        public double Damage;
        public double Interval;
        /// <summary>Vurabildiği uzaklık, metre.</summary>
        public double Reach;
        /// <summary>Yürüyüşü ya da girdabın çekişi, metre/saniye.</summary>
        public double Speed;
        /// <summary>Hedef aradığı uzaklık ya da girdabın yarıçapı.</summary>
        public double Sight;
        public int Count;
        public double Health;
    }

    public enum AbilityMark
    {
        None,
        /// <summary>Hedefe verilen hasar can olarak döner.</summary>
        Blood,
        /// <summary>Başka bir yetenek bir kez tüketir.</summary>
        Seal
    }
}
