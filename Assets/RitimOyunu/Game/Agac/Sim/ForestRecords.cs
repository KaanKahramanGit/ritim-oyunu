namespace RitimOyunu.Game.Agac.Sim
{
    public enum TreeKind { Dead, Birch, Pine, SnowyPine, Red, Oak, Elder }

    public enum TreeSize { Young, Medium, Big }

    public enum TreeState { Standing, Falling, Down }

    /// <summary>Haritadaki bir ağaç. Kaç vuruş yediğini ağaç tutar: yarım bırakılan yerden sürer, iki kişi birlikte kesebilir.</summary>
    public sealed class Tree
    {
        public int Id { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        /// <summary>Gövdenin yarıçapı.</summary>
        public float Radius { get; internal set; }
        public float Height { get; internal set; }
        public TreeKind Kind { get; internal set; }
        public TreeSize Size { get; internal set; }
        public int Wood { get; internal set; }
        public int Blows { get; internal set; }
        public int BlowsDone { get; internal set; }
        public TreeState State { get; internal set; }
        /// <summary>Devrildiği yön (birim uzunlukta): son vuranın karşı tarafı.</summary>
        public float FallX { get; internal set; }
        public float FallY { get; internal set; }
        public int FallStart { get; internal set; }
        public int FallEnd { get; internal set; }
        /// <summary>Son vuruşu yapan; odun onundur. Kesilmediyse -1.</summary>
        public int Feller { get; internal set; } = -1;
    }

    public enum ChopState
    {
        /// <summary>Kesmiyor: ağaç uzakta ya da devrildi.</summary>
        None,
        Swinging,
        /// <summary>Staminası bitti, soluklanıyor.</summary>
        Resting
    }

    public enum ForestEventKind
    {
        /// <summary>Balta ağaca değdi.</summary>
        Blow,
        /// <summary>Son vuruş indi: ağaç devrilmeye başladı, gövdesi artık yolu kapatmaz.</summary>
        Felled,
        /// <summary>Yere çarptı: altındakilere hasar verir, odunu kesenindir.</summary>
        Landed
    }

    public readonly struct ForestEvent
    {
        public readonly ForestEventKind Kind;
        public readonly Tree Tree;
        public readonly int Worker;

        public ForestEvent(ForestEventKind kind, Tree tree, int worker)
        {
            Kind = kind;
            Tree = tree;
            Worker = worker;
        }
    }
}
