using Game.Core;
using Game.Network;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.Gameplay
{
    public sealed class BridgeSequenceController
    {
        internal const int SequenceId = 10;
        public const float Duration = 40f;
        private CellStreamingState _state;
        private IInputContextStack _input;
        private InputContextHandle _lock;
        private CanvasGroup _hud;
        private float _alpha;
        private bool _interactable, _raycasts;
        private Camera _camera;
        private CinemachineBrain _brain;
        private bool _brainEnabled;
        private Vector3 _position;
        private Quaternion _rotation;
        private float _fov;
        public float Elapsed { get; private set; } = -1f;
        public Vector3 GazeTarget => _state.SequenceTarget;
        public float Reach => (Ease(Elapsed, 13.6f, 17.55f) + .09f * Ease(Elapsed, 16.9f, 17.55f)
            * (1f - Ease(Elapsed, 17.55f, 18.4f))) * (1f - Ease(Elapsed, 29f, 34f));
        public float Charge => Ease(Elapsed, 20f, 25.7f) * (1f - Ease(Elapsed, 27.2f, 27.36f));
        public float Repel => Ease(Elapsed, 27.23f, 27.68f) * (1f - Ease(Elapsed, 28f, 33f));
        public float Withdraw => Ease(Elapsed, 34.6f, 37.85f);
        public Vector3 DragonEye
        {
            get
            {
                float turn = Withdraw;
                return new Vector3(9f, 30f, 300f) + new Vector3(5.5f, -24f * turn, 2.7f) * turn +
                    new Vector3(-3.35f, 2.7f, 2.25f) * Reach + new Vector3(3.1f, 1.5f, -1.2f) * Repel;
            }
        }
        public static readonly Vector3 TreeCrown = new(12f, 64f, 435f);
        private readonly BridgeSway _sway = new();

        // 按快照接入，兼容晚加入、场景加载和菜单重新启用。
        public void Present(CellStreamingState state, GameObject canvas)
        {
            if (!state || !state.IsSequenceActive || state.SequenceId != SequenceId)
            {
                Restore();
                return;
            }

            if (_state != state || _input == null)
            {
                Restore();
                _state = state;
                _state.OnSequenceEnded += OnEnded;
                _input = Services.Get<IInputContextStack>();
                _lock = _input.Push(new InputContext(InputCapability.None, InputCapability.All, CursorPolicy.Locked));
            }

            if (state.Runner.SceneManager is not CellSceneManager scenes || !scenes.IsReady(1)) return;
            if (!_camera)
            {
                _camera = Camera.main;
                if (!_camera) return;
                _position = _camera.transform.position;
                _rotation = _camera.transform.rotation;
                _fov = _camera.fieldOfView;
                _brain = _camera.GetComponent<CinemachineBrain>();
                _brainEnabled = _brain && _brain.enabled;
                if (_brainEnabled) _brain.enabled = false;
            }
            if (!_hud)
            {
                if (!canvas.TryGetComponent(out _hud)) _hud = canvas.AddComponent<CanvasGroup>();
                _alpha = _hud.alpha;
                _interactable = _hud.interactable;
                _raycasts = _hud.blocksRaycasts;
                _hud.alpha = 0f;
                _hud.interactable = _hud.blocksRaycasts = false;
            }

            Elapsed = Mathf.Clamp(Duration - state.SequenceSecondsLeft, 0f, Duration);
            _sway.Present(scenes.LoadedScene(1), Elapsed);
            PresentShot(Elapsed);
        }

        private void PresentShot(float elapsed)
        {
            if (elapsed >= 32.1f)
            {
                PresentDeparture(elapsed);
                return;
            }
            // 切到树冠上方，避免高速穿越树屋。波前到桥之前切回龙头。
            if (elapsed >= 25.78f && elapsed < 26.95f)
            {
                float burst = Ease(elapsed, 26f, 26.92f);
                var eye = TreeCrown + Vector3.Lerp(new Vector3(21f, 12f, -49f),
                    new Vector3(24f, 20f, -64f), burst);
                _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(TreeCrown - eye));
                _camera.fieldOfView = 48f + 13f * burst;
                return;
            }
            // 每帧按房间时间直接取样，晚加入时无需从头播放。
            float settle = Ease(elapsed, 0f, 2f);
            float mist = Ease(elapsed, 2f, 6f);
            float focus = Ease(elapsed, 6f, 8f);
            float clear = Ease(elapsed, 35f, Duration);

            // 风停时沿桥减速，随后越过东侧护栏俯看雾谷。
            var bridge = new Vector3(1f, 33.5f, 291f);
            var deck = new Vector3(0f, 30f, 299f);
            var position = Vector3.Lerp(new Vector3(1f, 34f, 289f), bridge, settle);
            position = Vector3.Lerp(position, new Vector3(3.6f, 32f, 294f), mist);
            var target = Vector3.Lerp(deck, new Vector3(8f, 26f, 300f), mist);

            // 睁眼时推近，瞳孔收紧后缓缓让出眉骨和颊鳞。
            position = Vector3.Lerp(position, new Vector3(4f, 31.5f, 295f), focus);
            target = Vector3.Lerp(target, new Vector3(9f, 30f, 300f), focus);
            position = Vector3.Lerp(position, bridge, clear);
            target = Vector3.Lerp(target, deck, clear);
            // 拉到触发者后方，保留桥栏作前景。蓄力时从低角度推向喉部。
            float wide = Ease(elapsed, 13f, 17.1f) * (1f - Ease(elapsed, 29f, 34f));
            var hero = GazeTarget;
            var rear = new Vector3(-5.4f, 32.2f, Mathf.Min(hero.z - 5f, 291f));
            position = Vector3.Lerp(position, rear, wide);
            target = Vector3.Lerp(target, Vector3.Lerp(hero, new Vector3(6f, 32f, 300f), .65f), wide);
            position = Vector3.Lerp(position, new Vector3(-2f, 30.8f, 290f), Charge);
            target = Vector3.Lerp(target, new Vector3(5.7f, 32f, 298f), Charge);
            var kick = BridgeSway.Offset(elapsed);
            if (elapsed >= 26.95f)
            {
                float hold = 1f - Ease(elapsed, 31.8f, 34.8f);
                float push = Ease(elapsed, 28.1f, 31.8f);
                position = Vector3.Lerp(position, new Vector3(-6.5f + 3f * push, 33f, 289f + 3f * push), hold);
                target = Vector3.Lerp(target, new Vector3(5.5f, 32f + Repel, 301f), hold);
                float dt = Mathf.Max(0f, elapsed - 27.25f);
                kick += new Vector3(.12f * Mathf.Sin(33f * dt), .24f * Mathf.Sin(24f * dt),
                    -.62f * Mathf.Sin(12f * dt)) * Mathf.Exp(-4f * dt);
            }
            position += kick * .6f;
            target -= kick * .43f;
            _camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position)
                * Quaternion.Euler(0f, 0f, kick.x * 7f));
            float close = Ease(elapsed, 8f, 12.5f) * (1f - Ease(elapsed, 14f, 20f));
            _camera.fieldOfView = Mathf.Lerp(52f, 44f, focus * (1f - clear)) - 15f * close + 17f * wide - 14f * Charge;
            if (elapsed >= 26.95f)
                _camera.fieldOfView = Mathf.Lerp(61f, 44f, Ease(elapsed, 28f, 32f)) + 8f * clear;
        }

        private void PresentDeparture(float time)
        {
            // 王的声音落下后切回眼睛。镜头停在护栏外，视线跟随龙头下沉。
            float whisper = Ease(time, 32.1f, 34.5f);
            float follow = Ease(time, 34.65f, 37.15f);
            float returnToDeck = Ease(time, 37.15f, 39.85f);
            var eye = DragonEye;
            var position = Vector3.Lerp(new Vector3(3.2f, 32f, 294f),
                new Vector3(4.75f, 31f, 295.6f), whisper);
            position = Vector3.Lerp(position, new Vector3(4.1f, 31.8f, 296.4f), follow);
            var target = Vector3.Lerp(eye, new Vector3(11f, 17f, 302f), Ease(time, 36.8f, 37.65f));
            position = Vector3.Lerp(position, new Vector3(1f, 33.5f, 291f), returnToDeck);
            target = Vector3.Lerp(target, new Vector3(0f, 30f, 299f), returnToDeck);
            _camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            _camera.fieldOfView = Mathf.Lerp(35f - whisper * 9f, 56f, follow) - 4f * returnToDeck;
        }

        private static float Ease(float elapsed, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, elapsed));

        private void OnEnded(int id) => Restore();

        public void Restore()
        {
            _sway.Restore();
            Elapsed = -1f;
            if (_input == null) return;
            if (_state != null) _state.OnSequenceEnded -= OnEnded;
            _state = null;
            if (_camera)
            {
                _camera.transform.SetPositionAndRotation(_position, _rotation);
                _camera.fieldOfView = _fov;
            }
            if (_brain && _brainEnabled) _brain.enabled = true;
            _brain = null;
            _camera = null;
            if (_hud)
            {
                _hud.alpha = _alpha;
                _hud.interactable = _interactable;
                _hud.blocksRaycasts = _raycasts;
                _hud = null;
            }
            var input = _input;
            _input = null;
            input.Remove(_lock);
        }
    }
}
