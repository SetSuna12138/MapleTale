#if UNITY_EDITOR
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Dialogue;
using Game.Network;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory
    {
        public enum TestAction { None, Quest, Bridge, Level, Bag }
        private TestAction _testAction;
        private QuestStage _testStage;
        private int _testId, _testCount;
        public bool TestSession { get; private set; }
        public string TestMessage { get; private set; }
        public bool CanTest => QuestReady && HasStateAuthority && _health && _health.CanAct &&
            _serverBag != null && _localBag != null && _testAction == TestAction.None;

        public void QueueTest(TestAction action, int id = 0, QuestStage stage = QuestStage.Active, int count = 0)
        {
            if (!CanTest) return;
            _testAction = action;
            _testStage = stage;
            _testId = action == TestAction.Bridge ? 10 : id;
            _testCount = count;
            TestMessage = "等待主机模拟帧";
        }

        private void ApplyTestAction()
        {
            var action = _testAction;
            _testAction = TestAction.None;
            if (!CanTest) { TestMessage = "当前无法操作，已取消"; return; }
            if (!TestSession)
            {
                FlushProgress();
                if (_dirty) { TestMessage = "原进度尚未保存，已取消"; return; }
                TestSession = true;
            }
            TestMessage = "已执行临时测试操作";
            if (action == TestAction.Level) { _localBag.TestLevelUp?.Invoke(); return; }
            if (action == TestAction.Bag) { _localBag.FillTestBag?.Invoke(); return; }

            var table = Services.Get<IConfigService>().Tables.TbQuest;
            var selected = table.GetOrDefault(_testId);
            if (selected is null || _testId < 1 || _testId > 32) { TestMessage = "任务不存在"; return; }
            // 先补齐上游，再清除因本次回退而失去前置的后续任务，保留无关支线。
            var previous = selected.PreviousId;
            for (int depth = 0; previous > 0 && depth < 32; depth++)
            {
                var parent = table.Get(previous);
                SetTestStage(previous, QuestStage.Rewarded, parent.Required);
                previous = parent.PreviousId;
            }
            int count = _testStage == QuestStage.Active ? System.Math.Clamp(_testCount, 0, selected.Required) :
                _testStage == QuestStage.Available ? 0 : selected.Required;
            SetTestStage(_testId, _testStage, count);
            foreach (var q in table.DataList)
            {
                int ancestor = q.PreviousId;
                for (int depth = 0; ancestor > 0 && depth < 32; depth++)
                {
                    if (ancestor == _testId && _testStage != QuestStage.Rewarded)
                    {
                        SetTestStage(q.Id, QuestStage.Available, 0);
                        break;
                    }
                    ancestor = table.Get(ancestor).PreviousId;
                }
            }
            _checkingAreas = true;
            RewardFull = false;
            ObjectiveVersion++;
            QuestReply++;
            if (action == TestAction.Bridge && Runner.SceneManager is CellSceneManager scenes && scenes.State)
            {
                scenes.State.RearmForTest(BridgeSequenceController.SequenceId);
                TestMessage = "急信已接取，走到入口吊桥中段可触发全队演出";
            }
        }

        private void SetTestStage(int id, QuestStage stage, int count)
        {
            int shift = 2 * (id - 1);
            QuestStates = (QuestStates & ~(3UL << shift)) | ((ulong)stage << shift);
            ObjectiveCounts.Set(id - 1, count);
        }
    }
}
#endif
