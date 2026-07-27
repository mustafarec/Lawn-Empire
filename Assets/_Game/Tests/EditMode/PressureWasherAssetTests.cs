using System;
using System.Collections.Generic;
using System.Linq;
using LawnEmpire.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LawnEmpire.Tests.EditMode
{
    public sealed class PressureWasherAssetTests
    {
        private static readonly string[] UnitHierarchy =
        {
            "PressureWasherUnit",
            "PresentationRoot",
            "ChassisAssembly",
            "MainFrame",
            "LowerBumper",
            "FrontServicePanel",
            "LeftWheel",
            "RightWheel",
            "WheelAxle",
            "CarryHandle",
            "HandlePivot",
            "PumpAssembly",
            "MotorHousing",
            "PumpHousing",
            "VentLeft",
            "VentRight",
            "WaterInletSocket",
            "PressureOutletSocket",
            "HoseAssembly",
            "HoseReel",
            "HoseReelPivot",
            "HoseCoil",
            "ReelHandle",
            "HoseConnectionSocket",
            "CableStorageAssembly",
            "PowerCableCoil",
            "CableHooks",
            "GroundContactReference",
            "CollisionProxy"
        };

        private static readonly string[] ToolHierarchy =
        {
            "PressureWasherSprayTool",
            "PresentationRoot",
            "SprayGun",
            "RearGrip",
            "Trigger",
            "GunBody",
            "GunHoseSocket",
            "GunToWandSocket",
            "SprayWand",
            "WandTube",
            "NozzleHead",
            "WaterSpraySocket",
            "MistSocket",
            "GroundContactReference",
            "CollisionProxy"
        };

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            PressureWasherAssetBuilder.BuildFromCommandLine();
        }

        [Test]
        public void AllThreePrefabsExist()
        {
            Assert.That(Load(PressureWasherAssetBuilder.UnitPrefabPath), Is.Not.Null);
            Assert.That(Load(PressureWasherAssetBuilder.SprayToolPrefabPath), Is.Not.Null);
            Assert.That(Load(PressureWasherAssetBuilder.DisplayPrefabPath), Is.Not.Null);
        }

        [Test]
        public void RequiredHierarchyExists()
        {
            AssertRequiredNames(Load(PressureWasherAssetBuilder.UnitPrefabPath), UnitHierarchy);
            AssertRequiredNames(Load(PressureWasherAssetBuilder.SprayToolPrefabPath), ToolHierarchy);
        }

        [Test]
        public void ChildNamesAreUniqueWithinReusablePrefabs()
        {
            AssertUniqueNames(Load(PressureWasherAssetBuilder.UnitPrefabPath));
            AssertUniqueNames(Load(PressureWasherAssetBuilder.SprayToolPrefabPath));
        }

        [Test]
        public void AllRequiredMaterialsExist()
        {
            foreach (string name in PressureWasherAssetBuilder.GetRequiredMaterialNames())
            {
                Assert.That(
                    AssetDatabase.LoadAssetAtPath<Material>(
                        PressureWasherAssetBuilder.GetRequiredMaterialPath(name)),
                    Is.Not.Null,
                    name);
            }
        }

        [Test]
        public void MaterialReferencesAreValidAndShared()
        {
            HashSet<Material> allowed = PressureWasherAssetBuilder.GetRequiredMaterialNames()
                .Select(name => AssetDatabase.LoadAssetAtPath<Material>(
                    PressureWasherAssetBuilder.GetRequiredMaterialPath(name)))
                .ToHashSet();
            Renderer[] renderers = Load(PressureWasherAssetBuilder.DisplayPrefabPath)
                .GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(1), renderer.name);
                Assert.That(renderer.sharedMaterial, Is.Not.Null, renderer.name);
                Assert.That(allowed, Does.Contain(renderer.sharedMaterial), renderer.name);
            }
            Assert.That(renderers.Select(item => item.sharedMaterial).Distinct().Count(), Is.EqualTo(8));
        }

        [Test]
        public void MainUnitHasThreeLods()
        {
            AssertThreeLods(Load(PressureWasherAssetBuilder.UnitPrefabPath));
        }

        [Test]
        public void SprayToolHasThreeLods()
        {
            AssertThreeLods(Load(PressureWasherAssetBuilder.SprayToolPrefabPath));
        }

        [Test]
        public void TriangleCountsRemainWithinBudgets()
        {
            int[] unit = PressureWasherAssetBuilder.GetTriangleCounts(
                PressureWasherAssetBuilder.UnitPrefabPath);
            Assert.That(unit[0], Is.InRange(14000, 22000));
            Assert.That(unit[1], Is.InRange(6000, 10000));
            Assert.That(unit[2], Is.InRange(1500, 3500));

            int[] tool = PressureWasherAssetBuilder.GetTriangleCounts(
                PressureWasherAssetBuilder.SprayToolPrefabPath);
            Assert.That(tool[0], Is.InRange(4000, 8000));
            Assert.That(tool[1], Is.InRange(1500, 3500));
            Assert.That(tool[2], Is.InRange(400, 1000));
        }

        [Test]
        public void RequiredPivotsExist()
        {
            GameObject unit = Load(PressureWasherAssetBuilder.UnitPrefabPath);
            foreach (string name in new[]
                     {
                         "LeftWheel", "RightWheel", "HoseReelPivot", "ReelHandle", "HandlePivot"
                     })
            {
                Assert.That(Find(unit, name), Is.Not.Null, name);
            }

            GameObject tool = Load(PressureWasherAssetBuilder.SprayToolPrefabPath);
            foreach (string name in new[] { "Trigger", "GunToWandSocket", "NozzleHead" })
            {
                Assert.That(Find(tool, name), Is.Not.Null, name);
            }
        }

        [Test]
        public void RequiredSocketsExist()
        {
            GameObject unit = Load(PressureWasherAssetBuilder.UnitPrefabPath);
            foreach (string name in new[]
                     {
                         "WaterInletSocket", "PressureOutletSocket", "HoseConnectionSocket"
                     })
            {
                Assert.That(Find(unit, name), Is.Not.Null, name);
            }

            GameObject tool = Load(PressureWasherAssetBuilder.SprayToolPrefabPath);
            foreach (string name in new[]
                     {
                         "GunHoseSocket", "GunToWandSocket", "WaterSpraySocket", "MistSocket"
                     })
            {
                Assert.That(Find(tool, name), Is.Not.Null, name);
            }
        }

        [Test]
        public void GroundContactReferenceExistsOnReusablePrefabs()
        {
            foreach (string path in new[]
                     {
                         PressureWasherAssetBuilder.UnitPrefabPath,
                         PressureWasherAssetBuilder.SprayToolPrefabPath
                     })
            {
                Transform ground = Find(Load(path), "GroundContactReference");
                Assert.That(ground.localPosition, Is.EqualTo(Vector3.zero));
            }
        }

        [Test]
        public void CollisionProxiesAreSimpleAndDisabled()
        {
            Collider[] unit = Load(PressureWasherAssetBuilder.UnitPrefabPath)
                .GetComponentsInChildren<Collider>(true);
            Assert.That(unit.Length, Is.EqualTo(1));
            Assert.That(unit[0], Is.TypeOf<BoxCollider>());
            Assert.That(unit[0].name, Is.EqualTo("CollisionProxy"));
            Assert.That(unit[0].enabled, Is.False);
            Assert.That(unit[0].isTrigger, Is.True);

            Collider[] tool = Load(PressureWasherAssetBuilder.SprayToolPrefabPath)
                .GetComponentsInChildren<Collider>(true);
            Assert.That(tool.Length, Is.EqualTo(1));
            Assert.That(tool[0], Is.TypeOf<CapsuleCollider>());
            Assert.That(tool[0].name, Is.EqualTo("CollisionProxy"));
            Assert.That(tool[0].enabled, Is.False);
            Assert.That(tool[0].isTrigger, Is.True);
        }

        [Test]
        public void PrefabsContainNoMissingScripts()
        {
            foreach (GameObject prefab in LoadAllPrefabs())
            {
                Assert.That(
                    prefab.GetComponentsInChildren<Component>(true).Any(item => item == null),
                    Is.False,
                    prefab.name);
            }
        }

        [Test]
        public void PrefabsContainNoRuntimeUpdateComponents()
        {
            foreach (GameObject prefab in LoadAllPrefabs())
            {
                Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty, prefab.name);
            }
        }

        [Test]
        public void PrefabsContainNoGameplayControllers()
        {
            foreach (GameObject prefab in LoadAllPrefabs())
            {
                Assert.That(
                    prefab.GetComponentsInChildren<Component>(true)
                        .Any(item =>
                            item != null &&
                            (item.GetType().Namespace ?? string.Empty).StartsWith(
                                "LawnEmpire.Gameplay",
                                StringComparison.Ordinal)),
                    Is.False,
                    prefab.name);
            }
        }

        [Test]
        public void MaterialsUseSupportedUrpShader()
        {
            foreach (string name in PressureWasherAssetBuilder.GetRequiredMaterialNames())
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(
                    PressureWasherAssetBuilder.GetRequiredMaterialPath(name));
                Assert.That(material.shader, Is.Not.Null, name);
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"), name);
            }
        }

        [Test]
        public void ScaleAndForwardDirectionMatchUnityConvention()
        {
            foreach (GameObject prefab in new[]
                     {
                         Load(PressureWasherAssetBuilder.UnitPrefabPath),
                         Load(PressureWasherAssetBuilder.SprayToolPrefabPath)
                     })
            {
                Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one), prefab.name);
                Assert.That(
                    Vector3.Dot(prefab.transform.forward, Vector3.forward),
                    Is.EqualTo(1f).Within(0.0001f),
                    prefab.name);
            }

            GameObject tool = Load(PressureWasherAssetBuilder.SprayToolPrefabPath);
            Transform spray = Find(tool, "WaterSpraySocket");
            Transform wand = Find(tool, "SprayWand");
            Assert.That(
                Vector3.Dot(spray.forward, wand.forward),
                Is.GreaterThan(0.999f),
                "WaterSpraySocket must emit along the tool's local +Z axis.");
        }

        [Test]
        public void BuilderIsTwoRunIdempotent()
        {
            PressureWasherAssetBuilder.BuildFromCommandLine();
            string unitGuid = AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.UnitPrefabPath);
            string toolGuid = AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.SprayToolPrefabPath);
            string displayGuid = AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.DisplayPrefabPath);
            string[] signatures =
            {
                HierarchySignature(Load(PressureWasherAssetBuilder.UnitPrefabPath)),
                HierarchySignature(Load(PressureWasherAssetBuilder.SprayToolPrefabPath)),
                HierarchySignature(Load(PressureWasherAssetBuilder.DisplayPrefabPath))
            };

            PressureWasherAssetBuilder.BuildFromCommandLine();

            Assert.That(AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.UnitPrefabPath), Is.EqualTo(unitGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.SprayToolPrefabPath), Is.EqualTo(toolGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(PressureWasherAssetBuilder.DisplayPrefabPath), Is.EqualTo(displayGuid));
            Assert.That(HierarchySignature(Load(PressureWasherAssetBuilder.UnitPrefabPath)), Is.EqualTo(signatures[0]));
            Assert.That(HierarchySignature(Load(PressureWasherAssetBuilder.SprayToolPrefabPath)), Is.EqualTo(signatures[1]));
            Assert.That(HierarchySignature(Load(PressureWasherAssetBuilder.DisplayPrefabPath)), Is.EqualTo(signatures[2]));
        }

        [Test]
        public void BuilderDoesNotDuplicateMeshesOrMaterials()
        {
            int meshCount = AssetDatabase.FindAssets(
                "t:Mesh",
                new[] { PressureWasherAssetBuilder.OutputFolder + "/Meshes" }).Length;
            int materialCount = AssetDatabase.FindAssets(
                "t:Material",
                new[] { PressureWasherAssetBuilder.OutputFolder + "/Materials" }).Length;
            PressureWasherAssetBuilder.BuildFromCommandLine();
            Assert.That(
                AssetDatabase.FindAssets(
                    "t:Mesh",
                    new[] { PressureWasherAssetBuilder.OutputFolder + "/Meshes" }).Length,
                Is.EqualTo(meshCount));
            Assert.That(
                AssetDatabase.FindAssets(
                    "t:Material",
                    new[] { PressureWasherAssetBuilder.OutputFolder + "/Materials" }).Length,
                Is.EqualTo(materialCount));
            Assert.That(materialCount, Is.EqualTo(3), "Only pressure-washer-specific materials are local.");
        }

        [Test]
        public void DisplayContainsOneUnitAndOneSprayTool()
        {
            Transform[] transforms = Load(PressureWasherAssetBuilder.DisplayPrefabPath)
                .GetComponentsInChildren<Transform>(true);
            Assert.That(transforms.Count(item => item.name == "PressureWasherUnit"), Is.EqualTo(1));
            Assert.That(transforms.Count(item => item.name == "PressureWasherSprayTool"), Is.EqualTo(1));
        }

        private static IEnumerable<GameObject> LoadAllPrefabs()
        {
            yield return Load(PressureWasherAssetBuilder.UnitPrefabPath);
            yield return Load(PressureWasherAssetBuilder.SprayToolPrefabPath);
            yield return Load(PressureWasherAssetBuilder.DisplayPrefabPath);
        }

        private static GameObject Load(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            return prefab;
        }

        private static Transform Find(GameObject prefab, string name)
        {
            return prefab.GetComponentsInChildren<Transform>(true)
                .SingleOrDefault(item => item.name == name);
        }

        private static void AssertRequiredNames(GameObject prefab, IEnumerable<string> required)
        {
            HashSet<string> names = prefab.GetComponentsInChildren<Transform>(true)
                .Select(item => item.name)
                .ToHashSet();
            foreach (string name in required)
            {
                Assert.That(names, Does.Contain(name), name);
            }
        }

        private static void AssertUniqueNames(GameObject prefab)
        {
            string duplicate = prefab.GetComponentsInChildren<Transform>(true)
                .GroupBy(item => item.name)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .FirstOrDefault();
            Assert.That(duplicate, Is.Null, $"Duplicate name in {prefab.name}: {duplicate}");
        }

        private static void AssertThreeLods(GameObject prefab)
        {
            LODGroup group = prefab.GetComponent<LODGroup>();
            Assert.That(group, Is.Not.Null, prefab.name);
            LOD[] lods = group.GetLODs();
            Assert.That(lods.Length, Is.EqualTo(3), prefab.name);
            Assert.That(lods.All(lod => lod.renderers.Length > 0), Is.True, prefab.name);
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
