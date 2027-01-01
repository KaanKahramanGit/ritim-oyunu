using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Binaların ayar dosyası: bedeller, seviyeler, kuleler, atölyede güçlendirme.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Bina ayarları", fileName = "BinaAyarlari")]
    public sealed class BuildingTuning : ScriptableObject
    {
        [SerializeField] private BuildingSettings buildings = new BuildingSettings();
        [SerializeField] private GearSettings gear = new GearSettings();

        public BuildingSettings Buildings => buildings;
        public GearSettings Gear => gear;
    }
}
