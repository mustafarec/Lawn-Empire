using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LawnEmpire.Editor.QA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor
{
    public static class PressureWasherAssetBuilder
    {
        public const string OutputFolder = "Assets/_Game/Art/Equipment/PressureWasher";
        public const string UnitPrefabPath = OutputFolder + "/PressureWasherUnit.prefab";
        public const string SprayToolPrefabPath = OutputFolder + "/PressureWasherSprayTool.prefab";
        public const string DisplayPrefabPath = OutputFolder + "/PressureWasherDisplay.prefab";
        public const string MetadataPath = OutputFolder + "/PressureWasherMetadata.json";
        public const string ReviewScenePath = "Assets/_Game/Temp/PressureWasherReview.unity";

        private const string MaterialsFolder = OutputFolder + "/Materials";
        private const string MeshesFolder = OutputFolder + "/Meshes";
        private const string StringTrimmerMaterials =
            "Assets/_Game/Art/Equipment/StringTrimmer/Materials";

        private static readonly string[] RequiredMaterialNames =
        {
            "OrangePaintedPolymer",
            "GraphitePolymer",
            "MatteBlackRubber",
            "BrushedMetal",
            "DarkMechanicalMetal",
            "HoseRubber",
            "WheelRubber",
            "WaterConnectionMetal"
        };

        [MenuItem("Tools/Lawn Empire/Assets/Build Pressure Washer")]
        public static void BuildFromMenu()
        {
            BuildFromCommandLine();
        }

        [MenuItem("Tools/Lawn Empire/Assets/Build Pressure Washer Review Scene")]
        public static void BuildReviewSceneFromMenu()
        {
            BuildReviewSceneFromCommandLine();
        }

        [MenuItem("Tools/Lawn Empire/Assets/Capture Pressure Washer Review")]
        public static void CaptureReviewFromMenu()
        {
            CaptureReviewScreenshotsFromCommandLine();
        }

        public static void BuildFromCommandLine()
        {
            EnsureFolder(OutputFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(MeshesFolder);

            Dictionary<string, Material> materials = BuildMaterials();
            Dictionary<string, Mesh> meshes = BuildMeshes();
            BuildUnitPrefab(materials, meshes);
            BuildSprayToolPrefab(materials, meshes);
            BuildDisplayPrefab();
            int[] unitTriangles = GetTriangleCounts(UnitPrefabPath);
            int[] toolTriangles = GetTriangleCounts(SprayToolPrefabPath);
            WriteMetadata(unitTriangles, toolTriangles);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateGeneratedAssets();
            Debug.Log(
                $"Built native Pressure Washer prefabs. Unit triangles: " +
                $"LOD0 {unitTriangles[0]}, LOD1 {unitTriangles[1]}, LOD2 {unitTriangles[2]}; " +
                $"Spray tool: LOD0 {toolTriangles[0]}, LOD1 {toolTriangles[1]}, LOD2 {toolTriangles[2]}.");
        }

        public static void BuildReviewSceneFromCommandLine()
        {
            BuildFromCommandLine();
            EnsureFolder("Assets/_Game/Temp");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject unit = (GameObject)PrefabUtility.InstantiatePrefab(
                RequireAsset<GameObject>(UnitPrefabPath),
                scene);
            unit.name = "PressureWasherUnit";

            GameObject sprayTool = (GameObject)PrefabUtility.InstantiatePrefab(
                RequireAsset<GameObject>(SprayToolPrefabPath),
                scene);
            sprayTool.name = "PressureWasherSprayTool";
            sprayTool.SetActive(false);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "StudioGround";
            ground.transform.position = new Vector3(0f, -0.012f, 0f);
            ground.transform.localScale = new Vector3(0.35f, 1f, 0.35f);
            ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Game/Art/Prototype/EnvironmentCream.mat");

            GameObject cameraObject = new GameObject("ReviewCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.79f, 0.82f, 0.84f);
            SetCamera(camera, new Vector3(1.35f, 1.15f, 1.55f), new Vector3(0f, 0.43f, 0f));

            CreateLight("KeyLight", new Vector3(42f, -38f, 0f), 1.15f, new Color(1f, 0.93f, 0.84f));
            CreateLight("FillLight", new Vector3(58f, 132f, 0f), 0.58f, new Color(0.76f, 0.86f, 1f));
            CreateLight("RimLight", new Vector3(24f, 205f, 0f), 0.8f, new Color(1f, 0.75f, 0.54f));

            EditorSceneManager.SaveScene(scene, ReviewScenePath);
            Selection.activeGameObject = unit;
            Debug.Log($"Built ignored Pressure Washer review scene at {ReviewScenePath}.");
        }

        public static string[] CaptureReviewScreenshotsFromCommandLine()
        {
            BuildReviewSceneFromCommandLine();
            Camera camera = Object.FindFirstObjectByType<Camera>();
            GameObject unit = GameObject.Find("PressureWasherUnit");
            GameObject sprayTool = FindSceneRoot("PressureWasherSprayTool");
            if (camera == null || unit == null || sprayTool == null)
            {
                throw new InvalidOperationException("Pressure Washer review scene is incomplete.");
            }

            string folder = GetReviewCaptureFolder();
            Directory.CreateDirectory(folder);
            List<string> captures = new List<string>();
            unit.SetActive(true);
            sprayTool.SetActive(false);
            sprayTool.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Capture(
                camera,
                folder,
                "front-three-quarter.png",
                new Vector3(1.35f, 1.12f, 1.55f),
                new Vector3(0f, 0.43f, 0f),
                captures);
            Capture(
                camera,
                folder,
                "rear-three-quarter.png",
                new Vector3(-1.35f, 1.08f, -1.5f),
                new Vector3(0f, 0.43f, -0.02f),
                captures);
            Capture(
                camera,
                folder,
                "side.png",
                new Vector3(1.75f, 0.72f, 0f),
                new Vector3(0f, 0.42f, 0f),
                captures);
            Capture(
                camera,
                folder,
                "front.png",
                new Vector3(0f, 0.67f, 1.85f),
                new Vector3(0f, 0.42f, 0f),
                captures);
            Capture(
                camera,
                folder,
                "top.png",
                new Vector3(0f, 2.35f, 0.03f),
                new Vector3(0f, 0.39f, 0f),
                captures,
                Vector3.forward);
            Capture(
                camera,
                folder,
                "gameplay-isometric.png",
                new Vector3(1.45f, 1.65f, 1.35f),
                new Vector3(0f, 0.35f, 0f),
                captures);

            unit.SetActive(false);
            sprayTool.SetActive(true);
            Capture(
                camera,
                folder,
                "spray-gun-close-up.png",
                new Vector3(1.2f, 0.5f, -1.35f),
                new Vector3(0f, 0.15f, -0.34f),
                captures,
                Vector3.up,
                30f);
            Capture(
                camera,
                folder,
                "spray-tool-side.png",
                new Vector3(4f, 0.5f, 0.1f),
                new Vector3(0f, 0.16f, 0.05f),
                captures,
                Vector3.up,
                28f);
            sprayTool.transform.rotation = Quaternion.Euler(18f, -28f, -8f);
            Capture(
                camera,
                folder,
                "spray-tool-gameplay-held.png",
                new Vector3(2.8f, 1.6f, -3f),
                new Vector3(0f, 0.18f, 0.12f),
                captures,
                Vector3.up,
                28f);
            sprayTool.transform.rotation = Quaternion.identity;

            BuildComparisonSheet(
                ProjectPath("AssetSource/ThreeJS/PressureWasher/screenshots/front-three-quarter.png"),
                Path.Combine(folder, "front-three-quarter.png"),
                Path.Combine(folder, "comparison-main-front-three-quarter.png"));
            BuildComparisonSheet(
                ProjectPath("AssetSource/ThreeJS/PressureWasher/screenshots/spray-gun-close-up.png"),
                Path.Combine(folder, "spray-gun-close-up.png"),
                Path.Combine(folder, "comparison-spray-gun.png"));
            captures.Add(Path.Combine(folder, "comparison-main-front-three-quarter.png"));
            captures.Add(Path.Combine(folder, "comparison-spray-gun.png"));

            foreach (string capture in captures)
            {
                if (!LawnEmpireQaScreenshotUtility.Validate(capture, out string error))
                {
                    if (capture.IndexOf("comparison-", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        File.Exists(capture) &&
                        new FileInfo(capture).Length > 0)
                    {
                        continue;
                    }

                    throw new InvalidOperationException(error ?? $"Review screenshot is invalid: {capture}");
                }
            }

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ReviewScenePath);
            Debug.Log($"Captured {captures.Count} Pressure Washer review images under {folder}.");
            return captures.ToArray();
        }

        public static int[] GetTriangleCounts(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            LODGroup group = prefab == null ? null : prefab.GetComponent<LODGroup>();
            if (group == null)
            {
                return new[] { 0, 0, 0 };
            }

            LOD[] lods = group.GetLODs();
            int[] counts = new int[lods.Length];
            for (int lodIndex = 0; lodIndex < lods.Length; lodIndex++)
            {
                foreach (Renderer renderer in lods[lodIndex].renderers)
                {
                    MeshFilter filter = renderer == null ? null : renderer.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                    {
                        counts[lodIndex] += (int)filter.sharedMesh.GetIndexCount(0) / 3;
                    }
                }
            }

            return counts;
        }

        public static string GetRequiredMaterialPath(string materialName)
        {
            if (Array.IndexOf(RequiredMaterialNames, materialName) < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(materialName), materialName, "Unknown material.");
            }

            return materialName == "HoseRubber" ||
                   materialName == "WheelRubber" ||
                   materialName == "WaterConnectionMetal"
                ? $"{MaterialsFolder}/{materialName}.mat"
                : $"{StringTrimmerMaterials}/{materialName}.mat";
        }

        public static IReadOnlyList<string> GetRequiredMaterialNames()
        {
            return RequiredMaterialNames;
        }

        public static string GetReviewCaptureFolder()
        {
            return ProjectPath("MemoryCaptures/PressureWasher/latest");
        }

        public static void ValidateGeneratedAssets()
        {
            GameObject unit = RequireAsset<GameObject>(UnitPrefabPath);
            GameObject tool = RequireAsset<GameObject>(SprayToolPrefabPath);
            GameObject display = RequireAsset<GameObject>(DisplayPrefabPath);
            foreach (string materialName in RequiredMaterialNames)
            {
                Material material = RequireAsset<Material>(GetRequiredMaterialPath(materialName));
                if (material.shader == null ||
                    material.shader.name != "Universal Render Pipeline/Lit")
                {
                    throw new InvalidOperationException(
                        $"Pressure Washer material '{materialName}' does not use URP Lit.");
                }
            }

            RequireTriangleBudget(GetTriangleCounts(UnitPrefabPath), 14000, 22000, 6000, 10000, 1500, 3500, "unit");
            RequireTriangleBudget(GetTriangleCounts(SprayToolPrefabPath), 4000, 8000, 1500, 3500, 400, 1000, "spray tool");
            if (unit.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                tool.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 ||
                display.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
            {
                throw new InvalidOperationException("Pressure Washer art prefabs must not contain runtime scripts.");
            }
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(
                    $"{StringTrimmerMaterials}/OrangePaintedPolymer.mat") == null)
            {
                StringTrimmerAssetBuilder.BuildFromCommandLine();
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader is required for Pressure Washer materials.");
            }

            Dictionary<string, Material> materials = new Dictionary<string, Material>();
            foreach (string name in RequiredMaterialNames)
            {
                if (name == "HoseRubber" || name == "WheelRubber" || name == "WaterConnectionMetal")
                {
                    continue;
                }

                materials[name] = RequireAsset<Material>(GetRequiredMaterialPath(name));
            }

            materials["HoseRubber"] = EnsureMaterial(
                "HoseRubber", shader, new Color32(0x20, 0x24, 0x27, 0xFF), 0f, 0.24f);
            materials["WheelRubber"] = EnsureMaterial(
                "WheelRubber", shader, new Color32(0x12, 0x14, 0x16, 0xFF), 0f, 0.08f);
            materials["WaterConnectionMetal"] = EnsureMaterial(
                "WaterConnectionMetal", shader, new Color32(0x7F, 0x96, 0x9E, 0xFF), 0.84f, 0.73f);
            return materials;
        }

        private static Dictionary<string, Mesh> BuildMeshes()
        {
            return new Dictionary<string, Mesh>
            {
                ["Box"] = EnsureMesh("Box", CreateBoxMesh()),
                ["Rounded0"] = EnsureMesh("RoundedBox_LOD0", CreateRoundedBoxMesh(8)),
                ["Rounded1"] = EnsureMesh("RoundedBox_LOD1", CreateRoundedBoxMesh(4)),
                ["Rounded2"] = EnsureMesh("RoundedBox_LOD2", CreateRoundedBoxMesh(2)),
                ["Cylinder0"] = EnsureMesh("Cylinder_LOD0", CreateCylinderMesh(96)),
                ["Cylinder1"] = EnsureMesh("Cylinder_LOD1", CreateCylinderMesh(40)),
                ["Cylinder2"] = EnsureMesh("Cylinder_LOD2", CreateCylinderMesh(16)),
                ["Capsule0"] = EnsureMesh("Capsule_LOD0", CreateCapsuleMesh(32, 10)),
                ["Capsule1"] = EnsureMesh("Capsule_LOD1", CreateCapsuleMesh(24, 7)),
                ["Capsule2"] = EnsureMesh("Capsule_LOD2", CreateCapsuleMesh(12, 3)),
                ["Handle0"] = EnsureMesh("CarryHandle_LOD0", CreateCarryHandleMesh(64, 14)),
                ["Handle1"] = EnsureMesh("CarryHandle_LOD1", CreateCarryHandleMesh(32, 10)),
                ["Handle2"] = EnsureMesh("CarryHandle_LOD2", CreateCarryHandleMesh(16, 6)),
                ["Hose0"] = EnsureMesh("HoseCoil_LOD0", CreateCoilMesh(0.115f, 3f, -0.018f, 0.03f, 0.012f, 144, 12)),
                ["Hose1"] = EnsureMesh("HoseCoil_LOD1", CreateCoilMesh(0.115f, 3f, -0.018f, 0.03f, 0.012f, 64, 8)),
                ["Hose2"] = EnsureMesh("HoseCoil_LOD2", CreateCoilMesh(0.115f, 1f, 0f, 0f, 0.012f, 28, 5)),
                ["Cable0"] = EnsureMesh("PowerCableCoil_LOD0", CreateCoilMesh(0.075f, 2.2f, -0.012f, 0.018f, 0.009f, 72, 8)),
                ["Cable1"] = EnsureMesh("PowerCableCoil_LOD1", CreateCoilMesh(0.075f, 1.4f, -0.008f, 0.012f, 0.009f, 32, 6)),
                ["Cable2"] = EnsureMesh("PowerCableCoil_LOD2", CreateCoilMesh(0.075f, 1f, 0f, 0f, 0.009f, 16, 4)),
                ["Crank0"] = EnsureMesh("ReelHandle_LOD0", CreateArcMesh(0.062f, 0.013f, 20, 8)),
                ["Crank1"] = EnsureMesh("ReelHandle_LOD1", CreateArcMesh(0.062f, 0.013f, 12, 6)),
                ["Crank2"] = EnsureMesh("ReelHandle_LOD2", CreateArcMesh(0.062f, 0.013f, 8, 4)),
                ["Hook0"] = EnsureMesh("CableHooks_LOD0", CreateHookMesh(24, 8)),
                ["Hook1"] = EnsureMesh("CableHooks_LOD1", CreateHookMesh(12, 6)),
                ["Hook2"] = EnsureMesh("CableHooks_LOD2", CreateHookMesh(8, 4))
            };
        }

        private static void BuildUnitPrefab(
            Dictionary<string, Material> materials,
            Dictionary<string, Mesh> meshes)
        {
            GameObject root = new GameObject("PressureWasherUnit");
            List<Renderer>[] lodRenderers = NewLodRendererLists();
            try
            {
                Transform presentation = Child(root.transform, "PresentationRoot", Vector3.zero, new Vector3(-1.5f, 0f, 0f));
                Transform chassis = Child(presentation, "ChassisAssembly");
                Transform mainFrame = Child(chassis, "MainFrame", new Vector3(0f, 0.405f, -0.035f));
                AddGeometry(mainFrame, "Shell", meshes, "Rounded", materials["GraphitePolymer"], new Vector3(0.42f, 0.58f, 0.37f), lodRenderers);

                Transform bumper = Child(chassis, "LowerBumper", new Vector3(0f, 0.105f, -0.035f));
                AddGeometry(bumper, "Core", meshes, "Rounded", materials["MatteBlackRubber"], new Vector3(0.45f, 0.12f, 0.38f), lodRenderers);
                AddGeometry(bumper, "LeftFoot", meshes, "Cylinder", materials["MatteBlackRubber"], new Vector3(0.075f, 0.05f, 0.075f), lodRenderers, new Vector3(-0.14f, -0.052f, 0.11f));
                AddGeometry(bumper, "RightFoot", meshes, "Cylinder", materials["MatteBlackRubber"], new Vector3(0.075f, 0.05f, 0.075f), lodRenderers, new Vector3(0.14f, -0.052f, 0.11f));

                Transform servicePanel = Child(chassis, "FrontServicePanel", new Vector3(0f, 0.42f, 0.163f));
                AddGeometry(servicePanel, "Panel", meshes, "Rounded", materials["OrangePaintedPolymer"], new Vector3(0.295f, 0.32f, 0.025f), lodRenderers);
                Transform serviceInset = Child(chassis, "ServicePanelInset", new Vector3(0f, 0.44f, 0.182f));
                AddGeometry(serviceInset, "Inset", meshes, "Rounded", materials["DarkMechanicalMetal"], new Vector3(0.215f, 0.17f, 0.012f), lodRenderers, maxLod: 1);

                Transform leftWheel = Child(chassis, "LeftWheel", new Vector3(-0.242f, 0.137f, -0.105f), new Vector3(0f, 0f, 90f));
                AddGeometry(leftWheel, "Tyre", meshes, "Cylinder", materials["WheelRubber"], new Vector3(0.252f, 0.064f, 0.252f), lodRenderers);
                Transform leftHub = Child(leftWheel, "LeftWheelHub", new Vector3(0f, -0.002f, 0f));
                AddGeometry(leftHub, "Hub", meshes, "Cylinder", materials["BrushedMetal"], new Vector3(0.114f, 0.069f, 0.114f), lodRenderers);
                Transform leftCap = Child(leftWheel, "LeftWheelCap", new Vector3(0f, -0.005f, 0f));
                AddGeometry(leftCap, "Cap", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.048f, 0.072f, 0.048f), lodRenderers);

                Transform rightWheel = Child(chassis, "RightWheel", new Vector3(0.242f, 0.137f, -0.105f), new Vector3(0f, 0f, 90f));
                AddGeometry(rightWheel, "Tyre", meshes, "Cylinder", materials["WheelRubber"], new Vector3(0.252f, 0.064f, 0.252f), lodRenderers);
                Transform rightHub = Child(rightWheel, "RightWheelHub", new Vector3(0f, 0.002f, 0f));
                AddGeometry(rightHub, "Hub", meshes, "Cylinder", materials["BrushedMetal"], new Vector3(0.114f, 0.069f, 0.114f), lodRenderers);
                Transform rightCap = Child(rightWheel, "RightWheelCap", new Vector3(0f, 0.005f, 0f));
                AddGeometry(rightCap, "Cap", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.048f, 0.072f, 0.048f), lodRenderers);

                Transform axle = Child(chassis, "WheelAxle", new Vector3(0f, 0.135f, -0.105f), new Vector3(0f, 0f, 90f));
                AddGeometry(axle, "Axle", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.048f, 0.48f, 0.048f), lodRenderers);

                Transform handlePivot = Child(chassis, "HandlePivot", new Vector3(0f, 0.665f, -0.085f));
                Transform handle = Child(handlePivot, "CarryHandle", new Vector3(0f, 0f, -0.095f));
                AddGeometry(handle, "Grip", meshes, "Handle", materials["MatteBlackRubber"], Vector3.one, lodRenderers);
                Transform leftJoint = Child(handlePivot, "HandleLeftJoint", new Vector3(-0.15f, 0f, -0.095f), new Vector3(0f, 0f, 90f));
                AddGeometry(leftJoint, "Joint", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.078f, 0.04f, 0.078f), lodRenderers);
                Transform rightJoint = Child(handlePivot, "HandleRightJoint", new Vector3(0.15f, 0f, -0.095f), new Vector3(0f, 0f, 90f));
                AddGeometry(rightJoint, "Joint", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.078f, 0.04f, 0.078f), lodRenderers);

                Transform pump = Child(presentation, "PumpAssembly");
                Transform motor = Child(pump, "MotorHousing", new Vector3(0f, 0.5f, -0.125f), new Vector3(0f, 0f, 90f));
                AddGeometry(motor, "Body", meshes, "Capsule", materials["GraphitePolymer"], new Vector3(0.23f, 0.215f, 0.23f), lodRenderers);
                Transform pumpHousing = Child(pump, "PumpHousing", new Vector3(0f, 0.48f, 0.12f), new Vector3(90f, 0f, 0f));
                AddGeometry(pumpHousing, "Pump", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.21f, 0.16f, 0.21f), lodRenderers);
                Transform ventLeft = Child(pump, "VentLeft", new Vector3(-0.187f, 0.52f, -0.05f), new Vector3(0f, -90f, 0f));
                AddGeometry(ventLeft, "Vent", meshes, "Rounded", materials["MatteBlackRubber"], new Vector3(0.075f, 0.11f, 0.008f), lodRenderers, maxLod: 1);
                Transform ventRight = Child(pump, "VentRight", new Vector3(0.187f, 0.52f, -0.05f), new Vector3(0f, 90f, 0f));
                AddGeometry(ventRight, "Vent", meshes, "Rounded", materials["MatteBlackRubber"], new Vector3(0.075f, 0.11f, 0.008f), lodRenderers, maxLod: 1);
                Transform inlet = Child(pump, "WaterInletSocket", new Vector3(-0.105f, 0.29f, 0.195f), new Vector3(90f, 0f, 0f));
                AddGeometry(inlet, "Coupling", meshes, "Cylinder", materials["WaterConnectionMetal"], new Vector3(0.064f, 0.06f, 0.064f), lodRenderers);
                Transform outlet = Child(pump, "PressureOutletSocket", new Vector3(0.1f, 0.59f, 0.185f), new Vector3(90f, 0f, 0f));
                AddGeometry(outlet, "Coupling", meshes, "Cylinder", materials["WaterConnectionMetal"], new Vector3(0.056f, 0.07f, 0.056f), lodRenderers);

                Transform hoseAssembly = Child(presentation, "HoseAssembly");
                Transform reelPivot = Child(hoseAssembly, "HoseReelPivot", new Vector3(0f, 0.545f, 0.2f));
                Transform reel = Child(reelPivot, "HoseReel", Vector3.zero, new Vector3(90f, 0f, 0f));
                AddGeometry(reel, "Drum", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.22f, 0.06f, 0.22f), lodRenderers);
                AddGeometry(reel, "FrontFlange", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.28f, 0.018f, 0.28f), lodRenderers, new Vector3(0f, 0.038f, 0f));
                AddGeometry(reel, "RearFlange", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.28f, 0.018f, 0.28f), lodRenderers, new Vector3(0f, -0.038f, 0f));
                Transform hoseCoil = Child(reelPivot, "HoseCoil", Vector3.zero, new Vector3(90f, 0f, 0f));
                AddGeometry(hoseCoil, "StaticCoil", meshes, "Hose", materials["HoseRubber"], Vector3.one, lodRenderers);
                Transform reelHandle = Child(reelPivot, "ReelHandle", new Vector3(0.155f, 0.035f, 0f), new Vector3(0f, 90f, 0f));
                AddGeometry(reelHandle, "Crank", meshes, "Crank", materials["OrangePaintedPolymer"], Vector3.one, lodRenderers);
                Child(hoseAssembly, "HoseConnectionSocket", new Vector3(0.105f, 0.545f, 0.235f));

                Transform cable = Child(presentation, "CableStorageAssembly");
                Transform powerCable = Child(cable, "PowerCableCoil", new Vector3(-0.18f, 0.62f, -0.125f), new Vector3(0f, 90f, 0f));
                AddGeometry(powerCable, "StaticCoil", meshes, "Cable", materials["HoseRubber"], Vector3.one, lodRenderers);
                Transform cableHooks = Child(cable, "CableHooks", new Vector3(-0.215f, 0.6f, -0.11f), new Vector3(0f, 90f, 0f));
                AddGeometry(cableHooks, "Clip", meshes, "Hook", materials["OrangePaintedPolymer"], Vector3.one, lodRenderers);

                Child(root.transform, "GroundContactReference");
                Transform collision = Child(root.transform, "CollisionProxy", new Vector3(0f, 0.35f, -0.035f));
                BoxCollider box = collision.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(0.44f, 0.70f, 0.40f);
                box.isTrigger = true;
                box.enabled = false;

                AddLodGroup(root, lodRenderers, new Vector3(0f, 0.44f, 0f), 1.05f, 0.30f, 0.12f);
                SavePrefab(root, UnitPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildSprayToolPrefab(
            Dictionary<string, Material> materials,
            Dictionary<string, Mesh> meshes)
        {
            GameObject root = new GameObject("PressureWasherSprayTool");
            List<Renderer>[] lodRenderers = NewLodRendererLists();
            try
            {
                Transform presentation = Child(root.transform, "PresentationRoot");
                Transform gun = Child(presentation, "SprayGun", new Vector3(0f, 0.20f, -0.36f), new Vector3(0f, 3.4f, 0f));
                Transform rearGrip = Child(gun, "RearGrip", new Vector3(-0.058f, -0.095f, -0.002f), new Vector3(0f, 0f, -20.6f));
                AddGeometry(rearGrip, "Grip", meshes, "Capsule", materials["MatteBlackRubber"], new Vector3(0.07f, 0.09f, 0.07f), lodRenderers);
                AddGeometry(rearGrip, "Collar", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.082f, 0.035f, 0.082f), lodRenderers, new Vector3(0f, 0.09f, 0f));

                Transform trigger = Child(gun, "Trigger", new Vector3(0.006f, -0.062f, 0.01f), new Vector3(0f, 0f, -16f));
                AddGeometry(trigger, "Pad", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.022f, 0.066f, 0.026f), lodRenderers);

                Transform gunBody = Child(gun, "GunBody", new Vector3(0f, 0.012f, 0.005f), new Vector3(0f, 0f, 90f));
                AddGeometry(gunBody, "Body", meshes, "Capsule", materials["GraphitePolymer"], new Vector3(0.094f, 0.147f, 0.094f), lodRenderers);
                AddGeometry(gunBody, "RearCap", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.105f, 0.036f, 0.105f), lodRenderers, new Vector3(0f, -0.16f, 0f));

                Transform gunHoseSocket = Child(gun, "GunHoseSocket", new Vector3(-0.142f, -0.018f, 0.004f), new Vector3(0f, 0f, 90f));
                AddGeometry(gunHoseSocket, "Coupling", meshes, "Cylinder", materials["WaterConnectionMetal"], new Vector3(0.052f, 0.055f, 0.052f), lodRenderers);

                Transform wandSocket = Child(gun, "GunToWandSocket", new Vector3(0.15f, 0.012f, 0f));
                Transform wand = Child(wandSocket, "SprayWand");
                Transform wandTube = Child(wand, "WandTube", new Vector3(0f, 0f, 0.35f), new Vector3(90f, 0f, 0f));
                AddGeometry(wandTube, "Tube", meshes, "Cylinder", materials["BrushedMetal"], new Vector3(0.034f, 0.70f, 0.034f), lodRenderers);
                Transform nozzle = Child(wand, "NozzleHead", new Vector3(0f, 0f, 0.735f), new Vector3(90f, 0f, 0f));
                AddGeometry(nozzle, "Body", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.056f, 0.075f, 0.056f), lodRenderers);
                AddGeometry(nozzle, "AdjustmentRing", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.064f, 0.022f, 0.064f), lodRenderers, new Vector3(0f, 0.042f, 0f));
                Child(wand, "WaterSpraySocket", new Vector3(0f, 0f, 0.782f));
                Child(wand, "MistSocket", new Vector3(0f, 0f, 0.795f));

                Child(root.transform, "GroundContactReference");
                Transform collision = Child(root.transform, "CollisionProxy", new Vector3(0f, 0.15f, 0.05f));
                CapsuleCollider capsule = collision.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 2;
                capsule.radius = 0.075f;
                capsule.height = 0.92f;
                capsule.isTrigger = true;
                capsule.enabled = false;

                AddLodGroup(root, lodRenderers, new Vector3(0f, 0.15f, 0.08f), 1.05f, 0.28f, 0.10f);
                SavePrefab(root, SprayToolPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildDisplayPrefab()
        {
            GameObject root = new GameObject("PressureWasherDisplay");
            try
            {
                GameObject unit = (GameObject)PrefabUtility.InstantiatePrefab(
                    RequireAsset<GameObject>(UnitPrefabPath),
                    root.transform);
                unit.name = "PressureWasherUnit";
                unit.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                GameObject tool = (GameObject)PrefabUtility.InstantiatePrefab(
                    RequireAsset<GameObject>(SprayToolPrefabPath),
                    root.transform);
                tool.name = "PressureWasherSprayTool";
                tool.transform.SetLocalPositionAndRotation(
                    new Vector3(0.255f, 0.52f, 0.055f),
                    Quaternion.Euler(0f, -4.6f, -11f));
                SavePrefab(root, DisplayPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddGeometry(
            Transform parent,
            string detailName,
            Dictionary<string, Mesh> meshes,
            string meshFamily,
            Material material,
            Vector3 scale,
            List<Renderer>[] lodRenderers,
            Vector3? localPosition = null,
            Vector3? localRotation = null,
            int maxLod = 2,
            bool castShadows = true)
        {
            for (int lodIndex = 0; lodIndex <= maxLod; lodIndex++)
            {
                string meshKey = meshFamily == "Box" ? "Box" : meshFamily + lodIndex;
                GameObject visual = new GameObject(
                    $"{parent.name}_{detailName}_LOD{lodIndex}",
                    typeof(MeshFilter),
                    typeof(MeshRenderer));
                visual.transform.SetParent(parent, false);
                visual.transform.localPosition = localPosition ?? Vector3.zero;
                visual.transform.localRotation = Quaternion.Euler(localRotation ?? Vector3.zero);
                visual.transform.localScale = scale;
                visual.GetComponent<MeshFilter>().sharedMesh = meshes[meshKey];
                MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode =
                    castShadows && lodIndex < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = lodIndex < 2;
                lodRenderers[lodIndex].Add(renderer);
            }
        }

        private static List<Renderer>[] NewLodRendererLists()
        {
            return new[]
            {
                new List<Renderer>(),
                new List<Renderer>(),
                new List<Renderer>()
            };
        }

        private static void AddLodGroup(
            GameObject root,
            List<Renderer>[] renderers,
            Vector3 referencePoint,
            float size,
            float lod0Transition,
            float lod1Transition)
        {
            LODGroup group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.animateCrossFading = false;
            group.localReferencePoint = referencePoint;
            group.size = size;
            group.SetLODs(
                new[]
                {
                    new LOD(lod0Transition, renderers[0].ToArray()),
                    new LOD(lod1Transition, renderers[1].ToArray()),
                    new LOD(0.01f, renderers[2].ToArray())
                });
            group.RecalculateBounds();
        }

        private static Transform Child(
            Transform parent,
            string name,
            Vector3? localPosition = null,
            Vector3? localRotation = null)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition ?? Vector3.zero;
            child.transform.localRotation = Quaternion.Euler(localRotation ?? Vector3.zero);
            return child.transform;
        }

        private static Material EnsureMaterial(
            string name,
            Shader shader,
            Color color,
            float metallic,
            float smoothness)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.enableInstancing = true;
            material.renderQueue = -1;
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Opaque");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh EnsureMesh(string assetName, Mesh generated)
        {
            string path = $"{MeshesFolder}/{assetName}.asset";
            generated.name = assetName;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }

            EditorUtility.CopySerialized(generated, existing);
            existing.name = assetName;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(generated);
            return existing;
        }

        private static Mesh CreateBoxMesh()
        {
            GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                return Object.Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);
            }
            finally
            {
                Object.DestroyImmediate(primitive);
            }
        }

        private static Mesh CreateRoundedBoxMesh(int cornerSegments)
        {
            const float halfWidth = 0.5f;
            const float halfHeight = 0.5f;
            const float halfDepth = 0.5f;
            const float radius = 0.13f;
            List<Vector2> perimeter = new List<Vector2>();
            AddRoundedCorner(perimeter, halfWidth - radius, -halfHeight + radius, -90f, 0f, radius, cornerSegments);
            AddRoundedCorner(perimeter, halfWidth - radius, halfHeight - radius, 0f, 90f, radius, cornerSegments);
            AddRoundedCorner(perimeter, -halfWidth + radius, halfHeight - radius, 90f, 180f, radius, cornerSegments);
            AddRoundedCorner(perimeter, -halfWidth + radius, -halfHeight + radius, 180f, 270f, radius, cornerSegments);

            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();
            foreach (Vector2 point in perimeter)
            {
                vertices.Add(new Vector3(point.x, point.y, -halfDepth));
            }
            foreach (Vector2 point in perimeter)
            {
                vertices.Add(new Vector3(point.x, point.y, halfDepth));
            }

            int backCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, -halfDepth));
            int frontCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, halfDepth));
            int count = perimeter.Count;
            for (int index = 0; index < count; index++)
            {
                int next = (index + 1) % count;
                triangles.Add(backCenter);
                triangles.Add(next);
                triangles.Add(index);
                triangles.Add(frontCenter);
                triangles.Add(count + index);
                triangles.Add(count + next);
                AddQuad(triangles, index, count + index, next, count + next);
            }

            return CreateMesh(vertices, triangles);
        }

        private static void AddRoundedCorner(
            List<Vector2> points,
            float centerX,
            float centerY,
            float startDegrees,
            float endDegrees,
            float radius,
            int segments)
        {
            for (int index = 0; index < segments; index++)
            {
                float ratio = index / (float)segments;
                float angle = Mathf.Lerp(startDegrees, endDegrees, ratio) * Mathf.Deg2Rad;
                points.Add(new Vector2(
                    centerX + Mathf.Cos(angle) * radius,
                    centerY + Mathf.Sin(angle) * radius));
            }
        }

        private static Mesh CreateCylinderMesh(int segments)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int index = 0; index <= segments; index++)
            {
                float ratio = index / (float)segments;
                float angle = ratio * Mathf.PI * 2f;
                Vector3 normal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(normal * 0.5f + Vector3.down * 0.5f);
                vertices.Add(normal * 0.5f + Vector3.up * 0.5f);
                normals.Add(normal);
                normals.Add(normal);
                uvs.Add(new Vector2(ratio, 0f));
                uvs.Add(new Vector2(ratio, 1f));
            }

            for (int index = 0; index < segments; index++)
            {
                int baseIndex = index * 2;
                AddQuad(triangles, baseIndex, baseIndex + 1, baseIndex + 2, baseIndex + 3);
            }

            AddDisc(vertices, normals, uvs, triangles, segments, -0.5f, false);
            AddDisc(vertices, normals, uvs, triangles, segments, 0.5f, true);
            return CreateMesh(vertices, normals, uvs, triangles);
        }

        private static void AddDisc(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            int segments,
            float y,
            bool top)
        {
            int center = vertices.Count;
            Vector3 normal = top ? Vector3.up : Vector3.down;
            vertices.Add(new Vector3(0f, y, 0f));
            normals.Add(normal);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int index = 0; index <= segments; index++)
            {
                float angle = index / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * 0.5f;
                float z = Mathf.Sin(angle) * 0.5f;
                vertices.Add(new Vector3(x, y, z));
                normals.Add(normal);
                uvs.Add(new Vector2(x + 0.5f, z + 0.5f));
            }

            for (int index = 0; index < segments; index++)
            {
                triangles.Add(center);
                triangles.Add(center + index + (top ? 1 : 2));
                triangles.Add(center + index + (top ? 2 : 1));
            }
        }

        private static Mesh CreateCapsuleMesh(int radialSegments, int hemisphereRings)
        {
            List<Vector2> profile = new List<Vector2>();
            for (int ring = 0; ring <= hemisphereRings; ring++)
            {
                float angle = ring / (float)hemisphereRings * Mathf.PI * 0.5f;
                profile.Add(new Vector2(Mathf.Sin(angle) * 0.5f, 0.5f + Mathf.Cos(angle) * 0.5f));
            }
            for (int ring = 0; ring <= hemisphereRings; ring++)
            {
                float angle = ring / (float)hemisphereRings * Mathf.PI * 0.5f;
                profile.Add(new Vector2(Mathf.Cos(angle) * 0.5f, -0.5f - Mathf.Sin(angle) * 0.5f));
            }

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int ring = 0; ring < profile.Count; ring++)
            {
                Vector2 point = profile[ring];
                float centerY = Mathf.Clamp(point.y, -0.5f, 0.5f);
                for (int segment = 0; segment <= radialSegments; segment++)
                {
                    float ratio = segment / (float)radialSegments;
                    float angle = ratio * Mathf.PI * 2f;
                    Vector3 vertex = new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x);
                    vertices.Add(vertex);
                    normals.Add(new Vector3(vertex.x, vertex.y - centerY, vertex.z).normalized);
                    uvs.Add(new Vector2(ratio, ring / (float)(profile.Count - 1)));
                }
            }

            int stride = radialSegments + 1;
            for (int ring = 0; ring < profile.Count - 1; ring++)
            {
                for (int segment = 0; segment < radialSegments; segment++)
                {
                    int current = ring * stride + segment;
                    int next = current + stride;
                    if (ring > 0)
                    {
                        triangles.Add(current);
                        triangles.Add(next);
                        triangles.Add(current + 1);
                    }
                    if (ring < profile.Count - 2)
                    {
                        triangles.Add(current + 1);
                        triangles.Add(next);
                        triangles.Add(next + 1);
                    }
                }
            }

            return CreateMesh(vertices, normals, uvs, triangles);
        }

        private static Mesh CreateCarryHandleMesh(int curvedSegments, int radialSegments)
        {
            List<Vector3> path = new List<Vector3>
            {
                new Vector3(-0.15f, 0f, 0f),
                new Vector3(-0.15f, 0.19f, 0f)
            };
            for (int index = 0; index <= curvedSegments; index++)
            {
                float angle = Mathf.PI - index / (float)curvedSegments * Mathf.PI;
                path.Add(new Vector3(Mathf.Cos(angle) * 0.12f, 0.19f + Mathf.Sin(angle) * 0.04f, 0f));
            }
            path.Add(new Vector3(0.15f, 0.19f, 0f));
            path.Add(new Vector3(0.15f, 0f, 0f));
            return CreateTubeMesh(path, 0.024f, radialSegments);
        }

        private static Mesh CreateCoilMesh(
            float radius,
            float turns,
            float yStart,
            float yStep,
            float tubeRadius,
            int pathSegments,
            int radialSegments)
        {
            List<Vector3> path = new List<Vector3>();
            for (int index = 0; index <= pathSegments; index++)
            {
                float ratio = index / (float)pathSegments;
                float angle = ratio * Mathf.PI * 2f * turns;
                path.Add(new Vector3(
                    Mathf.Cos(angle) * radius,
                    yStart + ratio * yStep,
                    Mathf.Sin(angle) * radius));
            }
            return CreateTubeMesh(path, tubeRadius, radialSegments);
        }

        private static Mesh CreateArcMesh(float radius, float tubeRadius, int pathSegments, int radialSegments)
        {
            List<Vector3> path = new List<Vector3>();
            for (int index = 0; index <= pathSegments; index++)
            {
                float angle = index / (float)pathSegments * Mathf.PI;
                path.Add(new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
            return CreateTubeMesh(path, tubeRadius, radialSegments);
        }

        private static Mesh CreateHookMesh(int pathSegments, int radialSegments)
        {
            List<Vector3> controls = new List<Vector3>
            {
                new Vector3(-0.035f, 0f, 0f),
                new Vector3(-0.035f, 0.055f, 0f),
                new Vector3(0f, 0.07f, 0f),
                new Vector3(0.035f, 0.055f, 0f),
                new Vector3(0.035f, 0f, 0f)
            };
            List<Vector3> path = new List<Vector3>();
            for (int index = 0; index <= pathSegments; index++)
            {
                float scaled = index / (float)pathSegments * (controls.Count - 1);
                int segment = Mathf.Min(Mathf.FloorToInt(scaled), controls.Count - 2);
                path.Add(Vector3.Lerp(controls[segment], controls[segment + 1], scaled - segment));
            }
            return CreateTubeMesh(path, 0.012f, radialSegments);
        }

        private static Mesh CreateTubeMesh(
            IReadOnlyList<Vector3> path,
            float tubeRadius,
            int radialSegments)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int pathIndex = 0; pathIndex < path.Count; pathIndex++)
            {
                Vector3 before = path[Mathf.Max(0, pathIndex - 1)];
                Vector3 after = path[Mathf.Min(path.Count - 1, pathIndex + 1)];
                Vector3 tangent = (after - before).normalized;
                Vector3 reference = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.95f
                    ? Vector3.right
                    : Vector3.up;
                Vector3 normalAxis = Vector3.Cross(tangent, reference).normalized;
                Vector3 binormal = Vector3.Cross(tangent, normalAxis).normalized;
                for (int radial = 0; radial <= radialSegments; radial++)
                {
                    float ratio = radial / (float)radialSegments;
                    float angle = ratio * Mathf.PI * 2f;
                    Vector3 normal =
                        normalAxis * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                    vertices.Add(path[pathIndex] + normal * tubeRadius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(ratio, pathIndex / (float)(path.Count - 1)));
                }
            }

            int stride = radialSegments + 1;
            for (int pathIndex = 0; pathIndex < path.Count - 1; pathIndex++)
            {
                for (int radial = 0; radial < radialSegments; radial++)
                {
                    int current = pathIndex * stride + radial;
                    int next = current + stride;
                    triangles.Add(current);
                    triangles.Add(next);
                    triangles.Add(current + 1);
                    triangles.Add(current + 1);
                    triangles.Add(next);
                    triangles.Add(next + 1);
                }
            }
            return CreateMesh(vertices, normals, uvs, triangles);
        }

        private static Mesh CreateMesh(List<Vector3> vertices, List<int> triangles)
        {
            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateMesh(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles)
        {
            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(c);
            triangles.Add(b);
            triangles.Add(d);
        }

        private static void SavePrefab(GameObject root, string path)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success || saved == null)
            {
                throw new InvalidOperationException($"Failed to save Pressure Washer prefab at {path}.");
            }
        }

        private static void WriteMetadata(int[] unitTriangles, int[] toolTriangles)
        {
            string json =
                "{\n" +
                "  \"source\": \"AssetSource/ThreeJS/PressureWasher\",\n" +
                "  \"sourceQuality\": \"APPROVED ORIGINAL PROCEDURAL SOURCE\",\n" +
                "  \"unityUnitsPerMetre\": 1.0,\n" +
                "  \"upAxis\": \"+Y\",\n" +
                "  \"forwardAxis\": \"+Z\",\n" +
                "  \"origin\": \"GroundContactReference\",\n" +
                $"  \"unitPrefab\": \"{UnitPrefabPath}\",\n" +
                $"  \"sprayToolPrefab\": \"{SprayToolPrefabPath}\",\n" +
                $"  \"displayPrefab\": \"{DisplayPrefabPath}\",\n" +
                $"  \"unitLodTriangles\": [{unitTriangles[0]}, {unitTriangles[1]}, {unitTriangles[2]}],\n" +
                $"  \"sprayToolLodTriangles\": [{toolTriangles[0]}, {toolTriangles[1]}, {toolTriangles[2]}],\n" +
                "  \"staticHose\": \"Baked reel coil; no runtime rope or joints\",\n" +
                "  \"sprayDirection\": \"+Z from WaterSpraySocket and MistSocket\",\n" +
                "  \"gameplayOwnership\": \"None; art prefabs only\",\n" +
                "  \"collisionProxy\": \"Disabled authoring proxies only\"\n" +
                "}\n";
            File.WriteAllText(MetadataPath, json);
            AssetDatabase.ImportAsset(MetadataPath, ImportAssetOptions.ForceUpdate);
        }

        private static void RequireTriangleBudget(
            int[] counts,
            int lod0Min,
            int lod0Max,
            int lod1Min,
            int lod1Max,
            int lod2Min,
            int lod2Max,
            string label)
        {
            if (counts.Length != 3 ||
                counts[0] < lod0Min || counts[0] > lod0Max ||
                counts[1] < lod1Min || counts[1] > lod1Max ||
                counts[2] < lod2Min || counts[2] > lod2Max)
            {
                throw new InvalidOperationException(
                    $"Pressure Washer {label} triangle budget failed: [{string.Join(", ", counts)}].");
            }
        }

        private static void SetCamera(
            Camera camera,
            Vector3 position,
            Vector3 target,
            Vector3? up = null,
            float fieldOfView = 28f)
        {
            camera.fieldOfView = fieldOfView;
            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position, up ?? Vector3.up);
        }

        private static void Capture(
            Camera camera,
            string folder,
            string fileName,
            Vector3 position,
            Vector3 target,
            List<string> captures,
            Vector3? up = null,
            float fieldOfView = 28f)
        {
            SetCamera(camera, position, target, up, fieldOfView);
            string path = Path.Combine(folder, fileName);
            RenderCamera(camera, path);
            captures.Add(path);
        }

        private static void RenderCamera(Camera camera, string path)
        {
            RenderTexture target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            Texture2D image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            RenderTexture oldTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                RenderTexture.active = target;
                camera.Render();
                image.ReadPixels(new Rect(0f, 0f, 1080f, 1920f), 0, 0);
                image.Apply(false, false);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        private static void BuildComparisonSheet(string sourcePath, string unityPath, string outputPath)
        {
            Texture2D source = LoadImage(sourcePath);
            Texture2D unity = LoadImage(unityPath);
            Texture2D sheet = new Texture2D(source.width + unity.width, Math.Max(source.height, unity.height), TextureFormat.RGB24, false);
            try
            {
                Color32[] background = Enumerable.Repeat(
                        new Color32(50, 53, 56, 255),
                        sheet.width * sheet.height)
                    .ToArray();
                sheet.SetPixels32(background);
                sheet.SetPixels(0, 0, source.width, source.height, source.GetPixels());
                sheet.SetPixels(source.width, 0, unity.width, unity.height, unity.GetPixels());
                sheet.Apply(false, false);
                File.WriteAllBytes(outputPath, sheet.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(unity);
                Object.DestroyImmediate(sheet);
            }
        }

        private static Texture2D LoadImage(string path)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!File.Exists(path) || !ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
            {
                Object.DestroyImmediate(texture);
                throw new FileNotFoundException("Could not load review image.", path);
            }
            return texture;
        }

        private static GameObject FindSceneRoot(string name)
        {
            return SceneManager.GetActiveScene()
                .GetRootGameObjects()
                .SingleOrDefault(item => item.name == name);
        }

        private static void CreateLight(string name, Vector3 rotation, float intensity, Color color)
        {
            GameObject lightObject = new GameObject(name, typeof(Light));
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(rotation);
        }

        private static T RequireAsset<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new FileNotFoundException("Required Pressure Washer asset is missing.", path);
            }
            return asset;
        }

        private static string ProjectPath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), relativePath));
        }

        private static void EnsureFolder(string folderPath)
        {
            string normalized = folderPath.Replace('\\', '/');
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }
                current = next;
            }
        }
    }
}
