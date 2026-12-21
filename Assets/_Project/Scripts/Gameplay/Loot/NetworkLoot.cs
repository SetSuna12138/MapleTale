using Fusion;
using Game.Core;
using Game.Core.Config;
using Game.Gameplay.Combat;
using Game.Gameplay.Player;
using Game.Gameplay.Inventory;
using UnityEngine;

namespace Game.Gameplay.Loot
{
    public struct GroundDrop : INetworkStruct
    {
        public int Token;
        public int ItemId;
        public int Count;
        public Vector3 Position;
        public TickTimer Expiry;
    }

    [RequireComponent(typeof(NetworkMonster))]
    public sealed class NetworkLoot : NetworkBehaviour
    {
        [Networked, Capacity(DropRules.Capacity)]
        private NetworkArray<GroundDrop> Drops => default;
        [Networked] private int Sequence { get; set; }

        private NetworkMonster _monster;
        private IConfigService _config;
        private readonly GroundLootIcon[] _markers = new GroundLootIcon[DropRules.Capacity];
        [SerializeField] private Sprite _pouch;
        private Camera _camera;

        public override void Spawned()
        {
            _config = Services.Get<IConfigService>();
            _monster = GetComponent<NetworkMonster>();
            if (HasStateAuthority) _monster.Defeated += RollDrops;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || Sequence == 0) return;
            for (int i = 0; i < Drops.Length; i++)
            {
                var drop = Drops[i];
                if (drop.Token != 0 && drop.Expiry.Expired(Runner)) Drops.Set(i, default);
            }
        }

        private void RollDrops(ICombatant killer)
        {
            if (!HasStateAuthority || !(killer is NetworkPlayerHealth)) return;
            int index = 0;
            var enemy = _config.Tables.TbEnemy.Get(_monster.EnemyId);
            int gold = enemy.GoldReward;
            if (gold > 0) SpawnDrop(index++, DropRules.GoldId, gold, 60f);
            var rules = _config.Tables.TbDrop.DataList;
            for (int i = 0; i < rules.Count; i++)
            {
                var row = rules[i];
                if (row.EnemyId != _monster.EnemyId ||
                    !DropRules.Rolls(row.Chance, Random.Range(0, DropRules.Scale))) continue;
                SpawnDrop(index++, row.ItemId, Random.Range(row.MinCount, row.MaxCount + 1), row.Lifetime);
            }
        }

        private void SpawnDrop(int index, int itemId, int count, float lifetime)
        {
            int slot = FreeSlot();
            if (slot < 0) return;
            float angle = index * 2.399963f;
            var point = transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.55f;
            if (Runner.GetPhysicsScene().Raycast(point + Vector3.up, Vector3.down, out var hit,
                3f, (1 << 0) | (1 << 12), QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.7f)
                point.y = hit.point.y + 0.23f;
            else
                point = transform.position;

            Sequence = Sequence == int.MaxValue ? 1 : Sequence + 1;
            Drops.Set(slot, new GroundDrop
            {
                Token = Sequence, ItemId = itemId, Position = point,
                Count = count,
                Expiry = TickTimer.CreateFromSeconds(Runner, lifetime)
            });
        }

        private int FreeSlot()
        {
            for (int i = 0; i < Drops.Length; i++)
            {
                var drop = Drops[i];
                if (drop.Token == 0 || drop.Expiry.Expired(Runner)) return i;
            }
            return -1;
        }

        internal bool FindNearest(Vector3 origin, ref float best, out GroundDrop found)
        {
            found = default;
            for (int i = 0; i < Drops.Length; i++)
            {
                var drop = Drops[i];
                if (drop.Token == 0 || drop.Expiry.Expired(Runner)) continue;
                float distance = (origin - drop.Position).sqrMagnitude;
                if (distance > best) continue;
                found = drop;
                best = distance;
            }
            return found.Token != 0;
        }

        internal void Claim(NetworkPlayerInventory bag, int token)
        {
            if (!HasStateAuthority || bag == null || bag.Runner != Runner || token == 0) return;
            for (int i = 0; i < Drops.Length; i++)
            {
                var drop = Drops[i];
                if (drop.Token != token) continue;

                // Host RPCs run serially. Consume only after the whole stack fits.
                if (bag.TryCollect(drop, token)) Drops.Set(i, default);
                return;
            }
        }

        public override void Render()
        {
            for (int i = 0; i < Drops.Length; i++)
            {
                var drop = Drops[i];
                var marker = _markers[i];
                if (drop.Token == 0 || drop.Expiry.Expired(Runner))
                {
                    marker?.Release();
                    continue;
                }

                marker ??= _markers[i] = new GroundLootIcon(transform, _pouch);
                if (marker.Token != drop.Token)
                {
                    bool gold = drop.ItemId == DropRules.GoldId;
                    string path = gold ? DropRules.GoldIcon : _config.Tables.TbItem.GetOrDefault(drop.ItemId)?.Icon;
                    marker.Bind(drop.Token, gold, path);
                }
                if (!_camera || !_camera.isActiveAndEnabled) _camera = Camera.main;
                marker.Present(drop.Position, _camera ? _camera.transform.rotation : Quaternion.identity);
            }
        }

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_monster != null) _monster.Defeated -= RollDrops;
            foreach (var marker in _markers) marker?.Release();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            Unsubscribe();
        }
    }
}
