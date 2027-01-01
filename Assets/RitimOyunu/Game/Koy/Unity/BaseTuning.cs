using RitimOyunu.Game.Koy.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Base'in ayar dosyası: seviyeler, sur, depo ve altın yatakları.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Base ayarları", fileName = "BaseAyarlari")]
    public sealed class BaseTuning : ScriptableObject
    {
        [SerializeField] private BaseSettings settings = new BaseSettings();

        public BaseSettings Settings => settings;
    }
}
