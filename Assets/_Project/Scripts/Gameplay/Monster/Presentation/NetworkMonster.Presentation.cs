using Fusion;
using Game.Gameplay.Attributes;
using Game.Gameplay.Player;
using UnityEngine;
using Cue = Game.Gameplay.Combat.CombatAudio.Cue;

namespace Game.Gameplay.Combat
{
    public sealed partial class NetworkMonster
    {
        public string DisplayName => _enemy?.Name;
        public int MaxHp => _enemy?.MaxHp ?? 0;
        public int DisplayHp => _lastRenderedHp;

        [Networked] private int StrikeTick { get; set; }
        [Networked] private int HitTick { get; set; }
        [Networked] private NetworkBool HitCritical { get; set; }
        private CombatAudio _combatAudio;
        private int _heardStrike, _heardHit;
        private float _nextThreat;

        private void RenderCombatAudio()
        {
            // 从各端都能看到的主机状态采样，不依赖仅主机持有的 AI 目标。
            if (_combatAudio != null && Hp > 0 && Time.unscaledTime >= _nextThreat &&
                (State == MonsterState.Chase || State == MonsterState.Attack || HitTick != _heardHit))
            {
                _nextThreat = Time.unscaledTime + .2f;
                if (!SequenceActive && _enemy.Rank != "训练")
                    _combatAudio.ReportThreat(transform.position, _enemy.Rank == "首领");
            }
            if (_heardStrike == StrikeTick && _heardHit == HitTick) return;
            bool strike = StrikeTick != _heardStrike;
            bool hit = HitTick != _heardHit;
            _heardStrike = StrikeTick;
            _heardHit = HitTick;
            if (_combatAudio == null || SequenceActive) return;
            Vector3 at = transform.position;
            if (strike && (uint)(Runner.Tick.Raw - StrikeTick) < 18)
                _combatAudio.Play(Cue.MonsterAttack, at);
            if (!hit || (uint)(Runner.Tick.Raw - HitTick) >= 18) return;
            _combatAudio.Play(HitCritical ? Cue.Critical : Cue.Hit, at);
            if (_enemy.Rank != "训练")
                _combatAudio.Play(Hp == 0 ? Cue.MonsterDeath : Cue.MonsterHurt, at);
        }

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
            RenderCombatAudio();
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
