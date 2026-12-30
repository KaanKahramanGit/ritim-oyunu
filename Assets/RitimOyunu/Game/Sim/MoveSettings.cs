using System;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Hareket kurallarının bütün sayıları (saniye). GEÇİCİDİR: ekip henüz onaylamadı.
    /// Oyunun başka hiçbir yerinde bu sayılar tekrar yazılmaz.
    /// </summary>
    public sealed class MoveSettings
    {
        /// <summary>Doğru sayılan basışın vuruşa en büyük uzaklığı. Karar anı da vuruş + bu süredir.</summary>
        public double Window { get; }
        /// <summary>Tuş en az bu kadar tutulursa basış yürüyüştür.</summary>
        public double HoldThreshold { get; }
        /// <summary>
        /// Her adımın geçiş süresi. Basılan adım hemen başlar; tutma adımı vuruştan bu kadar önce başlar ki vuruşta varsın.
        /// </summary>
        public double Travel { get; }

        /// <summary>Deneme alanının kenarı, hücre.</summary>
        public const int TestMapSize = 41;

        public MoveSettings(double window = BeatJudge.DefaultWindow, double holdThreshold = 0.180,
            double travel = 0.080)
        {
            if (!(window > 0)) throw new ArgumentOutOfRangeException(nameof(window));
            if (!(holdThreshold > 0)) throw new ArgumentOutOfRangeException(nameof(holdThreshold));
            if (!(travel > 0)) throw new ArgumentOutOfRangeException(nameof(travel));
            Window = window;
            HoldThreshold = holdThreshold;
            Travel = travel;
        }

        /// <summary>Sayılar bu saatin en hızlı temposunda birlikte çalışabiliyor mu? Çalışamıyorsa hata verir.</summary>
        public void Validate(BeatClock clock)
        {
            // En geç basıştan (vuruş + pencere) sonra tutma adımı sonraki vuruşa yetişebilmeli.
            double total = Window + HoldThreshold + Travel;
            if (total > clock.ShortestPeriod + BeatJudge.Tolerance)
                throw new ArgumentException($"Pencere + tutma eşiği + adım süresi {total * 1000:F0} ms; " +
                    $"en hızlı tempoda ({clock.Map.MaxBpm:F0} BPM) en çok {clock.ShortestPeriod * 1000:F0} ms olabilir.");
        }
    }
}
