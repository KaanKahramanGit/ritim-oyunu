using RitimOyunu.Game.Koy.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Altının ayar dosyası: madenler, altın noktaları, inşa alanı.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Altın ayarları", fileName = "AltinAyarlari")]
    public sealed class GoldTuning : ScriptableObject
    {
        [SerializeField] private GoldSettings gold = new GoldSettings();

        public GoldSettings Gold => gold;
    }
}
