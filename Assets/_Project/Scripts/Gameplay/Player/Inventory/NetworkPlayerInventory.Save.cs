using System;
using System.IO;
using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Inventory;
using UnityEngine;
using Log = Game.Foundation.Log;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerInventory : IAfterSpawned
    {
        private IPlayerSaveStore _store;
        private PlayerData _snapshot;
        private bool _dirty;
        private float _retryAt;

        // All components, including health and its attribute model, are ready here.
        public void AfterSpawned()
        {
            if (!HasStateAuthority) return;
            try
            {
                string id = Object.InputAuthority == Runner.LocalPlayer ? Services.Get<IAccountService>().Selected.SaveKey :
                    new Guid(Runner.GetPlayerConnectionToken(Object.InputAuthority)).ToString("N");
                var store = new SqlitePlayerSaveStore(SqlitePlayerSaveStore.DatabasePath, Path.Combine(Application.persistentDataPath, "Saves"), id);
                var data = store.Load(ValidateAndRestore);
                if (data != null)
                {
                    _health.RestoreProgress(data.Experience);
                    QuestStates = data.QuestStates;
                    for (int i = 0; i < 32; i++) ObjectiveCounts.Set(i, data.Objectives[i]);
                    ObjectiveVersion++;
                    _checkingAreas = true;
                }
                else _serverBag.Seed();
                if (store.Recovered) Log.Warn("[Save] Recovered player from backup.");
                _store = store;
                _snapshot = data ?? new PlayerData { PlayerId = id, Objectives = new int[32] };
                InitializeAchievements();
                _health.ProgressChanged += CaptureProgress;
                PublishInventory(BagResult.Success);
            }
            catch (Exception ex)
            {
                Log.Error($"[Save] Read failed. Saving disabled for this character. {ex.Message}");
                _store = null;
                _achievements = null;
                _dirty = false;
                _serverBag = new InventoryService(Services.Get<IConfigService>(), GroceryShop.StartingGold);
                _serverBag.Seed();
                PublishInventory(BagResult.Success);
            }
            RefreshInventory();
        }

        private bool ValidateAndRestore(PlayerData data)
        {
            if (data.Objectives?.Length != 32) return false;
            foreach (int count in data.Objectives) if (count < 0) return false;
            foreach (var q in Services.Get<IConfigService>().Tables.TbQuest.DataList)
                if (data.Objectives[q.Id - 1] > q.Required) return false;
            return _serverBag.Restore(data, _health.Attributes);
        }

        private void CaptureProgress()
        {
            if (_store == null) return;
            if (SyncMilestones()) PublishAchievements();
            _serverBag.Capture(_snapshot);
            _snapshot.Level = _health.Stats.Level;
            _snapshot.Experience = _health.Experience;
            _snapshot.QuestStates = QuestStates;
            for (int i = 0; i < 32; i++) _snapshot.Objectives[i] = ObjectiveCounts[i];
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (_dirty && Time.unscaledTime >= _retryAt) FlushProgress();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) FlushProgress();
        }

        private void OnApplicationQuit() => FlushProgress();
        private void OnDisable() => FlushProgress();

        private void FlushProgress()
        {
#if UNITY_EDITOR
            if (TestSession) return;
#endif
            if (!_dirty || _store == null) return;
            try
            {
                _store.Save(_snapshot);
                _dirty = false;
            }
            catch (Exception ex)
            {
                _retryAt = Time.unscaledTime + 5;
                Log.Error($"[Save] Write failed. {ex.Message}");
            }
        }
    }
}
