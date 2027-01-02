using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Online.Sim
{
    public static class OnlineRules
    {
        /// <summary>Paketlerin biçimi değişince artar; farklı sürümler birbirine bağlanmaz.</summary>
        public const int Version = 14;
        /// <summary>Odayı kuran dahil.</summary>
        public const int MaxPlayers = 4;
        /// <summary>Oda sahibi kaç tikte bir durum yollar: saniyede 30.</summary>
        public const int SnapshotEvery = 2;
        /// <summary>Misafir ötekileri bu kadar tik geriden gösterir; geciken paket görüntüyü tekletmesin.</summary>
        public const int ViewDelay = 5;
    }

    public enum RoomAction
    {
        /// <summary>Value: 0 kapat, 1 aç.</summary>
        SetPvp,
        /// <summary>Value: deneme kampındaki aile.</summary>
        ShowFamily,
        /// <summary>Deneme alanını yeniler.</summary>
        RenewCamp,
        /// <summary>Value: 1 ise deneme alanındaki yaratıklar oyunculara saldırır.</summary>
        SetTrialFight,
        OpenGate, OpenChest,
        /// <summary>Kampı baştan kurar.</summary>
        ResetCamp,
        /// <summary>Çantamdan aşırılan. Value: eşya kodu × 16 + hırsızın odadaki numarası. Boş eşya kodu 0.</summary>
        GiveStolen,
        /// <summary>Value: ölen oyuncunun üstünden yere düşen altın.</summary>
        DropGold,
        /// <summary>Yerdeki ortak ganimeti almak istiyorum. Value: SharedDrop.Id.</summary>
        TakeDrop,

        // ---- Ortak dünya. Kaynaklar "tür × 100000 + miktar" diye tek sayıdır.
        /// <summary>Çantamdan bedele katkım; ardından gelen işin bedelinde kullanılır, artanı geri gelir. Value: kaynak.</summary>
        Offer,
        /// <summary>Value, Extra: ana binanın yeri.</summary>
        FoundBase,
        UpgradeBase,
        /// <summary>Value: hücre (x + y × 256), Extra: 1 kapı.</summary>
        BuildWall,
        /// <summary>Value: hücre.</summary>
        DemolishWall,
        /// <summary>Tezgâhın bedelini öde. Value: ItemAction, Extra: tarif.</summary>
        PayBench,
        /// <summary>Çantamdan depoya. Value: eşyanın numarası.</summary>
        StoreItem,
        /// <summary>Value: kaynak.</summary>
        StoreMaterial,
        /// <summary>Value: 0 depo, yoksa yığının numarası; Extra: eşyanın numarası.</summary>
        TakeItem,
        /// <summary>Value: 0 depo, yoksa yığının numarası; Extra: kaynak.</summary>
        TakeMaterial,
        /// <summary>Value: kaynağın sırası, Extra: daha taşıyabileceğim miktar.</summary>
        Gather,
        /// <summary>Value: yatağın sırası.</summary>
        BuildMine,
        /// <summary>Value: yatağın sırası, Extra: daha taşıyabileceğim miktar.</summary>
        TakeMine,
        /// <summary>Value: kestiğim ağaç, Extra: devrildiği yön (derece).</summary>
        FellTree,
        /// <summary>Ağaç keserken harcanan stamina. Value: yüzde biri.</summary>
        Work,
        /// <summary>Çantamdan yere bıraktığım. Value: eşyanın numarası.</summary>
        DropItem,
        /// <summary>Value: daha ne kadar altın taşıyabilirim.</summary>
        GoldRoom
    }

    public enum InputKind
    {
        Combat, Skill, Hero, Room,
        /// <summary>Ellerindekiler değişti. Action birinci, Value ikinci eldeki silahın Codec'teki numarası; 0 boş el.</summary>
        Hands
    }

    /// <summary>Oyuncunun bir tikte bastığı. Kind hangi kural kümesine gideceğini, Action oradaki komutu söyler.</summary>
    public readonly struct InputCommand
    {
        public readonly InputKind Kind;
        public readonly int Action, Value;
        /// <summary>Yalnız dövüş komutlarında: yön (derece) ve nişanın uzaklığı (metre).</summary>
        public readonly double Aim, Distance;
        /// <summary>Yalnız oda komutlarında: ikinci sayı.</summary>
        public readonly int Extra;

        public InputCommand(InputKind kind, int action, int value, double aim = 0, double distance = 0, int extra = 0)
        {
            Extra = extra;
            Kind = kind; Action = action; Value = value; Aim = aim; Distance = distance;
        }
    }

    /// <summary>Misafirin bir tiki: nerede durduğu ve ne bastığı. Yerini kendi belirler, vuruşun sonucunu oda sahibi.</summary>
    public sealed class InputFrame
    {
        public int Tick;
        public float X, Y;
        /// <summary>Yüzün yönü, derece.</summary>
        public double Facing;
        /// <summary>Koşunun staminasını ödedi.</summary>
        public bool Ran;
        public bool IsMoving, IsRunning, IsCrouching;
        /// <summary>Feneri yanıyor.</summary>
        public bool IsLit;
        public int Equipment;
        public IReadOnlyList<int> Gear = System.Array.Empty<int>();
        public readonly List<InputCommand> Commands = new List<InputCommand>();
    }

    public struct PlayerState
    {
        public bool IsPresent;
        public int Class, Level;
        /// <summary>Bu seviyede biriken tecrübe.</summary>
        public int Xp;
        public float X, Y;
        /// <summary>Yüzün yönü, derece.</summary>
        public double Facing;
        public bool IsMoving, IsRunning, IsCrouching, IsLit;
    }

    public enum NoteKind { Combat, Creature, Room, Camp, Boss, Loot }

    /// <summary>Olan bir şey: darbe, ölüm, kükreme, odaya giriş. Kaybolmasın diye alındığı bildirilene kadar yinelenir.</summary>
    public struct Note
    {
        public int Number, Tick;
        public NoteKind Kind;
        /// <summary>CombatEventKind, CreatureEventKind, RoomNote, CampEventKind ya da BossEventKind.</summary>
        public int What;
        /// <summary>Dövüşte vuran ve hedef, yaratıkta numarası, odada, kampta ve alınan ganimette oyuncu ve değer, boss'ta sırası ve düşen.</summary>
        public int A, B;
        public float X, Y;
    }

    public enum RoomNote { Joined, Left, PvpChanged, CampRenewed, TrialFightChanged, ItemStolen,
        /// <summary>Value: BaseNote.</summary>
        Base,
        /// <summary>Oyuncunun çantasına girer. Value: kaynak (tür × 100000 + miktar).</summary>
        GotMaterial,
        /// <summary>Value: eşyanın numarası.</summary>
        GotItem,
        /// <summary>Tezgâhın bedeli ödendi, eşyayı yapabilir. Value: ItemAction + tarif × 16.</summary>
        BenchPaid
    }

    /// <summary>Base'e dair haberler ve geri çevrilen istekler.</summary>
    public enum BaseNote { Founded, Upgrading, MineBuilt, Refused, NoResources, StashFull, Gone }

    /// <summary>Oda sahibinin bir tikteki dünyası, bir misafire göre.</summary>
    public sealed class Snapshot
    {
        /// <summary>Oda sahibinin saati; durum bu tik başlarkenkidir.</summary>
        public int Tick;
        /// <summary>Bu misafirin işlenmiş son tiki, misafirin saatinde; henüz yoksa -1.</summary>
        public int Ack;
        /// <summary>Bu misafirin numarası.</summary>
        public int You;
        public bool Pvp;
        /// <summary>Deneme alanındaki yaratıklar saldırıyor.</summary>
        public bool TrialFight;
        public int Family, Day;
        public float Hour;
        public readonly PlayerState[] Players = new PlayerState[OnlineRules.MaxPlayers];
        public readonly FighterState[] Fighters = NewFighters();
        public readonly List<CreatureState> Creatures = new List<CreatureState>();
        public CampState Camp = new CampState();
        /// <summary>Yenilen boss'lar, boss başına bir bit.</summary>
        public int BossesBeaten;
        /// <summary>Yerdeki ortak ganimet.</summary>
        public readonly List<SharedDrop> Drops = new List<SharedDrop>();
        /// <summary>Yaratıkların yerde uyarısı görünen saldırıları.</summary>
        public readonly List<DangerState> Dangers = new List<DangerState>();
        public readonly List<TurretState> Turrets = new List<TurretState>();
        /// <summary>Durumu alan oyuncunun surlara ve binalara saplı kıymıkları: hedefin numarası ve sayısı.</summary>
        public readonly List<(int Target, int Count)> Stuck = new List<(int, int)>();
        public readonly List<Note> Notes = new List<Note>();

        /// <summary>
        /// Her bilgisayarda kendi oyuncusu 0 numaradır. Odadaki numarayı buradakine çevirir; aynı işlem tersini de yapar.
        /// </summary>
        public static int Local(int number, int you) => number == you ? 0 : number == 0 ? you : number;

        /// <summary>Gelen durumdaki bütün oyuncu numaralarını bu bilgisayarın numaralarına çevirir.</summary>
        public void MakeLocal()
        {
            (Players[0], Players[You]) = (Players[You], Players[0]);
            (Fighters[0], Fighters[You]) = (Fighters[You], Fighters[0]);
            foreach (FighterState f in Fighters)
            {
                if (f.StuckTarget >= 0) f.StuckTarget = Local(f.StuckTarget, You);
                for (int i = 0; i < f.Bonds.Count; i++) if (f.Bonds[i] >= 0) f.Bonds[i] = Local(f.Bonds[i], You);
                for (int i = 0; i < f.Effects.Count; i++)
                {
                    FighterState.Effect e = f.Effects[i];
                    e.Source = Local(e.Source, You);
                    f.Effects[i] = e;
                }
            }
            if (Camp.KeyHolder >= 0) Camp.KeyHolder = Local(Camp.KeyHolder, You);
            for (int i = 0; i < Creatures.Count; i++)
            {
                CreatureState c = Creatures[i];
                if (c.Watching >= 0) c.Watching = Local(c.Watching, You); // MaxPlayers ve sonrası tarettir, olduğu gibi kalır
                Creatures[i] = c;
            }
            for (int i = 0; i < Turrets.Count; i++)
            {
                TurretState t = Turrets[i];
                t.Owner = Local(t.Owner, You);
                Turrets[i] = t;
            }
            for (int i = 0; i < Notes.Count; i++)
            {
                Note n = Notes[i];
                if (n.Kind != NoteKind.Creature && n.Kind != NoteKind.Boss) n.A = Local(n.A, You);
                if (n.Kind == NoteKind.Combat && n.B >= 0) n.B = Local(n.B, You);
                Notes[i] = n;
            }
        }

        private static FighterState[] NewFighters()
        {
            var all = new FighterState[OnlineRules.MaxPlayers];
            for (int i = 0; i < all.Length; i++) all[i] = new FighterState();
            return all;
        }
    }
}
