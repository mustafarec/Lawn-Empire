using System;
using System.Collections.Generic;
using System.Linq;
using LawnEmpire.Editor;
using LawnEmpire.Gameplay.Trimming;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class StringTrimmerAssetTests
    {
        private static readonly string[] RequiredTransforms =
        {
            "StringTrimmerRoot",
            "PresentationRoot",
            "RearAssembly",
            "BatteryPack",
            "BatterySocket",
            "MotorHousing",
            "RearGrip",
            "Trigger",
            "ShaftAssembly",
            "UpperShaft",
            "ShaftCoupling",
            "LowerShaft",
            "FrontAssistHandle",
            "CuttingAssembly",
            "CuttingHeadPivot",
            "CuttingHead",
            "CuttingLineDisc",
            "ProtectiveGuard",
            "DebrisSocket",
            "GroundContactReference",
            "CollisionProxy"
        };

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            StringTrimmerAssetBuilder.BuildFromCommandLine();
        }

        [Test]
        public void PrefabHasRequiredHierarchyAndUniqueNames()
        {
            GameObject prefab = LoadPrefab();
            Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
            HashSet<string> names = new HashSet<string>();
            foreach (Transform transform in transforms)
            {
                Assert.That(names.Add(transform.name), Is.True, $"Duplicate child name: {transform.name}");
            }

            foreach (string required in RequiredTransforms)
            {
                Assert.That(names, Does.Contain(required), required);
            }
        }

        [Test]
        public void RenderersUseOnlySharedStringTrimmerMaterials()
        {
            Renderer[] renderers = LoadPrefab().GetComponentsInChildren<Renderer>(true);
            HashSet<Material> materials = new HashSet<Material>();
            foreach (Renderer renderer in renderers)
            {
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(1), renderer.name);
                Material material = renderer.sharedMaterial;
                Assert.That(material, Is.Not.Null, renderer.name);
                Assert.That(
                    AssetDatabase.GetAssetPath(material),
                    Does.StartWith(StringTrimmerAssetBuilder.OutputFolder + "/Materials/"),
                    renderer.name);
                materials.Add(material);
            }

            Assert.That(materials.Count, Is.EqualTo(6));
        }

        [Test]
        public void ScaleOriginAndForwardMatchUnityConvention()
        {
            GameObject instance = Object.Instantiate(LoadPrefab());
            try
            {
                Assert.That(instance.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(Vector3.Dot(instance.transform.forward, Vector3.forward), Is.EqualTo(1f).Within(0.0001f));
                Assert.That(Find(instance.transform, "GroundContactReference").localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(Find(instance.transform, "CuttingHeadPivot").position.z, Is.GreaterThan(0f));
                Assert.That(Find(instance.transform, "BatteryPack").position.z, Is.LessThan(-1.2f));

                Bounds bounds = CalculateLodZeroBounds(instance);
                Assert.That(bounds.size.x, Is.InRange(0.44f, 0.52f));
                Assert.That(bounds.size.y, Is.InRange(0.95f, 1.25f));
                Assert.That(bounds.size.z, Is.InRange(1.58f, 1.86f));
                MeshFilter guard = Find(instance.transform, "ProtectiveGuard")
                    .GetComponentsInChildren<MeshFilter>(true)
                    .Single(filter => filter.name == "ProtectiveGuard_Shell_LOD0");
                Assert.That(guard.sharedMesh.bounds.size.x, Is.EqualTo(0.444f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void CollisionProxyIsSimpleDisabledAuthoringCollider()
        {
            GameObject prefab = LoadPrefab();
            Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
            Assert.That(colliders.Length, Is.EqualTo(1));
            CapsuleCollider proxy = colliders[0] as CapsuleCollider;
            Assert.That(proxy, Is.Not.Null);
            Assert.That(proxy.name, Is.EqualTo("CollisionProxy"));
            Assert.That(proxy.enabled, Is.False);
            Assert.That(proxy.isTrigger, Is.True);
            Assert.That(proxy.radius, Is.EqualTo(0.11f).Within(0.001f));
            Assert.That(proxy.height, Is.EqualTo(1.62f).Within(0.001f));
        }

        [Test]
        public void LodConfigurationAndTriangleBudgetsAreValid()
        {
            GameObject prefab = LoadPrefab();
            LODGroup group = prefab.GetComponent<LODGroup>();
            Assert.That(group, Is.Not.Null);
            LOD[] lods = group.GetLODs();
            Assert.That(lods.Length, Is.EqualTo(3));
            Assert.That(lods[0].screenRelativeTransitionHeight, Is.EqualTo(0.22f).Within(0.001f));
            Assert.That(lods[1].screenRelativeTransitionHeight, Is.EqualTo(0.08f).Within(0.001f));
            Assert.That(lods[2].screenRelativeTransitionHeight, Is.EqualTo(0.01f).Within(0.001f));

            int[] counts = StringTrimmerAssetBuilder.GetTriangleCounts(prefab);
            Assert.That(counts[0], Is.InRange(8000, 14000));
            Assert.That(counts[1], Is.InRange(3000, 6000));
            Assert.That(counts[2], Is.InRange(800, 1800));
        }

        [Test]
        public void ArtPrefabHasNoMissingOrRuntimeScripts()
        {
            GameObject prefab = LoadPrefab();
            Component[] components = prefab.GetComponentsInChildren<Component>(true);
            Assert.That(components.Any(component => component == null), Is.False, "Missing script found.");
            Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
        }

        [Test]
        public void BuilderIsIdempotent()
        {
            StringTrimmerAssetBuilder.BuildFromCommandLine();
            string prefabGuid = AssetDatabase.AssetPathToGUID(StringTrimmerAssetBuilder.PrefabPath);
            string[] materialGuids = AssetDatabase.FindAssets(
                    "t:Material",
                    new[] { StringTrimmerAssetBuilder.OutputFolder + "/Materials" })
                .OrderBy(guid => guid)
                .ToArray();
            int[] firstCounts = StringTrimmerAssetBuilder.GetTriangleCounts(LoadPrefab());
            string firstHierarchy = HierarchySignature(LoadPrefab());

            StringTrimmerAssetBuilder.BuildFromCommandLine();

            Assert.That(AssetDatabase.AssetPathToGUID(StringTrimmerAssetBuilder.PrefabPath), Is.EqualTo(prefabGuid));
            Assert.That(
                AssetDatabase.FindAssets(
                        "t:Material",
                        new[] { StringTrimmerAssetBuilder.OutputFolder + "/Materials" })
                    .OrderBy(guid => guid)
                    .ToArray(),
                Is.EqualTo(materialGuids));
            Assert.That(StringTrimmerAssetBuilder.GetTriangleCounts(LoadPrefab()), Is.EqualTo(firstCounts));
            Assert.That(HierarchySignature(LoadPrefab()), Is.EqualTo(firstHierarchy));
        }

        [Test]
        public void JobTwoUsesOnePrefabVisualAndNoLegacyPlaceholder()
        {
            Scene scene = EditorSceneManager.OpenScene(Milestone3B1Builder.Job2ScenePath, OpenSceneMode.Additive);
            try
            {
                List<Transform> transforms = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .ToList();
                Assert.That(transforms.Count(item => item.name == "StringTrimmerRoot"), Is.EqualTo(1));
                Assert.That(transforms.Any(item => item.name == "BatteryMotorHousing"), Is.False);
                Assert.That(transforms.Any(item => item.name == "HandleGrip"), Is.False);
                Assert.That(transforms.Any(item => item.name == "ContactShadow"), Is.False);

                Transform tool = transforms.Single(item => item.name == "TrimmerTool");
                Transform visual = tool.GetComponentsInChildren<Transform>(true)
                    .Single(item => item.name == "StringTrimmerRoot");
                Assert.That(tool.GetComponent<TrimmerPresentation>(), Is.Not.Null);
                Assert.That(tool.GetComponent<EdgeTrimDetector>(), Is.Not.Null);
                Assert.That(visual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject LoadPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StringTrimmerAssetBuilder.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StringTrimmerAssetBuilder.PrefabPath);
            return prefab;
        }

        private static Transform Find(Transform root, string name)
        {
            Transform result = root.GetComponentsInChildren<Transform>(true)
                .SingleOrDefault(transform => transform.name == name);
            Assert.That(result, Is.Not.Null, name);
            return result;
        }

        private static Bounds CalculateLodZeroBounds(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponent<LODGroup>().GetLODs()[0].renderers;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static string HierarchySignature(GameObject prefab)
        {
            return string.Join(
                "\n",
                prefab.GetComponentsInChildren<Transform>(true)
                    .Select(transform =>
                        $"{Path(transform)}|{transform.localPosition:F4}|{transform.localEulerAngles:F3}|{transform.localScale:F4}"));
        }

        private static string Path(Transform transform)
        {
            return transform.parent == null
                ? transform.name
                : Path(transform.parent) + "/" + transform.name;
        }
    }
}
