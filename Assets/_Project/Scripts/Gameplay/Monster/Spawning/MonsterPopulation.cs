using System.Collections.Generic;
using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Network;
using Game.Gameplay.Player;
using Game.Gameplay.Dialogue;
using UnityEngine;
using Rule = MapleConfig.CombatConfig.Spawn;

namespace Game.Gameplay.Combat
{
    // One host-owned population per encounter. A dead monster keeps its slot while its AI waits.
    internal sealed class MonsterPopulation
    {
        private sealed class Slot
        {
            public MonsterSpawnZone Zone;
            public Rule Rule;
            public int Cell, Sample;
            public Vector3 Home;
            public NetworkMonster Monster;

            public void Prepare(NetworkRunner runner, NetworkObject obj)
            {
                obj.GetComponent<NetworkMonster>().ConfigureSpawn(Rule.EnemyId, Rule.SafeRadius);
            }
        }

        private readonly NetworkRunner _runner;
        private readonly CellSceneManager _cells;
        private readonly NetworkObject _prefab;
        private readonly bool[] _loaded;
        private readonly List<Slot> _slots = new();
        private readonly Collider[] _hits = new Collider[1];
        private readonly int _players = LayerMask.GetMask("Player");
        private readonly IReadOnlyList<Rule> _rules;
        private readonly List<NetworkPlayerInventory> _playersWithQuests = new(4);
        private int _retry;
        internal readonly List<NetworkMonster> Active = new();

        internal MonsterPopulation(NetworkRunner runner, NetworkObject prefab)
        {
            _runner = runner;
            _cells = (CellSceneManager)runner.SceneManager;
            _prefab = prefab;
            _loaded = new bool[_cells.Route.CellCount];
            _rules = Services.Get<IConfigService>().Tables.TbSpawn.DataList;
        }

        internal void Tick()
        {
            for (int cell = 0; cell < _loaded.Length; cell++)
            {
                bool ready = _cells.IsReady(cell);
                if (ready == _loaded[cell]) continue;
                if (ready)
                {
                    var scene = _cells.LoadedScene(cell);
                    if (!scene.IsValid() || !scene.isLoaded) continue;
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var zone in root.GetComponentsInChildren<MonsterSpawnZone>())
                            if (zone.isActiveAndEnabled) AddZone(cell, zone);
                    _retry = 0;
                }
                else RemoveCell(cell);
                _loaded[cell] = ready;
            }

            if (_retry > 0) { _retry--; return; }
            _retry = _runner.TickRate - 1;
            foreach (var slot in _slots)
            {
                if (slot.Monster != null || slot.Zone == null) continue;
                if (!IsEncounterActive(slot)) continue;
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    if (!slot.Zone.Project(_runner.GetPhysicsScene(), ++slot.Sample, out var point) ||
                        !Available(slot, point)) continue;
                    var obj = _runner.Spawn(_prefab, point, Quaternion.identity, onBeforeSpawned: slot.Prepare);
                    if (obj != null)
                    {
                        slot.Home = point;
                        slot.Monster = obj.GetComponent<NetworkMonster>();
                        Active.Add(slot.Monster);
                    }
                    break;
                }
            }
        }

        private bool IsEncounterActive(Slot slot)
        {
            int questId = slot.Zone.RequiredQuest;
            if (questId == 0) return true;
            _playersWithQuests.Clear();
            _runner.GetAllBehaviours(_playersWithQuests);
            foreach (var player in _playersWithQuests)
                if (player && player.Object && player.Object.IsValid &&
                    QuestRules.Read(player.QuestStates, questId) == QuestStage.Active) return true;
            return false;
        }

        private void AddZone(int cell, MonsterSpawnZone zone)
        {
            int before = _slots.Count;
            for (int i = 0; i < _rules.Count; i++)
            {
                var row = _rules[i];
                if (row.ZoneId != zone.ZoneId) continue;
                for (int n = 0; n < row.Count; n++)
                    _slots.Add(new Slot { Zone = zone, Rule = row, Cell = cell, Sample = _slots.Count - before });
            }
            if (_slots.Count == before)
                Debug.LogWarning($"No Spawn.xlsx rows for zone {zone.ZoneId}", zone);
        }

        private bool Available(Slot slot, Vector3 point)
        {
            if (_cells.Route.CellAt(point.z) != slot.Cell) return false;
            foreach (var other in _slots)
            {
                if (other.Monster == null) continue;
                if (!SpawnRules.Separated((point - other.Home).sqrMagnitude,
                    slot.Rule.Spacing, other.Rule.Spacing)) return false;
            }
            var physics = _runner.GetPhysicsScene();
            return physics.OverlapSphere(point, slot.Rule.SafeRadius, _hits, _players,
                       QueryTriggerInteraction.Ignore) == 0 &&
                   physics.OverlapBox(point, Vector3.one * 0.49f, _hits, Quaternion.identity,
                       (1 << 0) | (1 << 9), QueryTriggerInteraction.Ignore) == 0;
        }

        private void RemoveCell(int cell)
        {
            for (int i = _slots.Count - 1; i >= 0; i--)
            {
                var slot = _slots[i];
                if (slot.Cell != cell) continue;
                _slots.RemoveAt(i);
                Active.Remove(slot.Monster);
                if (slot.Monster != null && slot.Monster.Object != null && slot.Monster.Object.IsValid)
                    _runner.Despawn(slot.Monster.Object);
            }
        }
    }
}
