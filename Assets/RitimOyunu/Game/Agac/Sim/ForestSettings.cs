using System;

namespace RitimOyunu.Game.Agac.Sim
{
    /// <summary>Bir ağaç türü. Sayılar orta boy ağacındır; genç ve büyük ağaç bunların katıdır.</summary>
    [Serializable]
    public sealed class TreeKindSettings
    {
        /// <summary>Verdiği odun.</summary>
        public int Wood;
        /// <summary>Kesilme süresi, saniye.</summary>
        public float Seconds;
        /// <summary>Tam büyümüşünün boyu, harita birimi. Ağacın genç mi büyük mü olduğu buna göre ayrılır.</summary>
        public float FullHeight;

        public TreeKindSettings() { }
        public TreeKindSettings(int wood, float seconds, float fullHeight) { Wood = wood; Seconds = seconds; FullHeight = fullHeight; }
    }

    /// <summary>Ağaç kesmenin bütün sayıları. Süreler saniye, uzunluklar harita birimidir.</summary>
    [Serializable]
    public sealed class ForestSettings
    {
        public TreeKindSettings Dead = new TreeKindSettings(3, 1, 14);
        public TreeKindSettings Birch = new TreeKindSettings(6, 2, 17.5f);
        public TreeKindSettings Pine = new TreeKindSettings(10, 3, 22);
        public TreeKindSettings SnowyPine = new TreeKindSettings(12, 4, 17.5f);
        public TreeKindSettings Red = new TreeKindSettings(14, 4, 19);
        public TreeKindSettings Oak = new TreeKindSettings(18, 6, 19);
        /// <summary>Haritadaki ulu ağaçların çoğu orta boy sayılır, bu yüzden tam boyu ötekilerden çok büyüktür.</summary>
        public TreeKindSettings Elder = new TreeKindSettings(80, 25, 50);

        /// <summary>Boyu tam boyun bu payından kısaysa genç, BigFrom'dan uzunsa büyüktür.</summary>
        public float YoungBelow = 0.37f;
        public float BigFrom = 0.7f;
        /// <summary>Genç ağacın odunu ve süresi orta boyun bu katıdır.</summary>
        public float YoungScale = 0.5f;
        public float BigScale = 2;

        /// <summary>İki balta vuruşunun arası.</summary>
        public float BlowTime = 0.6f;
        /// <summary>Baltanın ağaca değdiği an, vuruşun payı olarak.</summary>
        public float HitAt = 0.5f;
        /// <summary>Her vuruşun harcattığı stamina.</summary>
        public float BlowStamina = 4;
        /// <summary>Stamina vuruşa yetmeyince soluklanır; bu kadar dolunca kendiliğinden sürdürür.</summary>
        public float RestUntil = 40;
        /// <summary>Karakterin ortasından gövdenin kenarına en çok bu uzaklıktan kesilir.</summary>
        public float Reach = 2.4f;

        /// <summary>Devrilme süresi: FallTime, artı boyun her birimi için FallTimePerHeight.</summary>
        public float FallTime = 0.5f;
        public float FallTimePerHeight = 0.03f;
        /// <summary>Devrilen ağacın hasarı boyuyla artar; en azı ve en çoğu bellidir.</summary>
        public float DamagePerHeight = 2;
        public float MinDamage = 8;
        public float MaxDamage = 60;
        /// <summary>Yere serilen ağacın uzunluğu, boyunun payı olarak.</summary>
        public float FallenLength = 0.8f;
        /// <summary>Ezdiği şeridin yarı eni: FallenWidth, artı boyun her birimi için FallenWidthPerHeight.</summary>
        public float FallenWidth = 0.7f;
        public float FallenWidthPerHeight = 0.06f;

        public ForestSettings Clone()
        {
            var copy = (ForestSettings)MemberwiseClone();
            copy.Dead = Copy(Dead);
            copy.Birch = Copy(Birch);
            copy.Pine = Copy(Pine);
            copy.SnowyPine = Copy(SnowyPine);
            copy.Red = Copy(Red);
            copy.Oak = Copy(Oak);
            copy.Elder = Copy(Elder);
            return copy;
        }

        private static TreeKindSettings Copy(TreeKindSettings kind) => new TreeKindSettings(kind.Wood, kind.Seconds, kind.FullHeight);

        public TreeKindSettings Of(TreeKind kind)
        {
            switch (kind)
            {
                case TreeKind.Birch: return Birch;
                case TreeKind.Pine: return Pine;
                case TreeKind.SnowyPine: return SnowyPine;
                case TreeKind.Red: return Red;
                case TreeKind.Oak: return Oak;
                case TreeKind.Elder: return Elder;
                default: return Dead;
            }
        }
    }
}
