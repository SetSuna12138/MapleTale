using Game.Core;
using Fusion;
using Game.Gameplay;
using Game.Gameplay.Player;
using Game.UI;
using Game.World;
using UnityEngine;

namespace Game.Bootstrap
{
    [DefaultExecutionOrder(200)]
    public sealed class SessionWeather : MonoBehaviour
    {
        [SerializeField] private RegionalWeather _weather;
        [SerializeField] private AudioClip[] _ambienceClips;
        [SerializeField] private Vector3 _stream = new(2f, -1.2f, -51f);
        [SerializeField] private Vector3 _falls = new(-34f, 6f, 390f);
        private ForestAmbience _ambience;
        [SerializeField] private AudioClip[] _weatherClips;
        private WeatherAudio _weatherAudio;
        [SerializeField] private AudioClip[] _musicClips;
        private SessionMusic _music;
        [SerializeField] private MinimapView _map;
        private LocalPlayerAnchor _anchor;
        private Transform _tracked;
        private NetworkPlayerMotor _motor;
        private Camera _camera;
        private string _last;
        private int _lastMinute;
        private uint _roomSeed;
        private bool _hasSeed;
        internal BridgeSequenceController Bridge { get; set; }
        internal Game.Network.ICellRoute Route { get; set; }

        private void OnEnable()
        {
            _anchor = Services.Get<LocalPlayerAnchor>();
            _ambience ??= new ForestAmbience(Services.Get<IAudioService>(), _ambienceClips);
            _weatherAudio ??= new WeatherAudio(Services.Get<IAudioService>(), _weatherClips);
            _music ??= new SessionMusic(Services.Get<IAudioService>(), _musicClips);
            _camera = Camera.main;
            _last = null;
            _lastMinute = -1;
            _hasSeed = false;
        }

        private void LateUpdate()
        {
            var target = _anchor.Target;
            if (!target) { ResetView(); return; }
            if (_tracked != target)
            {
                _ambience.Stop();
                _weatherAudio.Stop();
                _music.Stop();
                _tracked = target;
                _motor = target.GetComponent<NetworkPlayerMotor>();
                _hasSeed = false;
            }
            if (!_motor || !_motor.Object || !_motor.Object.IsValid) { ResetView(); return; }
            var runner = _motor.Runner;
            if (!runner || !runner.IsRunning) { ResetView(); return; }
            if (!_hasSeed && !uint.TryParse(runner.SessionInfo.Name,
                    System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out _roomSeed)) { ResetView(); return; }
            _hasSeed = true;
            double seconds = (uint)runner.Tick.Raw / (double)runner.TickRate;
            var position = target.position;
            string state = _weather.Present(position.z, seconds, _roomSeed,
                _camera ? _camera.transform.position : position, out int minute, Bridge?.Elapsed ?? -1f);
            var physics = runner.GetPhysicsScene();
            bool cinematic = (Bridge?.Elapsed ?? -1f) >= 0f;
            _ambience.Present(_weather, position, physics, _stream, _falls, seconds, cinematic);
            _weatherAudio.Present(_weather.RainWeight, position, physics, seconds, _roomSeed, cinematic);
            _music.Present(Route, position.z, _weather.ForestWeight, Bridge?.Elapsed ?? -1f);
            if (_lastMinute != minute)
            {
                _lastMinute = minute;
                _map.SetClock(minute);
            }
            if (_last == state) return;
            _last = state;
            _map.SetWeather(state);
        }

        private void OnDisable() => ResetView();

        private void ResetView()
        {
            _ambience?.Stop();
            _weatherAudio?.Stop();
            _music?.Stop();
            _tracked = null;
            if (_weather) _weather.ResetView();
        }
    }
}
