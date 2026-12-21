using Game.Core;
using Game.Gameplay.Combat;
using UnityEngine;
using Cue = Game.Gameplay.Player.PlayerActionBank.Cue;

namespace Game.Gameplay.Player
{
    // 每个角色独立采样表现帧。网络预测回滚不直接发声，也不消耗玩法随机数。
    internal sealed class PlayerMotionAudio
    {
        private readonly PlayerActionBank _bank;
        private readonly IAudioService _audio = Services.Get<IAudioService>();
        private readonly LocalPlayerAnchor _listener = Services.Get<LocalPlayerAnchor>();
        private readonly PlayerAnimation _animation;
        private readonly NetworkPlayerInventory _equipment;
        private readonly bool _local;
        private readonly AudioHandle[] _playing = new AudioHandle[8];
        private readonly int[] _last = new int[9];
        private uint _random;
        private int _cursor, _phase = -1, _dodgeTick;
        private bool _ready, _wasAirborne, _running, _contact;
        private Vector3 _feet;
        private float _travel, _peak, _fallSpeed, _nextStep, _nextGear, _nextJump, _nextLand;

        internal PlayerMotionAudio(PlayerActionBank bank, PlayerAnimation animation,
            NetworkPlayerInventory equipment, bool local, int seed)
        {
            _bank = bank;
            _animation = animation;
            _equipment = equipment;
            _local = local;
            _random = unchecked((uint)seed * 747796405u + 2891336453u);
        }

        internal void Present(in PlayerState state, Vector3 feet, float verticalSpeed, int actionTick,
            PhysicsScene physics)
        {
            if (!state.CanAct || (!_local && (!_listener.Target ||
                (feet - _listener.Target.position).sqrMagnitude > 28f * 28f)))
            {
                if (_ready) Stop();
                return;
            }
            bool airborne = state.Movement is PlayerMovementState.Jump or PlayerMovementState.Fall;
            Vector3 delta = feet - _feet;
            _feet = feet;
            if (!_ready || delta.sqrMagnitude > 16f)
            {
                _ready = true;
                _wasAirborne = airborne;
                _peak = feet.y;
                _fallSpeed = _travel = 0f;
                _phase = -1;
                _contact = false;
                _dodgeTick = actionTick;
                return;
            }

            float now = Time.unscaledTime;
            if (state.IsDodging && actionTick != _dodgeTick)
            {
                _dodgeTick = actionTick;
                Play(Cue.Dodge, .88f);
                Gear(now, .8f);
            }
            if (airborne)
            {
                if (!_wasAirborne)
                {
                    _peak = feet.y;
                    _fallSpeed = 0f;
                    if (state.Movement == PlayerMovementState.Jump && now >= _nextJump)
                    {
                        Play(Cue.Jump, .8f);
                        Gear(now, .6f);
                        _nextJump = now + .22f;
                    }
                }
                _peak = Mathf.Max(_peak, feet.y);
                _fallSpeed = Mathf.Max(_fallSpeed, -verticalSpeed);
            }
            else if (_wasAirborne && now >= _nextLand && (_peak - feet.y > .12f || _fallSpeed > 3f))
            {
                bool heavy = _peak - feet.y >= 2.4f || _fallSpeed >= 11f;
                Play(heavy ? Cue.LandHeavy : Cue.LandLight, .86f);
                Play(_bank.Surface(physics, feet), heavy ? .68f : .46f);
                Gear(now, heavy ? .9f : .52f);
                _nextLand = now + .25f;
                _nextStep = now + .16f;
            }
            _wasAirborne = airborne;
            if (state.Action != PlayerCombatAction.None ||
                state.Movement is not (PlayerMovementState.Walk or PlayerMovementState.Run))
            {
                _travel = 0f;
                _phase = -1;
                _contact = false;
                return;
            }

            bool run = state.Movement == PlayerMovementState.Run;
            if (_running != run) { _phase = -1; _running = run; }
            _travel += Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            if (_animation && _animation.TryStepPhase(run, out int phase))
            {
                if (phase != _phase) _contact = true;
                _phase = phase;
            }
            // 无动画、过渡或远端动画被裁剪时以实际行进距离兜底。
            if (now < _nextStep || _travel < .075f ||
                (!_contact && _travel < (run ? 2.55f : 1.85f))) return;
            _travel = 0f;
            _contact = false;
            _nextStep = now + (run ? .17f : .25f);
            Play(_bank.Surface(physics, feet), run ? .95f : .65f, run ? 1.08f : 1f);
            Gear(now, run ? .52f : .33f);
        }

        private void Gear(float now, float gain)
        {
            if (now < _nextGear || !_equipment || !_equipment.HasWornGear()) return;
            _nextGear = now + .42f;
            Play(Cue.Gear, gain);
        }

        private void Play(Cue cue, float gain, float pitch = 1f)
        {
            _random = unchecked(1664525u * _random + 1013904223u);
            int index = (int)(_random >> 16) % PlayerActionBank.Variants;
            if (_last[(int)cue] == index + 1) index = (index + 1) % PlayerActionBank.Variants;
            _last[(int)cue] = index + 1;
            _audio.Stop(_playing[_cursor]);
            _playing[_cursor] = _audio.Play(_bank.Clip(cue, index), AudioBus.Action,
                gain * (_local ? 1f : .68f), position: _feet, spatialBlend: _local ? .22f : 1f,
                minDistance: _local ? 6f : 2f, maxDistance: 28f, pitch: pitch);
            _cursor = (_cursor + 1) % _playing.Length;
        }

        internal void Stop()
        {
            _ready = false;
            for (int i = 0; i < _playing.Length; i++) _audio.Stop(_playing[i]);
        }
    }
}
