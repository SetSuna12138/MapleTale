using Fusion;
using Game.Gameplay.Combat;
using UnityEngine;
using Cue = Game.Gameplay.Combat.CombatAudio.Cue;

namespace Game.Gameplay.Player
{
    public sealed partial class NetworkPlayerCombat
    {
        private Animator _pooledSkillEffect;
        private Animator _pooledSlamEffect;
        private Animator _playingEffect;
        private PlayerCombatAction _presentedImpactAction;
        private int _presentedImpactTick;
        private CombatAudio _combatAudio;
        private int _heardStart, _heardImpact, _heardHurt;
        private bool _sequenceMuted;

        private void InitializeEffects()
        {
            Game.Core.Services.TryGet<CombatAudio>(out _combatAudio);
            _heardStart = ActionStartTick;
            _heardImpact = SkillImpactTick;
            _heardHurt = _health.HurtTick;
            _sequenceMuted = false;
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
            RenderCombatAudio();
        }

        private void RenderCombatAudio()
        {
            if (_combatAudio == null) return;
            if (_health.IsSequenceActive)
            {
                if (!_sequenceMuted && HasInputAuthority) _combatAudio.StopAll();
                _sequenceMuted = true;
                _heardStart = ActionStartTick;
                _heardImpact = SkillImpactTick;
                _heardHurt = _health.HurtTick;
                return;
            }
            _sequenceMuted = false;
            bool local = HasInputAuthority;
            if (CurrentAction != PlayerCombatAction.None && ActionStartTick > _heardStart)
            {
                float age = RenderTickOffset(ActionStartTick);
                if (age >= 0)
                {
                    _heardStart = ActionStartTick;
                    if (age < 12 && CurrentAction == PlayerCombatAction.BasicAttack)
                        _combatAudio.Play(Cue.Swing, transform.position, local);
                    else if (age < 12 && CurrentAction == PlayerCombatAction.Slam && !SlamHasLanded)
                        _combatAudio.Play(Cue.SlamWindup, transform.position, local);
                    else if (age < 12 && CurrentAction == PlayerCombatAction.Skill && !HasSlam)
                        _combatAudio.Play(Cue.Spin, transform.position, local);
                }
            }
            if (SkillImpactAction != PlayerCombatAction.None && SkillImpactTick > _heardImpact)
            {
                float age = RenderTickOffset(SkillImpactTick);
                if (age >= 0)
                {
                    _heardImpact = SkillImpactTick;
                    if (age < 18)
                        _combatAudio.Play(SkillImpactAction == PlayerCombatAction.Slam ? Cue.SlamImpact : Cue.Spin,
                            SkillImpactPosition, local);
                }
            }
            if (_health.HurtTick <= _heardHurt) return;
            _heardHurt = _health.HurtTick;
            if ((uint)(Runner.Tick.Raw - _heardHurt) >= 18) return;
            _combatAudio.Play(_health.HurtCritical ? Cue.Critical : Cue.Hit, transform.position, local);
            _combatAudio.Play(_health.IsDowned ? Cue.PlayerDown : Cue.PlayerHurt, transform.position, local);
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
