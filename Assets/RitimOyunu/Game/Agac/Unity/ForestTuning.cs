using RitimOyunu.Game.Agac.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Agac.Client
{
    /// <summary>Ağaç kesmenin ayar dosyası. Süreler saniye, uzunluklar harita birimidir.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Ağaç ayarları", fileName = "AgacAyarlari")]
    public sealed class ForestTuning : ScriptableObject
    {
        [SerializeField] private ForestSettings forest = new ForestSettings();

        public ForestSettings Forest => forest;
    }
}
