using System.Collections.Generic;
using Game.Network;
using Game.World;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Gameplay
{
    // Lifetime follows the Fusion scene manager. Build one continuous mesh across ready seams.
    [DisallowMultipleComponent]
    public sealed class NavigationService : MonoBehaviour, INavigationService
    {
        private readonly NavigationScheduler _scheduler = new();
        private readonly List<NavMeshBuildSource> _sources = new(1024);
        private readonly List<NavMeshBuildMarkup> _markups = new();
        private CellSceneManager _cells;
        private NavMeshData _data;
        private NavMeshDataInstance _instance;
        private AsyncOperation _operation;
        private bool _dirty;

        public int Version { get; private set; }
        public bool Building => _dirty || _operation != null;

        public static INavigationService For(CellSceneManager cells)
        {
            if (!cells) return null;
            if (!cells.TryGetComponent(out NavigationService service))
                service = cells.gameObject.AddComponent<NavigationService>();
            return service;
        }

        private void OnEnable()
        {
            _cells = GetComponent<CellSceneManager>();
            _cells.OnCellReadinessChanged += Changed;
            _dirty = true;
        }

        public void Submit(NavigationRequest request, NavigationResult result) =>
            _scheduler.Submit(request, result, Version);

        private void Changed(int cell, bool ready)
        {
            Version++;
            _dirty = true;
            ReleaseMesh();
        }

        private void ReleaseMesh()
        {
            if (_instance.valid) _instance.Remove();
            if (_operation != null) NavMeshBuilder.Cancel(_data);
            _operation = null;
            if (_data) Destroy(_data);
            _data = null;
            _sources.Clear();
        }

        private void OnDisable()
        {
            if (_cells) _cells.OnCellReadinessChanged -= Changed;
            ReleaseMesh();
        }

        private void LateUpdate()
        {
            if (!_cells || _cells.HasFailed) return;
            if (_dirty && _cells.Route != null)
            {
                _dirty = false;
                Build();
            }
            if (_operation != null && _operation.isDone)
            {
                _operation = null;
                _instance = NavMesh.AddNavMeshData(_data);
                _sources.Clear();
                Version++;
            }
            _scheduler.Tick(_instance.valid, Version);
        }

        private void Build()
        {
            if (!_cells.IsReady(0) || _cells.Route is not ForestCellSeam route) return;
            int last = 0;
            while (last + 1 < route.CellCount && _cells.IsReady(last + 1)) last++;
            float maxZ = last + 1 < route.CellCount ? route.BoundaryZ(last + 1) :
                (last == 0 ? 256f : route.BoundaryZ(last) + 512f);
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-256, -64, -256), new Vector3(256, 192, maxZ));
            NavMeshBuilder.CollectSources(bounds, WorldRoutePlanner.GroundMask, NavMeshCollectGeometry.PhysicsColliders,
                0, _markups, _sources);
            int kept = 0;
            for (int i = 0; i < _sources.Count; i++)
            {
                var source = _sources[i];
                var component = source.component;
                if (!component || component is Collider collider && (collider.isTrigger || collider.attachedRigidbody)) continue;
                for (int cell = 0; cell <= last; cell++)
                {
                    if (component.gameObject.scene != _cells.LoadedScene(cell)) continue;
                    _sources[kept++] = source;
                    break;
                }
            }
            _sources.RemoveRange(kept, _sources.Count - kept);
            if (kept == 0)
            {
                Debug.LogWarning("[Navigation] No ready cell colliders. Local grid only.");
                return;
            }

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentClimb = .35f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .2f;
            settings.maxJobWorkers = 2;
            _data = new NavMeshData(settings.agentTypeID);
            _operation = NavMeshBuilder.UpdateNavMeshDataAsync(_data, settings, _sources, bounds);
            if (_operation == null) Debug.LogWarning("[Navigation] NavMesh build could not start.");
        }
    }
}
