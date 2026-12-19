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
            _route = AssetDatabase.LoadAssetAtPath<ForestCellSeam>("Assets/_Project/Content/Config/ForestRoute.asset");
            Assert.That(_route, Is.Not.Null);
        }

        [Test]
        public void RouteHasFourUniqueSpawnsAndValidScenes()
        {
            Assert.That(_route.IsValid, Is.True);
            Assert.That(_route.Capacity, Is.EqualTo(4));
            Assert.That(_route.CellCount, Is.EqualTo(3));
            for (int cell = 0; cell < 3; cell++)
            {
                string path = _route.ScenePath(cell);
                Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), Is.Not.Null);
                Assert.That(SceneUtility.GetBuildIndexByScenePath(path), Is.EqualTo(-1));
            }
            Assert.That(_route.HoldZ(1), Is.EqualTo(255.4f).Within(0.001f));
            Assert.That(_route.HoldZ(2), Is.EqualTo(767.4f).Within(0.001f));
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

        [TestCase(243.99f, 1, false, false)]
        [TestCase(244f, 1, false, true)]
        [TestCase(244f, -1, false, false)]
        [TestCase(255.4f, 0, false, true)]
        [TestCase(240.41f, -1, true, true)]
        [TestCase(240.39f, -1, true, false)]
        [TestCase(268f, 0, true, true)]
        public void PrefetchAndRetention(float z, float speed, bool retained, bool expected)
        {
            Assert.That(_route.WantsCell(1, Vector3.forward * z, Vector3.forward * speed, retained),
                Is.EqualTo(expected));
        }

        [TestCase(755.99f, 1, false, false)]
        [TestCase(756f, 1, false, true)]
        [TestCase(756f, -1, false, false)]
        [TestCase(752.41f, -1, true, true)]
        [TestCase(752.39f, -1, true, false)]
        public void SecondSeamHasIndependentThresholds(float z, float speed, bool retained, bool expected)
        {
            Assert.That(_route.WantsCell(2, Vector3.forward * z, Vector3.forward * speed, retained), Is.EqualTo(expected));
        }

        [TestCase(0, 255f, 272f, 255.4f)]
        [TestCase(1, 255f, 264f, 264f)]
        [TestCase(1, 767f, 783f, 767.4f)]
        [TestCase(2, 767f, 783f, 783f)]
        [TestCase(1, 767.4f, 751f, 751f)]
        public void CrossingAndTurningBack(int opened, float previous, float desired, float expected)
        {
            Assert.That(_route.LimitZ(opened, previous, desired), Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(255.9f, 0)]
        [TestCase(256f, 1)]
        [TestCase(767.9f, 1)]
        [TestCase(768f, 2)]
        public void CellOwnershipAtSeam(float z, int expected)
        {
            Assert.That(_route.CellAt(z), Is.EqualTo(expected));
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
