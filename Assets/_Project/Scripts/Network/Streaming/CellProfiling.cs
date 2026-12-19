using System.Collections;
using Unity.Profiling;

namespace Game.Network
{
    internal static class CellProfiling
    {
        internal static readonly ProfilerMarker Load = new("Maple.Cells.RequestLoad");
        internal static readonly ProfilerMarker Unload = new("Maple.Cells.RequestUnload");
        internal static readonly ProfilerMarker LoadStep = new("Maple.Cells.LoadStep");
        internal static readonly ProfilerMarker UnloadStep = new("Maple.Cells.UnloadStep");
        internal static readonly ProfilerMarker Register = new("Maple.Cells.Register");
        internal static readonly ProfilerMarker Ground = new("Maple.Cells.Ground");
        internal static readonly ProfilerMarker Confirm = new("Maple.Cells.Confirm");

        internal static readonly ProfilerMarker Objects = new("Maple.Cells.Objects");
        internal static readonly ProfilerMarker Complete = new("Maple.Cells.Complete");

        // End each sample before yielding so asynchronous waits never count as CPU work.
        internal static IEnumerator MeasureSteps(IEnumerator operation, ProfilerMarker marker)
        {
            try
            {
                while (true)
                {
                    bool next;
                    using (marker.Auto())
                        next = operation.MoveNext();
                    if (!next)
                        yield break;
                    yield return operation.Current;
                }
            }
            finally
            {
                (operation as System.IDisposable)?.Dispose();
            }
        }
    }
}
