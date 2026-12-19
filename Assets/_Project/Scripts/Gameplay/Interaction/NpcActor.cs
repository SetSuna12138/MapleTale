using Game.Core;
using Game.Core.Config;
using Game.World;
using MapleConfig.NpcConfig;
using UnityEngine;

namespace Game.Gameplay.Interaction
{
    [RequireComponent(typeof(MapPoint))]
    public sealed class NpcActor : MonoBehaviour
    {
        private Transform _head;
        private NpcInteractions _interactions;
        public Npc Data { get; private set; }
        public Vector3 LabelPosition => _head != null
            ? _head.position + Vector3.up * 0.52f
            : transform.position + Vector3.up * 2.25f;

        private void OnEnable()
        {
            if (!Services.TryGet<IConfigService>(out var config) || !config.IsReady ||
                !Services.TryGet(out _interactions)) return;

            var point = GetComponent<MapPoint>();
            Data = config.Tables.TbNpc.GetOrDefault(point.TargetId);
            if (Data is null || Data.SceneId != point.SceneName)
            {
                Debug.LogError($"Invalid NPC binding: {point.Id} / {point.TargetId}", this);
                return;
            }
            _interactions.Add(this);
        }

        private void OnDisable()
        {
            _interactions?.Remove(this);
            _interactions = null;
        }

        private void Start()
        {
            var rig = GetComponentInChildren<Animator>();
            if (rig == null || rig.avatar == null || !rig.avatar.isValid || !rig.avatar.isHuman) return;
            _head = rig.GetBoneTransform(HumanBodyBones.Head);
            if (rig.runtimeAnimatorController != null) return;
            // Rest pose for unanimated Humanoid presets. Leave animated rigs alone.
            RestArm(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1);
            RestArm(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1);
        }

        private void RestArm(Animator rig, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, int side)
        {
            var arm = rig.GetBoneTransform(upper);
            var elbow = rig.GetBoneTransform(lower);
            var wrist = rig.GetBoneTransform(hand);
            if (!arm || !elbow || !wrist) return;
            var down = Vector3.down + transform.right * (side * 0.22f);
            arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, down) * arm.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position,
                Vector3.down + transform.forward * 0.36f) * elbow.rotation;
        }
    }
}
