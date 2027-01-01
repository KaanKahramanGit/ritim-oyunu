using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Skill.Sim
{
    public enum HeroAction
    {
        /// <summary>Value: kaç seviye. Yalnız deneme düğmesi verir; oyunda seviye GainXp ile gelir.</summary>
        GainLevels,
        /// <summary>Boş ulti puanını harcar.</summary>
        RankUltimate,
        /// <summary>Value: 0 ya da 1. Ustalaşan yeteneğin hangi halinin kullanılacağı; sonradan değiştirilebilir.</summary>
        ChooseMastery,
        /// <summary>Value: karakter. Seviye oyuncunundur, ulti derecesi ve ustalık karakterindir.</summary>
        SelectClass,
        /// <summary>Yeni koşu: herkes yine 1. seviyeden başlar.</summary>
        NewRun,
        /// <summary>Value: toplanan tecrübe. Oyuncunun tuşu değildir, tecrübe topunu alınca kurallar yollar.</summary>
        GainXp
    }

    /// <summary>Bir oyuncunun seviye girdisi. Ağdan da aynı biçimde gelecek.</summary>
    public readonly struct HeroCommand
    {
        public readonly int Tick;
        public readonly int Player;
        public readonly HeroAction Action;
        public readonly int Value;

        public HeroCommand(int tick, int player, HeroAction action, int value = 0)
        {
            Tick = tick;
            Player = player;
            Action = action;
            Value = value;
        }
    }

    /// <summary>Oyuncuların koşu içindeki seviyesi, pasifi, açılan yetenekleri ve ulti dereceleri.</summary>
    public sealed class HeroSim
    {
        private sealed class Player
        {
            public int Class;
            public int Level = 1;
            public int Xp; // bu seviyede biriken
            public readonly Dictionary<int, int> ExtraRanks = new Dictionary<int, int>();
            public readonly Dictionary<int, int> Masteries = new Dictionary<int, int>();
        }

        private readonly HeroSettings _settings;
        private readonly List<Player> _players = new List<Player>();
        private readonly List<HeroCommand> _commands = new List<HeroCommand>();
        private readonly List<int> _changed = new List<int>();

        public HeroSim(HeroSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (settings.XpPerLevel <= 0) throw new ArgumentException("İlk seviye tecrübe istemeli.", nameof(settings));
            if (settings.UnlockLevels.Length != HeroSettings.AbilityCount) throw new ArgumentException("Her yetenek tuşunun bir açılma seviyesi olmalı.", nameof(settings));
            foreach (HeroKit kit in settings.Kits)
                if (kit.Abilities.Length != HeroSettings.AbilityCount) throw new ArgumentException("Her karakterin dört yeteneği olmalı: " + kit.PassiveName, nameof(settings));
            foreach (HeroKit kit in settings.Kits)
                if (kit.Masteries == null || kit.Masteries.Length != 2) throw new ArgumentException("Ustalığın iki hali olmalı: " + kit.PassiveName, nameof(settings));
            foreach (HeroKit kit in settings.Kits)
                if (kit.Forms.Length != 0 && kit.Forms.Length != 2) throw new ArgumentException("Dönüşen karakterin iki bedeni olmalı: " + kit.PassiveName, nameof(settings));
        }

        /// <summary>Sıradaki adımın numarası.</summary>
        public int Tick { get; private set; }
        /// <summary>Son adımda seviyesi, karakteri ya da ultisi değişen oyuncular.</summary>
        public IReadOnlyList<int> Changed => _changed;

        public int AddPlayer(int classIndex)
        {
            _settings.KitOf(classIndex);
            _players.Add(new Player { Class = classIndex });
            return _players.Count - 1;
        }

        /// <summary>Oyuncuyu sıfırdan başlatır: odaya giren, boşalan yeri tertemiz bulur.</summary>
        public void ResetPlayer(int player, int classIndex)
        {
            _settings.KitOf(classIndex);
            _players[player] = new Player { Class = classIndex };
            _commands.RemoveAll(c => c.Player == player);
        }

        public HeroKit Kit(int player) => _settings.KitOf(_players[player].Class);
        public int Level(int player) => _players[player].Level;
        /// <summary>Bu seviyede biriken tecrübe; son seviyede 0.</summary>
        public int Xp(int player) => _players[player].Xp;
        /// <summary>Sıradaki seviye için gereken; son seviyede 0.</summary>
        public int XpToNext(int player) => Level(player) >= _settings.MaxLevel ? 0 : _settings.XpPerLevel + (Level(player) - 1) * _settings.XpGrowth;

        /// <summary>Online, misafir: seviyeyi ve tecrübeyi oda sahibi söyler. Seviye değiştiyse true.</summary>
        public bool Mirror(int player, int level, int xp)
        {
            Player p = _players[player];
            bool changed = p.Level != level;
            p.Level = Math.Max(1, Math.Min(_settings.MaxLevel, level));
            p.Xp = xp;
            return changed;
        }

        public bool IsOpen(int player, int slot) => Level(player) >= _settings.UnlockLevels[slot];

        /// <summary>Ultinin derecesi: açılmadıysa 0, açılınca 1.</summary>
        public int UltimateRank(int player)
        {
            if (!IsOpen(player, HeroSettings.Ultimate)) return 0;
            Player p = _players[player];
            return 1 + (p.ExtraRanks.TryGetValue(p.Class, out int extra) ? extra : 0);
        }

        /// <summary>Harcanmamış ulti puanı.</summary>
        public int UltimatePoints(int player) =>
            IsOpen(player, HeroSettings.Ultimate) ? EarnedRanks(Level(player)) - UltimateRank(player) : 0;

        public bool CanChooseMastery(int player) => Level(player) >= _settings.MasteryLevel;

        /// <summary>Seçilen ustalık; seçilmediyse -1 ve yetenek ilk halindedir.</summary>
        public int Mastery(int player)
        {
            Player p = _players[player];
            return p.Masteries.TryGetValue(p.Class, out int option) ? option : -1;
        }

        /// <summary>Tuştaki yeteneğin şu anki hali.</summary>
        public AbilitySettings Ability(int player, int slot)
        {
            HeroKit kit = Kit(player);
            return slot == kit.MasterySlot && Mastery(player) >= 0 ? kit.Masteries[Mastery(player)] : kit.Abilities[slot];
        }

        public int MaxUltimateRank => EarnedRanks(_settings.MaxLevel);

        private int EarnedRanks(int level) =>
            1 + Math.Max(0, level - _settings.UnlockLevels[HeroSettings.Ultimate]) / Math.Max(1, _settings.LevelsPerUltimatePoint);

        /// <summary>Pasifin bu seviyedeki toplamı.</summary>
        public SkillAmount[] Passive(int player)
        {
            SkillAmount[] each = Kit(player).PassivePerLevel;
            var sum = new SkillAmount[each.Length];
            for (int i = 0; i < sum.Length; i++) sum[i] = new SkillAmount(each[i].Stat, each[i].Value * Level(player));
            return sum;
        }

        /// <summary>Atlanan seviyelerin verdiği en çok can; 1. seviyede 0.</summary>
        public double LevelHealth(int player) => (Level(player) - 1) * _settings.HealthPerLevel;
        /// <summary>Atlanan seviyelerin en çok manaya eklediği.</summary>
        public double LevelMana(int player) => (Level(player) - 1) * _settings.ManaPerLevel;

        /// <summary>Yeteneklerin tuşlara oturmuş hali. totals: ağaç ve pasif birlikte.</summary>
        public AbilitySlot[] Slots(int player, SkillTotals totals)
        {
            var slots = new AbilitySlot[HeroSettings.AbilityCount];
            HeroForm[] forms = Kit(player).Forms;
            AbilitySettings Turned(int form, int slot) => form < forms.Length && slot < forms[form].Abilities.Length ? forms[form].Abilities[slot] : null;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new AbilitySlot(Ability(player, i), IsOpen(player, i), Power(player, i, totals), totals.Scale(SkillStat.SkillRecharge), Kit(player).Abilities[i], Turned(0, i), Turned(1, i));
            return slots;
        }

        private double Power(int player, int slot, SkillTotals totals)
        {
            double percent = Math.Max(0, Level(player) - _settings.UnlockLevels[slot]) * _settings.PowerPerLevel;
            double power = totals.Scale(SkillStat.SkillPower);
            if (slot == HeroSettings.Ultimate)
            {
                percent += Math.Max(0, UltimateRank(player) - 1) * _settings.PowerPerRank;
                power *= totals.Scale(SkillStat.UltimatePower);
            }
            return power * (1 + percent / 100);
        }

        /// <summary>Komutu sıradaki adıma ekler. Geçmiş ya da gelecek adımın komutu kabul edilmez.</summary>
        public bool Submit(HeroCommand command)
        {
            if (command.Tick != Tick || command.Player < 0 || command.Player >= _players.Count) return false;
            _commands.Add(command);
            return true;
        }

        public void Step()
        {
            _changed.Clear();
            foreach (HeroCommand command in _commands)
                if (Apply(command) && !_changed.Contains(command.Player)) _changed.Add(command.Player);
            _commands.Clear();
            Tick++;
        }

        private bool Apply(HeroCommand command)
        {
            Player player = _players[command.Player];
            switch (command.Action)
            {
                case HeroAction.GainLevels:
                    if (command.Value <= 0 || player.Level >= _settings.MaxLevel) return false;
                    player.Level = (int)Math.Min(_settings.MaxLevel, (long)player.Level + command.Value);
                    if (player.Level == _settings.MaxLevel) player.Xp = 0;
                    return true;
                case HeroAction.GainXp:
                    if (command.Value <= 0 || player.Level >= _settings.MaxLevel) return false;
                    player.Xp = (int)Math.Min(int.MaxValue / 2, (long)player.Xp + command.Value);
                    int before = player.Level;
                    while (player.Level < _settings.MaxLevel && player.Xp >= XpToNext(command.Player))
                    {
                        player.Xp -= XpToNext(command.Player);
                        player.Level++;
                    }
                    if (player.Level >= _settings.MaxLevel) player.Xp = 0;
                    return player.Level != before;
                case HeroAction.RankUltimate:
                    if (UltimatePoints(command.Player) <= 0) return false;
                    player.ExtraRanks[player.Class] = UltimateRank(command.Player);
                    return true;
                case HeroAction.ChooseMastery:
                    if (!CanChooseMastery(command.Player) || command.Value < 0 || command.Value > 1 || Mastery(command.Player) == command.Value) return false;
                    player.Masteries[player.Class] = command.Value;
                    return true;
                case HeroAction.SelectClass:
                    if (!Array.Exists(_settings.Kits, k => k.Class == command.Value)) return false;
                    player.Class = command.Value;
                    return true;
                case HeroAction.NewRun:
                    player.Level = 1; player.Xp = 0;
                    player.ExtraRanks.Clear();
                    player.Masteries.Clear();
                    return true;
                default: return false;
            }
        }
    }
}
