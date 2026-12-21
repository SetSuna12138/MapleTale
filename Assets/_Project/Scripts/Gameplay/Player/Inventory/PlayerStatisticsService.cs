using System;
using System.Collections.Generic;

namespace Game.Gameplay.Player
{
    // Codes are persisted. Never renumber an existing stat.
    public enum PlayerStat { Kill = 1, Talk = 2, Level = 3, Quest = 4, Buy = 5, Sell = 6, Collect = 7, Equip = 8 }

    public sealed class PlayerStatisticsService
    {
        private readonly Dictionary<(PlayerStat Stat, int Target), int> _values = new(64);
        private readonly Dictionary<PlayerStat, int> _distinct = new(8);

        public PlayerStatisticsService(int[] saved)
        {
            if (saved == null) return;
            for (int i = 0; i < saved.Length; i += 3)
            {
                var stat = (PlayerStat)saved[i];
                int target = saved[i + 1], value = saved[i + 2];
                _values.Add((stat, target), value);
                if (target > 0 && value > 0) AddDistinct(stat);
            }
        }

        public int Read(PlayerStat stat, int target = 0) =>
            _values.TryGetValue((stat, target), out int value) ? value : 0;

        public int Distinct(PlayerStat stat) => _distinct.TryGetValue(stat, out int value) ? value : 0;

        private void AddDistinct(PlayerStat stat) => _distinct[stat] = Distinct(stat) + 1;

        public bool Record(PlayerStat stat, int target, int amount)
        {
            if (amount <= 0 || target < 0) return false;
            if (stat == PlayerStat.Level || stat == PlayerStat.Equip)
            {
                if (amount <= Read(stat)) return false;
                _values[(stat, 0)] = amount;
                return true;
            }
            if (target > 0)
            {
                int old = Read(stat, target);
                if (stat == PlayerStat.Quest && old > 0) return false;
                if (old == 0) AddDistinct(stat);
                _values[(stat, target)] = old + Math.Min(amount, int.MaxValue - old);
            }
            int total = Read(stat);
            _values[(stat, 0)] = total + Math.Min(amount, int.MaxValue - total);
            return true;
        }

        public int[] Capture(int[] buffer)
        {
            if (buffer == null || buffer.Length != _values.Count * 3) buffer = new int[_values.Count * 3];
            int i = 0;
            foreach (var pair in _values)
            {
                buffer[i++] = (int)pair.Key.Stat;
                buffer[i++] = pair.Key.Target;
                buffer[i++] = pair.Value;
            }
            return buffer;
        }
    }
}
