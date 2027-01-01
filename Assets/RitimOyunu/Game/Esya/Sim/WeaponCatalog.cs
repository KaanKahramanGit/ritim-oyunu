using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>
    /// Silah türleri ve ikinci silah dalgasının başlangıç değerleri (Docs/Esya.md). Oyundaki sayılar ayar dosyasındadır.
    /// Her tür bir kalıptır: aynı türdeki silahlar kalıbın kuralını paylaşır, üstüne kendi özelliğini ekler.
    /// </summary>
    internal static class WeaponCatalog
    {
        private const double Slow = 0.7;

        private static WeaponSettings Sword() => new WeaponSettings { Type = WeaponType.Sword, Damage = 9, HeavyDamage = 20, DeflectDiscount = 10 };
        private static WeaponSettings Greatsword() => new WeaponSettings { Type = WeaponType.Greatsword, Damage = 18, HeavyDamage = 34, Windup = 0.8, Range = 2.6 };
        private static WeaponSettings Axe() => new WeaponSettings { Type = WeaponType.Axe, Damage = 11, HeavyDamage = 22, Windup = 0.6, Arc = 150 };
        private static WeaponSettings Dagger() => new WeaponSettings { Type = WeaponType.Dagger, Damage = 7, HeavyDamage = 14, Range = 1.6, FullDashStrike = true };
        private static WeaponSettings Mace() => new WeaponSettings { Type = WeaponType.Mace, Damage = 10, HeavyDamage = 20, Windup = 0.6, BlockedExtra = 15 };
        private static WeaponSettings Glove() => new WeaponSettings { Type = WeaponType.Glove, Damage = 8, HeavyDamage = 16, Range = 1.4, WindupMoveScale = 0.7, StrikeMoveScale = 0.7 };
        private static WeaponSettings Rapier() => new WeaponSettings { Type = WeaponType.Rapier, Damage = 8, HeavyDamage = 16, Range = 2.6, Arc = 30, LungeCost = 20 };
        private static WeaponSettings Shield() => new WeaponSettings { Type = WeaponType.Shield, Damage = 10, HeavyDamage = 20, Range = 1.8, ChargeShare = 0.5, ChargeMax = 20, ChargeTime = 6 };
        private static WeaponSettings Spear() => new WeaponSettings { Type = WeaponType.Spear, Damage = 16, HeavyDamage = 22, Windup = 0.6, Range = 3, Arc = 40, TipFrom = 2, CloseDamage = 4 };
        private static WeaponSettings Chain() => new WeaponSettings { Type = WeaponType.Chain, Damage = 9, HeavyDamage = 18, Windup = 0.7, Range = 2.2 };
        private static WeaponSettings Staff() => new WeaponSettings { Type = WeaponType.Staff, Damage = 7, HeavyDamage = 7 };
        private static WeaponSettings Whip() => new WeaponSettings { Type = WeaponType.Whip, Damage = 6, HeavyDamage = 12, Range = 4, Arc = 40, InterruptStagger = 0.6 };
        private static WeaponSettings Instrument() => new WeaponSettings { Type = WeaponType.Instrument, Damage = 4, Range = 3.5, Arc = 360, NoHeavy = true };
        private static WeaponSettings Knife() => new WeaponSettings { Type = WeaponType.MixedKnife, Damage = 7, Shot = ShotKind.Straight, MeleeWithin = 2, ShotDamage = 7, ShotRange = 8, ShotSpeed = 16, NoHeavy = true };
        private static WeaponSettings Bow() => new WeaponSettings { Type = WeaponType.Bow, Damage = 4, Shot = ShotKind.Straight, ShotDamage = 10, ShotRange = 12, ShotSpeed = 24, NoHeavy = true, WindupMoveScale = 0.4, HoldTime = 3, TensionTime = 0.8, TensionDamage = 1.5, TensionRange = 1.5 };
        private static WeaponSettings Crossbow() => new WeaponSettings { Type = WeaponType.Crossbow, Damage = 5, Shot = ShotKind.Straight, ShotRange = 14, ShotSpeed = 32, ShotBlockedCost = 25, NoHeavy = true, AmmoMax = 1, LoadTime = 1.5, LoadsStanding = true };
        private static WeaponSettings Gun() => new WeaponSettings { Type = WeaponType.Gun, Damage = 5, Shot = ShotKind.Straight, ShotRange = 12, ShotSpeed = 40, NoHeavy = true, AmmoMax = 1, LoadTime = 2.5, ShowsAim = true };
        private static WeaponSettings Blowpipe() => new WeaponSettings { Type = WeaponType.Blowpipe, Damage = 3, Cost = 10, Shot = ShotKind.Straight, ShotDamage = 3, ShotRange = 12, ShotSpeed = 24, NoHeavy = true, StackHits = 3, StackTime = 6 };

        private static ItemSettings Item(string id, string name, string description, WeaponSettings weapon) =>
            new ItemSettings { Id = id, Name = name, Description = description, IsWeapon = true, Weapon = weapon };

        private static WeaponSettings With(WeaponSettings weapon, System.Action<WeaponSettings> change) { change(weapon); return weapon; }

        internal static ItemSettings[] Create() => new[]
        {
            // ---- yakın
            Item("kelle-kilici", "Kelle Kılıcı", "Öldürdükçe güçlenir: küçük 1, orta 3, elit 15, oyuncu 20, boss 40 puan. Ölünce sıfırlanır.", With(Sword(), w => w.HeadShare = 0.04)),
            Item("yemin-kilici", "Yemin Kılıcı", "Savaşta ilk vurduğun yeminlin olur: ona %20 çok, başkasına %20 az vurursun.", With(Sword(), w => w.OathShare = 0.2)),
            Item("yalanci-kilic", "Yalancı Kılıç", "Yavaş ve ağır. Sağ tıkla iptal ucuzdur; iptalden sonraki 2 sn içinde başlayan saldırı çok daha çabuk gelir.", With(Greatsword(), w => { w.FeintCost = 5; w.QuickWindup = 0.55; w.QuickTime = 2; })),
            Item("mezar-tasi", "Mezar Taşı", "Hazırlığı hafif darbeyle kesilmez, ama iptal de edilemez.", With(Greatsword(), w => { w.HeavyDamage = 40; w.SteadyWindup = true; w.NoFeint = true; })),
            Item("devirici", "Devirici", "Ağır saldırı yakındaki ağacı imlecin yönüne devirir, 12 sn'de bir.", With(Axe(), w => { w.Damage = 12; w.HeavyDamage = 24; w.Act = WeaponAct.FellTree; w.ActRange = 2.5; w.ActCooldown = 12; })),
            Item("cellat-baltasi", "Cellat Baltası", "Yavaşlamış, sendelemiş ya da yorulmuş hedefe yarı yarıya fazla vurur.", With(Axe(), w => { w.Damage = 14; w.HeavyDamage = 24; w.Windup = 0.7; w.WeakDamage = 21; })),
            Item("cali-bicagi", "Çalı Bıçağı", "Çalıdan çıktıktan sonraki 2 sn içinde ilk isabet 22 vurur.", With(Dagger(), w => { w.AmbushDamage = 22; w.AmbushTime = 2; })),
            Item("yankesici", "Yankesici", "Arkadan isabet, rakibin çantasından bir şey aşırır. 10 sn'de bir.", With(Dagger(), w => w.StealCooldown = 10)),
            Item("kursun-tokmak", "Kurşun Tokmak", "Canı değil nefesi bitirir: isabet 20, ağır isabet 35 stamina götürür.", With(Mace(), w => { w.Damage = 5; w.HeavyDamage = 10; w.StaminaDamage = 20; w.HeavyStaminaDamage = 35; })),
            Item("run-eldiveni", "Rün Eldiveni", "Yürürken vurur. Yetenekten sonraki 4 sn vuruşlar onun elementini taşır; aynı hedefte ateş ile buz buluşunca +14.", With(Glove(), w => { w.Elements = ElementSource.Rune; w.RuneTime = 4; w.ElementSet = 3; w.ElementBonus = 14; })),
            Item("kapan-eldiveni", "Kapan Eldiveni", "Yürürken vurur. Son anda savuşturduğun rakibi tutup 2 m arkana savurursun.", With(Glove(), w => w.ThrowBehind = 2)),
            Item("duello-meci", "Düello Meçi", "Dar ve uzun. Atılarak isabetten sonraki 1,5 sn içinde ilk hafif isabet +5.", With(Rapier(), w => { w.LungeBonus = 5; w.LungeBonusTime = 1.5; })),
            Item("igne", "İğne", "İsabet rakipte iğne bırakır, en çok 4. Atılarak saldırı hepsini söker, her biri 6 hasar.", With(Rapier(), w => { w.Damage = 6; w.HeavyDamage = 12; w.StickMax = 4; w.StickDamage = 6; w.PopsOnLunge = true; })),
            Item("ekin-tirpani", "Ekin Tırpanı", "Çevreni tümüyle biçer. Öldürdüğün her yaratık 10 sn %5 hız verir, en çok 3 kat.", new WeaponSettings { Type = WeaponType.Scythe, Damage = 12, HeavyDamage = 24, Windup = 0.8, Range = 3.5, Arc = 360, KillMax = 3, AllyEffect = new AbilityEffect { Duration = 10, MoveSpeed = 1.05 } }),
            Item("ates-ve-buz", "Ateş ve Buz", "Her saldırı iki kez vurur: ilki yavaşlatır, ikincisi yavaşlamışa +4. Son an bloğu yalnız ilkini savuşturur.", new WeaponSettings { Type = WeaponType.TwinBlades, Damage = 5, HeavyDamage = 10, Hits = 2, HitGap = 0.15, Elements = ElementSource.Twin, SlowedBonus = 4, FoeEffect = new AbilityEffect { Duration = 2, MoveSpeed = Slow } }),

            // ---- orta
            Item("sancak-mizragi", "Sancak Mızrağı", "Ucu sert, dibi zayıf. Ağır saldırı mızrağı yere diker: 4 m içindeki dostların staminası %30 hızlı dolar, 10 sn. Rakip söküp atabilir.", With(Spear(), w => { w.Act = WeaponAct.PlantBanner; w.ActRange = 2; w.ActTime = 10; w.BlastSize = 4; w.AllyEffect = new AbilityEffect { Duration = 0.5, StaminaRegen = 1.3 }; })),
            Item("uc-mizragi", "Uç Mızrağı", "Ucu sert, dibi zayıf. Ağır saldırının ucu 1 m iter.", With(Spear(), w => w.HeavyPush = 1)),
            Item("hasat-oragi", "Hasat Orağı", "Ağır isabet, hedefteki zehrin kalanını bir anda işletir.", With(Chain(), w => { w.Damage = 8; w.HeavyDamage = 14; w.Harvests = true; })),
            Item("zincir-orak", "Zincir Orak", "Ağır isabet ikinizi 4 sn zincirler: 5 m'den fazla ayrılamazsınız. Dash zinciri koparır ama iki kat stamina yer.", With(Chain(), w => { w.TetherTime = 4; w.TetherLength = 5; })),
            Item("donen-zincir", "Dönen Zincir", "Blok önden gelen ok ve mermiyi bedelsiz düşürür, yakın darbeyi karşılamak iki kat stamina yer.", With(Chain(), w => { w.HeavyDamage = 22; w.DropsArrows = true; w.BlockedScale = 2; })),
            Item("olu-cagiran", "Ölü Çağıran Asa", "Vurmaz. Yakındaki ölü yaratığı kaldırır: en çok 3, 60 sn senin için dövüşür.", With(Staff(), w => { w.Act = WeaponAct.Raise; w.ActsAlways = true; w.NoHeavy = true; w.ActRange = 6; w.ActTime = 60; w.ActMax = 3; w.ActDamage = 6; })),
            Item("emanet-asa", "Emanet Asa", "Ağır saldırı asayı 8 m'ye kadar yere diker; sıradaki yetenek ondan çıkar. Dikiliyken yumrukla dövüşürsün.", With(Staff(), w => { w.Act = WeaponAct.PlantStaff; w.ActRange = 8; w.ActTime = 12; })),
            Item("susturan-asa", "Susturan Asa", "İsabet, hedefin süren yetenek beklemelerine 1 sn ekler.", With(Staff(), w => { w.NoHeavy = true; w.SilenceTime = 1; })),
            Item("kapi-bekcisi", "Kapı Bekçisi", "Basılı tutarsan ağır saldırı 1,5 sn'ye kadar havada bekler; beklerken önüne giren kendiliğinden vurulur.", new WeaponSettings { Type = WeaponType.Halberd, Damage = 16, HeavyDamage = 32, Windup = 0.7, Range = 3, HoldTime = 1.5, HoldCostPerSecond = 10, AutoStrikes = true }),
            Item("terbiyeci", "Terbiyeci", "Vurduğun yaratık 5 sn en yakınındaki yaratığa saldırır. Boss'a işlemez.", With(Whip(), w => w.CharmTime = 5)),
            Item("kirbac", "Kırbaç", "Her isabet rakibin bloğunu 4 sn 5 stamina pahalılaştırır, en çok 3 kat.", With(Whip(), w => { w.BlockTax = 5; w.BlockTaxMax = 3; w.BlockTaxTime = 4; })),
            Item("yag-tulumu", "Yağ Tulumu", "Yere atılır, yavaşlatan yağ bırakır. Ateş değince 3 sn yanar.", new WeaponSettings { Type = WeaponType.Flask, Damage = 4, Shot = ShotKind.Lob, ShotRange = 8, ShotMinRange = 1, FlightTime = 0.6, BlastSize = 2, NoHeavy = true, ZoneTime = 6, BurnTime = 3, BurnDamage = 4, FoeEffect = new AbilityEffect { Duration = 0.4, MoveSpeed = 0.6 } }),
            Item("uc-sayfa", "Üç Sayfa", "Atışlar sırayla ateş, buz, yıldırım olur; sağ tıkla iptal sayfayı çevirir. Üçü de aynı hedefe değerse +14.", new WeaponSettings { Type = WeaponType.Book, Damage = 4, Shot = ShotKind.Straight, ShotDamage = 8, ShotRange = 10, ShotSpeed = 16, NoHeavy = true, Elements = ElementSource.Pages, ElementSet = 7, ElementBonus = 14 }),
            Item("ninni-flutu", "Ninni Flütü", "Çevredeki rakipler 4 sn %20 zayıf vurur.", With(Instrument(), w => w.FoeEffect = new AbilityEffect { Duration = 4, Damage = 0.8 })),
            Item("savas-borusu", "Savaş Borusu", "Çalınca sen ve 3,5 m içindeki dostlar 6 sn: sonraki 3 isabet %15 güçlü. Silah değiştirince sürer.", With(Instrument(), w => { w.AllyHits = 3; w.AllyEffect = new AbilityEffect { Duration = 6, Damage = 1.15 }; })),
            Item("kosu-zili", "Koşu Zili", "Çalınca sen ve 3,5 m içindeki dostlar 6 sn %15 hızlı yürür.", With(Instrument(), w => w.AllyEffect = new AbilityEffect { Duration = 6, MoveSpeed = 1.15 })),
            Item("tas-davul", "Taş Davul", "Çalınca sen ve 3,5 m içindeki dostlar 6 sn: yenen ilk darbe %40 az vurur.", With(Instrument(), w => { w.AllyGuards = 1; w.AllyEffect = new AbilityEffect { Duration = 6, DamageTaken = 0.6 }; })),
            Item("catlak-keman", "Çatlak Keman", "Güç vermez: 8 m'lik dar bir çizgiye vurur.", With(Instrument(), w => { w.Damage = 14; w.Range = 8; w.Arc = 15; })),
            Item("sacilan-bicaklar", "Saçılan Bıçaklar", "Yakında keser, uzağa fırlatır. Atılan yerde kalır; üstünden geçip alınca sonraki atış 12 vurur. 3 bıçak.", With(Knife(), w => { w.AmmoMax = 3; w.AmmoDrops = true; w.RetrievedDamage = 12; })),
            Item("cember-bicak", "Çember Bıçak", "Yakında keser, uzağa fırlatır. En yakındaki 2 kişiye daha seker, sonra döner; dönene kadar yumruk.", With(Knife(), w => { w.Damage = w.ShotDamage = 9; w.ChainTargets = 2; })),
            Item("suriken", "Şuriken", "Yakında keser, uzağa üçlü yelpaze atar, her biri 4 hasar.", With(Knife(), w => { w.ShotDamage = 4; w.ShotCount = 3; w.ShotArc = 24; })),
            Item("kunai", "Kunai", "Yakında keser, uzağa fırlatır. Saplandıktan sonraki 3 sn içinde ağır saldırı seni hedefin yanına atar.", With(Knife(), w => { w.Damage = w.ShotDamage = 8; w.NoHeavy = false; w.LeapsToStuck = true; w.StackTime = 3; w.LeapDistance = 12; w.LeapDamage = 14; w.LeapPush = 0; w.LeapCooldown = 0; })),

            // ---- uzak
            Item("seken-yay", "Seken Yay", "Basılı tuttukça gerilir. Ok taştan ve binadan bir kez seker, seken ok daha sert vurur.", With(Bow(), w => { w.WallBounces = 1; w.BounceDamage = 16; })),
            Item("igneli-yay", "İğneli Yay", "Basılı tuttukça gerilir. Ok saplı kalır, en çok 4; öteki eldeki yakın silahla vurunca sökülür, her biri 6 hasar.", With(Bow(), w => { w.ShotDamage = 6; w.StickMax = 4; w.StickDamage = 6; })),
            Item("cingirakli-yay", "Çıngıraklı Yay", "Basılı tuttukça gerilir. Vurulan 8 sn çalıda gizlenemez.", With(Bow(), w => { w.ShotDamage = 8; w.RevealTime = 8; })),
            Item("kurmali-arbalet", "Kurmalı Arbalet", "Tek ok. Yalnız yerinde dururken kurulur, darbe yemek kurmayı sıfırlar.", With(Crossbow(), w => w.ShotDamage = 20)),
            Item("kazik-arbaleti", "Kazık Arbaleti", "2,5 m iter; arkasında ağaç, kaya ya da bina varsa 1 sn oraya çivilenir. Yerinde dururken kurulur.", With(Crossbow(), w => { w.ShotDamage = 14; w.ShotPush = 2.5; w.PinTime = 1; })),
            Item("siperli-arbalet", "Siperli Arbalet", "Yerinde kurarken önden gelen ilk darbeyi kendisi karşılar.", With(Crossbow(), w => { w.ShotDamage = 15; w.LoadGuard = true; })),
            Item("agizdan-dolma", "Ağızdan Dolma", "Uzun nişan, çizgisi yerde görünür, çok sert vurur. 4 sn yerinde durarak dolar.", With(Gun(), w => { w.Windup = 1.2; w.ShotDamage = 40; w.ShotRange = 18; w.ShotBlockedCost = 45; w.ShotStagger = 0.5; w.LoadTime = 4; w.LoadsStanding = true; })),
            Item("tekrarli-tufek", "Tekrarlı Tüfek", "Üst üste 3 atış, çizgisi yerde görünür. Sonra 2,5 sn dolar.", With(Gun(), w => { w.ShotDamage = 8; w.BurstCount = 3; w.BurstGap = 0.35; })),
            Item("geri-tepen", "Geri Tepen", "5 m'lik koniye vurur ve seni 3 m geri fırlatır. 2 sn dolar.", With(Gun(), w => { w.Shot = ShotKind.Cone; w.ShotDamage = 22; w.ShotRange = 5; w.ShotArc = 40; w.Recoil = 3; w.LoadTime = 2; })),
            Item("uyku-dikeni", "Uyku Dikeni", "6 sn içindeki 3. isabet 1 sn uyutur. Hasar uyandırır.", With(Blowpipe(), w => w.SleepTime = 1)),
            Item("felc-dikeni", "Felç Dikeni", "6 sn içindeki 3. isabetten sonra hedef 1,5 sn dash atamaz.", With(Blowpipe(), w => w.DashLockTime = 1.5)),
            Item("kusatma-havani", "Kuşatma Havanı", "Engelin üstünden 6-20 m'ye atar. Düşeceği yer 1,2 sn önceden görünür. 2,5 sn dolar.", new WeaponSettings { Type = WeaponType.Mortar, Damage = 5, Shot = ShotKind.Lob, ShotDamage = 30, ShotRange = 20, ShotMinRange = 6, FlightTime = 1.2, BlastSize = 2, ShotBlockedCost = 35, ShotStagger = 0.4, NoHeavy = true, AmmoMax = 1, LoadTime = 2.5 }),
            Item("av-ciriti", "Av Ciriti", "Yakında saplar, ağır saldırı fırlatır; değdiği 2 sn %30 yavaşlar. 3 cirit taşırsın, atılanı yerden alırsın.", new WeaponSettings { Type = WeaponType.Javelin, Damage = 12, HeavyDamage = 18, Range = 3, Arc = 40, Shot = ShotKind.Straight, HeavyShoots = true, ShotDamage = 18, ShotRange = 12, ShotSpeed = 20, AmmoMax = 3, AmmoDrops = true, FoeEffect = new AbilityEffect { Duration = 2, MoveSpeed = Slow } }),

            // ---- kalkan
            Item("dikenli-kalkan", "Dikenli Kalkan", "Blokladığın yakın darbenin yarısı vurana döner, son anda bloklarsan hepsi. Ok ve büyü dönmez: gücü birikir, sıradaki isabetine eklenir.", With(Shield(), w => { w.Damage = 8; w.HeavyDamage = 16; w.BlockReflect = 0.5; w.DeflectReflect = 1; })),
            Item("firlatilan-kalkan", "Fırlatılan Kalkan", "Blokladığın güç birikir. Ağır saldırı kalkanı 8 m'ye fırlatır; 3 sn içinde sol tıkla ona zıplar, inişte çevrene vurursun. Kalkan elinde değilken blok yok.", With(Shield(), w => { w.ThrowDistance = 8; w.ThrowSpeed = 14; w.ThrowStay = 3; w.JumpDistance = 12; w.LeapTime = 0.3; w.BlastDamage = 14; w.BlastRadius = 2; w.HeavyCost = 25; }))
        };
    }
}
