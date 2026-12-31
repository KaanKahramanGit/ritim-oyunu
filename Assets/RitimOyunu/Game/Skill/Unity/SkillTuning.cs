using RitimOyunu.Game.Skill.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Skill.Client
{
    /// <summary>Pasif ağacın ayar dosyası. Değişiklik oyun yeniden başlayınca geçerli olur.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Yetenek ağacı ayarları", fileName = "YetenekAyarlari")]
    public sealed class SkillTuning : ScriptableObject
    {
        [SerializeField] private SkillSettings skills = new SkillSettings();

        public SkillSettings Skills => skills;
    }
}
