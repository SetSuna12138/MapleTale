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

        public override void Render()
        {
            if (!HasStateAuthority) ApplyBody();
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
