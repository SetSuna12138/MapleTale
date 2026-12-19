using Fusion;
using Game.Gameplay.Combat;
using UnityEngine;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerCombat
    {
        private Animator _pooledSkillEffect;
        private Animator _pooledSlamEffect;
        private Animator _playingEffect;
        private PlayerCombatAction _presentedImpactAction;
        private int _presentedImpactTick;

        private void InitializeEffects()
        {
            _pooledSkillEffect = CreateEffect(_skillEffect);
            _pooledSlamEffect = CreateEffect(_slamEffect);
            _playingEffect = null;
            _presentedImpactAction = PlayerCombatAction.None;
            if (_skillCue == null)
                return;

            _skillCue.positionCount = SkillCueSegments;
            float angleStep = Mathf.PI * 2f / SkillCueSegments;
            for (int i = 0; i < SkillCueSegments; i++)
            {
                float angle = i * angleStep;
                _skillCue.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _skill.Radius);
            }

            ApplySkillCue();
        }

        public override void Render()
        {
            ApplySkillCue();
            RenderSkillImpact();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_pooledSkillEffect != null)
                Destroy(_pooledSkillEffect.gameObject);
            if (_pooledSlamEffect != null)
                Destroy(_pooledSlamEffect.gameObject);
        }

        private void ApplySkillCue()
        {
            bool show = _pooledSkillEffect == null && CurrentAction == PlayerCombatAction.Skill;
            if (_skillCue != null && _skillCue.enabled != show)
                _skillCue.enabled = show;
        }

        private Animator CreateEffect(Animator prefab)
        {
            if (prefab == null)
                return null;
            var instance = Instantiate(prefab, transform);
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void RenderSkillImpact()
        {
            var action = SkillImpactAction;
            var effect = action == PlayerCombatAction.Slam ? _pooledSlamEffect : _pooledSkillEffect;
            float elapsed = RenderTickOffset(SkillImpactTick);
            int lead = action == PlayerCombatAction.Slam ? 1 : 5;
            int length = action == PlayerCombatAction.Slam ? 23 : 24;
            if (action == PlayerCombatAction.None || effect == null || elapsed + lead >= length)
            {
                if (_playingEffect != null)
                    _playingEffect.gameObject.SetActive(false);
                _playingEffect = null;
                return;
            }
            if (elapsed < 0)
                return;

            effect.transform.SetPositionAndRotation(SkillImpactPosition, Quaternion.identity);
            if (_playingEffect == effect && _presentedImpactTick == SkillImpactTick && _presentedImpactAction == action)
                return;

            if (_playingEffect != null && _playingEffect != effect)
                _playingEffect.gameObject.SetActive(false);
            _playingEffect = effect;
            _presentedImpactTick = SkillImpactTick;
            _presentedImpactAction = action;
            effect.gameObject.SetActive(true);
            effect.Update(0f);
            effect.Play(effect.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, (elapsed + lead) / length);
            effect.Update(0f);
        }
    }
}
