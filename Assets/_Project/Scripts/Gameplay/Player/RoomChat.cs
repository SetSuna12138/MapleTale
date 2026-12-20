using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed class RoomChat
    {
        public const int Limit = 80;
        public readonly struct Line
        {
            public readonly bool System;
            public readonly string Message;
            public Line(bool system, string message) { System = system; Message = message; }
        }

        private readonly List<Line> _history = new(100);
        private NetworkPlayerHealth _owner;
        private float _nextSend;
        public IReadOnlyList<Line> History => _history;
        public event Action Changed;

        internal void Bind(NetworkPlayerHealth player) => _owner = player;
        internal void Unbind(NetworkPlayerHealth player)
        {
            if (_owner == player) _owner = null;
        }

        public bool Send(string value)
        {
            string message = Clean(value);
            if (message.Length == 0) return false;
            if (!_owner || !_owner.Object || !_owner.Object.IsValid || !_owner.HasInputAuthority)
            {
                Add(true, "角色尚未就绪，请稍后再试。");
                return false;
            }
            if (Time.unscaledTime < _nextSend) return false;
            _nextSend = Time.unscaledTime + 0.6f;
            _owner.SendTeamMessage(message);
            return true;
        }

        internal void Add(bool system, string message)
        {
            if (_history.Count == 100) _history.RemoveAt(0);
            _history.Add(new Line(system, message));
            Changed?.Invoke();
        }

        internal static string Clean(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > Limit) return string.Empty;
            var text = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsControl(c) || c == '\u2028' || c == '\u2029') text.Append(' ');
                else if (c == '<') text.Append('＜');
                else if (c == '>') text.Append('＞');
                else text.Append(c);
            }
            return text.ToString().Trim();
        }
    }
}
