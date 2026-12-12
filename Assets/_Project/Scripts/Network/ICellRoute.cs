using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Network
{
    public interface ICellRoute
    {
        int StartCellIndex { get; }
        string NextCellPath { get; }
        int Capacity { get; }
        Vector3 SpawnPoint(int slot);
        float BoundaryZ { get; }
        float HoldZ { get; }
        bool IsValid { get; }
        bool WantsNextCell(Vector3 position, Vector3 velocity, bool retained);
        bool HasLandingGround(Scene scene, RaycastHit[] hits);
    }
}
