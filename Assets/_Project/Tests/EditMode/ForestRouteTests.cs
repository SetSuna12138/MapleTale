using Fusion;
using Game.Network;
using Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class ForestRouteTests
    {
        private ForestCellSeam _route;

        [SetUp]
        public void LoadRoute()
        {
            _route = AssetDatabase.LoadAssetAtPath<ForestCellSeam>("Assets/_Project/Content/Config/ForestAB.asset");
            Assert.That(_route, Is.Not.Null);
        }

        [Test]
        public void RouteHasFourUniqueSpawnsAndValidScenes()
        {
            Assert.That(_route.IsValid, Is.True);
            Assert.That(_route.Capacity, Is.EqualTo(4));
            Assert.That(SceneUtility.GetScenePathByBuildIndex(_route.StartCellIndex), Does.EndWith("Cell_Forest_01.unity"));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(_route.NextCellPath), Is.Not.Null);
            Assert.That(_route.HoldZ, Is.EqualTo(49.4f).Within(0.001f));
            Assert.That(_route.PrefetchZ, Is.EqualTo(38f).Within(0.001f));
            Assert.That(_route.ReleaseZ, Is.EqualTo(34.4f).Within(0.001f));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(4)]
        public void RejectsInvalidCapacityOrDuplicateSpawn(int slots)
        {
            var copy = Object.Instantiate(_route);
            try
            {
                var settings = new SerializedObject(copy);
                var spawns = settings.FindProperty("_spawnPoints");
                spawns.arraySize = slots;
                if (slots == 4)
                    spawns.GetArrayElementAtIndex(3).vector3Value = _route.SpawnPoint(0);
                else if (slots == 5)
                    spawns.GetArrayElementAtIndex(4).vector3Value = Vector3.right * 10;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(copy.IsValid, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        [TestCase(37.99f, 1, false, false)]
        [TestCase(38f, 1, false, true)]
        [TestCase(38f, -1, false, false)]
        [TestCase(49.4f, 0, false, true)]
        [TestCase(34.41f, -1, true, true)]
        [TestCase(34.39f, -1, true, false)]
        [TestCase(62f, 0, true, true)]
        public void PrefetchAndRetention(float z, float speed, bool retained, bool expected)
        {
            Assert.That(_route.WantsNextCell(Vector3.forward * z, Vector3.forward * speed, retained),
                Is.EqualTo(expected));
        }

        [Test]
        public void LateDuplicateAndReusedSlotCannotConfirmAnotherLoad()
        {
            var state = new CellConfirmations();
            var player = PlayerRef.FromIndex(1);
            state.Begin(1);
            state.Acknowledge(player, 1);
            state.Acknowledge(player, 1);
            Assert.That(state.IsReady(player), Is.True);
            state.Begin(-1);
            state.Acknowledge(player, 1);
            Assert.That(state.IsReady(player), Is.False);
            state.Begin(2);
            state.Acknowledge(player, -1);
            Assert.That(state.IsReady(player), Is.False);
            state.Acknowledge(player, 2);
            state.Forget(player);
            Assert.That(state.IsReady(player), Is.False);
        }

        [Test]
        public void DeadlinesArePerPlayerAndDisconnectIsBounded()
        {
            var state = new CellConfirmations();
            var first = PlayerRef.FromIndex(0);
            var late = PlayerRef.FromIndex(1);
            state.Begin(1);
            Assert.That(state.Check(first, 100), Is.EqualTo(CellConfirmations.Status.Waiting));
            Assert.That(state.Check(first, 144.9), Is.EqualTo(CellConfirmations.Status.Waiting));
            Assert.That(state.Check(late, 145), Is.EqualTo(CellConfirmations.Status.Waiting));
            Assert.That(state.Check(first, 145), Is.EqualTo(CellConfirmations.Status.TimedOut));
            state.MarkDisconnecting(first, 145);
            state.Acknowledge(first, 1);
            Assert.That(state.Check(first, 146), Is.EqualTo(CellConfirmations.Status.Waiting));
            Assert.That(state.Check(first, 155), Is.EqualTo(CellConfirmations.Status.Failed));
            state.Forget(first);
            state.Acknowledge(late, 1);
            Assert.That(state.Check(late, 155), Is.EqualTo(CellConfirmations.Status.Ready));
        }
    }
}
