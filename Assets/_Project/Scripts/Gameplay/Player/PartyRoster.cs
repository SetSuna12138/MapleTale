using System.Collections.Generic;

namespace Game.Gameplay.Player
{
    // Session-local read model. Remote health is already replicated by Fusion.
    public sealed class PartyRoster
    {
        public sealed class Member
        {
            internal readonly NetworkPlayerHealth Health;
            public int Number { get; }
            public bool Ready => Health && Health.Object && Health.Object.IsValid &&
                                 !Health.HasInputAuthority && Health.Stats.MaxHp > 0;
            public int Level => Health.Stats.Level;
            public int Hp => Health.Hp;
            public int MaxHp => Health.Stats.MaxHp;
            public int Mp => Health.Mp;
            public int MaxMp => Health.Stats.MaxMp;

            internal Member(NetworkPlayerHealth health)
            {
                Health = health;
                Number = health.Object.InputAuthority.PlayerId;
            }
        }

        private readonly List<Member> _members = new(3);
        public IReadOnlyList<Member> Members => _members;

        internal void Join(NetworkPlayerHealth health)
        {
            Leave(health);
            var member = new Member(health);
            int i = 0;
            while (i < _members.Count && _members[i].Number < member.Number) i++;
            if (i < _members.Count && _members[i].Number == member.Number) _members[i] = member;
            else _members.Insert(i, member);
        }

        internal void Leave(NetworkPlayerHealth health)
        {
            for (int i = _members.Count - 1; i >= 0; i--)
                if (ReferenceEquals(_members[i].Health, health)) _members.RemoveAt(i);
        }
    }
}
