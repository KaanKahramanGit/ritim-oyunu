using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Online.Sim
{
    public static class OnlineRules
    {
        /// <summary>Paketlerin biçimi değişince artar; farklı sürümler birbirine bağlanmaz.</summary>
        public const int Version = 1;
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
        RenewCamp
    }

    public enum InputKind { Combat, Skill, Hero, Room }

    /// <summary>Oyuncunun bir tikte bastığı. Kind hangi kural kümesine gideceğini, Action oradaki komutu söyler.</summary>
    public readonly struct InputCommand
    {
        public readonly InputKind Kind;
        public readonly int Action, Value;
        /// <summary>Yalnız dövüş komutlarında: yön (derece) ve nişanın uzaklığı (metre).</summary>
        public readonly double Aim, Distance;

        public InputCommand(InputKind kind, int action, int value, double aim = 0, double distance = 0)
        {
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
        public readonly List<InputCommand> Commands = new List<InputCommand>();
    }

    public struct PlayerState
    {
        public bool IsPresent;
        public int Class, Level;
        public float X, Y;
        /// <summary>Yüzün yönü, derece.</summary>
        public double Facing;
        public bool IsMoving, IsRunning, IsCrouching;
    }

    public enum NoteKind { Combat, Creature, Room }

    /// <summary>Olan bir şey: darbe, ölüm, kükreme, odaya giriş. Kaybolmasın diye alındığı bildirilene kadar yinelenir.</summary>
    public struct Note
    {
        public int Number, Tick;
        public NoteKind Kind;
        /// <summary>CombatEventKind, CreatureEventKind ya da RoomNote.</summary>
        public int What;
        /// <summary>Dövüşte vuran ve hedef, yaratıkta numarası, odada oyuncu ve değer.</summary>
        public int A, B;
        public float X, Y;
    }

    public enum RoomNote { Joined, Left, PvpChanged, CampRenewed }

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
        public int Family, Day;
        public float Hour;
        public readonly PlayerState[] Players = new PlayerState[OnlineRules.MaxPlayers];
        public readonly FighterState[] Fighters = NewFighters();
        public readonly List<CreatureState> Creatures = new List<CreatureState>();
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
                for (int i = 0; i < f.Effects.Count; i++)
                {
                    FighterState.Effect e = f.Effects[i];
                    e.Source = Local(e.Source, You);
                    f.Effects[i] = e;
                }
            for (int i = 0; i < Creatures.Count; i++)
            {
                CreatureState c = Creatures[i];
                if (c.Watching >= 0) c.Watching = Local(c.Watching, You);
                Creatures[i] = c;
            }
            for (int i = 0; i < Notes.Count; i++)
            {
                Note n = Notes[i];
                if (n.Kind != NoteKind.Creature) n.A = Local(n.A, You);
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
