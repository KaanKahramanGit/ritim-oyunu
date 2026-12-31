using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Skill.Sim
{
    public enum SkillNodeKind
    {
        /// <summary>Karakterin başladığı yer. Bedavadır; başkası buradan geçemez.</summary>
        Start,
        Small,
        Notable,
        /// <summary>Büyük, bedelli.</summary>
        Keystone,
        /// <summary>İki karakterin dilimi arasındaki geçit.</summary>
        Gate
    }

    public sealed class SkillNode
    {
        internal readonly List<int> LinkList = new List<int>();

        internal SkillNode(int id, SkillNodeKind kind, int sector, double x, double y, string name, SkillAmount[] effects)
        {
            Id = id;
            Kind = kind;
            Sector = sector;
            X = x;
            Y = y;
            Name = name;
            Effects = effects;
        }

        public int Id { get; }
        public SkillNodeKind Kind { get; }
        /// <summary>Ağacın çevresindeki dilim. Geçitler soldaki dilime yazılır.</summary>
        public int Sector { get; }
        /// <summary>Ağacın ortasına göre yer; X sağa, Y yukarı.</summary>
        public double X { get; }
        public double Y { get; }
        /// <summary>Küçük node'larda boştur.</summary>
        public string Name { get; }
        public IReadOnlyList<SkillAmount> Effects { get; }
        public IReadOnlyList<int> Links => LinkList;
    }

    /// <summary>
    /// Bütün karakterlerin ortak ağacı. Her karakterin bir dilimi vardır ve hepsi aynı biçimdedir: içeride küçük
    /// güçlendirmeler, dışarı gittikçe orta ve büyük node'lar. Komşu dilime geçit başlangıçtan 10 puan uzaktadır.
    /// Aynı ayarlar her zaman aynı ağacı verir.
    /// </summary>
    public sealed class SkillTree
    {
        /// <summary>Başlangıçtan komşuya geçide kadar harcanan puan.</summary>
        public const int GateDepth = 10;
        /// <summary>En uzak node'un ortaya uzaklığı.</summary>
        public const double Radius = 15.7 + CentreGap;
        /// <summary>Ortadaki karakter resminin yarıçapı.</summary>
        public const double CentreRadius = 2.3;
        private const double CentreGap = 0.9; // ortadaki portreye yer açmak için bütün halkalar bu kadar dışarıda
        private const double ClusterRadius = 0.5, InnerClusterRadius = 0.46;

        private readonly List<SkillNode> _nodes = new List<SkillNode>();
        private readonly int[] _starts;
        private readonly SkillSettings _settings;
        private readonly double _half; // yarım dilim, derece

        public SkillTree(SkillSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            int count = settings.Classes.Length;
            if (count < 3) throw new ArgumentException("Ağaçta en az üç dilim olmalı.", nameof(settings));
            _half = 180.0 / count;
            _starts = new int[count];
            var left = new Arms[count];
            var right = new Arms[count];
            for (int i = 0; i < count; i++) BuildSector(i, out left[i], out right[i]);
            for (int i = 0; i < count; i++) BuildBorder(i, right[i], left[(i + 1) % count]);
        }

        public IReadOnlyList<SkillNode> Nodes => _nodes;
        public int SectorCount => _starts.Length;
        public int StartOf(int sector) => _starts[sector];

        /// <summary>Dilimin kenarına uzanan iki yolun ucu.</summary>
        private struct Arms { public int Inner, Outer, Far; }

        private void BuildSector(int sector, out Arms left, out Arms right)
        {
            ClassSkills c = _settings.Classes[sector];
            int start = _starts[sector] = Add(SkillNodeKind.Start, sector, 1.75, 0, "");

            int a = Small(sector, 2.4, -12, c.InnerLeft.Main, start);
            a = Small(sector, 3.1, -13, c.MainAttribute, a);
            a = Small(sector, 3.8, -12, c.InnerLeft.Main, a);
            int b = Small(sector, 2.4, 12, c.InnerRight.Main, start);
            b = Small(sector, 3.1, 13, c.SecondAttribute, b);
            b = Small(sector, 3.8, 12, c.InnerRight.Main, b);
            Cluster(sector, 4.75, -14.5, c.InnerLeft, a, InnerClusterRadius);
            Cluster(sector, 4.75, 14.5, c.InnerRight, b, InnerClusterRadius);

            int middle = Notable(sector, 4.5, 0, c.FirstNotable, a);
            Link(middle, b);
            middle = Small(sector, 5.35, 0, c.MainAttribute, middle);
            middle = Small(sector, 6.2, 0, c.MainAttribute, middle);
            int outer = Small(sector, 7.1, 0, c.SecondNotable.Main, middle);
            outer = Notable(sector, 8, 0, c.SecondNotable, outer);
            outer = Small(sector, 8.9, 0, c.MainAttribute, outer);

            left = Side(sector, -1, c, c.MiddleLeft, c.OuterLeft, c.LeftKeystone, middle, outer);
            right = Side(sector, 1, c, c.MiddleRight, c.OuterRight, c.RightKeystone, middle, outer);
            BuildCrown(sector, c, outer, ref left, ref right);
        }

        /// <summary>Dış kuşak: dilimin tepesindeki taç, iki yana inen kollar ve karma kümeler.</summary>
        private void BuildCrown(int sector, ClassSkills c, int outer, ref Arms left, ref Arms right)
        {
            int up = Small(sector, 9.9, 0, c.MainAttribute, outer);
            up = Small(sector, 10.9, 0, c.Crown.Main, up);
            up = Small(sector, 11.9, 0, c.Crown.Main, up);
            up = Small(sector, 12.95, 0, c.MainAttribute, up);
            int crown = Notable(sector, 13.9, 0, c.Crown, up);
            int k = Small(sector, 14.7, 0, c.CrownKeystone.Effects[0].Stat, crown);
            Link(Add(SkillNodeKind.Keystone, sector, 15.7, 0, c.CrownKeystone.Name, c.CrownKeystone.Effects), k);
            left.Far = FarSide(sector, -1, c.SecondAttribute, c.FarLeft, crown, left.Outer);
            right.Far = FarSide(sector, 1, c.SecondAttribute, c.FarRight, crown, right.Outer);
        }

        private int FarSide(int sector, int side, SkillStat attribute, SkillTheme theme, int crown, int outer)
        {
            int f = Small(sector, 10.6, side * 18, theme.Side, outer);
            f = Small(sector, 11.6, side * 18.2, theme.Main, f);
            int far = Small(sector, 12.65, side * 17.6, attribute, f);
            int anchor = Small(sector, 13.15, side * 13.5, theme.Main, far);
            int arm = Small(sector, 13.75, side * 4.4, attribute, crown);
            Link(Small(sector, 13.5, side * 9, theme.Main, arm), anchor);
            Cluster(sector, 14.45, side * 13.5, theme, anchor);
            return far;
        }

        /// <summary>Dilimin bir yarısı: iki yanal yol, iki küme ve bir büyük node.</summary>
        private Arms Side(int sector, int side, ClassSkills c, SkillTheme middleTheme, SkillTheme outerTheme, BigSkill keystone, int middle, int outer)
        {
            int count = _settings.Classes.Length;
            SkillStat neighbour = _settings.Classes[(sector + side + count) % count].MainAttribute;
            var arms = new Arms();

            int d = Small(sector, 6.55, side * 6.5, middleTheme.Main, middle);
            d = Small(sector, 6.75, side * 11.5, c.SecondAttribute, d);
            Cluster(sector, 7.75, side * 14, middleTheme, d);
            arms.Inner = Small(sector, 6.75, side * 17, neighbour, d);

            int f = Small(sector, 9.3, side * 5.5, outerTheme.Main, outer);
            int k = Small(sector, 10.3, side * 4.5, keystone.Effects[0].Stat, f);
            k = Small(sector, 11.2, side * 4.2, keystone.Effects[0].Stat, k);
            Link(Add(SkillNodeKind.Keystone, sector, 12.2, side * 4.2, keystone.Name, keystone.Effects), k);
            f = Small(sector, 9.6, side * 10.5, c.SecondAttribute, f);
            Cluster(sector, 10.85, side * 12.5, outerTheme, f);
            arms.Outer = Small(sector, 9.6, side * 16.5, neighbour, f);
            return arms;
        }

        /// <summary>Dilim ile sağındakinin arasındaki üç geçit ve ortak büyük node.</summary>
        private void BuildBorder(int sector, Arms from, Arms to)
        {
            ClassSkills here = _settings.Classes[sector], next = _settings.Classes[(sector + 1) % _settings.Classes.Length];
            int gate = Gate(sector, 6.75, here, next);
            Link(gate, from.Inner);
            Link(gate, to.Inner);
            int inner = Small(sector, 6, _half, here.SecondAttribute, gate);
            Link(Add(SkillNodeKind.Notable, sector, 5.4, _half, _settings.GateNotable,
                Notable(SkillStat.Strength), Notable(SkillStat.Dexterity), Notable(SkillStat.Intelligence)), inner);

            gate = Gate(sector, 9.6, here, next);
            Link(gate, from.Outer);
            Link(gate, to.Outer);
            int k = Small(sector, 10.5, _half, here.SharedKeystone.Effects[0].Stat, gate);
            k = Small(sector, 11.4, _half, here.SharedKeystone.Effects[1].Stat, k);
            Link(Add(SkillNodeKind.Keystone, sector, 12.4, _half, here.SharedKeystone.Name, here.SharedKeystone.Effects), k);

            gate = Gate(sector, 14.1, here, next);
            Link(gate, from.Far);
            Link(gate, to.Far);
        }

        private int Gate(int sector, double radius, ClassSkills here, ClassSkills next)
        {
            double amount = _settings.GateAttribute;
            return here.MainAttribute == next.MainAttribute
                ? Add(SkillNodeKind.Gate, sector, radius, _half, "", new SkillAmount(here.MainAttribute, amount * 2))
                : Add(SkillNodeKind.Gate, sector, radius, _half, "", new SkillAmount(here.MainAttribute, amount), new SkillAmount(next.MainAttribute, amount));
        }

        /// <summary>Dört küçük node'luk halka; ortasındaki orta node'a halkanın uzak ucundan girilir.</summary>
        private void Cluster(int sector, double radius, double angle, SkillTheme theme, int anchor, double size = ClusterRadius)
        {
            Place(sector, radius, angle, out double cx, out double cy);
            double dx = _nodes[anchor].X - cx, dy = _nodes[anchor].Y - cy, length = Math.Sqrt(dx * dx + dy * dy);
            dx *= size / length;
            dy *= size / length;
            int entry = AddAt(SkillNodeKind.Small, sector, cx + dx, cy + dy, "", Small(theme.Main));
            int one = AddAt(SkillNodeKind.Small, sector, cx - dy, cy + dx, "", Small(theme.Main));
            int two = AddAt(SkillNodeKind.Small, sector, cx + dy, cy - dx, "", Small(theme.Side));
            int far = AddAt(SkillNodeKind.Small, sector, cx - dx, cy - dy, "", Small(theme.Main));
            int centre = AddAt(SkillNodeKind.Notable, sector, cx, cy, theme.Name, Notable(theme.Main), Small(theme.Side));
            Link(anchor, entry);
            Link(entry, one);
            Link(entry, two);
            Link(one, far);
            Link(two, far);
            Link(far, centre);
        }

        private SkillAmount Small(SkillStat stat) => new SkillAmount(stat, _settings.Rule(stat).Small);
        private SkillAmount Notable(SkillStat stat) => new SkillAmount(stat, _settings.Rule(stat).Notable);

        private int Small(int sector, double radius, double angle, SkillStat stat, int from)
        {
            int id = Add(SkillNodeKind.Small, sector, radius, angle, "", Small(stat));
            Link(id, from);
            return id;
        }

        private int Notable(int sector, double radius, double angle, SkillTheme theme, int from)
        {
            int id = Add(SkillNodeKind.Notable, sector, radius, angle, theme.Name, Notable(theme.Main), Small(theme.Side));
            Link(id, from);
            return id;
        }

        private int Add(SkillNodeKind kind, int sector, double radius, double angle, string name, params SkillAmount[] effects)
        {
            Place(sector, radius, angle, out double x, out double y);
            return AddAt(kind, sector, x, y, name, effects);
        }

        private int AddAt(SkillNodeKind kind, int sector, double x, double y, string name, params SkillAmount[] effects)
        {
            _nodes.Add(new SkillNode(_nodes.Count, kind, sector, x, y, name, effects));
            return _nodes.Count - 1;
        }

        /// <summary>angle: dilimin ortasından sapma, derece, saat yönünde artı.</summary>
        private void Place(int sector, double radius, double angle, out double x, out double y)
        {
            double radians = (sector * 2 * _half + angle) * Math.PI / 180;
            x = Math.Sin(radians) * (radius + CentreGap);
            y = Math.Cos(radians) * (radius + CentreGap);
        }

        private void Link(int a, int b)
        {
            _nodes[a].LinkList.Add(b);
            _nodes[b].LinkList.Add(a);
        }
    }
}
