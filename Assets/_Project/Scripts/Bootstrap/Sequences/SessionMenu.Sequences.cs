using UnityEngine;

namespace Game.Bootstrap
{
    public sealed partial class SessionMenu
    {
        // 保留入口场景中 SessionMenu 已序列化的资源引用。
        [SerializeField] private Mesh _dragonHead;
        [SerializeField] private Material _dragonSkin;
        [SerializeField] private AudioClip _heartbeat;
        [SerializeField] private AudioClip _dragonBreath;
        [SerializeField] private AudioClip _dragonGrowl;
        [SerializeField] private AudioClip _bridgeShake;
        [SerializeField] private AudioClip _dragonCharge;
        [SerializeField] private Material _forestWard;
        [SerializeField] private AudioClip _treeBurst;
        [SerializeField] private AudioClip _shockwave;
        [SerializeField] private AudioClip _kingVoice;
        [SerializeField] private AudioClip _dragonWhisper;
        [SerializeField] private AudioClip _dragonRetreat;
        [SerializeField] private AudioClip _goldenLeaves;
        [SerializeField] private Font _captionFont;

        private BridgeSequencePresenter CreateBridgeSequence()
        {
            var ward = new ForestWard(transform, _forestWard, _treeBurst, _shockwave, _kingVoice, _captionFont,
                _dragonWhisper, _dragonRetreat, _goldenLeaves);
            var dragon = new BridgeDragon(transform, _dragonHead, _dragonSkin, _heartbeat, _dragonBreath,
                _dragonGrowl, _bridgeShake, _dragonCharge);
            var sequence = new BridgeSequencePresenter(dragon, ward);
            var weather = GetComponentInChildren<SessionWeather>(true);
            if (weather)
            {
                weather.Bridge = sequence.Controller;
                weather.Route = _route;
            }
            return sequence;
        }
    }
}
