using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Yaratik.Client
{
    /// <summary>Yaratık davranışlarının ayar dosyası. Süreler saniye, uzunluklar harita birimidir.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Yaratık ayarları", fileName = "YaratikAyarlari")]
    public sealed class CreatureTuning : ScriptableObject
    {
        [SerializeField] private CreatureSettings creatures = new CreatureSettings();

        public CreatureSettings Creatures => creatures;
    }
}
