using System;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Silahın türü. Yalnız gruplamak içindir; kuralı belirleyen aşağıdaki sayılardır.</summary>
    public enum WeaponType
    {
        None, Sword, Greatsword, Axe, Dagger, Mace, Glove, Rapier, Scythe, TwinBlades,
        Spear, Chain, Thrown, Staff, Halberd, Whip, Flask, Book, Instrument, MixedKnife,
        Bow, Crossbow, Gun, Blowpipe, Mortar, Javelin, Shield
    }

    public enum ShotKind
    {
        None,
        /// <summary>Düz giden mermi.</summary>
        Straight,
        /// <summary>Engellerin üstünden aşar, yere düşer.</summary>
        Lob,
        /// <summary>Mermi yok: öndeki dilime bir anda vurur.</summary>
        Cone
    }

    /// <summary>Vurmak yerine yapılan iş.</summary>
    public enum WeaponAct
    {
        None,
        /// <summary>Silahı dikildiği yerde dostları güçlendirir.</summary>
        PlantBanner,
        /// <summary>Silah yere dikilir, sıradaki yetenek ondan çıkar.</summary>
        PlantStaff,
        /// <summary>Darbenin yanında, yakındaki ağacı imlece doğru devirir.</summary>
        FellTree,
        /// <summary>Yakındaki ölü yaratığı kaldırır.</summary>
        Raise
    }

    public enum ElementSource
    {
        None,
        /// <summary>Her atışta sıradaki: ateş, buz, yıldırım.</summary>
        Pages,
        /// <summary>Son kullanılan yeteneğin elementi.</summary>
        Rune,
        /// <summary>Birinci vuruş buz, ikincisi ateş.</summary>
        Twin
    }

    /// <summary>Tür kuralları ve silahların özellikleri. 0, o özellik yok demektir.</summary>
    public sealed partial class WeaponSettings
    {
        public WeaponType Type;

        // ---- tür kuralları
        /// <summary>Savuşturunca sonraki saldırı bu kadar ucuz.</summary>
        public double DeflectDiscount;
        /// <summary>İptalin bedeli; 0 ise CombatSettings.CancelCost.</summary>
        public double FeintCost;
        /// <summary>İptalden sonraki QuickTime içinde başlayan saldırının hazırlığı.</summary>
        public double QuickWindup;
        public double QuickTime;
        /// <summary>Dash'in hemen ardından gelen saldırı tam hasar verir.</summary>
        public bool FullDashStrike;
        /// <summary>Bloklanan darbesi karşılayandan bu kadar fazla stamina götürür.</summary>
        public double BlockedExtra;
        /// <summary>Bundan yakındaki hedefe CloseDamage ile vurur: uzun silahın dibi zayıf.</summary>
        public double TipFrom;
        public double CloseDamage;
        /// <summary>Hazırlıkta ve vururken yürüme çarpanı. Öteki silahlarda saldıran yerinde durur.</summary>
        public double WindupMoveScale;
        public double StrikeMoveScale;
        /// <summary>Atılarak saldırının bedeli; 0 ise CombatSettings.DashCost.</summary>
        public double LungeCost;
        /// <summary>Tek saldırının vuruş sayısı ve aralarındaki süre.</summary>
        public int Hits;
        public double HitGap;
        /// <summary>Hazır saldırı tuş basılıyken bu kadar bekletilebilir. Yayda germe de bu sürede olur.</summary>
        public double HoldTime;
        public double HoldCostPerSecond;
        /// <summary>Beklerken önüne giren kendiliğinden vurulur.</summary>
        public bool AutoStrikes;
        /// <summary>Hazırlıktaki rakibe değerse sendeletme süresi.</summary>
        public double InterruptStagger;
        /// <summary>Basılı tutmak saldırıyı ağırlaştırmaz.</summary>
        public bool NoHeavy;
        /// <summary>Saldırı iptal edilemez.</summary>
        public bool NoFeint;
        /// <summary>Hazırlığı hafif darbeyle kesilmez.</summary>
        public bool SteadyWindup;
        /// <summary>Blok ok ve mermiyi bedelsiz düşürür.</summary>
        public bool DropsArrows;

        /// <summary>Blokladığı darbenin hasarının bu payı birikir, sıradaki yakın isabete eklenir. En çok ChargeMax, ChargeTime sonra söner.</summary>
        public double ChargeShare;
        public double ChargeMax;
        public double ChargeTime;
        /// <summary>Bloklanan ve son anda savuşturulan yakın darbenin vurana dönen payı. Dönen birikmez; mermi dönmez, birikir.</summary>
        public double BlockReflect;
        public double DeflectReflect;
        /// <summary>Fırlatılan silah kimseye değmez, düştüğü yerde ThrowStay kadar bekler. Hafif saldırı sahibini en çok bu kadar uzaktan oraya
        /// zıplatır: LeapTime sürer, inince BlastRadius içine BlastDamage vurur. Silah elden uzaktayken blok yoktur.</summary>
        public double JumpDistance;
        public double ThrowStay;

        // ---- mermi
        public ShotKind Shot;
        /// <summary>Yalnız ağır saldırı fırlatır; hafifi yakından vurur.</summary>
        public bool HeavyShoots;
        /// <summary>İmleç bundan yakındaysa fırlatmaz, keser.</summary>
        public double MeleeWithin;
        public double ShotDamage;
        public double ShotRange;
        public double ShotSpeed;
        /// <summary>Gövdeye değme payı; konide kullanılmaz.</summary>
        public double ShotRadius = 0.6;
        /// <summary>Normal blokta karşılayanın ödediği; 0 ise CombatSettings.WeaponShot.</summary>
        public double ShotBlockedCost;
        public double ShotStagger;
        public int ShotCount = 1;
        /// <summary>Birden çok merminin yayıldığı açı; konide dilimin açısı.</summary>
        public double ShotArc;
        /// <summary>Lob bundan yakına düşmez.</summary>
        public double ShotMinRange;
        /// <summary>Lob'un uçuş süresi; düşeceği yer baştan görünür.</summary>
        public double FlightTime;
        public double BlastSize;
        /// <summary>Gerilen yay: tam gerilmesi, tam gerilince hasarın ve menzilin çarpanı.</summary>
        public double TensionTime;
        public double TensionDamage = 1;
        public double TensionRange = 1;
        /// <summary>Taştan ve binadan sekme sayısı; seken merminin hasarı.</summary>
        public int WallBounces;
        public double BounceDamage;
        /// <summary>İsabetten sonra sıçradığı kişi sayısı. Silahın kendisi uçar, sonra döner.</summary>
        public int ChainTargets;
        public double ChainRange = 5;
        /// <summary>Bir basıştaki atış sayısı ve aralığı.</summary>
        public int BurstCount = 1;
        public double BurstGap;
        /// <summary>Nişan çizgisi yerde herkese görünür.</summary>
        public bool ShowsAim;
        /// <summary>Ateş edeni geri fırlatır.</summary>
        public double Recoil;
        public double ShotPush;
        /// <summary>İtilen, arkasındaki engele bu kadar süre çivilenir.</summary>
        public double PinTime;

        // ---- cephane. Bitince Damage ile yakından vurur; yere düşen türde yumruk kalır
        public int AmmoMax;
        /// <summary>Kurma süresi; 0 ise kurulmaz.</summary>
        public double LoadTime;
        /// <summary>Yalnız yerinde dururken kurulur.</summary>
        public bool LoadsStanding;
        /// <summary>Yerinde kurarken önden gelen ilk darbeyi karşılar.</summary>
        public bool LoadGuard;
        /// <summary>Atılan yerde kalır, üstünden geçince geri alınır.</summary>
        public bool AmmoDrops;
        /// <summary>Geri alınandan sonraki ilk atışın hasarı.</summary>
        public double RetrievedDamage;

        // ---- isabet
        public double StaminaDamage;
        public double HeavyStaminaDamage;
        public double HeavyPush;
        /// <summary>Yavaşlamış, sendelemiş ya da kırılmış hedefe.</summary>
        public double WeakDamage;
        /// <summary>İkinci vuruş, yavaşlamış hedefe bu kadar fazla.</summary>
        public double SlowedBonus;
        public AbilityEffect FoeEffect = new AbilityEffect();
        /// <summary>Değen ok ya da iğne saplı kalır: en çok bu kadar, sökülünce her biri StickDamage.</summary>
        public int StickMax;
        public double StickDamage;
        /// <summary>Atılarak saldırı saplıları söker. Kapalıysa öteki eldeki yakın silah söker.</summary>
        public bool PopsOnLunge;
        /// <summary>Atılma, bıçağın saplandığı hedefe gider; ağır saldırı yalnız o zaman vardır. StackTime içinde geçerlidir.</summary>
        public bool LeapsToStuck;
        /// <summary>Atılarak isabetten sonra LungeBonusTime içindeki ilk hafif isabet bu kadar fazla.</summary>
        public double LungeBonus;
        public double LungeBonusTime;
        /// <summary>Savaşta ilk vurulana bu pay kadar çok, ötekilere az.</summary>
        public double OathShare;
        /// <summary>Çalıdan çıktıktan sonra AmbushTime içindeki ilk isabet.</summary>
        public double AmbushDamage;
        public double AmbushTime;
        /// <summary>Hasar, öldürülenlerin puanının kareköküyle bu kadar büyür; ölünce sıfırlanır.</summary>
        public double HeadShare;
        /// <summary>Her isabet hedefin blok basışını pahalılaştırır.</summary>
        public double BlockTax;
        public int BlockTaxMax;
        public double BlockTaxTime;
        /// <summary>Hedefin süren beklemelerine eklenir.</summary>
        public double SilenceTime;
        /// <summary>Hedef bu kadar süre çalıda gizlenemez.</summary>
        public double RevealTime;
        /// <summary>StackTime içindeki bu isabette birikme dolar: uyutur ya da dash'i kilitler.</summary>
        public int StackHits;
        public double StackTime;
        public double SleepTime;
        public double DashLockTime;
        /// <summary>Arkadan isabet çantadan bir göz aşırır; bu kadar sürede bir.</summary>
        public double StealCooldown;
        /// <summary>Ağır isabet hedefteki zehrin kalanını bir anda işletir.</summary>
        public bool Harvests;
        /// <summary>Ağır isabet ikisini bağlar.</summary>
        public double TetherTime;
        public double TetherLength;
        /// <summary>Savuşturulan saldıran bu kadar arkaya savrulur.</summary>
        public double ThrowBehind;
        /// <summary>Vurulan yaratık bu kadar süre ötekilere saldırır; boss'a işlemez.</summary>
        public double CharmTime;

        // ---- element
        public ElementSource Elements;
        /// <summary>Yetenekten sonra elementi taşıma süresi.</summary>
        public double RuneTime;
        /// <summary>Aynı hedefte toplanınca ElementBonus veren elementler: ateş 1, buz 2, yıldırım 4.</summary>
        public int ElementSet;
        public double ElementBonus;

        // ---- dostlar ve kendisi
        /// <summary>Vururken Range içindeki dostlara ve sahibine işler. Sancakta dikildiği yerin çevresine.</summary>
        public AbilityEffect AllyEffect = new AbilityEffect();
        /// <summary>AllyEffect bu kadar isabetten sonra biter; 0: süresi bitene kadar sürer.</summary>
        public int AllyHits;
        /// <summary>AllyEffect bu kadar darbe yiyince biter.</summary>
        public int AllyGuards;
        /// <summary>Öldürülen yaratık AllyEffect'i kendine bir kat daha verir, en çok bu kadar.</summary>
        public int KillMax;

        // ---- vurmak yerine yapılan iş
        public WeaponAct Act;
        /// <summary>Hafif saldırı da bu işi yapar.</summary>
        public bool ActsAlways;
        public double ActRange;
        public double ActTime;
        public double ActCooldown;
        public int ActMax;
        public double ActDamage;

        // ---- şişe
        public double ZoneTime;
        /// <summary>Ateş değince yanma süresi ve her PoisonInterval'daki hasarı.</summary>
        public double BurnTime;
        public double BurnDamage;

        /// <summary>Hafif saldırısı uzaktan mı çıkar?</summary>
        public bool ShootsLight => (Shot == ShotKind.Straight || Shot == ShotKind.Lob) && !HeavyShoots;
        public bool Charges => ChargeMax > 0;
        public bool JumpsToThrown => JumpDistance > 0;
        public bool HasAmmo => AmmoMax > 0;
        public bool Plays => Type == WeaponType.Instrument;
    }
}
