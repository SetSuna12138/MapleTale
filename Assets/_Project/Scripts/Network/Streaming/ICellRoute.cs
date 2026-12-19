using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Network
{
    public interface ICellRoute
    {
        int CellCount { get; }
        string ScenePath(int cell);
        int Capacity { get; }
        Vector3 SpawnPoint(int slot);
        bool IsValid { get; }
        int CellAt(float z);
        bool WantsCell(int cell, Vector3 position, Vector3 velocity, bool retained);
        float LimitZ(int openThrough, float previousZ, float desiredZ);
        bool HasLandingGround(int cell, Scene scene, RaycastHit[] hits);
    }
}
