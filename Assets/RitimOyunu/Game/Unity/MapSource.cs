using RitimOyunu.Game.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Client
{
    /// <summary>Hareket sürücüsüne kendi haritasını vermek isteyen sahneler için.</summary>
    public abstract class MapSource : MonoBehaviour
    {
        /// <summary>Sürücünün Start'ında bir kez çağrılır.</summary>
        public abstract GridMap CreateMap(out Cell start);
    }
}
