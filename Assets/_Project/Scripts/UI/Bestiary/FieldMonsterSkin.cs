using Game.Gameplay.Combat;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Game.UI
{
    public sealed class FieldMonsterSkin : MonoBehaviour
    {
        [SerializeField] private MeshRenderer _placeholder;
        private NetworkMonster _owner;
        private Transform _pivot;
        private GameObject _model;
        private Animator _animator;
        private Vector3 _last;
        private int _id, _generation, _motion = -1;
        public float Height { get; private set; } = 1;

        private void Awake()
        {
            _owner = GetComponent<NetworkMonster>();
            _pivot = new GameObject("Model pivot").transform;
            _pivot.SetParent(_placeholder.transform, false);
            _pivot.localPosition = Vector3.down * .5f;
        }

        private void LateUpdate()
        {
            if (!_owner.Object || !_owner.Object.IsValid)
            {
                if (_id != 0) ResetSkin();
                return;
            }
            if (_id != _owner.EnemyId)
            {
                ResetSkin();
                _id = _owner.EnemyId;
                var entry = MonsterCatalog.Find(_id);
                if (entry != null) Load(entry, _generation);
            }
            if (!_model || !_model.activeInHierarchy)
            {
                _motion = -1;
                _last = transform.position;
                return;
            }
            var delta = transform.position - _last;
            _last = transform.position;
            delta.y = 0;
            bool moving = delta.sqrMagnitude > .000001f;
            if (moving) _pivot.rotation = Quaternion.LookRotation(delta);
            int motion = _owner.AttackWarning.IsRunning ? 2 :
                _owner.State is MonsterState.Patrol or MonsterState.Chase or MonsterState.Return ? 1 : 0;
            if (!_animator || _motion == motion) return;
            _motion = motion;
            string state = _id == 3002 ? motion == 2 ? "Attack1" : motion == 1 ? "RunForward" : "Idle"
                : motion == 2 ? "Attack01" : motion == 1 ? "RunFWD" : "IdleNormal";
            int hash = Animator.StringToHash("Base Layer." + state);
            if (_animator.HasState(0, hash)) _animator.CrossFadeInFixedTime(hash, .1f, 0);
        }

        private async void Load(MonsterCatalog entry, int generation)
        {
            var handle = Addressables.InstantiateAsync(entry.Address, _pivot, false);
            bool retained = false;
            try
            {
                var model = await handle.Task;
                if (!this || generation != _generation || !model) return;
                Height = MonsterCatalog.Fit(model, entry.Boss ? 1.85f : 1f, entry.Boss ? 2.6f : 1.35f).y;
                _animator = model.GetComponentInChildren<Animator>();
                _last = transform.position;
                _model = model;
                _placeholder.enabled = false;
                retained = true;
            }
            catch (System.Exception e) { if (this) Debug.LogException(e, this); }
            finally
            {
                if (!retained && handle.IsValid())
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded) Addressables.ReleaseInstance(handle);
                    else Addressables.Release(handle);
                }
            }
        }

        private void ResetSkin()
        {
            _generation++;
            _motion = -1;
            _id = 0;
            Height = 1;
            if (_placeholder) _placeholder.enabled = true;
            if (_model) Addressables.ReleaseInstance(_model);
            _model = null;
        }

        private void OnDisable() => ResetSkin();
    }
}
