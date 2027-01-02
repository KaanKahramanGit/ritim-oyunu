using System;
using static RitimOyunu.Game.Skill.Sim.SkillStat;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Bir özelliğin küçük ve orta node'daki miktarı ile toplamda çıkabileceği sınırlar.</summary>
    [Serializable]
    public sealed class StatRule
    {
        public SkillStat Stat;
        public double Small;
        public double Notable;
        public double Min;
        public double Max;

        public StatRule() { }

        public StatRule(SkillStat stat, double small, double notable, double min, double max)
        {
            Stat = stat;
            Small = small;
            Notable = notable;
            Min = min;
            Max = max;
        }
    }

    /// <summary>Küçük bir node kümesi: ana özelliği, yan özelliği ve ortasındaki orta node'un adı.</summary>
    [Serializable]
    public sealed class SkillTheme
    {
        public string Name;
        public SkillStat Main;
        public SkillStat Side;

        public SkillTheme() { }

        public SkillTheme(string name, SkillStat main, SkillStat side)
        {
            Name = name;
            Main = main;
            Side = side;
        }
    }

    /// <summary>Çok veren ama bedeli olan büyük node.</summary>
    [Serializable]
    public sealed class BigSkill
    {
        public string Name;
        public SkillAmount[] Effects;

        public BigSkill() { }

        /// <summary>Özellik ve miktar sırayla yazılır.</summary>
        public BigSkill(string name, params object[] pairs)
        {
            Name = name;
            Effects = new SkillAmount[pairs.Length / 2];
            for (int i = 0; i < Effects.Length; i++)
                Effects[i] = new SkillAmount((SkillStat)pairs[i * 2], Convert.ToDouble(pairs[i * 2 + 1]));
        }
    }

    /// <summary>Ağaçta dilimi olmayan karakterin başlangıcı.</summary>
    [Serializable]
    public sealed class GuestClass
    {
        public int Class;
        /// <summary>Dilimini paylaştığı karakter.</summary>
        public int Host;
        public AttackStyle Style;
        public int Strength;
        public int Dexterity;
        public int Intelligence;
    }

    /// <summary>Bir karakterin ağaçtaki dilimi. Sol ve sağ, ağacın ortasından dışarı bakana göredir.</summary>
    [Serializable]
    public sealed class ClassSkills
    {
        /// <summary>Karakterin haritadaki sıra numarası.</summary>
        public int Class;
        public AttackStyle Style;
        public int Strength;
        public int Dexterity;
        public int Intelligence;
        /// <summary>Dilimin yollarındaki nitelikler.</summary>
        public SkillStat MainAttribute;
        public SkillStat SecondAttribute;
        public SkillTheme FirstNotable;
        public SkillTheme SecondNotable;
        public SkillTheme InnerLeft;
        public SkillTheme InnerRight;
        public SkillTheme MiddleLeft;
        public SkillTheme MiddleRight;
        public SkillTheme OuterLeft;
        public SkillTheme OuterRight;
        public BigSkill LeftKeystone;
        public BigSkill RightKeystone;
        /// <summary>Bu dilim ile sağındaki dilimin ortak büyük node'u.</summary>
        public BigSkill SharedKeystone;
        /// <summary>Dış kuşak: dilimin tepesindeki orta node, iki yanındaki karma kümeler ve karakterin tacı.</summary>
        public SkillTheme Crown;
        public SkillTheme FarLeft;
        public SkillTheme FarRight;
        public BigSkill CrownKeystone;
    }

    /// <summary>Pasif ağacın bütün sayıları ve adları. Hepsi başlangıç değeridir. Yüzdeler 100 üzerindendir.</summary>
    [Serializable]
    public sealed class SkillSettings
    {
        /// <summary>Oyuna başlarken her karakterin puanı.</summary>
        public int StartPoints = 0;
        /// <summary>GEÇİCİ: deneme düğmesinin verdiği puan. Puanın nasıl kazanılacağı kararlaştırılmadı.</summary>
        public int TrialPoints = 10;

        // Niteliklerin kendiliğinden verdiği
        public double HealthPerStrength = 0.2;
        public double ManaPerIntelligence = 1;
        /// <summary>Yüzde. Büyü hızına işlemez.</summary>
        public double AttackSpeedPerDexterity = 0.1;

        /// <summary>Başka türün hasar ya da hız güçlendirmesinin karaktere işleyen payı, yüzde.</summary>
        public double OtherStyleShare = 50;
        /// <summary>Paylarla birlikte bir hasar türünün çıkabileceği en çok artış, yüzde.</summary>
        public double MaxDamageBonus = 120;

        public string GateNotable = "Dengeli Yol";
        /// <summary>Geçit node'unda iki komşu niteliğin her birinden.</summary>
        public double GateAttribute = 2;

        public StatRule[] Stats =
        {
            new StatRule(Strength, 3, 5, 0, 999),
            new StatRule(Dexterity, 3, 5, 0, 999),
            new StatRule(Intelligence, 3, 5, 0, 999),
            new StatRule(MaxHealth, 3, 8, -60, 150),
            new StatRule(MaxStamina, 3, 8, -50, 80),
            new StatRule(MaxMana, 5, 15, -50, 300),
            new StatRule(StaminaRegen, 3, 8, -50, 60),
            new StatRule(AttackSpeed, 2, 5, -40, 40),
            new StatRule(CastSpeed, 2, 5, -40, 40),
            new StatRule(MoveSpeed, 1, 3, -30, 25),
            new StatRule(MeleeDamage, 2, 6, -50, 80),
            new StatRule(ProjectileDamage, 2, 6, -50, 80),
            new StatRule(SpellDamage, 2, 6, -50, 80),
            new StatRule(PoisonDamage, 3, 8, -50, 100),
            new StatRule(FinisherDamage, 4, 10, -50, 100),
            new StatRule(StaminaDamage, 3, 8, -50, 60),
            new StatRule(AreaSize, 2, 6, -40, 50),
            new StatRule(Armour, 1, 3, -50, 40),
            new StatRule(PoisonResist, 3, 8, -60, 60),
            new StatRule(FireResist, 3, 8, -60, 60),
            new StatRule(ColdResist, 3, 8, -60, 60),
            new StatRule(LightningResist, 3, 8, -60, 60),
            new StatRule(BlockCost, 3, 8, -50, 50),
            new StatRule(DodgeDistance, 2, 6, -30, 40),
            new StatRule(HealPower, 3, 8, -50, 100),
            new StatRule(AllyBuff, 2, 6, -50, 80),
            new StatRule(ExtractionSpeed, 3, 8, -50, 60),
            new StatRule(CraftSpeed, 3, 10, -50, 100),
            new StatRule(GatherSpeed, 4, 10, -50, 100),
            new StatRule(SkillPower, 2, 6, -50, 60),
            new StatRule(SkillRecharge, 2, 5, -40, 40),
            new StatRule(UltimatePower, 4, 10, -50, 80)
        };

        /// <summary>Ağacın çevresindeki sıra: 0 tepede, saat yönünde. Komşular birbirine benzer, sonuncu ilkine bağlanır.</summary>
        public ClassSkills[] Classes =
        {
            new ClassSkills // Koruyucu
            {
                Class = 1, Style = AttackStyle.Melee, Strength = 20, Dexterity = 5, Intelligence = 5,
                MainAttribute = SkillStat.Strength, SecondAttribute = SkillStat.Dexterity,
                FirstNotable = new SkillTheme("Sağlam Duruş", Armour, MaxHealth),
                SecondNotable = new SkillTheme("Kale Duvarı", BlockCost, UltimatePower),
                InnerLeft = new SkillTheme("Kalın Deri", MaxHealth, Armour),
                InnerRight = new SkillTheme("Kalkan Ustalığı", BlockCost, StaminaRegen),
                MiddleLeft = new SkillTheme("Demirci Teri", Armour, CraftSpeed),
                MiddleRight = new SkillTheme("Savunma Sanatı", SkillPower, SkillRecharge),
                OuterLeft = new SkillTheme("Element Siperi", FireResist, ColdResist),
                OuterRight = new SkillTheme("Gürz Darbesi", StaminaDamage, MeleeDamage),
                LeftKeystone = new BigSkill("Yaşayan Kale", Armour, 20, BlockCost, 25, MoveSpeed, -15, AttackSpeed, -15),
                RightKeystone = new BigSkill("Dev Kanı", MaxHealth, 60, StaminaRegen, -25, DodgeDistance, -20),
                SharedKeystone = new BigSkill("Demir İrade", StaminaDamage, 30, MaxStamina, 30, UltimatePower, 25, MoveSpeed, -12),
                Crown = new SkillTheme("Sancaktar", AllyBuff, MaxHealth),
                FarLeft = new SkillTheme("Dikenli Zırh", MeleeDamage, Armour),
                FarRight = new SkillTheme("Fırtına Siperi", LightningResist, PoisonResist),
                CrownKeystone = new BigSkill("Altın Burç", BlockCost, 25, SkillPower, 20, MaxHealth, 20, AttackSpeed, -15)
            },
            new ClassSkills // Savaşçı
            {
                Class = 0, Style = AttackStyle.Melee, Strength = 15, Dexterity = 10, Intelligence = 5,
                MainAttribute = SkillStat.Strength, SecondAttribute = SkillStat.Dexterity,
                FirstNotable = new SkillTheme("Kılıç Eğitimi", MeleeDamage, AttackSpeed),
                SecondNotable = new SkillTheme("Savaş Nefesi", StaminaRegen, UltimatePower),
                InnerLeft = new SkillTheme("Savaşçı Bedeni", MaxHealth, Armour),
                InnerRight = new SkillTheme("Hızlı Kılıç", AttackSpeed, MeleeDamage),
                MiddleLeft = new SkillTheme("Silah Ustası", SkillPower, SkillRecharge),
                MiddleRight = new SkillTheme("Fırsatçı", FinisherDamage, AttackSpeed),
                OuterLeft = new SkillTheme("Kırıcı", StaminaDamage, MeleeDamage),
                OuterRight = new SkillTheme("Uzun Sefer", MoveSpeed, MaxStamina),
                LeftKeystone = new BigSkill("Yıkılmaz", MaxHealth, 40, Armour, 12, MoveSpeed, -15),
                RightKeystone = new BigSkill("Kan Öfkesi", MeleeDamage, 30, AttackSpeed, 15, SkillPower, 15, Armour, -25),
                SharedKeystone = new BigSkill("Bıçak Fırtınası", AttackSpeed, 30, MeleeDamage, 10, MaxStamina, -30),
                Crown = new SkillTheme("Cenk Ustası", MeleeDamage, SkillPower),
                FarLeft = new SkillTheme("Kanlı Zafer", FinisherDamage, MaxHealth),
                FarRight = new SkillTheme("Zehirli Kılıç", PoisonDamage, MeleeDamage),
                CrownKeystone = new BigSkill("Savaş Lordu", SkillPower, 25, UltimatePower, 30, MeleeDamage, 15, StaminaRegen, -20)
            },
            new ClassSkills // Suikastçı
            {
                Class = 2, Style = AttackStyle.Melee, Strength = 5, Dexterity = 20, Intelligence = 5,
                MainAttribute = SkillStat.Dexterity, SecondAttribute = SkillStat.Strength,
                FirstNotable = new SkillTheme("Çift Hançer", AttackSpeed, MeleeDamage),
                SecondNotable = new SkillTheme("Can Alıcı", FinisherDamage, UltimatePower),
                InnerLeft = new SkillTheme("Keskin Uç", MeleeDamage, FinisherDamage),
                InnerRight = new SkillTheme("Hafif Adım", MoveSpeed, DodgeDistance),
                MiddleLeft = new SkillTheme("Gölge Sanatı", SkillRecharge, SkillPower),
                MiddleRight = new SkillTheme("Takla Ustası", DodgeDistance, StaminaRegen),
                OuterLeft = new SkillTheme("Sızma", ExtractionSpeed, MoveSpeed),
                OuterRight = new SkillTheme("Panzehir", PoisonResist, MaxHealth),
                LeftKeystone = new BigSkill("Cam Hançer", MeleeDamage, 40, FinisherDamage, 40, BlockCost, -35),
                RightKeystone = new BigSkill("Gölge Adım", MoveSpeed, 15, DodgeDistance, 25, SkillRecharge, 20, Armour, -25),
                SharedKeystone = new BigSkill("Hayalet Avcı", ExtractionSpeed, 35, MoveSpeed, 10, MaxStamina, -25),
                Crown = new SkillTheme("Engerek", PoisonDamage, SkillPower),
                FarLeft = new SkillTheme("Zehirli Hançer", PoisonDamage, AttackSpeed),
                FarRight = new SkillTheme("Kör Nokta", FinisherDamage, DodgeDistance),
                CrownKeystone = new BigSkill("Yılan Dişi", PoisonDamage, 45, AttackSpeed, 12, SkillPower, 10, StaminaRegen, -25)
            },
            new ClassSkills // Avcı
            {
                Class = 3, Style = AttackStyle.Projectile, Strength = 7, Dexterity = 18, Intelligence = 5,
                MainAttribute = SkillStat.Dexterity, SecondAttribute = SkillStat.Intelligence,
                FirstNotable = new SkillTheme("Nişancı", ProjectileDamage, AttackSpeed),
                SecondNotable = new SkillTheme("Çevik Eller", AttackSpeed, UltimatePower),
                InnerLeft = new SkillTheme("Orman Koşusu", MoveSpeed, MaxStamina),
                InnerRight = new SkillTheme("Sivri Ok", ProjectileDamage, StaminaDamage),
                MiddleLeft = new SkillTheme("Keskin Sezgi", SkillRecharge, SkillPower),
                MiddleRight = new SkillTheme("Otacı", GatherSpeed, PoisonResist),
                OuterLeft = new SkillTheme("İz Sürücü", ExtractionSpeed, GatherSpeed),
                OuterRight = new SkillTheme("Delici Uç", StaminaDamage, ProjectileDamage),
                LeftKeystone = new BigSkill("Rüzgârın Oğlu", MoveSpeed, 15, AttackSpeed, 15, ProjectileDamage, -20),
                RightKeystone = new BigSkill("Kartal Gözü", ProjectileDamage, 40, SkillPower, 15, AttackSpeed, -20),
                SharedKeystone = new BigSkill("Zehirli Uç", PoisonDamage, 35, ProjectileDamage, 25, StaminaRegen, -25),
                Crown = new SkillTheme("Avın İzi", ProjectileDamage, MoveSpeed),
                FarLeft = new SkillTheme("Engerek Oku", PoisonDamage, ProjectileDamage),
                FarRight = new SkillTheme("Buzlu Uç", SpellDamage, ColdResist),
                CrownKeystone = new BigSkill("Orman Ruhu", ProjectileDamage, 25, PoisonDamage, 25, GatherSpeed, 30, Armour, -15)
            },
            new ClassSkills // Simyacı
            {
                Class = 6, Style = AttackStyle.Poison, Strength = 5, Dexterity = 12, Intelligence = 13,
                MainAttribute = SkillStat.Intelligence, SecondAttribute = SkillStat.Dexterity,
                FirstNotable = new SkillTheme("Güçlü Karışım", PoisonDamage, AreaSize),
                SecondNotable = new SkillTheme("Geniş Bulut", AreaSize, UltimatePower),
                InnerLeft = new SkillTheme("Bağışıklık", PoisonResist, MaxHealth),
                InnerRight = new SkillTheme("Seri Şişe", CastSpeed, PoisonDamage),
                MiddleLeft = new SkillTheme("Bitki Bilgisi", GatherSpeed, PoisonResist),
                MiddleRight = new SkillTheme("Damıtma", SkillPower, MaxMana),
                OuterLeft = new SkillTheme("Tezgâh Bilgisi", CraftSpeed, GatherSpeed),
                OuterRight = new SkillTheme("Şifalı İksir", HealPower, AllyBuff),
                LeftKeystone = new BigSkill("Filozof Taşı", CraftSpeed, 40, PoisonResist, 40, MoveSpeed, -12),
                RightKeystone = new BigSkill("Veba Ustası", PoisonDamage, 60, AreaSize, 15, UltimatePower, 25, DodgeDistance, -25),
                SharedKeystone = new BigSkill("Yasak Bilgi", SpellDamage, 30, PoisonDamage, 30, SkillRecharge, -20),
                Crown = new SkillTheme("Kimyager", SkillPower, AreaSize),
                FarLeft = new SkillTheme("Yanıcı Karışım", SpellDamage, FireResist),
                FarRight = new SkillTheme("Keskin Asit", PoisonDamage, StaminaDamage),
                CrownKeystone = new BigSkill("Bitmeyen Kazan", SkillRecharge, 25, HealPower, 30, AreaSize, 15, MoveSpeed, -12)
            },
            new ClassSkills // Büyücü
            {
                Class = 4, Style = AttackStyle.Spell, Strength = 5, Dexterity = 5, Intelligence = 20,
                MainAttribute = SkillStat.Intelligence, SecondAttribute = SkillStat.Dexterity,
                FirstNotable = new SkillTheme("Odaklanma", SpellDamage, CastSpeed),
                SecondNotable = new SkillTheme("Büyü Seli", CastSpeed, UltimatePower),
                InnerLeft = new SkillTheme("Mana Kuyusu", MaxMana, SpellDamage),
                InnerRight = new SkillTheme("Yıkım", SpellDamage, AreaSize),
                MiddleLeft = new SkillTheme("Büyü Bilgisi", SkillPower, SkillRecharge),
                MiddleRight = new SkillTheme("Element Kalkanı", LightningResist, FireResist),
                OuterLeft = new SkillTheme("Buz Derisi", ColdResist, Armour),
                OuterRight = new SkillTheme("Patlama", AreaSize, SpellDamage),
                LeftKeystone = new BigSkill("Sınırsız Güç", SpellDamage, 45, MaxMana, 50, CastSpeed, -20),
                RightKeystone = new BigSkill("Zaman Bükümü", CastSpeed, 30, SkillRecharge, 25, SpellDamage, -20),
                SharedKeystone = new BigSkill("Kadim Ses", AreaSize, 25, CastSpeed, 15, Armour, -20),
                Crown = new SkillTheme("Başbüyücü", SpellDamage, SkillRecharge),
                FarLeft = new SkillTheme("Zehirli Sis", PoisonDamage, SpellDamage),
                FarRight = new SkillTheme("Kan Büyüsü", SpellDamage, MaxHealth),
                CrownKeystone = new BigSkill("Üç Element", SpellDamage, 30, FireResist, 25, ColdResist, 25, LightningResist, 25, MaxStamina, -30)
            },
            new ClassSkills // Savaş davulcusu
            {
                Class = 5, Style = AttackStyle.Spell, Strength = 10, Dexterity = 5, Intelligence = 15,
                MainAttribute = SkillStat.Intelligence, SecondAttribute = SkillStat.Strength,
                FirstNotable = new SkillTheme("Cesaret Çağrısı", AllyBuff, SpellDamage),
                SecondNotable = new SkillTheme("Şifa Dalgası", HealPower, UltimatePower),
                InnerLeft = new SkillTheme("Gür Ses", AreaSize, SpellDamage),
                InnerRight = new SkillTheme("Dayanıklı Ciğer", MaxStamina, StaminaRegen),
                MiddleLeft = new SkillTheme("Davul Ustası", SkillRecharge, SkillPower),
                MiddleRight = new SkillTheme("Yol Arkadaşı", ExtractionSpeed, AllyBuff),
                OuterLeft = new SkillTheme("Koruyan Ezgi", HealPower, LightningResist),
                OuterRight = new SkillTheme("Öncü", MoveSpeed, AllyBuff),
                LeftKeystone = new BigSkill("Savaşın Kalbi", AllyBuff, 40, AreaSize, 20, SkillRecharge, 15, SpellDamage, -30),
                RightKeystone = new BigSkill("Hayat Çemberi", HealPower, 50, StaminaRegen, 30, CastSpeed, -20),
                SharedKeystone = new BigSkill("Ortak Emek", AllyBuff, 30, CraftSpeed, 30, ExtractionSpeed, 25, MeleeDamage, -20, SpellDamage, -20),
                Crown = new SkillTheme("Savaş Sesi", SpellDamage, AllyBuff),
                FarLeft = new SkillTheme("Gök Gürültüsü", LightningResist, AreaSize),
                FarRight = new SkillTheme("Kabile Dövüşü", MeleeDamage, StaminaRegen),
                CrownKeystone = new BigSkill("Aslan Gürlemesi", AreaSize, 25, SpellDamage, 20, StaminaDamage, 20, MoveSpeed, -12)
            },
            new ClassSkills // Usta
            {
                Class = 7, Style = AttackStyle.Melee, Strength = 14, Dexterity = 5, Intelligence = 11,
                MainAttribute = SkillStat.Strength, SecondAttribute = SkillStat.Intelligence,
                FirstNotable = new SkillTheme("Çekiç Eli", MeleeDamage, StaminaDamage),
                SecondNotable = new SkillTheme("Usta İşi", CraftSpeed, UltimatePower),
                InnerLeft = new SkillTheme("Tezgâh Düzeni", CraftSpeed, MaxStamina),
                InnerRight = new SkillTheme("Deri Önlük", Armour, FireResist),
                MiddleLeft = new SkillTheme("Toplayıcı", GatherSpeed, MoveSpeed),
                MiddleRight = new SkillTheme("Alet Ustası", SkillPower, SkillRecharge),
                OuterLeft = new SkillTheme("Hazır Çanta", ExtractionSpeed, GatherSpeed),
                OuterRight = new SkillTheme("Ocak Ateşi", FireResist, MaxHealth),
                LeftKeystone = new BigSkill("Seri Üretim", CraftSpeed, 60, GatherSpeed, 30, MeleeDamage, -20),
                RightKeystone = new BigSkill("Yürüyen Örs", Armour, 15, MaxHealth, 35, SkillPower, 20, MoveSpeed, -15),
                SharedKeystone = new BigSkill("Taş Ocağı", MaxHealth, 45, GatherSpeed, 40, AttackSpeed, -20),
                Crown = new SkillTheme("Baş Demirci", CraftSpeed, SkillPower),
                FarLeft = new SkillTheme("Kızgın Demir", MeleeDamage, FireResist),
                FarRight = new SkillTheme("Barut Ustası", AreaSize, SkillRecharge),
                CrownKeystone = new BigSkill("Demir Dev", MeleeDamage, 30, FireResist, 30, MaxHealth, 25, DodgeDistance, -25)
            }
        };

        public StatRule Rule(SkillStat stat)
        {
            foreach (StatRule rule in Stats) if (rule.Stat == stat) return rule;
            throw new ArgumentException("Ayar dosyasında bu özelliğin satırı yok: " + stat);
        }

        /// <summary>
        /// Ağaçta kendi dilimi olmayan karakterler: başka bir karakterin diliminden başlarlar ama tarzları ve nitelikleri kendilerinindir.
        /// Kendi dilimleri tasarlanınca Classes'a taşınırlar.
        /// </summary>
        public GuestClass[] Guests =
        {
            new GuestClass { Class = 8, Host = 4, Style = AttackStyle.Spell, Strength = 7, Dexterity = 5, Intelligence = 18 }, // Derin Kâhin, Büyücü'nün dalında
            new GuestClass { Class = 9, Host = 0, Style = AttackStyle.Melee, Strength = 12, Dexterity = 8, Intelligence = 10 }, // Araf, Savaşçı'nın dalında
            new GuestClass { Class = 10, Host = 0, Style = AttackStyle.Melee, Strength = 12, Dexterity = 5, Intelligence = 13 } // Ölüm Şövalyesi, Savaşçı'nın dalında
        };

        /// <summary>Karakterin başlangıç tarzı ve nitelikleri; yoksa false.</summary>
        public bool TryStartOf(int classIndex, out GuestClass start)
        {
            foreach (ClassSkills c in Classes)
                if (c.Class == classIndex)
                {
                    start = new GuestClass { Class = c.Class, Host = c.Class, Style = c.Style, Strength = c.Strength, Dexterity = c.Dexterity, Intelligence = c.Intelligence };
                    return true;
                }
            return (start = Array.Find(Guests, g => g.Class == classIndex)) != null;
        }

        /// <summary>Karakterin ağacın çevresindeki yeri.</summary>
        public int SectorOf(int classIndex)
        {
            if (Array.Find(Guests, g => g.Class == classIndex) is GuestClass guest) classIndex = guest.Host;
            for (int i = 0; i < Classes.Length; i++) if (Classes[i].Class == classIndex) return i;
            throw new ArgumentOutOfRangeException(nameof(classIndex), "Ağaçta bu karakterin dilimi yok: " + classIndex);
        }
    }
}
