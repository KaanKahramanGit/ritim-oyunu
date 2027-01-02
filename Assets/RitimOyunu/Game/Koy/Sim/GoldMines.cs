using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Haritadaki bir yatak: altın madeni, odunluk ya da taş yatağı. Ortası tam sayıdır.</summary>
    public sealed class GoldMine
    {
        public double X { get; }
        public double Y { get; }
        public OreMine Ore { get; }

        internal GoldMine(double x, double y, int amount, Resource resource)
        {
            X = x;
            Y = y;
            Ore = new OreMine(amount, resource);
        }
    }

    /// <summary>
    /// Haritadaki altın madenleri. Yerleri bir kez, tohumdan seçilir: her başlangıç kampının yakınında birkaç tane, sonra
    /// haritaya eşit yayılmış. Her madenin yanında bir odunluk ve bir taş yatağı aranır. İnşa alanına giren yatak köyün olur;
    /// oyuncu binasını kurar ve bandını kendi bağlar.
    /// </summary>
    public sealed class GoldMines : IOreSource
    {
        /// <summary>Madenin haritadaki engeli. Köydeki 3x3 hücresi bunu her yerde örter, yanındaki hücreye bant konabilir.</summary>
        public const double Radius = 2;
        private const double Clear = 5, CompanionClear = 3, MaxRise = 1.5;

        private readonly List<GoldMine> _mines = new List<GoldMine>(), _companions = new List<GoldMine>();
        private readonly GoldSettings _settings;
        private readonly GroundMap _ground;
        private readonly WalkMap _walk;
        private uint _random;

        /// <summary>Altın madenleri.</summary>
        public IReadOnlyList<GoldMine> All => _mines;
        /// <summary>Altın madenlerinin yanındaki odunluklar ve taş yatakları.</summary>
        public IReadOnlyList<GoldMine> Companions => _companions;
        /// <summary>Hepsi.</summary>
        public IEnumerable<GoldMine> Deposits
        {
            get
            {
                foreach (GoldMine mine in _mines) yield return mine;
                foreach (GoldMine deposit in _companions) yield return deposit;
            }
        }

        /// <param name="ground">Ağaçları, kaynakları ve özel yerleri eklenmiş harita.</param>
        /// <param name="bases">Başlangıç kamplarının ortası.</param>
        public GoldMines(GroundMap ground, WalkMap walk, IReadOnlyList<GridPoint> bases, GoldSettings settings, uint seed)
        {
            _ground = ground ?? throw new ArgumentNullException(nameof(ground));
            _walk = walk ?? throw new ArgumentNullException(nameof(walk));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = seed == 0 ? 1 : seed; // xorshift sıfırdan çıkamaz

            for (int i = 0; i < settings.NearMines; i++)
                foreach (GridPoint home in bases)
                    TryAdd(settings.NearMineGold, 600, () =>
                    {
                        double angle = Next() * 2 * Math.PI, far = settings.NearFrom + Next() * (settings.NearTo - settings.NearFrom);
                        return new GridPoint(home.X + Math.Cos(angle) * far, home.Y + Math.Sin(angle) * far);
                    });
            int count = Math.Max(1, (int)(ground.Size / settings.Spread));
            double side = ground.Size / (double)count;
            for (int y = 0; y < count; y++)
            for (int x = 0; x < count; x++)
            {
                int column = x, row = y;
                // Onar onar: yazısı da dağılımı da temiz dursun
                int gold = settings.MinMineGold + (int)(Next() * (settings.MaxMineGold - settings.MinMineGold) / 10 + 0.5) * 10;
                TryAdd(gold, 60, () => new GridPoint((column + Next()) * side, (row + Next()) * side));
            }
            foreach (GoldMine mine in _mines)
            {
                AddCompanion(mine, Resource.Wood, settings.DepositWood);
                AddCompanion(mine, Resource.Stone, settings.DepositStone);
            }
        }

        public bool TryPlace(VillageGrid grid, TownMap map)
        {
            foreach (GoldMine mine in Deposits)
            {
                Cell middle = grid.CellAt(mine.X, mine.Y), corner = new Cell(middle.X - OreMine.Size / 2, middle.Y - OreMine.Size / 2);
                if (!map.Grid.Contains(corner) || !map.Grid.Contains(new Cell(corner.X + OreMine.Size - 1, corner.Y + OreMine.Size - 1))) continue;
                if (corner.X < map.CentreCorner.X + TownSettings.CentreSize && corner.X + OreMine.Size > map.CentreCorner.X &&
                    corner.Y < map.CentreCorner.Y + TownSettings.CentreSize && corner.Y + OreMine.Size > map.CentreCorner.Y) return false;
                map.AddMine(corner, mine.Ore);
            }
            return true;
        }

        private void TryAdd(int gold, int tries, Func<GridPoint> pick)
        {
            for (int i = 0; i < tries; i++)
            {
                GridPoint at = pick();
                double x = VillageWorld.Snap(at.X), y = VillageWorld.Snap(at.Y);
                if (!Fits(x, y)) continue;
                _mines.Add(new GoldMine(x, y, gold, Resource.Gold));
                return;
            }
        }

        private void AddCompanion(GoldMine mine, Resource resource, int amount)
        {
            if (amount <= 0) return;
            for (int i = 0; i < 500; i++)
            {
                double angle = Next() * 2 * Math.PI, far = _settings.CompanionFrom + Next() * (_settings.CompanionTo - _settings.CompanionFrom);
                double x = VillageWorld.Snap(mine.X + Math.Cos(angle) * far), y = VillageWorld.Snap(mine.Y + Math.Sin(angle) * far);
                bool free = true;
                foreach (GoldMine other in Deposits)
                    free &= new GridPoint(x, y).DistanceTo(new GridPoint(other.X, other.Y)) >= _settings.CompanionFrom - 1;
                if (!free || !IsFree(x, y, CompanionClear, MaxRise) ||
                    !_walk.CanLeave(x + CompanionClear, y, x - Radius, y - Radius, x + Radius, y + Radius)) continue;
                _companions.Add(new GoldMine(x, y, amount, resource));
                return;
            }
        }

        private bool Fits(double x, double y)
        {
            foreach (GoldMine other in _mines)
                if (new GridPoint(x, y).DistanceTo(new GridPoint(other.X, other.Y)) < _settings.MinGap) return false;
            return IsFree(x, y, Clear, MaxRise) && HasRoomForBase(x, y) && _walk.CanLeave(x + Clear, y, x - Radius, y - Radius, x + Radius, y + Radius);
        }

        private bool IsFree(double x, double y, double half, double maxRise) =>
            _ground.Look(x - half, y - half, x + half, y + half, out double rise) == GroundFlag.None && rise <= maxRise;

        /// <summary>Yakınında ana binaya yer olmayan maden işe yaramazdı.</summary>
        private bool HasRoomForBase(double x, double y)
        {
            for (int i = 0; i < 48; i++)
            {
                double angle = i % 16 * Math.PI / 8, far = 14 + i / 16 * 6;
                if (IsFree(VillageWorld.Snap(x + Math.Cos(angle) * far), VillageWorld.Snap(y + Math.Sin(angle) * far), 3, 1)) return true;
            }
            return false;
        }

        private double Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / 4294967296.0;
        }
    }
}
