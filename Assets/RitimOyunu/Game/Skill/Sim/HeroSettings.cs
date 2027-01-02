using System;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Bir karakterin seviyeyle gelen gücü: bir pasif, üç yetenek ve ulti.</summary>
    [Serializable]
    public sealed class HeroKit
    {
        /// <summary>Karakterin haritadaki sıra numarası.</summary>
        public int Class;
        public string PassiveName = "";
        /// <summary>Her seviyenin verdiği. 1. seviyede de işler.</summary>
        public SkillAmount[] PassivePerLevel;
        /// <summary>Tuş sırasıyla; sonuncusu ulti.</summary>
        public AbilitySettings[] Abilities;
        /// <summary>Son seviyede ustalaşan yeteneğin tuşu ve seçilebilecek iki hali.</summary>
        public int MasterySlot;
        public AbilitySettings[] Masteries;
        /// <summary>Seviyeyle büyümeyen pasifin anlatımı; yoksa boş.</summary>
        public string PassiveDescription = "";
        public TraitSettings Trait = new TraitSettings();
        /// <summary>Dönüştüğü bedenler: önce şeytan, sonra melek. Dönüşmeyende boş.</summary>
        public HeroForm[] Forms = new HeroForm[0];
    }

    /// <summary>Dönüşmüş bedenin ilk tuşlardaki yetenekleri; kalan tuşlar değişmez.</summary>
    [Serializable]
    public sealed class HeroForm
    {
        public string Name = "";
        public AbilitySettings[] Abilities;
    }

    /// <summary>Seviyelerin ve karakter yeteneklerinin bütün sayıları. Hepsi başlangıç değeridir.</summary>
    [Serializable]
    public sealed class HeroSettings
    {
        public const int AbilityCount = 4;
        public const int Ultimate = AbilityCount - 1;

        public int MaxLevel = 15;
        /// <summary>Tuş sırasıyla, yeteneğin açıldığı seviye.</summary>
        public int[] UnlockLevels = { 2, 4, 6, 10 };
        /// <summary>Ulti ilk derecesiyle açılır; sonraki her bu kadar seviyede bir puan daha verir.</summary>
        public int LevelsPerUltimatePoint = 1;
        /// <summary>Yetenek açıldıktan sonra her seviyenin eklediği güç, yüzde.</summary>
        public double PowerPerLevel = 1.75;
        /// <summary>Ustalık seçiminin açıldığı seviye.</summary>
        public int MasteryLevel = 15;
        /// <summary>Ultinin her ek derecesinin eklediği güç, yüzde.</summary>
        public double PowerPerRank = 12;
        /// <summary>Atlanan her seviyenin eklediği en çok can. Ağacın can sınırına sayılmaz.</summary>
        public double HealthPerLevel = 10;
        /// <summary>Atlanan her seviyenin eklediği en çok mana. Ağacın ve pasiflerin manasına eklenir.</summary>
        public double ManaPerLevel = 5;

        /// <summary>1. seviyeden 2.'ye geçmek için gereken tecrübe ve her sonraki seviyenin buna eklediği.</summary>
        public int XpPerLevel = 20, XpGrowth = 10;

        public HeroKit[] Kits =
        {
            new HeroKit // Savaşçı
            {
                Class = 0, PassiveName = "Savaş Tecrübesi", PassivePerLevel = Per(SkillStat.MeleeDamage, 1.75),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Yarma", Description = "Önündekileri geniş bir kılıç darbesiyle biçer.",
                        Shape = AbilityShape.Cone, ManaCost = 20, Cooldown = 6, Damage = 22, Stagger = 0.4, Range = 2.6, Arc = 120 },
                    new AbilitySettings { Name = "Atılma", Description = "İleri atılır, yolundakilere vurur.",
                        Shape = AbilityShape.Dash, ManaCost = 20, Cooldown = 9, Strike = 0.25, Damage = 15, Stagger = 0.3, Radius = 1.3, Dash = 5 },
                    new AbilitySettings { Name = "Kasırga", Description = "Kılıcını açıp döner; dönerken yürür ve çevresindekilere art arda vurur.",
                        Shape = AbilityShape.Circle, ManaCost = 30, Cooldown = 12, Strike = 2.5, Damage = 6, Hits = 6,
                        BlockedCost = 8, Radius = 2.4, MoveScale = 0.9 },
                    new AbilitySettings { Name = "Ezici Sıçrayış", Description = "Sıçrayıp yolundakileri ezer, ardından bir süre daha sert ve hızlı vurur.",
                        Shape = AbilityShape.Dash, ManaCost = 50, Cooldown = 60, Windup = 0.7, Strike = 0.4, Recovery = 0.5, Damage = 35,
                        Stagger = 0.8, Push = 2, BlockedCost = 50, Radius = 2.4, Dash = 5, Unstoppable = true,
                        SelfEffect = new AbilityEffect { Duration = 8, Damage = 1.25, AttackRate = 1.2 } }
                },
                MasterySlot = 2,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Kan Kasırgası", Description = "Sen durdurana kadar döner. Dönerken canını yer.",
                        Shape = AbilityShape.Circle, ManaCost = 15, Cooldown = 12, Strike = 2.5, Damage = 7, Hits = 6, BlockedCost = 8, Radius = 2.6, MoveScale = 0.9,
                        Channel = true, HealthPerSecond = 4 },
                    new AbilitySettings { Name = "Bitmeyen Kasırga", Description = "Sen durdurana kadar döner. Dönerken mananı yer.",
                        Shape = AbilityShape.Circle, ManaCost = 15, Cooldown = 12, Strike = 2.5, Damage = 6, Hits = 6, BlockedCost = 8, Radius = 2.4, MoveScale = 0.9,
                        Channel = true, ManaPerSecond = 8 }
                }
            },
            new HeroKit // Koruyucu
            {
                Class = 1, PassiveName = "Çelik İrade", PassivePerLevel = Per(SkillStat.Armour, 1),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Kalkan Darbesi", Description = "Kalkanıyla iter ve uzun süre sendeletir. Bloklayanın staminasını çok yer.",
                        Shape = AbilityShape.Cone, ManaCost = 20, Cooldown = 8, Damage = 10, Stagger = 0.8, Push = 2, BlockedCost = 45, Range = 2.1, Arc = 90 },
                    new AbilitySettings { Name = "Siper", Description = "Bir süre çok daha az hasar alır ama yavaşlar.",
                        Shape = AbilityShape.Self, ManaCost = 25, Cooldown = 16, StartsFight = false,
                        SelfEffect = new AbilityEffect { Duration = 5, DamageTaken = 0.6, MoveSpeed = 0.85 } },
                    new AbilitySettings { Name = "Yer Yarığı", Description = "Gürzünü yere indirir; önünde uzun bir yarık açılır, üstündekiler yavaşlar.",
                        Shape = AbilityShape.Cone, ManaCost = 25, Cooldown = 12, Windup = 0.7, Damage = 18, Stagger = 0.4, Range = 6, Arc = 40,
                        TargetEffect = new AbilityEffect { Duration = 3, MoveSpeed = 0.55 } },
                    new AbilitySettings { Name = "Meydan Okuma", Description = "Kalkanını yere vurur, çevresindekileri üstüne çeker ve sendeletir. Ardından bir süre daha az hasar alır ve sendelemez.",
                        Shape = AbilityShape.Circle, Cleanses = true, ManaCost = 50, Cooldown = 65, Windup = 0.7, Recovery = 0.5, Damage = 20, Stagger = 0.8, Push = -4.5,
                        BlockedCost = 45, Radius = 6, SelfEffect = new AbilityEffect { Duration = 6, DamageTaken = 0.6, Unstoppable = true } }
                },
                MasterySlot = 1,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Kale Siperi", Description = "Daha uzun ve daha sağlam bir siper, ama ağır yürürsün.",
                        Shape = AbilityShape.Self, ManaCost = 25, Cooldown = 16, StartsFight = false,
                        SelfEffect = new AbilityEffect { Duration = 7, DamageTaken = 0.4, MoveSpeed = 0.6 } },
                    new AbilitySettings { Name = "Yürüyen Siper", Description = "Yavaşlatmayan siper: hızlanır ve sendelemezsin.",
                        Shape = AbilityShape.Self, ManaCost = 25, Cooldown = 16, StartsFight = false,
                        SelfEffect = new AbilityEffect { Duration = 5, DamageTaken = 0.65, MoveSpeed = 1.15, Unstoppable = true } }
                }
            },
            new HeroKit // Suikastçı
            {
                Class = 2, PassiveName = "Gölge Ustalığı", PassivePerLevel = Per(SkillStat.FinisherDamage, 2.75, SkillStat.MoveSpeed, 0.5),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Gölge Hamlesi", Description = "Rakibin içinden geçerek keser. Geçerken hasar almaz.",
                        Shape = AbilityShape.Dash, ManaCost = 20, Cooldown = 7, Strike = 0.2, Damage = 14, Stagger = 0.3, Radius = 1.2, Dash = 5, Safe = true },
                    new AbilitySettings { Name = "Zehirli Bıçak", Description = "Bıçak fırlatır; değdiğini bir süre zehirler.",
                        Shape = AbilityShape.Projectile, ManaCost = 15, Cooldown = 8, StartsFight = false, Damage = 8, Stagger = 0.15, BlockedCost = 10, Range = 10, Speed = 20,
                        TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 4 } },
                    new AbilitySettings { Name = "Duman", Description = "Dumanda kaybolur: görünmez ve hızlısın. Vurunca ya da darbe yiyince görünürsün; ilk vuruşun daha serttir.",
                        Shape = AbilityShape.Self, ManaCost = 25, Cooldown = 18, Windup = 0.3, StartsFight = false,
                        SelfEffect = new AbilityEffect { Duration = 4, MoveSpeed = 1.3, Damage = 1.25, Hidden = true } },
                    new AbilitySettings { Name = "Gölge İnfazı", Description = "Gölgeye karışır, dokunulmaz olur; gölgeleri çevresindekileri beş kez keser ve zehirler. Sürerken hızlı yürürsün.",
                        Shape = AbilityShape.Circle, ManaCost = 50, Cooldown = 60, Windup = 0.6, Strike = 1.5, Recovery = 0.5, Damage = 10, Hits = 5,
                        Stagger = 0.2, BlockedCost = 12, Radius = 3.2, MoveScale = 1.4, Safe = true, Unstoppable = true,
                        TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 4 } }
                },
                MasterySlot = 0,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Kan Hamlesi", Description = "Mana yerine canla ödenir ve çok daha sert keser.",
                        Shape = AbilityShape.Dash, ManaCost = 0, HealthCost = 12, Cooldown = 7, Strike = 0.2, Damage = 26, Stagger = 0.4, Radius = 1.4, Dash = 5, Safe = true },
                    new AbilitySettings { Name = "Seri Hamle", Description = "Neredeyse beklemeden yeniden atılırsın, ama çok mana yer.",
                        Shape = AbilityShape.Dash, ManaCost = 25, Cooldown = 1.5, Strike = 0.2, Damage = 14, Stagger = 0.3, Radius = 1.2, Dash = 5, Safe = true }
                }
            },
            new HeroKit // Avcı
            {
                Class = 3, PassiveName = "Seri Atış", PassivePerLevel = Per(SkillStat.AttackSpeed, 1.75),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Üçlü Ok", Description = "Yelpaze gibi üç ok atar.",
                        Shape = AbilityShape.Projectile, Type = DamageType.Projectile, ManaCost = 20, Cooldown = 7, StartsFight = false,
                        Damage = 10, Stagger = 0.15, BlockedCost = 10, Range = 14, Arc = 24, Count = 3, Speed = 20 },
                    new AbilitySettings { Name = "Geri Sıçrama", Description = "Fareye bakarak geri sıçrar ve kısa süre hızlanır.",
                        Shape = AbilityShape.Dash, Type = DamageType.Projectile, ManaCost = 15, Cooldown = 9, Windup = 0.15, Strike = 0.25, Recovery = 0.2,
                        StartsFight = false, Dash = -5, SelfEffect = new AbilityEffect { Duration = 3, MoveSpeed = 1.2 } },
                    new AbilitySettings { Name = "Delici Ok", Description = "Uzun gerilen ok herkesin içinden geçer.",
                        Shape = AbilityShape.Projectile, Type = DamageType.Projectile, ManaCost = 25, Cooldown = 11, Windup = 0.8, StartsFight = false,
                        Damage = 26, Stagger = 0.3, BlockedCost = 40, Range = 20, Speed = 26, Pierce = true },
                    new AbilitySettings { Name = "Ok Yağmuru", Description = "Seçtiği yere üç saniye ok yağdırır, altındakiler yavaşlar.",
                        Shape = AbilityShape.Ground, Type = DamageType.Projectile, ManaCost = 50, Cooldown = 60, Windup = 0.7, StartsFight = false,
                        Damage = 9, Hits = 6, Interval = 0.5, CanBeBlocked = false, Range = 14, Radius = 4, Delay = 0.7,
                        TargetEffect = new AbilityEffect { Duration = 0.8, MoveSpeed = 0.7 } }
                },
                MasterySlot = 0,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Beşli Ok", Description = "Daha geniş yelpazeyle beş ok atar.",
                        Shape = AbilityShape.Projectile, Type = DamageType.Projectile, ManaCost = 25, Cooldown = 7, StartsFight = false,
                        Damage = 10, Stagger = 0.15, BlockedCost = 10, Range = 14, Arc = 44, Count = 5, Speed = 20 },
                    new AbilitySettings { Name = "Delici Üçlü", Description = "Dar açılı üç ok, değdiğinin içinden geçip uzağa gider.",
                        Shape = AbilityShape.Projectile, Type = DamageType.Projectile, ManaCost = 25, Cooldown = 7, StartsFight = false,
                        Damage = 12, Stagger = 0.15, BlockedCost = 12, Range = 20, Arc = 10, Count = 3, Speed = 24, Pierce = true }
                }
            },
            new HeroKit // Büyücü
            {
                Class = 4, PassiveName = "Büyülü Zihin", PassivePerLevel = Per(SkillStat.SpellDamage, 1.4, SkillStat.MaxMana, 3.5),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Alev Topu", Description = "Değdiği yerde patlayan ateş topu.",
                        Shape = AbilityShape.Projectile, Element = DamageElement.Fire, Type = DamageType.Spell, ManaCost = 20, Cooldown = 6, StartsFight = false,
                        Damage = 20, Stagger = 0.3, Range = 13, Radius = 2, Speed = 13 },
                    new AbilitySettings { Name = "Buz Halkası", Description = "Çevresindekileri dondurup yarı hıza düşürür.",
                        Shape = AbilityShape.Circle, Element = DamageElement.Cold, Type = DamageType.Spell, ManaCost = 25, Cooldown = 12, StartsFight = false,
                        Damage = 10, Stagger = 0.2, Radius = 3.5, TargetEffect = new AbilityEffect { Duration = 3, MoveSpeed = 0.5 } },
                    new AbilitySettings { Name = "Işınlanma", Description = "Farenin yönüne bir anda geçer.",
                        Shape = AbilityShape.Dash, Type = DamageType.Spell, ManaCost = 25, Cooldown = 14, Windup = 0.25, Strike = 0.1, Recovery = 0.2,
                        StartsFight = false, Dash = 6, Safe = true },
                    new AbilitySettings { Name = "Meteor", Description = "Seçtiği yere gökten kaya düşer. Bloklanamaz ama düşeceği yer görünür.",
                        Shape = AbilityShape.Ground, Element = DamageElement.Fire, Type = DamageType.Spell, ManaCost = 60, Cooldown = 70, Windup = 0.8, StartsFight = false,
                        Damage = 50, Stagger = 0.8, Push = 2, CanBeBlocked = false, Range = 14, Radius = 4, Delay = 1.2 }
                },
                MasterySlot = 1,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Kar Fırtınası", Description = "Sen durdurana kadar çevrende fırtına kopar, seninle yürür. Mananı yer.",
                        Shape = AbilityShape.Circle, Element = DamageElement.Cold, Type = DamageType.Spell, ManaCost = 15, Cooldown = 12, StartsFight = false, Strike = 2, Damage = 5, Hits = 4,
                        BlockedCost = 5, Radius = 4, MoveScale = 0.7, Channel = true, ManaPerSecond = 9, TargetEffect = new AbilityEffect { Duration = 1, MoveSpeed = 0.6 } },
                    new AbilitySettings { Name = "Buz Hapsi", Description = "Çevrendekileri neredeyse yerine çiviler.",
                        Shape = AbilityShape.Circle, Element = DamageElement.Cold, Type = DamageType.Spell, ManaCost = 30, Cooldown = 12, StartsFight = false,
                        Damage = 16, Stagger = 0.2, Radius = 3.5, TargetEffect = new AbilityEffect { Duration = 2.5, MoveSpeed = 0.2 } }
                }
            },
            new HeroKit // Savaş davulcusu
            {
                Class = 5, PassiveName = "Yorulmaz Kollar", PassivePerLevel = Per(SkillStat.StaminaRegen, 1.75, SkillStat.AllyBuff, 1.4),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Şok Vuruşu", Description = "Sen durdurana kadar her saniye davula vurur; şok dalgası çevresindekilere hasar verir.",
                        Shape = AbilityShape.Circle, Element = DamageElement.Lightning, Type = DamageType.Spell, ManaCost = 6, Cooldown = 3, Strike = 1, Recovery = 0.15,
                        Damage = 8, BlockedCost = 8, Radius = 3.4, MoveScale = 0.75, Channel = true, Pulse = true },
                    new AbilitySettings { Name = "Şifa Vuruşu", Description = "Sen durdurana kadar her saniye davula vurur; sana ve çevrendeki dostlara can verir.",
                        Shape = AbilityShape.Self, ManaCost = 7, Cooldown = 4, StartsFight = false, Strike = 1, Recovery = 0.15,
                        Heal = 4, AllyRadius = 5, MoveScale = 0.75, Channel = true, Pulse = true },
                    new AbilitySettings { Name = "Hızlı Tempo", Description = "Sen ve çevrendeki dostlar bir süre daha hızlı yürür, vurur ve soluklanır.",
                        Shape = AbilityShape.Self, ManaCost = 25, Cooldown = 18, StartsFight = false, AllyRadius = 6,
                        SelfEffect = new AbilityEffect { Duration = 8, MoveSpeed = 1.15, AttackRate = 1.2, StaminaRegen = 1.3 } },
                    new AbilitySettings { Name = "Savaş Marşı", Description = "Kocaman bir davula vurur: rakipleri sarsar, sana ve çevrendeki dostlara can verir; bir süre güçlenir ve korunursunuz.",
                        Shape = AbilityShape.Circle, Element = DamageElement.Lightning, Type = DamageType.Spell, ManaCost = 55, Cooldown = 70, Windup = 0.8, Damage = 20, Stagger = 0.6, Radius = 5,
                        Heal = 20, AllyRadius = 5,
                        SelfEffect = new AbilityEffect { Duration = 10, Damage = 1.25, DamageTaken = 0.75, HealPerSecond = 2 } }
                },
                MasterySlot = 1,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Yürüyen Ezgi", Description = "Davulu yürürken çalarsın: yavaşlamazsın, çevrendeki dostlar da hızlanır.",
                        Shape = AbilityShape.Self, ManaCost = 7, Cooldown = 4, StartsFight = false, Strike = 1, Recovery = 0.15,
                        Heal = 4, AllyRadius = 6, MoveScale = 1, Channel = true, Pulse = true, SelfEffect = new AbilityEffect { Duration = 1.2, MoveSpeed = 1.1 } },
                    new AbilitySettings { Name = "Büyük Şifa", Description = "Her vuruş çok daha fazla can verir, ama çok mana yer ve ağır yürürsün.",
                        Shape = AbilityShape.Self, ManaCost = 13, Cooldown = 4, StartsFight = false, Strike = 1, Recovery = 0.15,
                        Heal = 8, AllyRadius = 5, MoveScale = 0.5, Channel = true, Pulse = true }
                }
            },
            new HeroKit // Simyacı
            {
                Class = 6, PassiveName = "Kıvamlı Zehir", PassivePerLevel = Per(SkillStat.PoisonDamage, 2),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Asit Şişesi", Description = "Seçtiği yerde patlar ve değdiğini zehirler. Zehri ötekilerin üstüne biner.",
                        Shape = AbilityShape.Ground, Type = DamageType.Poison, ManaCost = 20, Cooldown = 8, StartsFight = false,
                        Damage = 10, CanBeBlocked = false, Range = 10, Radius = 2.2, Delay = 0.6, TargetEffect = new AbilityEffect { Duration = 6, DamagePerSecond = 4 } },
                    new AbilitySettings { Name = "Uyku Gazı", Description = "Şişeyi ayağının dibinde kırar; çevresindekiler uyuşur: zayıf vurur, yavaş saldırır ve yavaş yürür.",
                        Shape = AbilityShape.Circle, Type = DamageType.Poison, ManaCost = 25, Cooldown = 16, StartsFight = false, Damage = 8, CanBeBlocked = false, Radius = 3.6,
                        TargetEffect = new AbilityEffect { Duration = 4, Damage = 0.7, AttackRate = 0.8, MoveSpeed = 0.7 } },
                    new AbilitySettings { Name = "Yapışkan Karışım", Description = "Yeri üç saniye yapışkan yapar, üstündekiler yarı hızda yürür.",
                        Shape = AbilityShape.Ground, Type = DamageType.Poison, ManaCost = 25, Cooldown = 14, StartsFight = false,
                        Damage = 1.5, Hits = 6, Interval = 0.5, CanBeBlocked = false, Range = 10, Radius = 3, Delay = 0.6,
                        TargetEffect = new AbilityEffect { Duration = 0.8, MoveSpeed = 0.5 } },
                    new AbilitySettings { Name = "Veba Bulutu", Description = "Seçtiği yeri beş saniye boyunca zehirli buluta boğar; değdiği hastalanır ve zehri ötekilerin üstüne biner.",
                        Shape = AbilityShape.Ground, Type = DamageType.Poison, ManaCost = 50, Cooldown = 65, Windup = 0.7, StartsFight = false,
                        Damage = 6, Hits = 10, Interval = 0.5, CanBeBlocked = false, Range = 11, Radius = 4.5, Delay = 0.6,
                        TargetEffect = new AbilityEffect { Duration = 6, MoveSpeed = 0.85, DamagePerSecond = 4 } }
                },
                MasterySlot = 0,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Asit Gölü", Description = "Şişe patladığı yerde dört saniye asit bırakır.",
                        Shape = AbilityShape.Ground, Type = DamageType.Poison, ManaCost = 25, Cooldown = 9, StartsFight = false,
                        Damage = 5, Hits = 8, Interval = 0.5, CanBeBlocked = false, Range = 10, Radius = 2.4, Delay = 0.6,
                        TargetEffect = new AbilityEffect { Duration = 6, DamagePerSecond = 4 } },
                    new AbilitySettings { Name = "Patlayıcı Asit", Description = "Tek ve büyük bir patlama; sendeletir ve iter.",
                        Shape = AbilityShape.Ground, Type = DamageType.Poison, ManaCost = 25, Cooldown = 9, StartsFight = false,
                        Damage = 26, Stagger = 0.4, Push = 1.5, CanBeBlocked = false, Range = 10, Radius = 3, Delay = 0.7,
                        TargetEffect = new AbilityEffect { Duration = 6, DamagePerSecond = 4 } }
                }
            },
            new HeroKit // Usta
            {
                Class = 7, PassiveName = "Örs Gibi", PassivePerLevel = Per(SkillStat.MaxHealth, 2, SkillStat.GatherSpeed, 3.5),
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Çekiç Savurma", Description = "Çekicini geniş savurur, değdiğini iter. Taretine değerse taret o yöne kayar ve kızar: bir süre daha hızlı ve daha sert vurur.",
                        Shape = AbilityShape.Cone, Turret = TurretUse.Anger, ManaCost = 20, Cooldown = 7, Windup = 0.6, Damage = 18, Stagger = 0.5, Push = 2, Range = 2.6, Arc = 120 },
                    new AbilitySettings { Name = "Taret", Description = "Yere 50 canlı bir taret kurar. Yürümez, yakınındaki düşmana ateş eder; yaratıklar ve rakipler ona saldırabilir.",
                        Shape = AbilityShape.Ground, Turret = TurretUse.Place, ManaCost = 25, Cooldown = 14, Windup = 0.6, StartsFight = false, CanBeBlocked = false, Range = 4, Radius = 0.9 },
                    new AbilitySettings { Name = "Kıvılcım Bombası", Description = "Seçtiği yere bomba atar.",
                        Shape = AbilityShape.Ground, Element = DamageElement.Fire, ManaCost = 25, Cooldown = 11, StartsFight = false,
                        Damage = 20, Stagger = 0.4, Range = 10, Radius = 2.5, Delay = 0.8 },
                    new AbilitySettings { Name = "Örs Darbesi", Description = "Bütün gücüyle yere vurur; çevresindekileri devirir ve yorar. Taretine değerse onu tamamen onarır ve yanına bir taret daha kurar.",
                        Shape = AbilityShape.Circle, Turret = TurretUse.Repair, ManaCost = 50, Cooldown = 65, Windup = 0.9, Recovery = 0.7, Damage = 40, Stagger = 1, Push = 3,
                        StaminaDamage = 40, BlockedCost = 60, Radius = 4 }
                },
                MasterySlot = 2,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Küme Bombası", Description = "Aynı yerde art arda dört kez patlar.",
                        Shape = AbilityShape.Ground, Element = DamageElement.Fire, ManaCost = 30, Cooldown = 11, StartsFight = false,
                        Damage = 10, Hits = 4, Interval = 0.35, Stagger = 0.15, BlockedCost = 12, Range = 10, Radius = 3, Delay = 0.8 },
                    new AbilitySettings { Name = "Ağır Bomba", Description = "Geç patlar ama devirir ve uzağa savurur.",
                        Shape = AbilityShape.Ground, Element = DamageElement.Fire, ManaCost = 30, Cooldown = 11, StartsFight = false,
                        Damage = 36, Stagger = 0.8, Push = 3, BlockedCost = 45, Range = 10, Radius = 3, Delay = 1.2 }
                }
            },
            new HeroKit // Derin Kâhin
            {
                Class = 8, PassiveName = "Kan Borcu", PassivePerLevel = new SkillAmount[0],
                PassiveDescription = "Mana yerine canınla ödersin. Canın azaldıkça yeteneklerin sertleşir, en çok +%30. Bedel seni öldürmez.",
                Trait = new TraitSettings { Kind = TraitKind.BloodDebt, PowerPerMissing = 0.3 },
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Kan Mührü", Description = "Önünde içten dışa açılan kan dalgası. Değdiğini yavaşlatır, değdiği her hedef sana 4 can verir.", Shape = AbilityShape.Cone, Type = DamageType.Spell, Strike = 0.25, ManaCost = 0, HealthCost = 8, Cooldown = 4, Damage = 12, BlockedCost = 15, Range = 4, Arc = 70, Spreads = true, HealPerTarget = 4, TargetEffect = new AbilityEffect { Duration = 1.5, MoveSpeed = 0.8 } },
                    new AbilitySettings { Name = "Yarık", Description = "Yeri yarar; çıkan kol üstündekileri sersemletir, 6 saniye kalıp yakınına vurur. Birini sersemletirse hemen bir kez daha vurur.", Shape = AbilityShape.Ground, Type = DamageType.Spell, ManaCost = 0, HealthCost = 12, Cooldown = 12, Damage = 6, Stagger = 0.6, CanBeBlocked = false, Range = 8, Radius = 1.4, Delay = 0.6, CalmTime = 4, Summon = new SummonSettings { Kind = SummonKind.Tentacle, Time = 6, Damage = 8, Interval = 1.5, Reach = 2.6 } },
                    new AbilitySettings { Name = "Fısıltı", Description = "İçten dışa açılan geniş bir fısıltı. Oyuncular korkup senden uzaklaşır, yaratıklar bir süre birbirine saldırır.", Shape = AbilityShape.Cone, Type = DamageType.Spell, Windup = 0.6, Strike = 0.4, ManaCost = 0, HealthCost = 15, Cooldown = 14, Damage = 10, Stagger = 1, Push = 2.4, Range = 6, Arc = 100, Spreads = true, CalmTime = 4, CharmTime = 4 },
                    new AbilitySettings { Name = "Uyuyanı Uyandır", Description = "Canının %30'uyla derindekini çağırır. Girdabı 10 saniye içine çeker ve yavaşlatır, ortasındakileri ezer. Kimseye değmezse son darbesi sana iner.", Shape = AbilityShape.Ground, Type = DamageType.Spell, Windup = 0.8, Recovery = 0.5, ManaCost = 0, HealthShare = 0.3, Cooldown = 60, Damage = 0, CanBeBlocked = false, Range = 9, Radius = 5, Delay = 0.6, TargetEffect = new AbilityEffect { Duration = 0.5, MoveSpeed = 0.8 }, Summon = new SummonSettings { Kind = SummonKind.Sleeper, Time = 10, Damage = 15, Interval = 2, Reach = 1.6, Speed = 1.6, Sight = 5 } }
                },
                MasterySlot = 1,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Ana Kol", Description = "Tek büyük kol çıkar ve en yakın düşmanı ağır ağır izler.", Shape = AbilityShape.Ground, Type = DamageType.Spell, ManaCost = 0, HealthCost = 12, Cooldown = 12, Damage = 6, Stagger = 0.6, CanBeBlocked = false, Range = 8, Radius = 1.8, Delay = 0.6, CalmTime = 4, Summon = new SummonSettings { Kind = SummonKind.Walker, Time = 6, Damage = 8, Interval = 1.5, Reach = 2.8, Speed = 2.6, Sight = 12 } },
                    new AbilitySettings { Name = "Sürü", Description = "Kol yerine dört küçük yaratık çıkar; peşine düşer, hızlı hızlı ısırırlar.", Shape = AbilityShape.Ground, Type = DamageType.Spell, ManaCost = 0, HealthCost = 12, Cooldown = 12, Damage = 6, Stagger = 0.6, CanBeBlocked = false, Range = 8, Radius = 1.4, Delay = 0.6, CalmTime = 4, Summon = new SummonSettings { Kind = SummonKind.Swarm, Time = 6, Damage = 2, Interval = 1, Reach = 1.3, Speed = 4.2, Sight = 12, Count = 4, Health = 12 } }
                }
            },
            new HeroKit // Araf
            {
                Class = 9, PassiveName = "İki Kan", PassivePerLevel = new SkillAmount[0],
                PassiveDescription = "Pençe teraziyi şeytana, ışık meleğe kaydırır. Düz vuruşların ağır basan yanı doldurur. Şeytana yaklaştıkça saldırın, meleğe yaklaştıkça yeteneklerin güçlenir, en çok +%10.",
                Trait = new TraitSettings { Kind = TraitKind.Scales, BalancePower = 0.1, BalanceRest = 5, BalanceWait = 3, BalanceStrike = 5, Devil = new AbilityEffect { Duration = 24, AttackRate = 1.25, Damage = 1.25 }, Angel = new AbilityEffect { Duration = 24, DamageTaken = 0.9, SpellBonus = 0.3 }, ClawEvery = 3, ClawBonus = 0.5, BloodShare = 0.2, ShieldShare = 0.3, ShieldMax = 25, ShieldTime = 4, Burst = 8 },
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Kızıl Pençe", Description = "Geniş bir pençe. Teraziyi şeytana kaydırır.", Shape = AbilityShape.Cone, ManaCost = 15, Cooldown = 5, Damage = 16, Stagger = 0.3, Range = 2.6, Arc = 110, Balance = -20 },
                    new AbilitySettings { Name = "Işık Halkası", Description = "Yakındakilere hafif hasar verip iter, kalkan kazanır. Teraziyi meleğe kaydırır.", Shape = AbilityShape.Circle, Type = DamageType.Spell, Windup = 0.3, ManaCost = 20, Cooldown = 8, Damage = 8, Stagger = 0.2, Push = 1.2, Radius = 2.6, Shield = 20, ShieldTime = 3, Balance = 20 },
                    new AbilitySettings { Name = "Kanat Hamlesi", Description = "Kanatla öne atılır, içinden geçtiğine vurur. Teraziyi ağır basan yana kaydırır.", Shape = AbilityShape.Dash, ManaCost = 15, Cooldown = 10, Windup = 0.15, Strike = 0.2, Recovery = 0.2, Damage = 10, Radius = 1.2, Dash = 4, BalanceOnward = 10 },
                    new AbilitySettings { Name = "Hüküm", Description = "Terazi bir uçtaysa 24 saniye o uca dönüşürsün: şeytan ya da melek. Değilse 6 saniye saldırı hızın ve gücün artar. Üstündeki kötü etkilerden kurtulursun; içinde durduğun alanınki geri gelir.", Shape = AbilityShape.Self, Windup = 0.8, ManaCost = 40, Cooldown = 50, StartsFight = false, Frees = true, FormTime = 24, SelfEffect = new AbilityEffect { Duration = 6, AttackRate = 1.1, Damage = 1.1 } }
                },
                MasterySlot = 3,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Düşmüş", Description = "Terazi iki kat hızlı dolar; daha sık dönüşürsün. Üstündeki kötü etkilerden kurtulursun; içinde durduğun alanınki geri gelir.", Shape = AbilityShape.Self, Windup = 0.8, ManaCost = 40, Cooldown = 50, StartsFight = false, Frees = true, FormTime = 24, BalanceRate = 2, SelfEffect = new AbilityEffect { Duration = 6, AttackRate = 1.1, Damage = 1.1 } },
                    new AbilitySettings { Name = "Başkaldırı", Description = "İki yanı da reddeder: terazi kırılır, hep insan kalırsın ve sürekli güçlüsün. Basınca 10 saniye daha da güçlenirsin. Üstündeki kötü etkilerden kurtulursun; içinde durduğun alanınki geri gelir.", Shape = AbilityShape.Self, Windup = 0.3, ManaCost = 40, Cooldown = 40, StartsFight = false, Frees = true, BreaksBalance = true, SelfEffect = new AbilityEffect { Duration = 10, MoveSpeed = 1.1, AttackRate = 1.25, Damage = 1.3, DamageTaken = 0.85 }, Lasting = new AbilityEffect { Duration = 1, AttackRate = 1.1, Damage = 1.12, DamageTaken = 0.95 } }
                },
                Forms = new[]
                {
                    new HeroForm
                    {
                        Name = "Şeytan",
                        Abilities = new[]
                        {
                            new AbilitySettings { Name = "Parçala", Description = "Üç pençe. Değdiğinde kan izi bırakır: o hedefe verdiğin her hasarın %20'si can olarak döner.", Shape = AbilityShape.Cone, ManaCost = 15, Cooldown = 5, Strike = 0.45, Damage = 7, Hits = 3, BlockedCost = 12, Range = 2.8, Arc = 110, Mark = AbilityMark.Blood, TargetEffect = new AbilityEffect { Duration = 4 } },
                            new AbilitySettings { Name = "Zincir", Description = "Dümdüz giden zincir; değdiğini önüne çeker.", Shape = AbilityShape.Projectile, ManaCost = 15, Cooldown = 9, Damage = 10, Stagger = 0.4, Push = -7, Range = 8, Speed = 22 },
                            new AbilitySettings { Name = "Çakılma", Description = "Sıçrayıp yere çakılır, çevresindekileri yavaşlatır.", Shape = AbilityShape.Dash, ManaCost = 15, Cooldown = 9, Strike = 0.35, Damage = 16, Stagger = 0.3, Radius = 2.2, Dash = 5, Unstoppable = true, TargetEffect = new AbilityEffect { Duration = 1.5, MoveSpeed = 0.7 } }
                        }
                    },
                    new HeroForm
                    {
                        Name = "Melek",
                        Abilities = new[]
                        {
                            new AbilitySettings { Name = "Işık Mızrağı", Description = "Delip geçen mızrak; değdiğine mühür bırakır, menzilinin sonunda patlar.", Shape = AbilityShape.Projectile, Type = DamageType.Spell, ManaCost = 15, Cooldown = 4, Damage = 20, Stagger = 0.15, Range = 12, Speed = 24, Pierce = true, BlastsAtEnd = true, StartsFight = false, Mark = AbilityMark.Seal, TargetEffect = new AbilityEffect { Duration = 4 } },
                            new AbilitySettings { Name = "Yargı Halkası", Description = "Çevrende patlayan ışık. Mühürlü hedefe 10 fazla vurur ve mührü bitirir.", Shape = AbilityShape.Circle, Type = DamageType.Spell, ManaCost = 15, Cooldown = 7, Damage = 18, Stagger = 0.3, Push = 1, Radius = 3, SealBonus = 10 },
                            new AbilitySettings { Name = "Göğün İnişi", Description = "Süzülüp iner. Mühürlü hedefe değerse Işık Mızrağı hemen hazır olur.", Shape = AbilityShape.Dash, Type = DamageType.Spell, ManaCost = 15, Cooldown = 9, Strike = 0.4, Damage = 14, Stagger = 0.3, Radius = 2.2, Dash = 5, SealRefreshes = true }
                        }
                    }
                }
            },
            new HeroKit // Ölüm Şövalyesi
            {
                Class = 10, PassiveName = "Sahipsiz Kemikler", PassivePerLevel = Per(SkillStat.SkillPower, 1),
                PassiveDescription = "Üstünde kıymık olan düşman ölünce en çok 4 kıymık, 5 metre içindeki en yakın düşmana saplanır.",
                Trait = new TraitSettings { Kind = TraitKind.Bones, Splinter = new AbilityEffect { Duration = 8 }, SplinterMax = 8, JumpMax = 4, JumpRange = 5 },
                Abilities = new[]
                {
                    new AbilitySettings { Name = "Kemik Kıymıkları", Description = "Yelpaze gibi beş kıymık atar. Değen kıymık saplı kalır, yenisi süreyi tazeler; bir hedefte en çok 8 kıymık birikir.",
                        Shape = AbilityShape.Projectile, Type = DamageType.Spell, ManaCost = 15, HealthCost = 6, Cooldown = 5, StartsFight = false,
                        Damage = 4, BlockedCost = 6, Range = 9, Arc = 60, Count = 5, Speed = 18, Splinters = 1 },
                    new AbilitySettings { Name = "Ruh Çekimi", Description = "İmlece en yakın düşmana bağlanıp canını çeker. Hedefteki kıymıklar hasarı ve gelen canı artırır, hedefi yavaşlatır; bağ tamamlanınca düşerler. Uzaklaşmak ya da seni sendeletmek bağı koparır.",
                        Shape = AbilityShape.Bond, Type = DamageType.Spell, Strike = 3, ManaCost = 25, Cooldown = 12, StartsFight = false, Range = 7, Interval = 0.5, MoveScale = 1,
                        TargetEffect = new AbilityEffect { Duration = 0.6, MoveSpeed = 0.97 },
                        Bond = new BondSettings { Kind = BondKind.Drain, BreakRange = 9, Damage = 2, DamagePerSplinter = 0.5, Heal = 0.3, HealPerSplinter = 0.05, CreatureHeal = 0.5, ExtraHeal = 0.5 } },
                    new AbilitySettings { Name = "Dağılış", Description = "Kemikleri ayrılır ve süzülür; süzülürken hasar almaz. İçinden geçtiği her düşmana kıymık saplar.",
                        Shape = AbilityShape.Dash, Type = DamageType.Spell, Windup = 0.25, Strike = 0.5, Recovery = 0.25, ManaCost = 20, Cooldown = 14, StartsFight = false,
                        CanBeBlocked = false, Radius = 1.3, Dash = 4.5, Safe = true, Splinters = 2 },
                    new AbilitySettings { Name = "Kemik Kafes", Description = "Yerden çıkan kaburgalar çevresini kapatır. İçeridekine sürekli hasar verip kıymık saplar; kenarı geçen hasar alır ve yavaşlar. İçindeyken hızlanırsın, ikinci yeteneğin 3 hedefe işler.",
                        Shape = AbilityShape.Circle, Type = DamageType.Spell, Windup = 0.8, Recovery = 0.5, ManaCost = 50, HealthCost = 15, Cooldown = 60, StartsFight = false,
                        CanBeBlocked = false, Radius = 6, SelfEffect = new AbilityEffect { Duration = 0.5, MoveSpeed = 1.1 }, TargetEffect = new AbilityEffect { Duration = 1, MoveSpeed = 0.7 },
                        Cage = new CageSettings { Time = 6, Interval = 1, Damage = 4, Splinters = 1, EdgeDamage = 8, EdgeSplinters = 2, EdgeWait = 0.5, CloseDamage = 3, Links = 3 } }
                },
                MasterySlot = 1,
                Masteries = new[]
                {
                    new AbilitySettings { Name = "Doymak Bilmez", Description = "Bağ, hedefteki kıymıklar bitene kadar sürer; saniyede bir kıymık yer. Yeniden basınca bırakır.",
                        Shape = AbilityShape.Bond, Type = DamageType.Spell, Strike = 1, ManaCost = 0, Cooldown = 12, StartsFight = false, Range = 7, Interval = 0.5, Channel = true, ManaPerSecond = 9, MoveScale = 1,
                        TargetEffect = new AbilityEffect { Duration = 0.6, MoveSpeed = 0.97 },
                        Bond = new BondSettings { Kind = BondKind.Feast, BreakRange = 9, Damage = 2, DamagePerSplinter = 0.5, Heal = 0.3, HealPerSplinter = 0.05, CreatureHeal = 0.5, ExtraHeal = 0.5, EatTime = 1 } },
                    new AbilitySettings { Name = "Ruhu Sök", Description = "Bağ kurmaz: hedefteki bütün kıymıkları tek darbede söker.",
                        Shape = AbilityShape.Bond, Type = DamageType.Spell, ManaCost = 25, Cooldown = 12, StartsFight = false, Range = 7,
                        Bond = new BondSettings { Kind = BondKind.Rip, BreakRange = 9, Damage = 8, DamagePerSplinter = 4, Heal = 0.4, CreatureHeal = 0.5, ExtraHeal = 0.5 } }
                }
            }
        };

        public HeroKit KitOf(int classIndex)
        {
            foreach (HeroKit kit in Kits) if (kit.Class == classIndex) return kit;
            throw new ArgumentOutOfRangeException(nameof(classIndex), "Bu karakterin yetenekleri yok: " + classIndex);
        }

        private static SkillAmount[] Per(SkillStat stat, double value) => new[] { new SkillAmount(stat, value) };
        private static SkillAmount[] Per(SkillStat stat, double value, SkillStat second, double secondValue) =>
            new[] { new SkillAmount(stat, value), new SkillAmount(second, secondValue) };
    }
}
