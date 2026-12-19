using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    public interface INavigationService
    {
        int Version { get; }
        bool Building { get; }
        void Submit(NavigationRequest request, NavigationResult result);
    }

    public readonly struct NavigationRequest
    {
        internal readonly PhysicsScene Scene;
        internal readonly Vector3 Start, End, Size, Home;
        internal readonly float Radius, Leash;
        internal readonly int Mask;
        internal readonly bool GridOnly, AllowPartial;

        // Start and End are ground points. Grid fallback uses body centres internally.
        public NavigationRequest(PhysicsScene scene, Vector3 start, Vector3 end, Vector3 size,
            int mask, float radius, Vector3 home = default, float leash = float.PositiveInfinity,
            bool gridOnly = false, bool allowPartial = false)
        {
            Scene = scene;
            Start = start;
            End = end;
            Size = size;
            Mask = mask;
            Radius = radius;
            Home = home;
            Leash = leash;
            GridOnly = gridOnly;
            AllowPartial = allowPartial;
        }
    }

    // A caller owns its result and can cancel or replace a queued request in place.
    public sealed class NavigationResult
    {
        internal readonly Vector3[] Corners = new Vector3[128];
        internal NavigationRequest Request;
        internal bool Queued, UsingGrid;
        internal GroundRoute Grid;
        internal int ExpandedBudget;
        public RouteStatus Status { get; internal set; }
        public int Version { get; internal set; }
        public bool Partial { get; internal set; }
        public bool IsGrid => UsingGrid;
        public int Count => Status == RouteStatus.Found ? (UsingGrid ? Grid.Count : CornerCount) : 0;
        internal int CornerCount;
        public Vector3 Point(int index) => UsingGrid
            ? Grid.Point(index) - Vector3.up * (Request.Size.y * .5f) : Corners[index];

        public void Cancel() => Status = RouteStatus.Idle;
    }

    internal sealed class NavMeshPathfinder
    {
        private NavMeshPath _path;

        internal bool Calculate(NavigationResult result)
        {
            _path ??= new NavMeshPath();
            var r = result.Request;
            if (r.GridOnly || !NavMesh.SamplePosition(r.Start, out var start, 1.25f, NavMesh.AllAreas))
                return false;

            bool sampled = NavMesh.SamplePosition(r.End, out var end, Mathf.Max(.55f, r.Radius), NavMesh.AllAreas);
            if (!sampled && r.AllowPartial)
            {
                // Map clicks may land on a roof, cliff or outside the walkable surface.
                sampled = NavMesh.SamplePosition(r.End, out end, 8f, NavMesh.AllAreas) ||
                    NavMesh.SamplePosition(r.End, out end, 64f, NavMesh.AllAreas);
                if (!sampled && NavMesh.Raycast(start.position, r.End, out var edge, NavMesh.AllAreas))
                    sampled = NavMesh.SamplePosition(edge.position, out end, 1f, NavMesh.AllAreas);
            }
            if (!sampled || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path) ||
                _path.status == NavMeshPathStatus.PathInvalid)
            {
                if (!r.AllowPartial || !NavMesh.Raycast(start.position, r.End, out var stop, NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(stop.position, out end, .5f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path)) return false;
            }
            bool partial = _path.status == NavMeshPathStatus.PathPartial;
            if (_path.status != NavMeshPathStatus.PathComplete && !(r.AllowPartial && partial)) return false;
            int count = _path.GetCornersNonAlloc(result.Corners);
            if (count < 1 || count >= result.Corners.Length) return false;
            Vector3 last = result.Corners[count - 1];
            if (!partial && (last - end.position).sqrMagnitude > .04f) return false;
            for (int i = 0; i < count; i++)
            {
                var delta = result.Corners[i] - r.Home;
                if (delta.x * delta.x + delta.z * delta.z > r.Leash * r.Leash) return false;
            }
            var offset = last - r.End;
            offset.y = 0;
            result.Partial = r.AllowPartial && (partial || offset.sqrMagnitude > r.Radius * r.Radius);
            result.CornerCount = count;
            return true;
        }
    }

    public sealed class NavigationScheduler
    {
        private readonly Queue<NavigationResult> _pending = new(64);
        private readonly NavMeshPathfinder _mesh = new();

        public void Submit(NavigationRequest request, NavigationResult result, int version)
        {
            result.Status = RouteStatus.Searching;
            result.Version = version;
            result.Request = request;
            result.UsingGrid = false;
            result.Partial = false;
            result.ExpandedBudget = 0;
            if (result.Queued) return;
            result.Queued = true;
            _pending.Enqueue(result);
        }

        public void Tick(bool meshReady, int version)
        {
            int remaining = Mathf.Min(4, _pending.Count);
            while (remaining-- > 0)
            {
                var result = _pending.Dequeue();
                result.Queued = false;
                if (result.Status != RouteStatus.Searching) continue;
                var request = result.Request;
                if (result.Version != version || !request.Scene.IsValid())
                {
                    result.Cancel();
                    continue;
                }
                if (!result.UsingGrid)
                {
                    if (meshReady && _mesh.Calculate(result))
                    {
                        result.Status = RouteStatus.Found;
                        continue;
                    }
                    var delta = request.Start - request.End;
                    if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.z)) > 16f)
                    {
                        result.Status = RouteStatus.LimitReached;
                        continue;
                    }
                    result.UsingGrid = true;
                    result.Grid ??= new GroundRoute();
                    result.Grid.Begin(request.Scene, request.Start + Vector3.up * (.5f * request.Size.y),
                        request.End, request.Size, request.Mask, request.Radius, request.Home, request.Leash);
                }
                result.Status = result.Grid.Advance(8);
                result.ExpandedBudget += 8;
                if (result.Status == RouteStatus.Searching && result.ExpandedBudget >= 512)
                    result.Status = RouteStatus.LimitReached;
                if (result.Status != RouteStatus.Searching)
                {
                    if (request.AllowPartial && result.Grid.TryFinishNearest())
                    {
                        result.Partial = true;
                        result.Status = RouteStatus.Found;
                    }
                    continue;
                }
                result.Queued = true;
                _pending.Enqueue(result);
            }
        }
    }
}
