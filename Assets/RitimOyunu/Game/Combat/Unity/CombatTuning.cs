using RitimOyunu.Game.Combat.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Combat.Client
{
    /// <summary>Dövüşün ve deneme rakibinin ayar dosyası. Süreler saniyedir.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Dövüş ayarları", fileName = "DovusAyarlari")]
    public sealed class CombatTuning : ScriptableObject
    {
        [SerializeField] private CombatSettings combat = new CombatSettings();
        [SerializeField] private DummySettings dummy = new DummySettings();

        public CombatSettings Combat => combat;
        public DummySettings Dummy => dummy;
    }
}
