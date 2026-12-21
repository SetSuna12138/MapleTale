using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Gameplay.Interaction;
using Game.Gameplay.Inventory;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory
    {
        [Networked] public ulong QuestStates { get; private set; }
        [Networked] public int QuestReply { get; private set; }
        [Networked] public NetworkBool RewardFull { get; private set; }

        public bool QuestReady => Object && Object.IsValid && HasInputAuthority;
        public bool IsRewardFull => RewardFull;

        public void RequestQuest(int optionId)
        {
            if (HasInputAuthority) RPC_Quest(optionId);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Quest(int optionId)
        {
            QuestReply++;
            RewardFull = false;
            if (!_health.CanAct || _serverBag == null) return;
            var tables = Services.Get<IConfigService>().Tables;
            var option = tables.TbDialogueOption.GetOrDefault(optionId);
            if (option is null || !QuestRules.TryAdvance(QuestStates, option.QuestId, option.Action, out var next) ||
                !QuestRules.Matches(option.Condition, QuestRules.Read(QuestStates, option.QuestId))) return;

            var quest = tables.TbQuest.Get(option.QuestId);
            if (!QuestRules.Unlocked(QuestStates, quest.PreviousId)) return;
            int npcId = QuestRules.Target(QuestRules.Read(QuestStates, quest.Id),
                quest.AcceptNpc, quest.SubmitNpc, quest.RewardNpc);
            if (tables.TbDialogue.Get(option.NodeId).SpeakerId != npcId) return;
            if (!InInteractionRange(npcId)) return;
            if (option.Action == "SubmitQuest" && !CanSubmit(quest.Id)) return;
            if (option.Action == "ClaimQuest")
            {
                if (!_serverBag.TryGrantReward(quest.ItemId, quest.Count, quest.GoldReward))
                {
                    RewardFull = true;
                    return;
                }
            }
            QuestStates = next;
            if (option.Action == "ClaimQuest")
            {
                RecordStat(PlayerStat.Quest, quest.Id);
                PublishInventory(BagResult.Success);
            }
            else CaptureProgress();
            if (option.Action == "AcceptQuest" && quest.Objective == "Reach") _checkingAreas = true;
        }
    }
}
