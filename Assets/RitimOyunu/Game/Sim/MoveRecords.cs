using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    public enum PressClass
    {
        /// <summary>Pencere dışında basıldı; yanlış mı yürüyüş mü, bırakılınca ya da eşik dolunca belli olur.</summary>
        Pending,
        Correct,
        Wrong,
        Walk,
        /// <summary>Adım attırmadı ve sayılmadı: aynı döngüde zaten doğru ya da pencere dışı bir basış değerlendirildi.</summary>
        Ignored,
        /// <summary>Odak kaybı ya da duraklatma, sonuç belli olmadan basışı kesti. Hata sayılmaz.</summary>
        Cancelled
    }

    /// <summary>Tek bir yön basışının kaydı. Sınıfı sonradan kesinleşebilir.</summary>
    public sealed class PressRecord
    {
        public Direction Direction { get; }
        public double Time { get; }
        /// <summary>En yakın vuruşa göre uzaklık ve basışın döngüsü.</summary>
        public BeatJudgement Judgement { get; }
        public PressClass Class { get; internal set; }
        /// <summary>Sınıfın kesinleştiği an. Pending iken anlamsızdır.</summary>
        public double ResolvedAt { get; internal set; }
        /// <summary>Gidilmek istenen hücre kapalıydı.</summary>
        public bool Blocked { get; internal set; }

        /// <summary>Adım hakkı olmadığı için yürütmedi. Yanlış ya da yürüyüş yine de sayılır.</summary>
        public bool WithoutStep { get; internal set; }

        internal PressRecord(Direction direction, double time, BeatJudgement judgement)
        {
            Direction = direction;
            Time = time;
            Judgement = judgement;
        }
    }

    /// <summary>Bir adım. Bir döngüde en çok iki yer değiştiren adım olur (ikincisi borçtur). Engelliyse From ile To aynıdır.</summary>
    public readonly struct MoveStep
    {
        public readonly long Cycle;
        public readonly Direction Direction;
        public readonly Cell From;
        public readonly Cell To;
        /// <summary>Görsel hareketin başladığı ve hücreye vardığı an.</summary>
        public readonly double Start;
        public readonly double Land;
        /// <summary>Yeni basışla değil, tuş tutulduğu için atıldı.</summary>
        public readonly bool FromHold;

        public bool Blocked => From.Equals(To);

        public MoveStep(long cycle, Direction direction, Cell from, Cell to, double start, double land, bool fromHold)
        {
            Cycle = cycle;
            Direction = direction;
            From = from;
            To = to;
            Start = start;
            Land = land;
            FromHold = fromHold;
        }
    }

    public sealed class MoveStats
    {
        public int Correct { get; internal set; }
        public int Wrong { get; internal set; }
        public int Walk { get; internal set; }
        public int Ignored { get; internal set; }
        public int Cancelled { get; internal set; }
        /// <summary>Tuş tutularak atılan (yeni basış olmayan) adımlar.</summary>
        public int HoldSteps { get; internal set; }

        /// <summary>Doğru / (doğru + yanlış). Yürüyüş girmez. Henüz veri yoksa 0.</summary>
        public double CorrectRate => Ratio(Correct, Correct + Wrong);

        /// <summary>(Yürüyüş basışı + tutma adımı) / bütün sayılan adımlar.</summary>
        public double HoldShare => Ratio(Walk + HoldSteps, Correct + Wrong + Walk + HoldSteps);

        private static double Ratio(int part, int whole) => whole == 0 ? 0 : (double)part / whole;
    }
}
