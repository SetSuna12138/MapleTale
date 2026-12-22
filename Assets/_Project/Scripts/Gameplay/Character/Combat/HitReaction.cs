using UnityEngine;

namespace Game.Gameplay.Combat
{
    internal struct HitReaction
    {
        private Transform _visual;
        private Vector3 _position, _scale, _direction;
        private Quaternion _rotation;
        private float _start, _strength;
        private int _seen;

        // Zero is reserved for damage without a physical impact (poison).
        internal static int Heading(Transform target, Transform attacker)
        {
            var away = target.position - attacker.position;
            away.y = 0;
            if (away.sqrMagnitude < .0001f) away = -target.forward;
            return 1 + Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg, 360f));
        }

        internal void Bind(int tick)
        {
            Reset();
            _seen = tick;
        }

        internal void Render(Transform visual, int now, int tick, int heading, bool critical, bool monster)
        {
            if (tick != _seen)
            {
                _seen = tick;
                if (heading != 0 && (uint)(now - tick) < 18)
                {
                    Reset();
                    _visual = visual;
                    _position = visual.localPosition;
                    _rotation = visual.localRotation;
                    _scale = visual.localScale;
                    var away = Quaternion.Euler(0, heading - 1, 0) * Vector3.forward;
                    _direction = visual.parent.InverseTransformDirection(away);
                    _strength = critical ? 1.45f : 1f;
                    _start = Time.unscaledTime;
                }
            }
            if (!_visual) return;
            float t = (Time.unscaledTime - _start) / (_strength > 1f ? .28f : .21f);
            if (t >= 1f)
            {
                Reset();
                return;
            }

            // Snap into the hit, hold briefly, then overshoot before settling.
            float pulse = t < .12f ? Mathf.Lerp(.55f, 1f, t / .12f) :
                t < .65f ? Mathf.SmoothStep(1f, -.12f, (t - .27f) / .38f) :
                Mathf.SmoothStep(-.12f, 0f, (t - .65f) / .35f);
            float amount = pulse * _strength;
            var tilt = Quaternion.AngleAxis(amount * (monster ? 12f : 8f), Vector3.Cross(Vector3.up, _direction));
            visual.SetLocalPositionAndRotation(_position + _direction * (amount * (monster ? .13f : .075f)),
                tilt * _rotation);
            if (monster)
                visual.localScale = Vector3.Scale(_scale, Vector3.one + new Vector3(.045f, -.12f, .045f) * amount);
        }

        internal void Reset()
        {
            if (_visual)
            {
                _visual.SetLocalPositionAndRotation(_position, _rotation);
                _visual.localScale = _scale;
            }
            _visual = null;
        }
    }
}
