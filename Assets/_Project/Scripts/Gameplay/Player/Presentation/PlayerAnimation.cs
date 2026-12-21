using Game.Gameplay.Combat;
using UnityEngine;

namespace Game.Gameplay.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkPlayerMotor))]
    public sealed class PlayerAnimation : MonoBehaviour
    {
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        private static readonly int Run = Animator.StringToHash("Base Layer.Run");
        private static readonly int Jump = Animator.StringToHash("Base Layer.Jump");
        private static readonly int Fall = Animator.StringToHash("Base Layer.Fall");
        private static readonly int Land = Animator.StringToHash("Base Layer.Land");
        private static readonly int CombatIdle = Animator.StringToHash("Base Layer.CombatIdle");
        private static readonly int Attack01 = Animator.StringToHash("Base Layer.Attack01");
        private static readonly int Attack02 = Animator.StringToHash("Base Layer.Attack02");
        private static readonly int Attack03 = Animator.StringToHash("Base Layer.Attack03");
        private static readonly int Skill01 = Animator.StringToHash("Base Layer.Skill01");
        private static readonly int Skill02 = Animator.StringToHash("Base Layer.Skill02");
        private static readonly int Skill02Air = Animator.StringToHash("Base Layer.Skill02Air");
        private static readonly int Dodge = Animator.StringToHash("Base Layer.Dodge");
        private static readonly int Downed = Animator.StringToHash("Base Layer.Downed");
        private static readonly int ActionTime = Animator.StringToHash("ActionTime");
        private const float LandingSeconds = 0.1f;

        [SerializeField] private Animator _animator;

        private int _state;
        private int _actionTick;
        private bool _playingAction;
        private float _landingRemaining;

        private void OnDisable() => ResetPlayback();

        internal bool TryStepPhase(bool running, out int halfCycle)
        {
            halfCycle = 0;
            if (!_animator || !_animator.isActiveAndEnabled) return false;
            var current = _animator.IsInTransition(0)
                ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
            if (current.fullPathHash != (running ? Run : Walk)) return false;
            halfCycle = Mathf.FloorToInt(current.normalizedTime * 2f);
            return true;
        }

        private void ResetPlayback()
        {
            _state = 0;
            _playingAction = false;
            _landingRemaining = 0f;
        }

        internal void Apply(in PlayerState state, NetworkPlayerCombat combat)
        {
            if (!_animator.isActiveAndEnabled)
            {
                ResetPlayback();
                return;
            }

            bool action = state.Action != PlayerCombatAction.None;
            int next = SelectState(state, combat);
            if (action)
                _animator.SetFloat(ActionTime, combat.GetRenderActionTime());

            if (next == _state && (!action || _actionTick == combat.CurrentActionStartTick))
                return;

            // 相邻动作共用 ActionTime，直接切换以免上一段在混合期间倒回首帧。
            if (next == Downed || _state == 0 || (action && _playingAction))
                _animator.Play(next, 0, 0f);
            else
                _animator.CrossFadeInFixedTime(next, action || next == Land ? 0.04f : 0.1f, 0, 0f);

            _actionTick = action ? combat.CurrentActionStartTick : 0;
            _playingAction = action;
            _state = next;
        }

        private int SelectState(in PlayerState state, NetworkPlayerCombat combat)
        {
            if (!state.CanAct || state.Action != PlayerCombatAction.None ||
                state.Movement is PlayerMovementState.Jump or PlayerMovementState.Fall)
                _landingRemaining = 0f;

            if (!state.CanAct)
                return state.IsDowned ? Downed : Idle;

            switch (state.Action)
            {
                case PlayerCombatAction.BasicAttack:
                    return combat.AttackVariant switch
                    {
                        2 => Attack02,
                        3 => Attack03,
                        _ => Attack01
                    };
                case PlayerCombatAction.Skill: return Skill01;
                case PlayerCombatAction.Slam: return combat.SlamStartedInAir ? Skill02Air : Skill02;
                case PlayerCombatAction.Dodge: return Dodge;
            }

            // FSM 的落地只持续一帧，短暂保留动作，不延迟移动、下一跳或战斗。
            if (state.Movement == PlayerMovementState.Land)
                _landingRemaining = LandingSeconds;
            else if (_landingRemaining > 0f)
                _landingRemaining -= Time.deltaTime;
            if (_landingRemaining > 0f)
                return Land;

            return state.Movement switch
            {
                PlayerMovementState.Walk => Walk,
                PlayerMovementState.Run => Run,
                PlayerMovementState.Jump => Jump,
                PlayerMovementState.Fall => Fall,
                _ => combat.InAttackWindow ? CombatIdle : Idle
            };
        }
    }
}
