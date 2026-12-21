using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    // One local view. Sampling the room clock needs no additional network state.
    public sealed class RegionalWeather : MonoBehaviour
    {
        [SerializeField] private Material _skyTemplate;
        [SerializeField] private Material _rainMaterial;
        [SerializeField] private Light _keyLight;
        [SerializeField, Min(1)] private float _realMinutesPerDay = 120;
        [SerializeField, Min(60)] private float _cycleSeconds = 300;
        [SerializeField, Range(0.004f, 0.022f)] private float _forestDensity = .011f;
        [SerializeField, Range(.2f, 1)] private float _forestBrightness = .56f;
        [SerializeField, Range(0, 650)] private float _rainRate = 420;

        private static readonly int Weather = Shader.PropertyToID("_Weather");
        private static readonly int Horizon = Shader.PropertyToID("_Horizon");
        private static readonly int Solar = Shader.PropertyToID("_Solar");
        private static readonly int Stillness = Shader.PropertyToID("_MapleBridgeStillness");
        private readonly BridgeMist _mist = new();
        private float _originalStillness;
        private bool _overriding;
        private Quaternion _originalRotation;
        private Material _sky, _previousSky;
        private ParticleSystem _rain;
        private Color _sunColor, _skyColor, _equator, _ground, _fogColor;
        private float _intensity, _density, _forest;
        private FogMode _fogMode;
        private AmbientMode _ambient;
        private bool _fog, _started;
        public float Daylight { get; private set; }
        public float ForestWeight => _forest;
        public float RainWeight { get; private set; }
        public float StillnessWeight { get; private set; }
#if UNITY_EDITOR
        public enum Preview { Auto, Clear, Cloudy, Drizzle, Storm }
        public Preview TestWeather { get; set; }
        public int TestRate { get; set; } = 1;
        public int DisplayMinute { get; private set; }
        private double _timeOffset, _lastSeconds = -1, _displayClock;

        public void ShiftMinutes(int minutes) => _timeOffset += minutes;
        public void SetHour(int hour) => _timeOffset += hour * 60 - _displayClock;

        public void ResetPreview()
        {
            TestWeather = Preview.Auto;
            TestRate = 1;
            _timeOffset = 0;
            _lastSeconds = -1;
        }
#endif

        private void Begin()
        {
            _previousSky = RenderSettings.skybox;
            _ambient = RenderSettings.ambientMode;
            _skyColor = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fog;
            _density = RenderSettings.fogDensity;
            _fogMode = RenderSettings.fogMode;
            _fogColor = RenderSettings.fogColor;
            _intensity = _keyLight.intensity;
            _sunColor = _keyLight.color;
            _originalRotation = _keyLight.transform.rotation;
            if (!_sky) _sky = new Material(_skyTemplate);
            RenderSettings.skybox = _sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            _started = true;
        }

        private static float Ease(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        public string Present(float z, double roomSeconds, uint roomSeed, Vector3 cameraPosition,
            out int minute, float bridgeTime = -1f)
        {
            double duration = System.Math.Max(1, _realMinutesPerDay) * 60.0;
            // Independent offsets from the two halves of the host's random room code.
            double startMinute = (roomSeed >> 16) * (1440.0 / 65536.0);
            double clock = (startMinute + roomSeconds % duration * 1440.0 / duration) % 1440.0;
#if UNITY_EDITOR
            if (_lastSeconds >= 0 && roomSeconds >= _lastSeconds)
                _timeOffset += (roomSeconds - _lastSeconds) * (TestRate - 1) * 1440.0 / duration;
            _lastSeconds = roomSeconds;
            clock = ((clock + _timeOffset) % 1440.0 + 1440.0) % 1440.0;
            _displayClock = clock;
            DisplayMinute = (int)clock;
#endif
            minute = (int)clock;
            float angle = (float)(clock / 1440.0 - .25) * (2 * Mathf.PI);
            float elevation = Mathf.Sin(angle);
            var sun = new Vector3(Mathf.Cos(angle), .84f * elevation, -.54f * elevation).normalized;
            float daylight = Ease(-.24f, .25f, elevation);
            float twilight = 1 - Ease(.015f, .33f, Mathf.Abs(elevation));
            bool night = minute < 360 || minute >= 1080;
            // The southern pass darkens before the bridge. The northern exit clears gradually.
            float region = Ease(218, 286, z) * (1 - Ease(739, 793, z));
            if (!_started)
            {
                Begin();
                _forest = region;
            }
            _forest = Mathf.MoveTowards(_forest, region, Time.unscaledDeltaTime * .35f);
            // 保留本地天气的演进。分散在不同区域的队友在同一镜头中使用森林光照。
            float fade = 1f - Ease(35f, 40f, bridgeTime);
            float still = Ease(0f, 1.8f, bridgeTime) * fade;
            float dark = Ease(.5f, 4.5f, bridgeTime) * fade;
            float mistFade = 1f - Ease(36.6f, 39.55f, bridgeTime);
            float surge = Ease(2f, 6f, bridgeTime) * mistFade;
            float forest = Mathf.Lerp(_forest, 1f, still);
            if (bridgeTime >= 0f)
            {
                if (!_overriding) _originalStillness = Shader.GetGlobalFloat(Stillness);
                _overriding = true;
                Shader.SetGlobalFloat(Stillness, Mathf.Lerp(_originalStillness, 1f, still));
                _mist.Present(transform, _rainMaterial, bridgeTime, mistFade);
            }
            else ClearBridge();
            double startPhase = (roomSeed & 0xffffu) / 65536.0;
            float phase = (float)((startPhase + roomSeconds / _cycleSeconds) % 1.0);
            float clouds = Ease(.25f, .45f, phase) * (1 - Ease(.74f, .96f, phase));
            float rain = Ease(.46f, .55f, phase) * (1 - Ease(.67f, .76f, phase));
#if UNITY_EDITOR
            if (TestWeather != Preview.Auto)
            {
                clouds = TestWeather == Preview.Clear ? 0f : 1f;
                rain = TestWeather == Preview.Storm ? 1f : TestWeather == Preview.Drizzle ? .28f : 0f;
            }
#endif
            clouds = Mathf.Lerp(clouds, 1f, dark);
            rain *= 1f - still;
            Daylight = daylight;
            RainWeight = rain;
            StillnessWeight = still;
            var mist = Color.Lerp(new Color(.64f,.78f,.85f), new Color(.12f,.235f,.285f), forest);
            mist = Color.Lerp(mist, new Color(.19f,.25f,.34f), clouds * .44f);
            mist = Color.Lerp(Color.Lerp(new Color(.10f,.15f,.28f), new Color(.055f,.13f,.16f), forest), mist, daylight);
            float warmth = twilight * (1 - clouds * .78f) * (1 - forest * .8f);
            mist = Color.Lerp(mist, new Color(.92f,.51f,.34f), warmth * .74f);
            mist = Color.Lerp(mist, new Color(.065f, .15f, .17f), dark);
            float radiance = Ease(25.78f, 26.14f, bridgeTime) * (1f - Ease(27.42f, 31f, bridgeTime));
            mist = Color.Lerp(mist, new Color(.29f, .53f, .36f), radiance);
            RenderSettings.fogColor = mist;
            RenderSettings.fogDensity = Mathf.Lerp(Mathf.Lerp(.00325f, _forestDensity, forest) +
                clouds * .002f + .026f * surge, .008f, radiance);
            _sky.SetColor(Horizon, mist);
            double skyClock = roomSeconds - Mathf.Max(0f, bridgeTime - 1f) * still;
            _sky.SetVector(Weather, new Vector4(forest, clouds, rain, (float)(skyClock % 1800 / 1800)));
            _sky.SetVector(Solar, new Vector4(sun.x, sun.y, sun.z, daylight));
            float shade = (1 - clouds * .21f) * (1 - dark * .38f);
            // Switch shadow direction only when the direct light has faded below the horizon.
            var source = night ? -sun : sun;
            source.y = Mathf.Max(.18f, source.y);
            _keyLight.transform.rotation = Quaternion.LookRotation(-source);
            float direct = Ease(0, .36f, Mathf.Abs(elevation)) * (night ? .34f : 1);
            _keyLight.intensity = _intensity * Mathf.Lerp(1, _forestBrightness, forest) * shade * direct * (1 - dark * .48f);
            var noon = Color.Lerp(_sunColor, new Color(.57f,.79f,1), forest + .22f * clouds);
            var moon = new Color(.48f,.65f,1);
            _keyLight.color = night ? moon : Color.Lerp(noon, new Color(1,.59f,.32f), warmth);
            var sky = Color.Lerp(_skyColor, new Color(.29f,.4f,.51f), forest);
            var horizon = Color.Lerp(_equator, new Color(.23f,.32f,.36f), forest);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.19f,.26f,.41f), sky, daylight) * shade;
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(new Color(.15f,.20f,.28f), horizon, daylight),
                mist, warmth * .3f) * shade;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.10f,.12f,.16f),
                Color.Lerp(_ground, new Color(.14f,.16f,.2f), forest), daylight) * (1 - dark * .3f);
            UpdateRain(cameraPosition, rain);
            return rain > .08f ? "雨" : _forest > .5f ? "雾" : clouds > .3f ? "阴" : night ? "月" : "";
        }

        private void UpdateRain(Vector3 eye, float strength)
        {
            if (strength <= 0 && !_rain) return;
            if (!_rain)
            {
                var go = new GameObject("Local Rain");
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                _rain = go.AddComponent<ParticleSystem>();
                var main = _rain.main;
                main.playOnAwake = false;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Local;
                main.maxParticles = 650;
                main.startLifetime = .95f;
                main.startSpeed = 17;
                main.startSize = .017f;
                main.startColor = new Color(.67f,.82f,.94f,.35f);
                var shape = _rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(21, 21, .2f);
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = _rainMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .018f;
                renderer.lengthScale = 1;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(true);
            }
            if (strength <= 0)
            {
                if (_rain.isEmitting) _rain.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            _rain.transform.position = eye + Vector3.up * 7;
            var emission = _rain.emission;
            emission.rateOverTime = strength * _rainRate;
            if (!_rain.isPlaying) _rain.Play(false);
        }

        private void ClearBridge()
        {
            if (!_overriding) return;
            _overriding = false;
            Shader.SetGlobalFloat(Stillness, _originalStillness);
            _mist.Hide();
        }

        private void OnDisable() => ResetView();

        public void ResetView()
        {
#if UNITY_EDITOR
            ResetPreview();
#endif
            ClearBridge();
            if (!_started) return;
            if (_rain) _rain.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            _started = false;
            RenderSettings.skybox = _previousSky;
            RenderSettings.fog = _fog;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogDensity = _density;
            RenderSettings.ambientSkyColor = _skyColor;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.ambientMode = _ambient;
            if (_keyLight)
            {
                _keyLight.color = _sunColor;
                _keyLight.intensity = _intensity;
                _keyLight.transform.rotation = _originalRotation;
            }
        }

        private void OnDestroy()
        {
            _mist.Dispose();
            if (_sky) Destroy(_sky);
        }
    }
}
