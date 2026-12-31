using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Skill.Sim
{
    public enum SkillAction
    {
        /// <summary>Value: node.</summary>
        Take,
        /// <summary>Value: node.</summary>
        Refund,
        RefundAll,
        /// <summary>Value: karakter. Her karakterin puanı ve node'ları ayrı durur.</summary>
        SelectClass,
        /// <summary>GEÇİCİ: deneme puanı.</summary>
        GrantTrialPoints
    }

    /// <summary>Bir oyuncunun ağaçtaki girdisi. Ağdan da aynı biçimde gelecek.</summary>
    public readonly struct SkillCommand
    {
        public readonly int Tick;
        public readonly int Player;
        public readonly SkillAction Action;
        public readonly int Value;

        public SkillCommand(int tick, int player, SkillAction action, int value = 0)
        {
            Tick = tick;
            Player = player;
            Action = action;
            Value = value;
        }
    }

    /// <summary>Oyuncuların ağaçları. Dünya saatinin her tikinde bir kez Step çağrılır.</summary>
    public sealed class SkillSim
    {
        private sealed class Player
        {
            public SkillBuild Current;
            public readonly Dictionary<int, SkillBuild> Builds = new Dictionary<int, SkillBuild>();
        }

        private readonly SkillSettings _settings;
        private readonly List<Player> _players = new List<Player>();
        private readonly List<SkillCommand> _commands = new List<SkillCommand>();
        private readonly List<int> _changed = new List<int>();

        public SkillSim(SkillSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Tree = new SkillTree(settings);
        }

        public SkillTree Tree { get; }
        /// <summary>Sıradaki adımın numarası.</summary>
        public int Tick { get; private set; }
        /// <summary>Son adımda toplamı değişen oyuncular.</summary>
        public IReadOnlyList<int> Changed => _changed;

        public int AddPlayer(int classIndex)
        {
            var player = new Player();
            Select(player, classIndex);
            _players.Add(player);
            return _players.Count - 1;
        }

        /// <summary>Oyuncuyu sıfırdan başlatır: odaya giren, boşalan yeri tertemiz bulur.</summary>
        public void ResetPlayer(int player, int classIndex)
        {
            _players[player] = new Player();
            Select(_players[player], classIndex);
            _commands.RemoveAll(c => c.Player == player);
        }

        /// <summary>Oyuncunun şu anki karakterinin ağacı.</summary>
        public SkillBuild Build(int player) => _players[player].Current;

        /// <summary>Komutu sıradaki adıma ekler. Geçmiş ya da gelecek adımın komutu kabul edilmez.</summary>
        public bool Submit(SkillCommand command)
        {
            if (command.Tick != Tick || command.Player < 0 || command.Player >= _players.Count) return false;
            _commands.Add(command);
            return true;
        }

        public void Step()
        {
            _changed.Clear();
            foreach (SkillCommand command in _commands)
                if (Apply(_players[command.Player], command) && !_changed.Contains(command.Player)) _changed.Add(command.Player);
            _commands.Clear();
            Tick++;
        }

        private bool Apply(Player player, SkillCommand command)
        {
            switch (command.Action)
            {
                case SkillAction.Take: return player.Current.Take(command.Value);
                case SkillAction.Refund: return player.Current.Refund(command.Value);
                case SkillAction.RefundAll:
                    player.Current.RefundAll();
                    return true;
                case SkillAction.SelectClass:
                    if (!Array.Exists(_settings.Classes, c => c.Class == command.Value)) return false;
                    Select(player, command.Value);
                    return true;
                case SkillAction.GrantTrialPoints:
                    player.Current.Grant(_settings.TrialPoints);
                    return true;
                default: return false;
            }
        }

        private void Select(Player player, int classIndex)
        {
            if (!player.Builds.TryGetValue(classIndex, out SkillBuild build))
                player.Builds[classIndex] = build = new SkillBuild(Tree, _settings, classIndex);
            player.Current = build;
        }
    }
}
