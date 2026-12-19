using Fusion;
using Game.Gameplay.Attributes;
using Game.Gameplay.Player;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        public string DisplayName => _enemy?.Name;
        public int MaxHp => _enemy?.MaxHp ?? 0;
        public int DisplayHp => _lastRenderedHp;

        private void ConfigureAttackWarning()
        {
            if (_attackWarning == null)
                return;

            _attackWarning.positionCount = WarningSegments;
            float angleStep = Mathf.PI * 2f / WarningSegments;
            for (int i = 0; i < WarningSegments; i++)
            {
                float angle = i * angleStep;
                _attackWarning.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _attack.Radius);
            }
        }

        private void ApplyAttackWarning()
        {
            if (_attackWarning != null)
                _attackWarning.enabled = AttackWarning.IsRunning;
        }

        private BestiaryProgress _journal;
        private LocalPlayerAnchor _observer;
        private float _nextSight;

        private void ResetDiscovery()
        {
            _journal = null;
            if (_enemy.Rank == "训练" || !Game.Core.Services.TryGet<BestiaryProgress>(out var progress) ||
                progress.Get(EnemyId) != Discovery.Unknown) return;
            _journal = progress;
            _observer = Game.Core.Services.Get<LocalPlayerAnchor>();
            _nextSight = 0;
        }

        private void CheckSight()
        {
            if (_journal == null || Hp <= 0 || Time.unscaledTime < _nextSight) return;
            _nextSight = Time.unscaledTime + .25f;
            if (_journal.Get(EnemyId) != Discovery.Unknown) { _journal = null; return; }
            var player = _observer.Target;
            if (!player) return;
            var eye = player.position + Vector3.up * 1.3f;
            var delta = transform.position - eye;
            if (delta.sqrMagnitude > 18f * 18f ||
                Runner.GetPhysicsScene().Raycast(eye, delta.normalized, out _, delta.magnitude,
                    WorldMask, QueryTriggerInteraction.Ignore)) return;
            _journal.Record(EnemyId, Discovery.Seen);
            _journal = null;
        }

        public override void Render()
        {
            if (!HasStateAuthority) ApplyBody();
            CheckSight();
            if (_hitstopUntil > 0 && Time.unscaledTimeAsDouble >= _hitstopUntil)
                RestoreVisual();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _lastRenderedHp = 0;
            _enemy = null;
            Defeated -= GrantKillExperience;
            RestoreVisual();
        }

        private void ReportHp()
        {
            int hp = Hp;
            if (hp > 0 && hp < _lastRenderedHp)
            {
                _visual.localScale = new Vector3(_restScale.x, _restScale.y * 0.85f, _restScale.z);
                _hitstopUntil = Time.unscaledTimeAsDouble + HitstopSeconds;
            }

            _lastRenderedHp = hp;
        }

        private void RestoreVisual()
        {
            if (_hitstopUntil == 0)
                return;

            _visual.localScale = _restScale;
            _hitstopUntil = 0;
        }
    }
}
