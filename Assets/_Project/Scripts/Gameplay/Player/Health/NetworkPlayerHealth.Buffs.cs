using Fusion;
using Game.Gameplay.Buffs;
using Game.Gameplay.Combat;
using Game.Gameplay.Attributes;
using MapleConfig.CombatConfig;

namespace Game.Gameplay.Player
{
    public struct BuffState : INetworkStruct
    {
        public int Id, EndTick, NextPulse;
        public NetworkId Source;
    }

    public sealed partial class NetworkPlayerHealth
    {
        private TbBuff _buffTable;

        internal void ApplySkillEffects(int skillId, NetworkMonster attacker = null)
        {
            if (!HasStateAuthority || !CanAct) return;
            var rows = _buffTable.DataList;
            int now = Runner.Tick.Raw;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.SkillId != skillId) continue;
                var slot = BuffRules.Slot(row.Kind);
                var previous = Effects[(int)slot];
                bool refresh = previous.Id == row.Id && !BuffRules.Expired(now, previous.EndTick);
                Effects.Set((int)slot, new BuffState
                {
                    Id = row.Id,
                    EndTick = unchecked(now + row.DurationTicks),
                    NextPulse = BuffRules.NextPulse(now, row.IntervalTicks, refresh, previous.NextPulse),
                    Source = attacker == null ? default : attacker.Object.Id
                });
                if (refresh) continue;
                var modifiers = BuffRules.Modifiers(slot, row.Amount);
                if (modifiers.Length != 0)
                    ReplaceModifiers(ModifierSource.Buff, (int)slot, modifiers);
            }
        }

        internal void TickEffects()
        {
            if (!HasStateAuthority || IsDowned || RoundEnded) return;
            int now = Runner.Tick.Raw;
            for (int i = 0; i < Effects.Length; i++)
            {
                var state = Effects[i];
                if (state.Id == 0) continue;
                var row = _buffTable.Get(state.Id);
                if (BuffRules.Due(now, state.EndTick, state.NextPulse, row.IntervalTicks))
                {
                    // 保留原到期时间，跳过演出期间的脉冲，避免恢复时逐 tick 补扣。
                    if (!IsSequenceActive)
                    {
                        int before = Hp;
                        Hp = BuffRules.Pulse(Hp, Stats.MaxHp, row.Amount, (BuffSlot)i);
                        if (Hp < before) MarkHurt(false);
                    }
                    if (Hp == 0)
                    {
                        NetworkMonster attacker = null;
                        if (Runner.TryFindObject(state.Source, out var source))
                            source.TryGetComponent(out attacker);
                        Down(attacker);
                        return;
                    }
                    state.NextPulse = unchecked(state.NextPulse + row.IntervalTicks);
                    Effects.Set(i, state);
                }
                if (BuffRules.Expired(now, state.EndTick)) RemoveEffect(i);
            }
        }

        private void RemoveEffect(int index)
        {
            Effects.Set(index, default);
            RemoveModifiers(ModifierSource.Buff, index);
        }

        private void ClearEffects()
        {
            for (int i = 0; i < Effects.Length; i++)
                if (Effects[i].Id != 0) RemoveEffect(i);
        }

        internal void PresentEffects(CharacterStats stats)
        {
            for (int i = 0; i < Effects.Length; i++)
            {
                var state = Effects[i];
                int remaining = unchecked(state.EndTick - Runner.Tick.Raw);
                int seconds = state.Id == 0 || remaining <= 0 ? 0 : (remaining - 1) / Runner.TickRate + 1;
                stats.SyncEffect(i, seconds == 0 ? null : _buffTable.Get(state.Id).Name, seconds,
                    seconds == 0 ? 0 : state.Id);
            }
        }
    }
}
