using System;
using System.IO;
using System.Linq;
using Fusion;
using Game.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class ProjectSetupTests
    {
        private static readonly string[] Layers =
        {
            "Game.Foundation", "Game.Core", "Game.Network", "Game.World",
            "Game.Gameplay", "Game.UI", "Game.Bootstrap"
        };

        [Test]
        public void PlayerContainsOnlyRuntimeLayersWithDownwardReferences()
        {
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.Player)
                .Where(a => a.name.StartsWith("Game.", StringComparison.Ordinal)).ToArray();
            CollectionAssert.AreEquivalent(Layers, assemblies.Select(a => a.name));
            foreach (var assembly in assemblies)
            {
                int index = Array.IndexOf(Layers, assembly.name);
                foreach (var dependency in assembly.assemblyReferences)
                {
                    if (!dependency.name.StartsWith("Game.", StringComparison.Ordinal))
                        continue;
                    Assert.That(Array.IndexOf(Layers, dependency.name), Is.GreaterThanOrEqualTo(0).And.LessThan(index),
                        $"{assembly.name} → {dependency.name} violates the runtime layer order.");
                }
            }
        }

        [Test]
        public void ProjectScriptsBelongToTheirOwnAssemblies()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".cs", StringComparison.Ordinal))
                    continue;

                string name = Path.GetFileNameWithoutExtension(CompilationPipeline.GetAssemblyNameFromScriptPath(path));
                Assert.That(name, Does.StartWith("Game."), path);
                if (path.StartsWith("Assets/_Project/Scripts/Editor/", StringComparison.Ordinal))
                    Assert.That(name, Is.EqualTo("Game.Editor"), path);
                if (path.StartsWith("Assets/_Project/Tests/EditMode/", StringComparison.Ordinal))
                    Assert.That(name, Is.EqualTo("Game.Tests.EditMode"), path);
            }
        }

        [Test]
        public void FusionWeavesBothAssembliesWithNetworkState()
        {
            var assemblies = NetworkProjectConfig.Global.AssembliesToWeave;
            CollectionAssert.Contains(assemblies, "Game.Network");
            CollectionAssert.Contains(assemblies, "Game.Gameplay");
        }

        [Test]
        public void SessionShortcutsUseSeparateTransparentSprites()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/BootstrapEntry.unity");
            try
            {
                var shortcuts = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))
                    .Where(component => component && component.GetType().FullName == "Game.UI.HudShortcut")
                    .ToDictionary(component => component.name);
                CollectionAssert.AreEquivalent(new[] { "Inventory", "Character" }, shortcuts.Keys);

                foreach (var pair in shortcuts)
                {
                    var shortcut = new SerializedObject(pair.Value);
                    var icon = shortcut.FindProperty("_icon").objectReferenceValue;
                    var sprite = new SerializedObject(icon).FindProperty("m_Sprite").objectReferenceValue;
                    string path = AssetDatabase.GetAssetPath(sprite);
                    string id = pair.Key == "Inventory" ? "Bundle" : "Witch";
                    Assert.That(path, Is.EqualTo($"Assets/_Project/Art/UI/UI_{id}.png"));
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
                    Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.True);
                    Assert.That(importer.mipmapEnabled, Is.False);
                    Assert.That(importer.maxTextureSize, Is.LessThanOrEqualTo(256));
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void SavedBootstrapAndAssetsAreValidWithoutChangingOpenScenes()
        {
            var scene = SceneManager.GetActiveScene();
            bool dirty = scene.isDirty;
            int previews = EditorSceneManager.previewSceneCount;
            int open = SceneManager.sceneCount;
            var issues = ProjectAssetValidator.Validate();
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
            Assert.That(scene.isDirty, Is.EqualTo(dirty));
            Assert.That(SceneManager.sceneCount, Is.EqualTo(open));
            Assert.That(EditorSceneManager.previewSceneCount, Is.EqualTo(previews));
            Assert.That(issues, Is.Empty, string.Join("\n", issues));
        }
    }
}
