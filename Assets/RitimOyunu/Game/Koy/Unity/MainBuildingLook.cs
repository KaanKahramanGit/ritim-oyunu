using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Ana binanın görünüşü, seviyesine göre. Çizimler gelince yalnız burası değişir. Şimdilik her seviye aynı küplerdir.
    /// </summary>
    internal static class MainBuildingLook
    {
        private static readonly Vector2 North = new Vector2(0f, -1f);
        private static readonly Color Wall = new Color(0.55f, 0.46f, 0.33f), Roof = new Color(0.50f, 0.27f, 0.18f),
            Dark = new Color(0.15f, 0.14f, 0.14f), Pole = new Color(0.72f, 0.58f, 0.34f);

        /// <param name="ground">Tabanın oturduğu yükseklik.</param>
        /// <param name="progress">1'den küçükse inşaat: duvarlar yükselir, çevresinde iskele durur.</param>
        public static void Draw(BoxMesh mesh, Vector2 at, float ground, int level, float progress)
        {
            mesh.Box(at, North, 2.9f, 2.9f, ground - 1.5f, ground + Mathf.Max(0.15f, 1.8f * progress), Wall);
            if (progress >= 1f)
            {
                mesh.Box(at, North, 2.1f, 2.1f, ground + 1.8f, ground + 2.8f, Roof);
                mesh.Box(at, North, 0.8f, 0.8f, ground + 2.8f, ground + 3.5f, Wall);
                mesh.Box(at + new Vector2(0f, 2.9f), North, 0.6f, 0.08f, ground, ground + 1.3f, Dark); // Kapı, güneyde
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -2.8f : 2.8f, y = i < 2 ? -2.8f : 2.8f;
                mesh.Box(at + new Vector2(x, y), North, 0.13f, 0.13f, ground - 0.5f, ground + 2.6f, Pole);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                mesh.Box(at + new Vector2(0f, 2.8f * i), North, 2.9f, 0.08f, ground + 2.3f, ground + 2.45f, Pole);
                mesh.Box(at + new Vector2(2.8f * i, 0f), North, 0.08f, 2.9f, ground + 2.3f, ground + 2.45f, Pole);
            }
        }
    }
}
