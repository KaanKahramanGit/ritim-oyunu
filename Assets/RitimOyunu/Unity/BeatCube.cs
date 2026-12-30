using System;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Client
{
    /// <summary>Her vuruşta büyüyüp sönen küp. Ayarlanmış görüntü zamanını kullanır.</summary>
    public sealed class BeatCube : MonoBehaviour
    {
        [SerializeField] private BeatConductor conductor;

        public void SetConductor(BeatConductor value) => conductor = value;

        private void Update()
        {
            // Görüntü ayarı sırasında ham zamanla ve 4 vuruşta bir atar; ölçülen şey ekranın kendisidir.
            bool measuringScreen = conductor.Mode == MetronomeMode.Silent;
            double time = measuringScreen ? conductor.SongTime : conductor.Latency.VisualTime(conductor.SongTime);

            BeatClock clock = measuringScreen ? LatencyCalibration.Clock : conductor.Clock;
            long beat = clock.BeatAt(time);
            bool pulses = beat >= 0 && (!measuringScreen || beat % LatencyCalibration.BeatsPerClick == 0);
            float pulse = pulses ? (float)Math.Exp(-6.0 * clock.PhaseAt(time)) : 0f;
            transform.localScale = Vector3.one * (1f + 0.6f * pulse);
        }
    }
}
