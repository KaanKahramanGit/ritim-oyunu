using RitimOyunu.Game.Ganimet.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Ganimet.Client
{
    /// <summary>Ganimetin ayar dosyası: bölge zorlukları, düşme ihtimalleri ve nadirlikler.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Ganimet ayarları", fileName = "GanimetAyarlari")]
    public sealed class LootTuning : ScriptableObject
    {
        [SerializeField] private LootSettings settings = new LootSettings();

        public LootSettings Settings => settings;
    }
}
