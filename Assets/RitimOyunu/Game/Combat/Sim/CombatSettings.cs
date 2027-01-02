using System;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Elle vurulmayan bir saldırının etkisi: mermi, patlama, dalga ya da yerdeki zehir.</summary>
    [Serializable]
    public sealed class RangedSettings
    {
        public double Damage;
        /// <summary>0 ise sendeletmez.</summary>
        public double Stagger;
        public bool CanBeBlocked;
        /// <summary>Normal blokta karşılayanın harcadığı stamina. Son an blokta harcanmaz.</summary>
        public double BlockedCost;
        /// <summary>Ok kimseyi savaşa zorlayamaz: savaşı başlatmaz, uzatmaz ve kaçanın koşusunu kesmez.</summary>
        public bool StartsFight;
        /// <summary>Etki alanının yarıçapı, metre. Okta gövdeye değme payıdır.</summary>
        public double Radius;
        /// <summary>İsabet edince götürdüğü stamina.</summary>
        public double StaminaDamage;
        /// <summary>İsabet edince ittiği uzaklık, metre. Bloklanınca itmez.</summary>
        public double Push;
        /// <summary>Hangi direncin azalttığı. Zırh da ayrıca işler.</summary>
        public DamageElement Element;

        public RangedSettings Clone() => (RangedSettings)MemberwiseClone();
    }

    /// <summary>Ustanın taretleri. Atışın hasarı CombatSettings.Turret'tadır.</summary>
    [Serializable]
    public sealed class TurretSettings
    {
        public double Health = 50;
        /// <summary>Gövdesinin yarıçapı.</summary>
        public double Radius = 0.6;
        public double Range = 7;
        /// <summary>İki atış arası, saniye.</summary>
        public double Interval = 1.25;
        /// <summary>Bir oyuncunun en çok bu kadar tareti olur; yenisi en eskisinin yerine geçer.</summary>
        public int Max = 3;
        /// <summary>Çekiç değince kaydığı yol ve hızı, metre ve metre/saniye.</summary>
        public double Slide = 4;
        public double SlideSpeed = 11;
        public double AngerTime = 6;
        /// <summary>Kızgınken hasarın ve atış hızının çarpanları.</summary>
        public double AngerDamage = 1.6;
        public double AngerRate = 2;

        public TurretSettings Clone() => (TurretSettings)MemberwiseClone();
    }

    /// <summary>Dövüşün bütün sayıları. Süreler saniye, açılar derece, uzunluklar metre.</summary>
    [Serializable]
    public sealed class CombatSettings
    {
        public double MaxHealth = 100;
        public double MaxStamina = 100;
        public double MaxMana = 100;
        /// <summary>Yalnız savaş dışında dolar: son hasar alışverişinden FightTime sonra.</summary>
        public double HealthRegenPerSecond = 1;
        public double ManaRegenPerSecond = 1;
        /// <summary>Deneme: yetenekler mana istemez ve harcamaz. Can bedeli ve bekleme süresi değişmez. Asıl oyunda kapalı olmalı.</summary>
        public bool FreeMana;
        public int FlaskCost = 20;
        public double FlaskBase = 30, FlaskPerLevel = 5, FlaskSeconds = 5;

        // Saldırı
        public double Windup = 0.5;
        public double Strike = 0.1;
        public double Recovery = 0.4;
        public double AttackDamage = 12;
        /// <summary>Kırılmış rakibe inen darbenin hasarı.</summary>
        public double FinisherDamage = 30;
        public double AttackRange = 2;
        /// <summary>Darbenin önünde kapladığı toplam açı.</summary>
        public double AttackArc = 90;
        /// <summary>Darbe sürerken ileri atılma, metre. 0: saldıran yerinde durur (Kaan, 31 Aralık 2026). Önceden 1,8.</summary>
        public double LungeDistance = 0;
        /// <summary>Darbe yiyenin sendelediği süre. Hazırlığı da kesilir.</summary>
        public double StaggerTime = 0.3;

        // Ağır saldırı: tuş basılı kalırsa hazırlık uzar
        public double HeavyCharge = 0.4;
        public double HeavyRecovery = 0.6;
        public double HeavyDamage = 25;
        public double HeavyCost = 35;
        public double HeavyBlockedCost = 50;
        public double HeavyStagger = 0.5;
        /// <summary>Ağır saldırının ileri atılması. Önceden 2,2.</summary>
        public double HeavyLunge = 0;

        // Atılarak saldırı: dash ve saldırı tuşuna birlikte basılırsa. Hasarı ve hazırlığı hafif saldırınınkidir
        /// <summary>İki basış arasında en çok bu kadar varsa birlikte sayılır.</summary>
        public double TogetherTime = 0.1;
        public double DashDistance = 3;
        public double DashStrike = 0.2;
        public double DashCost = 30;

        // Dash saldırısı: dash'in yolu bitince çıkan hızlı, zayıf vuruş
        /// <summary>Dash'in yolu (DodgeMoveTime) ile birlikte uyarı 0,5 saniyeyi geçer. Yavaş silahta aynı oranda uzar.</summary>
        public double DashStrikeWindup = 0.3;
        public double DashStrikeScale = 0.6;
        /// <summary>Dash'in bedelinin üstüne.</summary>
        public double DashStrikeCost = 10;

        // Stamina. Saldırının bedeli darbe çıkınca, iptalinki iptal anında ödenir.
        public double AttackCost = 20;
        /// <summary>İptalde ve hazırlık darbeyle kesilince ödenir.</summary>
        public double CancelCost = 10;
        /// <summary>Her blok basışında ödenir, son an olsa da olmasa da.</summary>
        public double BlockPressCost = 10;
        /// <summary>Normal blokta karşılanan her darbede ayrıca ödenir.</summary>
        public double BlockedHitCost = 25;
        /// <summary>Savuşturulan saldıranın fazladan kaybettiği.</summary>
        public double DeflectDamage = 15;
        public double DodgeCost = 25;
        /// <summary>Savaş sürerken koşulur mu? Kapalıyken kaçış yolu yürümek ve dash'tir.</summary>
        public bool RunInFight;
        /// <summary>RunInFight açıksa savaşta koşunun bedeli.</summary>
        public double RunCostPerSecond = 10;
        public double RegenDelay = 0.5;
        public double RegenPerSecond = 30;
        /// <summary>Blok basılıyken dolma hızının çarpanı.</summary>
        public double BlockRegenScale = 0.2;
        public double ExhaustedTime = 1;

        // Blok ve savaş duruşu
        public double LastMomentWindow = 0.2;
        public double BlockArc = 90;
        /// <summary>Bırakılan blok bu kadar süre kalkmaz; darbe karşıladıysa beklenmez.</summary>
        public double BlockCooldown = 0.2;
        /// <summary>Blok bırakılınca yüz bu kadar yerinde kalır; bırak-bas yaparken sırt dönülmez.</summary>
        public double FaceHoldTime = 0.25;
        /// <summary>Blok basılıyken gövdenin fareyi izleme hızı, derece/saniye.</summary>
        public double StanceTurnSpeed = 180;

        // Feint
        /// <summary>İptale kanıp blok basanın açık kaldığı süre. Kesin vuruşa yetmez.</summary>
        public double BaitedTime = 0.4;
        /// <summary>İptal eden bu kadar süre blok yapamaz.</summary>
        public double CancelBlockDelay = 0.2;

        // Dodge
        public double DodgeTime = 0.5;
        public double DodgeDistance = 3;
        /// <summary>Dash'in yol aldığı süre; kalan süre toparlanmadır.</summary>
        public double DodgeMoveTime = 0.25;
        /// <summary>Dodge'un başında hasar alınmayan süre.</summary>
        public double DodgeSafeTime = 0.25;

        // Uzak saldırılar
        /// <summary>Patlayan merminin gövdeye değme payı. Düz gidenlerinki Arrow ve HeavyArrow yarıçapıdır: tutturması zor olduğu için geniştir.</summary>
        public double BlastTouch = 0.4;
        public RangedSettings Arrow = new RangedSettings { Damage = 10, Stagger = 0.15, CanBeBlocked = true, BlockedCost = 10, Radius = 0.6 };
        public RangedSettings Magic = new RangedSettings { Element = DamageElement.Cold, Damage = 10, Stagger = 0.15, CanBeBlocked = true, BlockedCost = 15, Radius = 1.2 };
        public RangedSettings Drum = new RangedSettings { Element = DamageElement.Lightning, Damage = 8, Stagger = 0.15, CanBeBlocked = true, BlockedCost = 15, StartsFight = true, Radius = 2.5 };
        /// <summary>Yerdeki zehrin tek dokunuşu.</summary>
        public RangedSettings Poison = new RangedSettings { Damage = 4, Radius = 1 };
        public RangedSettings HeavyArrow = new RangedSettings { Damage = 14, Stagger = 0.3, CanBeBlocked = true, BlockedCost = 30, Radius = 0.6, StaminaDamage = 30, Push = 2.5 };
        public RangedSettings HeavyMagic = new RangedSettings { Element = DamageElement.Cold, Damage = 16, Stagger = 0.3, CanBeBlocked = true, BlockedCost = 30, Radius = 2.2 };
        public RangedSettings HeavyDrum = new RangedSettings { Element = DamageElement.Lightning, Damage = 10, Stagger = 0.3, CanBeBlocked = true, BlockedCost = 25, StartsFight = true, Radius = 3.5, Push = 1.5 };
        /// <summary>Öne boşaltılan gazın tek dokunuşu.</summary>
        public RangedSettings HeavyPoison = new RangedSettings { Damage = 6, Radius = 1.6 };
        /// <summary>Devrilen ağaç: bloklanmaz, dash ile kaçılır. Hasarı ağacın boyundan gelir (ağaç ayarları).</summary>
        public RangedSettings FallingTree = new RangedSettings { Damage = 20, Stagger = 0.6, StartsFight = true, Push = 1 };
        /// <summary>Fırlatılan silah. Hasarı silahın kendisinden gelir (ThrowDamage).</summary>
        public RangedSettings ThrownWeapon = new RangedSettings { Damage = 18, Stagger = 0.3, CanBeBlocked = true, BlockedCost = 25 };
        /// <summary>Mıknatısın çektiği. Hasarı silahtan gelir (PulseDamage); tek işaretli yalnız çekilir.</summary>
        public RangedSettings Magnet = new RangedSettings { Stagger = 0.35, CanBeBlocked = true, BlockedCost = 25, StartsFight = true };
        /// <summary>Yerdeki korun tek dokunuşu. Hasarı silahtan gelir (EmberDamage).</summary>
        public RangedSettings Ember = new RangedSettings { Element = DamageElement.Fire, Damage = 3 };
        /// <summary>Silahtan çıkan mermi. Hasarı, itmesi ve istenirse blok bedeli silahtan gelir.</summary>
        public RangedSettings WeaponShot = new RangedSettings { Stagger = 0.2, CanBeBlocked = true, BlockedCost = 15 };
        /// <summary>Kaldırılan ölünün vuruşu. Hasarı silahtan gelir (ActDamage).</summary>
        public RangedSettings Minion = new RangedSettings { Damage = 5, CanBeBlocked = true, BlockedCost = 8, StartsFight = true };
        /// <summary>Ustanın taretinin atışı.</summary>
        public RangedSettings Turret = new RangedSettings { Damage = 5, CanBeBlocked = true, BlockedCost = 8 };
        public TurretSettings TurretRules = new TurretSettings();
        /// <summary>Yaratığın düz vuruşu. Hasarı yaratık ayarlarından gelir.</summary>
        public RangedSettings Creature = new RangedSettings { Damage = 5, Stagger = 0.15, CanBeBlocked = true, BlockedCost = 12, StartsFight = true };
        /// <summary>Yaratığın yerde uyarısı görünen yeteneği: bloklanmaz, alandan çıkarak ya da dash ile kaçılır.</summary>
        public RangedSettings CreatureSkill = new RangedSettings { Damage = 15, Stagger = 0.4, StartsFight = true, Push = 1 };
        /// <summary>Seçkin yaratığın yerde bıraktığı iz: sendeletmez, bloklanmaz. Hasarı ve elementi yaratık ayarlarından gelir.</summary>
        public RangedSettings Ground = new RangedSettings { Damage = 1, StartsFight = true };
        public double HeavyPoisonTime = 2;
        /// <summary>Gazın merkezinin atana uzaklığı.</summary>
        public double HeavyPoisonDistance = 1.5;
        public double PoisonInterval = 0.5;
        public double PoisonTime = 3.2;
        /// <summary>Oyuncunun üstündeki bütün zehirler bu aralıkla, tek seferde işler. Yaratıklara işleyen bundan etkilenmez.</summary>
        public double PoisonBeat = 1;
        /// <summary>Süren zehrin oyuncuya işleyen payı.</summary>
        public double PoisonOnPlayers = 0.7;

        // Silaha bulaşan zehir: ağaçtan zehir hasarı alan herkesin darbesi zehirler
        /// <summary>Darbenin bıraktığı zehrin işleme süresi.</summary>
        public double VenomTime = 4;
        /// <summary>Üst üste binen zehir, tek darbeninkinin en çok bu katı olur.</summary>
        public double VenomStacks = 5;
        /// <summary>Simyacının düz vuruşunun bıraktığı zehir: süresi ve saniyedeki hasarı. Yeteneklerininkinin üstüne biner.</summary>
        public double BrewTime = 6;
        public double BrewDamage = 4;

        // Silah
        /// <summary>Öteki eldeki silaha geçme süresi.</summary>
        public double SwapTime = 0.5;
        /// <summary>Hedefteki saplı ok, element ve uyku birikimi bu kadar temassız kalınca silinir.</summary>
        public double StickTime = 12;
        public double ElementTime = 6;
        /// <summary>Uyutulan ve çivilenen dışında, arkaya savrulanın sendelediği süre.</summary>
        public double ThrownStagger = 0.5;
        /// <summary>Öldürülen oyuncunun kelle puanı. Yaratıklarınkini harita bildirir.</summary>
        public double PlayerScore = 20;
        /// <summary>Silahı uçarken dövüşen eli.</summary>
        public WeaponSettings Fists = new WeaponSettings { Damage = 4, HeavyDamage = 8, Range = 1.6, Cost = 15, HeavyCost = 25 };
        /// <summary>Çeken darbe hedefi atanın bu kadar yakınında bırakır.</summary>
        public double PullGap = 1.2;

        // Yön
        /// <summary>Sağ ve sol çaprazın yüzün baktığı yönden uzaklığı.</summary>
        public double DiagonalAngle = 45;
        /// <summary>Hazırlıkta ön ve çaprazlar arasında geçiş hızı, derece/saniye.</summary>
        public double DirectionChangeSpeed = 180;
        /// <summary>Yön tuşuyla arkaya dönme süresi. Haritadaki yürüyüş anında döndüğü için 0.</summary>
        public double WalkTurnTime = 0;
        /// <summary>Hızlı bir oyuncunun yön tuşu ile blok tuşu arasında geçirdiği süre. Tahmin, ölçülmedi.</summary>
        public double TwoKeyGap = 0.1;
        /// <summary>Tek tuşla arkaya blok ve saldırının, elle dönüp basmaya göre fazladan süresi.</summary>
        public double BackTurnPenalty = 0.05;

        // Hareket
        public double SlowMoveScale = 0.4;
        public double BlockMoveScale = 0.5;
        /// <summary>Darbe yiyen bu kadar süre koşamaz.</summary>
        public double RunBlockedTime = 1;
        /// <summary>Son temastan bu kadar sonra savaş biter.</summary>
        public double FightTime = 6;

        // Çalı
        /// <summary>Çalıda saldıran ya da vurulan bu kadar süre görünür kalır. Savaş sürerken hep görünür.</summary>
        public double RevealTime = 3;

        /// <summary>Erken basılan saldırı ya da dodge'un hatırlandığı süre. Yalnız son basış hatırlanır.</summary>
        public double InputMemory = 0.2;

        /// <summary>
        /// Arkaya blok ve saldırıda dönüş süresi. Karakter dönerken parmak da tuşa gittiği için
        /// iki süre toplanmaz, uzun olanı sayılır.
        /// </summary>
        public double BackTurnTime => Math.Max(WalkTurnTime, TwoKeyGap) + BackTurnPenalty;

        public CombatSettings Clone()
        {
            var copy = (CombatSettings)MemberwiseClone();
            copy.Arrow = Arrow.Clone();
            copy.Magic = Magic.Clone();
            copy.Drum = Drum.Clone();
            copy.Poison = Poison.Clone();
            copy.HeavyArrow = HeavyArrow.Clone();
            copy.HeavyMagic = HeavyMagic.Clone();
            copy.HeavyDrum = HeavyDrum.Clone();
            copy.HeavyPoison = HeavyPoison.Clone();
            copy.FallingTree = FallingTree.Clone();
            copy.ThrownWeapon = ThrownWeapon.Clone();
            copy.Magnet = Magnet.Clone();
            copy.Ember = Ember.Clone();
            copy.WeaponShot = WeaponShot.Clone();
            copy.Minion = Minion.Clone();
            copy.Turret = Turret.Clone();
            copy.TurretRules = TurretRules.Clone();
            copy.Fists = Fists.Clone();
            copy.Creature = Creature.Clone();
            copy.CreatureSkill = CreatureSkill.Clone();
            copy.Ground = Ground.Clone();
            return copy;
        }
    }
}
