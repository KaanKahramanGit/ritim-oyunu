using RitimOyunu.Game.Skill.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Skill.Client
{
    /// <summary>Seviyelerin, pasiflerin, yeteneklerin ve ultilerin ayar dosyası. Değişiklik oyun yeniden başlayınca geçerli olur.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Karakter yetenekleri", fileName = "KarakterYetenekleri")]
    public sealed class HeroTuning : ScriptableObject
    {
        [SerializeField] private HeroSettings heroes = new HeroSettings();

        public HeroSettings Heroes => heroes;
    }
}
