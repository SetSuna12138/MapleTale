using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed class PlayerPresentation : MonoBehaviour
    {
        private const float RescueBarWidth = 0.9f;
        [SerializeField] private Transform _visual;
        [SerializeField] private Transform _rescueBar;
        [SerializeField] private bool _usesAnimatedDownedPose;
        internal Transform Visual => _visual;
        private Vector3 _standingPosition;
        private Quaternion _standingRotation;

        private void Awake()
        {
            _standingPosition = _visual.localPosition;
            _standingRotation = _visual.localRotation;
        }

        internal void ApplyRescueProgress(int ticks, int duration)
        {
            if (ticks > 0)
            {
                float width = RescueBarWidth * ticks / duration;
                Vector3 offset = _rescueBar.localPosition;
                offset.x = (width - RescueBarWidth) * 0.5f;
                Vector3 scale = _rescueBar.localScale;
                scale.x = width;
                _rescueBar.localPosition = offset;
                _rescueBar.localScale = scale;
            }

            _rescueBar.gameObject.SetActive(ticks > 0);
        }

        internal void ApplyDownedPose(bool isDowned)
        {
            if (_usesAnimatedDownedPose)
                return;

            Vector3 position = _standingPosition;
            Quaternion rotation = _standingRotation;
            if (isDowned)
            {
                position.y *= 0.4f;
                rotation *= Quaternion.Euler(0, 0, 90);
            }

            _visual.SetLocalPositionAndRotation(position, rotation);
        }
    }
}
