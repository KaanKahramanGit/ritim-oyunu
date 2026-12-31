using RitimOyunu.Game.Esya.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Esya.Client
{
    /// <summary>Eşyaların ayar dosyası: silahlar, aletler, yapma bedelleri.</summary>
    [CreateAssetMenu(menuName = "Ritim Oyunu/Eşya ayarları", fileName = "EsyaAyarlari")]
    public sealed class ItemTuning : ScriptableObject
    {
        [SerializeField] private ItemsSettings items = new ItemsSettings();

        public ItemsSettings Items => items;
    }
}
