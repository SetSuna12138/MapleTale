using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    public enum MapPointKind
    {
        Landmark = 0, Npc = 1, Shop = 2, Portal = 3, Quest = 4, MonsterZone = 5, AreaEntrance = 6
    }

    public interface IMapPoint
    {
        string Id { get; }
        string Label { get; }
        MapPointKind Kind { get; }
        string SceneName { get; }
        Vector3 Position { get; }
        float Yaw { get; }
        int TargetId { get; }
        string IconKey { get; }
        bool ShowOnMiniMap { get; }
    }

    public interface IMapPointRegistry
    {
        event Action Changed;
        IReadOnlyCollection<IMapPoint> Points { get; }
        bool TryGet(string id, out IMapPoint point);
    }
}
