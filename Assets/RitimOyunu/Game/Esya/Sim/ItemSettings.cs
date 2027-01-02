using System;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Esya.Sim
{
    public enum GearKind { None, Weapon, Helmet, Body, Boots, Gloves, Ring, Necklace, Belt, Health, Mana }
    public enum GearSlot { First, Second, Helmet, Body, Boots, Gloves, RingA, RingB, Necklace, Belt, Health, Mana, Count }

    public enum ToolKind { None, Rod, Lantern }

    /// <summary>Bir temel eşya (base item): silah, alet ya da ikisi birden.</summary>
    [Serializable]
    public sealed partial class ItemSettings
    {
        /// <summary>Kayıtlarda ve komutlarda geçen ad; değişmez.</summary>
        public string Id;
        public string Name;
        public string Description;
        public ToolKind Tool;
        public GearKind Wearable;
        public int Width, Height;
        public GearKind Kind => IsWeapon ? GearKind.Weapon : Wearable;
        public bool IsFlask => Kind == GearKind.Health || Kind == GearKind.Mana;

        // Veri dosyasında boyut verilmemiş silahlar aynı türün kalıbına uyar.
        public (int W, int H) Size
        {
            get
            {
                if (Width > 0 && Height > 0) return (Width, Height);
                if (!IsWeapon) return Tool == ToolKind.Rod ? (1, 3) : (1, 2);
                return Weapon.Type switch
                {
                    WeaponType.MixedKnife or WeaponType.Dagger or WeaponType.Flask => (1, 2),
                    WeaponType.Glove or WeaponType.Book or WeaponType.Whip or WeaponType.Instrument => (2, 2),
                    WeaponType.Sword or WeaponType.Rapier or WeaponType.Blowpipe or WeaponType.Javelin => (1, 3),
                    WeaponType.Spear or WeaponType.Staff => (1, 4),
                    WeaponType.Greatsword or WeaponType.Scythe or WeaponType.Halberd or WeaponType.Gun => (2, 4),
                    _ => (2, 3)
                };
            }
        }
        /// <summary>Ele alınır mı? Alınmayan alet çantadayken iş görür.</summary>
        public bool IsWeapon;
        /// <summary>Yalnız IsWeapon ise geçerli.</summary>
        public WeaponSettings Weapon = new WeaponSettings();

        /// <summary>Bir temel silahın kuralını bozan sürümü.</summary>
        public bool IsUnique;

        // Aletin base'de yapma bedeli; ikisi de 0 ise yapılamaz. Silahlar tezgâhta rastgele çıkar (Bench).
        public int Wood;
        public int Stone;
        public bool CanBeCrafted => !IsWeapon && (Wood > 0 || Stone > 0);
    }

    /// <summary>Eşyaların bütün sayıları. Süreler saniye, uzunluklar metre.</summary>
    [Serializable]
    public sealed partial class ItemsSettings
    {
        /// <summary>Çantadaki eşya gözü. Kaynaklar burada yer tutmaz.</summary>
        public int BagSize = 60, BagColumns = 12;
        public ModifierSettings Modifiers = new ModifierSettings();

        public BenchSettings Bench = new BenchSettings();

        public ItemSettings[] Items = Join(new[]
        {
            new ItemSettings
            {
                Id = "kinli-kilic", Name = "Kınlı Kılıç", IsWeapon = true,
                Description = "2 sn vurmayınca kın dolar; ilk darbe uzaktan ve sert çıkar. Kın doluyken son anda savuşturursan karşılık verir. Düz blok kını boşa harcar.",
                Weapon = new WeaponSettings { Type = WeaponType.Sword, DeflectDiscount = 10, Damage = 9, HeavyDamage = 18, SheathTime = 2, DrawDamage = 22, DrawRange = 3.5, DrawArc = 60 }
            },
            new ItemSettings
            {
                Id = "donen-balta", Name = "Dönen Balta", IsWeapon = true,
                Description = "Ağır saldırıda bumerang gibi uçar, giderken de dönerken de vurur. Dönene kadar yumrukla dövüşürsün.",
                Weapon = new WeaponSettings { Type = WeaponType.Thrown, Damage = 11, HeavyDamage = 18, ThrowDistance = 8, ThrowSpeed = 7, ThrowDamage = 18 }
            },
            new ItemSettings
            {
                Id = "ucleme-hanceri", Name = "Üçleme Hançerleri", IsWeapon = true,
                Description = "Aynı hedefe üst üste üçüncü isabet çok sert vurur. Boşa giden ya da bloklanan vuruş sayacı siler.",
                Weapon = new WeaponSettings { Type = WeaponType.Dagger, FullDashStrike = true, Damage = 7, HeavyDamage = 14, ComboHits = 3, ComboDamage = 24 }
            },
            new ItemSettings
            {
                Id = "kor-cekici", Name = "Kor Çekici", IsWeapon = true,
                Description = "Blokladıkça ısınır, savuşturma iki kat ısıtır. Kızgınken ağır saldırı çevrene patlar. Temas kesilince soğur.",
                Weapon = new WeaponSettings { Type = WeaponType.Mace, BlockedExtra = 15, Damage = 10, Windup = 0.6, HeavyDamage = 20, HeatMax = 3, BlockedScale = 0.72, BlastDamage = 28, BlastRadius = 1.8 }
            },
            new ItemSettings
            {
                Id = "gemi-capasi", Name = "Gemi Çapası", IsWeapon = true,
                Description = "Ağır saldırı çapayı ileri saplar, zincir seni ona çeker; yolundakine çarpıp itersin. 8 sn'de bir.",
                Weapon = new WeaponSettings { Type = WeaponType.Chain, Damage = 12, Windup = 0.7, Range = 2.2, HeavyDamage = 22, LeapDistance = 6, LeapDamage = 14 }
            },
            new ItemSettings
            {
                Id = "miknatis-gurz", Name = "Mıknatıs Gürz", IsWeapon = true,
                Description = "Vurduğunu işaretler, en çok iki kişi. Ağır saldırı iki işaretliyi birbirine çarptırır, tek işaretliyi sana çeker.",
                Weapon = new WeaponSettings { Type = WeaponType.Mace, BlockedExtra = 15, Damage = 10, HeavyDamage = 20, MarkTime = 6, PulseDamage = 12 }
            },

            new ItemSettings
            {
                Id = "kalabalik", Name = "Kalabalık", IsWeapon = true, IsUnique = true,
                Description = "Üçleme Hançerleri: sayaç hedef değiştirince silinmez. Üçüncü vuruş daha zayıf.",
                Weapon = new WeaponSettings { Type = WeaponType.Dagger, FullDashStrike = true, Damage = 7, HeavyDamage = 14, ComboHits = 3, ComboDamage = 18, ComboAnyTarget = true }
            },
            new ItemSettings
            {
                Id = "kanca", Name = "Kanca", IsWeapon = true, IsUnique = true,
                Description = "Dönen Balta: giderken kimseye değmez, dönerken vurur ve ilk değdiğini sana doğru sürükler.",
                Weapon = new WeaponSettings { Type = WeaponType.Thrown, Damage = 11, HeavyDamage = 18, ThrowDistance = 8, ThrowSpeed = 7, ThrowDamage = 18, ThrowPull = 2 }
            },
            new ItemSettings
            {
                Id = "koz", Name = "Köz", IsWeapon = true, IsUnique = true,
                Description = "Kor Çekici: patlama daha zayıf ama yerde 3 sn yanan bir alan bırakır.",
                Weapon = new WeaponSettings { Type = WeaponType.Mace, BlockedExtra = 15, Damage = 10, Windup = 0.6, HeavyDamage = 20, HeatMax = 3, BlockedScale = 0.72, BlastDamage = 18, BlastRadius = 1.8, EmberTime = 3, EmberDamage = 3 }
            },
            new ItemSettings
            {
                Id = "ters-akinti", Name = "Ters Akıntı", IsWeapon = true, IsUnique = true,
                Description = "Gemi Çapası: sen gitmezsin, çapa ilk değdiğini sana çeker. Dönene kadar yumrukla dövüşürsün.",
                Weapon = new WeaponSettings { Type = WeaponType.Chain, Damage = 12, Windup = 0.7, Range = 2.2, HeavyDamage = 22, ThrowDistance = 6, ThrowSpeed = 18, ThrowDamage = 14, ThrowPull = 6, ThrowCatches = true }
            },
            new ItemSettings
            {
                Id = "kutup", Name = "Kutup", IsWeapon = true, IsUnique = true,
                Description = "Mıknatıs Gürz: ağacı, kayayı ve binayı da işaretler, rakibi onlara çarptırırsın. İşaret daha kısa sürer.",
                Weapon = new WeaponSettings { Type = WeaponType.Mace, BlockedExtra = 15, Damage = 10, HeavyDamage = 20, MarkTime = 4, PulseDamage = 12, MarksWorld = true }
            },

            new ItemSettings
            {
                Id = "olta", Name = "Olta", Tool = ToolKind.Rod, Wood = 15,
                Description = "Su kenarında balık tutar. Dövüşte işe yaramaz."
            },
            new ItemSettings
            {
                Id = "fener", Name = "Fener", Tool = ToolKind.Lantern, Wood = 5, Stone = 10,
                Description = "Gece görüşünü açar ama seni de belli eder. Çalıdakini göstermez; çalıya girince kendiliğinden söner."
            }
        }, Join(WeaponCatalog.Create(), new[]
        {
            new ItemSettings { Id = "kaya-baslik", Name = "Kaya Miğferi", Wearable = GearKind.Helmet, Width = 2, Height = 2 },
            new ItemSettings { Id = "kaya-zirh", Name = "Kaya Zırhı", Wearable = GearKind.Body, Width = 2, Height = 3 },
            new ItemSettings { Id = "kaya-cizme", Name = "Kaya Çizmeleri", Wearable = GearKind.Boots, Width = 2, Height = 2 },
            new ItemSettings { Id = "kaya-eldiven", Name = "Kaya Eldivenleri", Wearable = GearKind.Gloves, Width = 2, Height = 2 },
            new ItemSettings { Id = "yakut", Name = "Yakut Yüzük", Wearable = GearKind.Ring, Width = 1, Height = 1 },
            new ItemSettings { Id = "safir", Name = "Safir Yüzük", Wearable = GearKind.Ring, Width = 1, Height = 1 },
            new ItemSettings { Id = "ay-kolye", Name = "Ay Kolyesi", Wearable = GearKind.Necklace, Width = 1, Height = 1 },
            new ItemSettings { Id = "gunes-kemer", Name = "Güneş Kemeri", Wearable = GearKind.Belt, Width = 2, Height = 1 },
            new ItemSettings { Id = "can-iksiri", Name = "Can İksiri", Wearable = GearKind.Health, Width = 1, Height = 2 },
            new ItemSettings { Id = "mana-iksiri", Name = "Mana İksiri", Wearable = GearKind.Mana, Width = 1, Height = 2 },
        }));


        // Fener: karanlıkta görüş yarıçapına eklenen (harita birimi) ve ışığının yarıçapı
        public float LanternSight = 10;
        public float LanternLight = 26;

        // Olta
        /// <summary>Suya bu kadar yakından atılır.</summary>
        public float FishReach = 3;
        public float FishMinTime = 4;
        public float FishMaxTime = 8;
        /// <summary>Bandın üstündeki cevhere bu kadar yakından uzanılır.</summary>
        public float StealReach = 4;
        public float StealTime = 1.5f;

        private static ItemSettings[] Join(ItemSettings[] first, ItemSettings[] then)
        {
            var all = new ItemSettings[first.Length + then.Length];
            first.CopyTo(all, 0);
            then.CopyTo(all, first.Length);
            return all;
        }

        public ItemSettings Find(string id)
        {
            foreach (ItemSettings item in Items) if (item.Id == id) return item;
            return null;
        }
    }
}
