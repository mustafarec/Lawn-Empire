using System;
using System.Collections.Generic;
using LawnEmpire.Data;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Input;
using LawnEmpire.Services;
using LawnEmpire.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor
{
    public static class MowingPrototypeBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Prototype_Mowing.unity";
        private const string SceneRootName = "MowingPrototype";
        private const string DataFolder = "Assets/_Game/Data/Prototype";
        private const string MaterialFolder = "Assets/_Game/Art/Prototype";
        private const string GrassMaterialPath = MaterialFolder + "/GrassPresentation.mat";
        private const string MowerDarkMaterialPath = MaterialFolder + "/MowerDark.mat";
        private const string MowerBlackMaterialPath = MaterialFolder + "/MowerBlack.mat";
        private const string EnvironmentGroundMaterialPath = MaterialFolder + "/EnvironmentGround.mat";
        private const string EnvironmentCreamMaterialPath = MaterialFolder + "/EnvironmentCream.mat";
        private const string ShrubMaterialPath = MaterialFolder + "/Shrub.mat";
        private const string StreetMaterialPath = MaterialFolder + "/Street.mat";
        private const string ConcreteMaterialPath = MaterialFolder + "/Concrete.mat";
        private const string HouseWallMaterialPath = MaterialFolder + "/HouseWall.mat";
        private const string WindowMaterialPath = MaterialFolder + "/Window.mat";
        private const string SoilMaterialPath = MaterialFolder + "/Soil.mat";

        [MenuItem("Tools/Lawn Empire/Build Mowing Prototype")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildInternal();
        }

        [MenuItem("Tools/Lawn Empire/Validate Mowing Prototype")]
        public static void ValidateFromMenu()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateSceneOrThrow(scene);
            Debug.Log("Lawn Empire mowing prototype validation passed.");
        }

        public static void BuildFromCommandLine()
        {
            BuildInternal();
        }

        public static void ValidateFromCommandLine()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateSceneOrThrow(scene);
            Debug.Log("Lawn Empire mowing prototype validation passed.");
        }

        public static void BuildAndroidValidationFromCommandLine()
        {
            string outputPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LawnEmpire-M25-Android.apk");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Android validation build failed: {report.summary.result}.");
            }

            Debug.Log($"Android validation build succeeded: {outputPath} ({report.summary.totalSize} bytes).");
        }

        public static void BuildTwiceAndValidateFromCommandLine()
        {
            BuildInternal();
            BuildInternal();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateSceneOrThrow(scene);
            Debug.Log("Lawn Empire mowing prototype two-run idempotency validation passed.");
        }

        private static void BuildInternal()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(MaterialFolder);

            LawnPrototypeConfig lawnConfig = GetOrCreateAsset<LawnPrototypeConfig>($"{DataFolder}/LawnPrototypeConfig.asset");
            MowerConfig mowerConfig = GetOrCreateAsset<MowerConfig>($"{DataFolder}/MowerConfig.asset");
            CameraConfig cameraConfig = GetOrCreateAsset<CameraConfig>($"{DataFolder}/CameraConfig.asset");
            FeedbackConfig feedbackConfig = GetOrCreateAsset<FeedbackConfig>($"{DataFolder}/FeedbackConfig.asset");
            UpgradePresentationDefaults(lawnConfig, cameraConfig);

            Shader litShader = RequireShader("Universal Render Pipeline/Lit");
            Shader particleShader = RequireShader("Universal Render Pipeline/Particles/Unlit");
            Shader grassShader = RequireShader("Lawn Empire/Grass Vertex Color");
            Material lawnBaseMaterial = GetOrCreateMaterial($"{MaterialFolder}/LawnBase.mat", litShader, new Color(0.15f, 0.36f, 0.1f));
            Material grassMaterial = GetOrCreateMaterial(GrassMaterialPath, grassShader, Color.white);
            Material mowerMaterial = GetOrCreateMaterial($"{MaterialFolder}/Mower.mat", litShader, new Color(0.95f, 0.35f, 0.08f));
            Material boundaryMaterial = GetOrCreateMaterial($"{MaterialFolder}/Boundary.mat", litShader, new Color(0.58f, 0.5f, 0.37f));
            Material particleMaterial = GetOrCreateMaterial($"{MaterialFolder}/GrassParticle.mat", particleShader, new Color(0.35f, 0.8f, 0.18f));
            Material mowerDarkMaterial = GetOrCreateMaterial(MowerDarkMaterialPath, litShader, new Color(0.16f, 0.19f, 0.18f));
            Material mowerBlackMaterial = GetOrCreateMaterial(MowerBlackMaterialPath, litShader, new Color(0.045f, 0.055f, 0.05f));
            Material environmentGroundMaterial = GetOrCreateMaterial(EnvironmentGroundMaterialPath, litShader, new Color(0.43f, 0.46f, 0.31f));
            Material environmentCreamMaterial = GetOrCreateMaterial(EnvironmentCreamMaterialPath, litShader, new Color(0.95f, 0.88f, 0.7f));
            Material shrubMaterial = GetOrCreateMaterial(ShrubMaterialPath, litShader, new Color(0.1f, 0.32f, 0.11f));
            Material streetMaterial = GetOrCreateMaterial(StreetMaterialPath, litShader, new Color(0.16f, 0.19f, 0.2f));
            Material concreteMaterial = GetOrCreateMaterial(ConcreteMaterialPath, litShader, new Color(0.68f, 0.67f, 0.6f));
            Material houseWallMaterial = GetOrCreateMaterial(HouseWallMaterialPath, litShader, new Color(0.86f, 0.61f, 0.39f));
            Material windowMaterial = GetOrCreateMaterial(WindowMaterialPath, litShader, new Color(0.16f, 0.32f, 0.38f));
            Material soilMaterial = GetOrCreateMaterial(SoilMaterialPath, litShader, new Color(0.3f, 0.18f, 0.1f));
            grassMaterial.SetColor("_UncutColor", new Color(0.24f, 0.62f, 0.16f));
            grassMaterial.SetColor("_CutColor", new Color(0.2f, 0.51f, 0.14f));
            environmentGroundMaterial.SetColor("_BaseColor", new Color(0.47f, 0.5f, 0.36f));
            streetMaterial.SetColor("_BaseColor", new Color(0.24f, 0.25f, 0.24f));
            concreteMaterial.SetColor("_BaseColor", new Color(0.72f, 0.7f, 0.62f));
            EditorUtility.SetDirty(grassMaterial);
            EditorUtility.SetDirty(environmentGroundMaterial);
            EditorUtility.SetDirty(streetMaterial);
            EditorUtility.SetDirty(concreteMaterial);

            AssetDatabase.SaveAssets();
            lawnConfig = RequireAsset<LawnPrototypeConfig>($"{DataFolder}/LawnPrototypeConfig.asset");
            mowerConfig = RequireAsset<MowerConfig>($"{DataFolder}/MowerConfig.asset");
            cameraConfig = RequireAsset<CameraConfig>($"{DataFolder}/CameraConfig.asset");
            feedbackConfig = RequireAsset<FeedbackConfig>($"{DataFolder}/FeedbackConfig.asset");
            lawnBaseMaterial = RequireAsset<Material>($"{MaterialFolder}/LawnBase.mat");
            grassMaterial = RequireAsset<Material>(GrassMaterialPath);
            mowerMaterial = RequireAsset<Material>($"{MaterialFolder}/Mower.mat");
            boundaryMaterial = RequireAsset<Material>($"{MaterialFolder}/Boundary.mat");
            particleMaterial = RequireAsset<Material>($"{MaterialFolder}/GrassParticle.mat");
            mowerDarkMaterial = RequireAsset<Material>(MowerDarkMaterialPath);
            mowerBlackMaterial = RequireAsset<Material>(MowerBlackMaterialPath);
            environmentGroundMaterial = RequireAsset<Material>(EnvironmentGroundMaterialPath);
            environmentCreamMaterial = RequireAsset<Material>(EnvironmentCreamMaterialPath);
            shrubMaterial = RequireAsset<Material>(ShrubMaterialPath);
            streetMaterial = RequireAsset<Material>(StreetMaterialPath);
            concreteMaterial = RequireAsset<Material>(ConcreteMaterialPath);
            houseWallMaterial = RequireAsset<Material>(HouseWallMaterialPath);
            windowMaterial = RequireAsset<Material>(WindowMaterialPath);
            soilMaterial = RequireAsset<Material>(SoilMaterialPath);

            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            List<GameObject> oldRoots = FindRoots(scene, SceneRootName);
            EventSystem preservedEventSystem = FindSceneEventSystem(scene);
            if (preservedEventSystem != null)
            {
                foreach (GameObject oldRoot in oldRoots)
                {
                    if (preservedEventSystem.transform.IsChildOf(oldRoot.transform))
                    {
                        preservedEventSystem.transform.SetParent(null, true);
                        break;
                    }
                }
            }

            foreach (GameObject oldRoot in oldRoots)
            {
                Object.DestroyImmediate(oldRoot);
            }

            GameObject root = new GameObject(SceneRootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            LawnGridController lawn = BuildLawn(root.transform, lawnConfig, lawnBaseMaterial, grassMaterial);
            BuildEnvironment(
                root.transform,
                lawnConfig,
                environmentGroundMaterial,
                boundaryMaterial,
                environmentCreamMaterial,
                shrubMaterial,
                mowerMaterial,
                mowerDarkMaterial,
                streetMaterial,
                concreteMaterial,
                houseWallMaterial,
                windowMaterial,
                soilMaterial);
            BuildLighting(root.transform);

            GameObject inputRoot = new GameObject("Input");
            inputRoot.transform.SetParent(root.transform, false);
            KeyboardMovementInputSource keyboard = inputRoot.AddComponent<KeyboardMovementInputSource>();
            MovementInputRouter inputRouter = inputRoot.AddComponent<MovementInputRouter>();

            MowerMovementController mower = BuildMower(
                root.transform,
                mowerConfig,
                mowerMaterial,
                mowerDarkMaterial,
                mowerBlackMaterial,
                inputRouter,
                out Transform cuttingOrigin);
            IsometricFollowCamera camera = BuildCamera(root.transform, cameraConfig, mower.transform, lawn.transform);
            MowingFeedbackController feedback = BuildFeedback(root.transform, feedbackConfig, particleMaterial, camera);

            BuildUI(
                root.transform,
                lawn,
                mower,
                out PrototypeUIController ui,
                out VirtualJoystickInputSource joystick,
                out PrototypeDebugPanel debugPanel,
                out GameObject eventSystem);

            inputRouter.Configure(keyboard, joystick, 0.12f);
            mower.Configure(mowerConfig, inputRouter);

            MowerCutDetector cutDetector = mower.gameObject.AddComponent<MowerCutDetector>();
            cutDetector.Configure(lawn, mower, mowerConfig, cuttingOrigin, feedback);

            PrototypeGameFlow flow = root.AddComponent<PrototypeGameFlow>();
            flow.Configure(lawnConfig, lawn, mower, cutDetector, ui, feedback, camera);
            debugPanel.Configure(debugPanel.GetComponentInChildren<Text>(), lawn, mower, flow, false);

            MarkDirty(inputRouter, mower, cutDetector, flow, debugPanel, eventSystem);
            EnsureBuildScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateSceneOrThrow(scene);
            Selection.activeGameObject = FindRoot(scene, SceneRootName);
            Debug.Log($"Built Lawn Empire mowing prototype at {ScenePath}.");
        }

        private static LawnGridController BuildLawn(
            Transform parent,
            LawnPrototypeConfig config,
            Material lawnBaseMaterial,
            Material grassMaterial)
        {
            GameObject lawnRoot = new GameObject("Lawn");
            lawnRoot.transform.SetParent(parent, false);

            CreateCube(
                "LawnBase",
                lawnRoot.transform,
                new Vector3(0f, -0.1f, 0f),
                new Vector3(config.Width, 0.2f, config.Length),
                lawnBaseMaterial,
                true);

            GameObject visualObject = new GameObject("GrassGridVisual", typeof(MeshFilter), typeof(MeshRenderer));
            visualObject.transform.SetParent(lawnRoot.transform, false);
            visualObject.GetComponent<MeshRenderer>().sharedMaterial = grassMaterial;
            LawnGridVisual visual = visualObject.AddComponent<LawnGridVisual>();

            LawnGridController controller = lawnRoot.AddComponent<LawnGridController>();
            controller.Configure(config, visual);
            BuildBoundaries(lawnRoot.transform, config);
            MarkDirty(controller, visual);
            return controller;
        }

        private static void BuildBoundaries(Transform parent, LawnPrototypeConfig config)
        {
            GameObject boundaries = new GameObject("BoundaryColliders");
            boundaries.transform.SetParent(parent, false);
            const float thickness = 0.45f;
            const float height = 0.65f;
            float halfWidth = config.Width * 0.5f;
            float halfLength = config.Length * 0.5f;

            CreateBoxCollider("LeftBoundary", boundaries.transform, new Vector3(-halfWidth - thickness * 0.5f, height * 0.5f, 0f), new Vector3(thickness, height, config.Length + thickness * 2f));
            CreateBoxCollider("RightBoundary", boundaries.transform, new Vector3(halfWidth + thickness * 0.5f, height * 0.5f, 0f), new Vector3(thickness, height, config.Length + thickness * 2f));
            CreateBoxCollider("BackBoundary", boundaries.transform, new Vector3(0f, height * 0.5f, halfLength + thickness * 0.5f), new Vector3(config.Width, height, thickness));
            CreateBoxCollider("FrontBoundary", boundaries.transform, new Vector3(0f, height * 0.5f, -halfLength - thickness * 0.5f), new Vector3(config.Width, height, thickness));
        }

        private static void BuildEnvironment(
            Transform parent,
            LawnPrototypeConfig config,
            Material groundMaterial,
            Material borderMaterial,
            Material creamMaterial,
            Material shrubMaterial,
            Material accentMaterial,
            Material darkMaterial,
            Material streetMaterial,
            Material concreteMaterial,
            Material houseWallMaterial,
            Material windowMaterial,
            Material soilMaterial)
        {
            float halfWidth = config.Width * 0.5f;
            float halfLength = config.Length * 0.5f;
            GameObject environment = new GameObject("Environment");
            environment.transform.SetParent(parent, false);

            CreateCube(
                "SurroundingGround",
                environment.transform,
                new Vector3(0.5f, -0.36f, 0.5f),
                new Vector3(config.Width + 15f, 0.5f, config.Length + 22f),
                groundMaterial,
                false);

            GameObject lawnBorder = new GameObject("LawnBorder");
            lawnBorder.transform.SetParent(environment.transform, false);
            const float edgingWidth = 0.22f;
            const float edgingHeight = 0.08f;
            CreateCube("LeftEdging", lawnBorder.transform, new Vector3(-halfWidth - edgingWidth * 0.5f, edgingHeight * 0.5f, 0f), new Vector3(edgingWidth, edgingHeight, config.Length + edgingWidth * 2f), borderMaterial, false);
            CreateCube("RightEdging", lawnBorder.transform, new Vector3(halfWidth + edgingWidth * 0.5f, edgingHeight * 0.5f, 0f), new Vector3(edgingWidth, edgingHeight, config.Length + edgingWidth * 2f), borderMaterial, false);
            CreateCube("BackEdging", lawnBorder.transform, new Vector3(0f, edgingHeight * 0.5f, halfLength + edgingWidth * 0.5f), new Vector3(config.Width, edgingHeight, edgingWidth), borderMaterial, false);
            CreateCube("FrontEdging", lawnBorder.transform, new Vector3(0f, edgingHeight * 0.5f, -halfLength - edgingWidth * 0.5f), new Vector3(config.Width, edgingHeight, edgingWidth), borderMaterial, false);

            GameObject street = new GameObject("Street");
            street.transform.SetParent(environment.transform, false);
            CreateCube("AsphaltEdge", street.transform, new Vector3(0.5f, -0.08f, -12.1f), new Vector3(config.Width + 13f, 0.14f, 3.3f), streetMaterial, false);
            CreateCube("Curb", street.transform, new Vector3(0.5f, 0.02f, -10.65f), new Vector3(config.Width + 13f, 0.16f, 0.22f), concreteMaterial, false);

            GameObject sidewalk = new GameObject("Sidewalk");
            sidewalk.transform.SetParent(environment.transform, false);
            CreateCube("SidewalkSurface", sidewalk.transform, new Vector3(0.5f, -0.025f, -10f), new Vector3(config.Width + 13f, 0.12f, 1.05f), concreteMaterial, false);

            GameObject driveway = new GameObject("Driveway");
            driveway.transform.SetParent(environment.transform, false);
            CreateCube("DrivewaySurface", driveway.transform, new Vector3(halfWidth + 1.7f, -0.045f, 0.65f), new Vector3(3.2f, 0.13f, 21.4f), concreteMaterial, false);
            CreateCube("DrivewayInnerEdge", driveway.transform, new Vector3(halfWidth + 0.12f, 0.01f, 0.65f), new Vector3(0.12f, 0.1f, 21.4f), creamMaterial, false);

            GameObject fenceSections = new GameObject("FenceSections");
            fenceSections.transform.SetParent(environment.transform, false);
            GameObject fenceLeftFront = CreateFenceSection("FenceLeftFront", fenceSections.transform, new Vector3(-halfWidth - 0.8f, 0f, -4.7f), creamMaterial);
            fenceLeftFront.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            GameObject fenceLeftRear = CreateFenceSection("FenceLeftRear", fenceSections.transform, new Vector3(-halfWidth - 0.8f, 0f, -0.9f), creamMaterial);
            fenceLeftRear.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateFenceSection("FenceBackLeft", fenceSections.transform, new Vector3(-4.7f, 0f, halfLength + 0.85f), creamMaterial);

            GameObject flowerBed = new GameObject("FlowerBed");
            flowerBed.transform.SetParent(environment.transform, false);
            CreateCube("Soil", flowerBed.transform, new Vector3(-1.3f, -0.015f, halfLength + 1.25f), new Vector3(7.5f, 0.14f, 1.35f), soilMaterial, false);
            for (int index = 0; index < 6; index++)
            {
                float x = -4.2f + index * 1.15f;
                CreateSphere($"Flower{index + 1}", flowerBed.transform, new Vector3(x, 0.15f, halfLength + 1.1f), new Vector3(0.26f, 0.2f, 0.26f), index % 2 == 0 ? accentMaterial : creamMaterial);
            }

            GameObject shrubs = new GameObject("Shrubs");
            shrubs.transform.SetParent(environment.transform, false);
            CreateSphere("Shrub1", shrubs.transform, new Vector3(-4.25f, 0.42f, halfLength + 1.3f), new Vector3(1.25f, 0.82f, 0.88f), shrubMaterial);
            CreateSphere("Shrub2", shrubs.transform, new Vector3(-1.4f, 0.46f, halfLength + 1.35f), new Vector3(1.4f, 0.9f, 0.95f), shrubMaterial);
            CreateSphere("Shrub3", shrubs.transform, new Vector3(3.9f, 0.4f, halfLength + 1.2f), new Vector3(1.2f, 0.8f, 0.9f), shrubMaterial);

            GameObject mailbox = new GameObject("Mailbox");
            mailbox.transform.SetParent(environment.transform, false);
            CreateCube("Post", mailbox.transform, new Vector3(halfWidth - 0.45f, 0.65f, -10.15f), new Vector3(0.18f, 1.3f, 0.18f), darkMaterial, false);
            CreateCube("Box", mailbox.transform, new Vector3(halfWidth - 0.45f, 1.35f, -10f), new Vector3(0.72f, 0.5f, 1.05f), creamMaterial, false);
            CreateCube("Flag", mailbox.transform, new Vector3(halfWidth - 0.02f, 1.5f, -10f), new Vector3(0.08f, 0.46f, 0.08f), accentMaterial, false);

            GameObject house = new GameObject("House");
            house.transform.SetParent(environment.transform, false);
            CreateCube("HouseFacade", house.transform, new Vector3(0f, 1.7f, halfLength + 3.2f), new Vector3(10f, 3.4f, 0.65f), houseWallMaterial, false);
            CreateCube("GarageWing", house.transform, new Vector3(halfWidth + 0.8f, 1.45f, halfLength + 3.2f), new Vector3(4.1f, 2.9f, 0.65f), houseWallMaterial, false);
            CreateCube("FrontDoor", house.transform, new Vector3(-0.15f, 1.15f, halfLength + 2.83f), new Vector3(1.15f, 2.3f, 0.12f), darkMaterial, false);
            CreateCube("WindowLeft", house.transform, new Vector3(-3.3f, 1.75f, halfLength + 2.83f), new Vector3(1.65f, 1.35f, 0.12f), windowMaterial, false);
            CreateCube("WindowRight", house.transform, new Vector3(2.65f, 1.75f, halfLength + 2.83f), new Vector3(1.65f, 1.35f, 0.12f), windowMaterial, false);
            CreateCube("GarageDoor", house.transform, new Vector3(halfWidth + 0.8f, 1.25f, halfLength + 2.83f), new Vector3(3.35f, 2.45f, 0.12f), creamMaterial, false);
            CreateCube("RoofOverhang", house.transform, new Vector3(0.9f, 3.45f, halfLength + 2.95f), new Vector3(14.8f, 0.32f, 1.15f), darkMaterial, false);

            GameObject background = new GameObject("BackgroundSilhouettes");
            background.transform.SetParent(environment.transform, false);
            CreateCube("NeighbourHouseLeft", background.transform, new Vector3(-8.3f, 1.2f, halfLength + 6.2f), new Vector3(4.2f, 2.4f, 0.6f), creamMaterial, false);
            CreateCube("NeighbourRoofLeft", background.transform, new Vector3(-8.3f, 2.55f, halfLength + 6f), new Vector3(4.8f, 0.35f, 1f), darkMaterial, false);
            CreateCube("TreeTrunk", background.transform, new Vector3(9.2f, 1.1f, halfLength + 5.5f), new Vector3(0.45f, 2.2f, 0.45f), soilMaterial, false);
            CreateSphere("TreeCanopy", background.transform, new Vector3(9.2f, 3f, halfLength + 5.5f), new Vector3(2.8f, 2.4f, 2.2f), shrubMaterial);

            foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
            }

            DisableRealtimeShadows(environment.transform);
        }

        private static MowerMovementController BuildMower(
            Transform parent,
            MowerConfig config,
            Material orangeMaterial,
            Material darkMaterial,
            Material blackMaterial,
            MovementInputRouter input,
            out Transform cuttingOrigin)
        {
            GameObject mowerRoot = new GameObject("PushMower");
            mowerRoot.transform.SetParent(parent, false);
            mowerRoot.transform.localPosition = new Vector3(0f, 0.05f, -6f);

            Rigidbody rigidbody = mowerRoot.AddComponent<Rigidbody>();
            rigidbody.mass = 12f;
            rigidbody.linearDamping = 2f;
            rigidbody.angularDamping = 4f;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = config.CollisionDetection;
            rigidbody.useGravity = false;
            rigidbody.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            BoxCollider collider = mowerRoot.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.35f, 0f);
            collider.size = new Vector3(1.05f, 0.65f, 1.45f);

            GameObject model = new GameObject("MowerModel");
            model.transform.SetParent(mowerRoot.transform, false);
            model.transform.localScale = Vector3.one * 1.22f;
            CreateCylinder("Deck", model.transform, new Vector3(0f, 0.16f, 0.16f), new Vector3(1.3f, 0.075f, 1.55f), Quaternion.identity, darkMaterial);
            CreateCylinder("DeckRim", model.transform, new Vector3(0f, 0.235f, 0.16f), new Vector3(1.18f, 0.035f, 1.4f), Quaternion.identity, orangeMaterial);
            CreateCube("Body", model.transform, new Vector3(0f, 0.5f, -0.02f), new Vector3(0.9f, 0.46f, 0.82f), orangeMaterial, false);
            CreateCube("EngineHousing", model.transform, new Vector3(0f, 0.79f, -0.08f), new Vector3(0.58f, 0.24f, 0.5f), darkMaterial, false);
            CreateCube("FrontBumper", model.transform, new Vector3(0f, 0.3f, 0.82f), new Vector3(0.96f, 0.16f, 0.2f), orangeMaterial, false);

            GameObject wheelsRoot = new GameObject("Wheels");
            wheelsRoot.transform.SetParent(model.transform, false);
            Transform[] wheels =
            {
                CreateCylinder("WheelFrontLeft", wheelsRoot.transform, new Vector3(-0.69f, 0.23f, 0.59f), new Vector3(0.54f, 0.13f, 0.54f), Quaternion.Euler(0f, 0f, 90f), darkMaterial).transform,
                CreateCylinder("WheelFrontRight", wheelsRoot.transform, new Vector3(0.69f, 0.23f, 0.59f), new Vector3(0.54f, 0.13f, 0.54f), Quaternion.Euler(0f, 0f, 90f), darkMaterial).transform,
                CreateCylinder("WheelRearLeft", wheelsRoot.transform, new Vector3(-0.69f, 0.23f, -0.52f), new Vector3(0.54f, 0.13f, 0.54f), Quaternion.Euler(0f, 0f, 90f), darkMaterial).transform,
                CreateCylinder("WheelRearRight", wheelsRoot.transform, new Vector3(0.69f, 0.23f, -0.52f), new Vector3(0.54f, 0.13f, 0.54f), Quaternion.Euler(0f, 0f, 90f), darkMaterial).transform
            };

            GameObject handle = new GameObject("HandleAssembly");
            handle.transform.SetParent(model.transform, false);
            GameObject leftRail = CreateCube("LeftRail", handle.transform, new Vector3(-0.4f, 1.1f, -0.76f), new Vector3(0.12f, 1.55f, 0.12f), darkMaterial, false);
            GameObject rightRail = CreateCube("RightRail", handle.transform, new Vector3(0.4f, 1.1f, -0.76f), new Vector3(0.12f, 1.55f, 0.12f), darkMaterial, false);
            leftRail.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            rightRail.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            CreateCube("Grip", handle.transform, new Vector3(0f, 1.7f, -1.2f), new Vector3(1.04f, 0.13f, 0.13f), blackMaterial, false);

            CreateCylinder(
                "BlobShadow",
                mowerRoot.transform,
                new Vector3(0f, -0.015f, 0.08f),
                new Vector3(0.92f, 0.012f, 1.18f),
                Quaternion.identity,
                blackMaterial);

            GameObject originObject = new GameObject("CuttingOrigin");
            originObject.transform.SetParent(mowerRoot.transform, false);
            originObject.transform.localPosition = new Vector3(0f, 0.08f, 0.55f);
            cuttingOrigin = originObject.transform;

            MowerMovementController movement = mowerRoot.AddComponent<MowerMovementController>();
            movement.Configure(config, input);
            MowerPresentation presentation = mowerRoot.AddComponent<MowerPresentation>();
            presentation.Configure(movement, model.transform, wheels);
            DisableRealtimeShadows(mowerRoot.transform);
            MarkDirty(rigidbody, collider, movement, presentation);
            return movement;
        }

        private static IsometricFollowCamera BuildCamera(Transform parent, CameraConfig config, Transform target, Transform lawnCenter)
        {
            GameObject cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = config.OrthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.58f, 0.52f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            IsometricFollowCamera follow = cameraObject.AddComponent<IsometricFollowCamera>();
            follow.Configure(config, target, lawnCenter);
            MarkDirty(camera, follow);
            return follow;
        }

        private static MowingFeedbackController BuildFeedback(Transform parent, FeedbackConfig config, Material particleMaterial, IsometricFollowCamera camera)
        {
            GameObject feedbackObject = new GameObject("Feedback");
            feedbackObject.transform.SetParent(parent, false);
            AudioSource audioSource = feedbackObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            GameObject particleObject = new GameObject("GrassCutParticles");
            particleObject.transform.SetParent(feedbackObject.transform, false);
            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.25f;
            main.startLifetime = 0.35f;
            main.startSpeed = 1.8f;
            main.startSize = 0.12f;
            main.maxParticles = 64;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.25f;
            particleObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            MowingFeedbackController feedback = feedbackObject.AddComponent<MowingFeedbackController>();
            feedback.Configure(config, particles, audioSource);
            MarkDirty(audioSource, particles, feedback);
            return feedback;
        }

        private static void BuildUI(
            Transform parent,
            LawnGridController lawn,
            MowerMovementController mower,
            out PrototypeUIController ui,
            out VirtualJoystickInputSource joystick,
            out PrototypeDebugPanel debugPanel,
            out GameObject eventSystem)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite roundedSprite = RequireBuiltinSprite("UI/Skin/UISprite.psd");
            Sprite circleSprite = RequireBuiltinSprite("UI/Skin/Knob.psd");
            Color forest = new Color(0.045f, 0.17f, 0.09f, 1f);
            Color green = new Color(0.2f, 0.62f, 0.28f, 1f);
            Color cream = new Color(0.98f, 0.93f, 0.81f, 1f);
            Color orange = new Color(0.95f, 0.36f, 0.08f, 1f);

            GameObject canvasObject = new GameObject("PrototypeUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform safeArea = CreateRect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform topHud = CreateRect("TopHUD", safeArea, new Vector2(0.055f, 0.918f), new Vector2(0.945f, 0.98f), Vector2.zero, Vector2.zero);
            CanvasGroup topHudCanvasGroup = topHud.gameObject.AddComponent<CanvasGroup>();
            Image topHudImage = topHud.gameObject.AddComponent<Image>();
            topHudImage.sprite = roundedSprite;
            topHudImage.type = Image.Type.Sliced;
            topHudImage.color = cream;
            topHudImage.raycastTarget = false;
            AddShadow(topHud.gameObject, new Color(0f, 0f, 0f, 0.18f), new Vector2(0f, -5f));

            Text jobLabel = CreateText("JobLabel", topHud, font, "Front Yard", 27, TextAnchor.MiddleLeft);
            jobLabel.color = new Color(forest.r, forest.g, forest.b, 0.78f);
            jobLabel.fontStyle = FontStyle.Bold;
            SetStretch(jobLabel.rectTransform, new Vector2(0.055f, 0.48f), new Vector2(0.5f, 0.94f), Vector2.zero, Vector2.zero);

            Text progressText = CreateText("ProgressText", topHud, font, "0%", 60, TextAnchor.MiddleRight);
            progressText.color = forest;
            progressText.fontStyle = FontStyle.Bold;
            SetStretch(progressText.rectTransform, new Vector2(0.48f, 0.38f), new Vector2(0.84f, 0.98f), Vector2.zero, Vector2.zero);

            RectTransform barBackground = CreateRect("ProgressBar", topHud, new Vector2(0.055f, 0.1f), new Vector2(0.84f, 0.4f), Vector2.zero, Vector2.zero);
            Image barBackgroundImage = barBackground.gameObject.AddComponent<Image>();
            barBackgroundImage.sprite = roundedSprite;
            barBackgroundImage.type = Image.Type.Sliced;
            barBackgroundImage.color = new Color(forest.r, forest.g, forest.b, 0.2f);
            barBackgroundImage.raycastTarget = false;
            RectTransform fillRect = CreateRect("Fill", barBackground, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = roundedSprite;
            fill.color = green;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            RectTransform settingsPlaceholder = CreateAnchoredRect(
                "PausePlaceholder",
                topHud,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-27f, 0f),
                new Vector2(60f, 60f));
            Image settingsImage = settingsPlaceholder.gameObject.AddComponent<Image>();
            settingsImage.sprite = circleSprite;
            settingsImage.color = forest;
            settingsImage.raycastTarget = false;
            RectTransform pauseLeft = CreateRect("PauseBarLeft", settingsPlaceholder, new Vector2(0.31f, 0.27f), new Vector2(0.45f, 0.73f), Vector2.zero, Vector2.zero);
            Image pauseLeftImage = pauseLeft.gameObject.AddComponent<Image>();
            pauseLeftImage.color = Color.white;
            pauseLeftImage.raycastTarget = false;
            RectTransform pauseRight = CreateRect("PauseBarRight", settingsPlaceholder, new Vector2(0.55f, 0.27f), new Vector2(0.69f, 0.73f), Vector2.zero, Vector2.zero);
            Image pauseRightImage = pauseRight.gameObject.AddComponent<Image>();
            pauseRightImage.color = Color.white;
            pauseRightImage.raycastTarget = false;

            RectTransform joystickBackground = CreateAnchoredRect(
                "VirtualJoystick",
                safeArea,
                Vector2.zero,
                Vector2.zero,
                new Vector2(92f, 96f),
                new Vector2(228f, 228f));
            CanvasGroup joystickCanvasGroup = joystickBackground.gameObject.AddComponent<CanvasGroup>();
            joystickCanvasGroup.alpha = 0.52f;
            Image joystickBackgroundImage = joystickBackground.gameObject.AddComponent<Image>();
            joystickBackgroundImage.sprite = circleSprite;
            joystickBackgroundImage.color = new Color(forest.r, forest.g, forest.b, 0.64f);
            AddShadow(joystickBackground.gameObject, new Color(0f, 0f, 0f, 0.24f), new Vector2(0f, -5f));
            RectTransform joystickFace = CreateRect("Face", joystickBackground, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            Image joystickFaceImage = joystickFace.gameObject.AddComponent<Image>();
            joystickFaceImage.sprite = circleSprite;
            joystickFaceImage.color = new Color(cream.r, cream.g, cream.b, 0.26f);
            joystickFaceImage.raycastTarget = false;
            RectTransform joystickHandle = CreateAnchoredRect(
                "Handle",
                joystickBackground,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(88f, 88f));
            Image joystickHandleImage = joystickHandle.gameObject.AddComponent<Image>();
            joystickHandleImage.sprite = circleSprite;
            joystickHandleImage.color = new Color(orange.r, orange.g, orange.b, 0.92f);
            AddShadow(joystickHandle.gameObject, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -4f));
            joystick = joystickBackground.gameObject.AddComponent<VirtualJoystickInputSource>();
            joystick.Configure(joystickBackground, joystickHandle, joystickCanvasGroup, 62f, 0.52f, 0.95f);

            RectTransform debugRect = CreateRect("DebugPanel", safeArea, new Vector2(0.54f, 0.72f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
            Image debugBackground = debugRect.gameObject.AddComponent<Image>();
            debugBackground.sprite = roundedSprite;
            debugBackground.type = Image.Type.Sliced;
            debugBackground.color = new Color(0f, 0f, 0f, 0.55f);
            Text debugText = CreateText("DebugText", debugRect, font, string.Empty, 24, TextAnchor.MiddleLeft);
            SetStretch(debugText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-12f, -10f));
            debugPanel = debugRect.gameObject.AddComponent<PrototypeDebugPanel>();

            RectTransform completionPanel = CreateRect("CompletionOverlay", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image completionBackdrop = completionPanel.gameObject.AddComponent<Image>();
            completionBackdrop.color = new Color(0.01f, 0.025f, 0.018f, 0.74f);
            CanvasGroup completionCanvasGroup = completionPanel.gameObject.AddComponent<CanvasGroup>();
            completionCanvasGroup.alpha = 0f;
            RectTransform completionSafeArea = CreateRect("CompletionSafeArea", completionPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            completionSafeArea.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform completionCard = CreateRect("CompletionCard", completionSafeArea, new Vector2(0.075f, 0.275f), new Vector2(0.925f, 0.725f), Vector2.zero, Vector2.zero);
            Image completionBackground = completionCard.gameObject.AddComponent<Image>();
            completionBackground.sprite = roundedSprite;
            completionBackground.type = Image.Type.Sliced;
            completionBackground.color = cream;
            AddShadow(completionCard.gameObject, new Color(0f, 0f, 0f, 0.38f), new Vector2(0f, -10f));
            Text completionTitle = CreateText("Title", completionCard, font, "Yard Complete!", 66, TextAnchor.MiddleCenter);
            completionTitle.color = forest;
            completionTitle.fontStyle = FontStyle.Bold;
            SetStretch(completionTitle.rectTransform, new Vector2(0.05f, 0.75f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);

            Text completionPercentage = CreateText("FinalPercentage", completionCard, font, "0%", 72, TextAnchor.MiddleCenter);
            completionPercentage.color = forest;
            completionPercentage.fontStyle = FontStyle.Bold;
            SetStretch(completionPercentage.rectTransform, new Vector2(0.05f, 0.57f), new Vector2(0.95f, 0.75f), Vector2.zero, Vector2.zero);

            RectTransform completionBadge = CreateRect("CompletionBadge", completionCard, new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.54f), Vector2.zero, Vector2.zero);
            Image badgeBackground = completionBadge.gameObject.AddComponent<Image>();
            badgeBackground.sprite = roundedSprite;
            badgeBackground.type = Image.Type.Sliced;
            badgeBackground.color = new Color(green.r, green.g, green.b, 0.16f);
            Text badgeText = CreateText("Label", completionBadge, font, "Job Complete", 36, TextAnchor.MiddleCenter);
            badgeText.color = forest;
            badgeText.fontStyle = FontStyle.Bold;
            SetStretch(badgeText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));

            RectTransform restartRect = CreateRect("MowAgainButton", completionCard, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.28f), Vector2.zero, Vector2.zero);
            Image restartImage = restartRect.gameObject.AddComponent<Image>();
            restartImage.sprite = roundedSprite;
            restartImage.type = Image.Type.Sliced;
            restartImage.color = green;
            AddShadow(restartRect.gameObject, new Color(0f, 0f, 0f, 0.2f), new Vector2(0f, -4f));
            Button restartButton = restartRect.gameObject.AddComponent<Button>();
            restartButton.targetGraphic = restartImage;
            Text restartLabel = CreateText("Label", restartRect, font, "Mow Again", 44, TextAnchor.MiddleCenter);
            restartLabel.fontStyle = FontStyle.Bold;

            ui = canvasObject.AddComponent<PrototypeUIController>();
            ui.Configure(progressText, fill, completionPanel.gameObject, completionPercentage, restartButton, completionCanvasGroup, completionCard, badgeText, topHudCanvasGroup, joystick);
            completionPanel.gameObject.SetActive(false);

            eventSystem = EnsureEventSystem(parent);

            MarkDirty(canvas, scaler, ui, joystick, debugPanel, restartButton);
        }

        private static void BuildLighting(Transform parent)
        {
            GameObject lightObject = new GameObject("DirectionalLight", typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localRotation = Quaternion.Euler(63f, -32f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.9f, 0.76f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.42f;
            light.shadowBias = 0.05f;
            light.shadowNormalBias = 0.25f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.62f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.41f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.22f, 0.15f);
            MarkDirty(light);
        }

        private static void DisableRealtimeShadows(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static GameObject CreateCube(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                Object.DestroyImmediate(cube.GetComponent<Collider>());
            }

            return cube;
        }

        private static GameObject CreateCylinder(
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = localPosition;
            cylinder.transform.localRotation = localRotation;
            cylinder.transform.localScale = localScale;
            cylinder.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());
            return cylinder;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = localPosition;
            sphere.transform.localScale = localScale;
            sphere.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(sphere.GetComponent<Collider>());
            return sphere;
        }

        private static void CreateBoxCollider(string name, Transform parent, Vector3 localPosition, Vector3 size)
        {
            GameObject boundary = new GameObject(name, typeof(BoxCollider));
            boundary.transform.SetParent(parent, false);
            boundary.transform.localPosition = localPosition;
            boundary.GetComponent<BoxCollider>().size = size;
        }

        private static GameObject CreateFenceSection(string name, Transform parent, Vector3 localPosition, Material material)
        {
            GameObject section = new GameObject(name);
            section.transform.SetParent(parent, false);
            section.transform.localPosition = localPosition;
            CreateCube("LeftPost", section.transform, new Vector3(-1.9f, 0.65f, 0f), new Vector3(0.16f, 1.3f, 0.16f), material, false);
            CreateCube("RightPost", section.transform, new Vector3(1.9f, 0.65f, 0f), new Vector3(0.16f, 1.3f, 0.16f), material, false);
            CreateCube("LowerRail", section.transform, new Vector3(0f, 0.42f, 0f), new Vector3(3.8f, 0.13f, 0.12f), material, false);
            CreateCube("UpperRail", section.transform, new Vector3(0f, 0.9f, 0f), new Vector3(3.8f, 0.13f, 0.12f), material, false);
            return section;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetStretch(rect, anchorMin, anchorMax, offsetMin, offsetMax);
            return rect;
        }

        private static RectTransform CreateAnchoredRect(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text CreateText(string name, Transform parent, Font font, string value, int fontSize, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static void AddShadow(GameObject gameObject, Color color, Vector2 distance)
        {
            Shadow shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }

        private static Sprite RequireBuiltinSprite(string path)
        {
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException($"Required built-in UI sprite was not found: {path}");
            }

            return sprite;
        }

        private static GameObject EnsureEventSystem(Transform parent)
        {
            EventSystem existing = FindSceneEventSystem(parent.gameObject.scene);
            if (existing != null)
            {
                if (existing.GetComponent<BaseInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
                }

                return existing.gameObject;
            }

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return eventSystem;
        }

        private static EventSystem FindSceneEventSystem(Scene scene)
        {
            foreach (EventSystem eventSystem in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (eventSystem.gameObject.scene == scene)
                {
                    return eventSystem;
                }
            }

            return null;
        }

        private static void SetStretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T RequireAsset<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Required generated asset could not be loaded: {path}");
            }

            return asset;
        }

        private static Material GetOrCreateMaterial(string path, Shader shader, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else
            {
                material.color = color;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void UpgradePresentationDefaults(
            LawnPrototypeConfig lawnConfig,
            CameraConfig cameraConfig)
        {
            SerializedObject lawn = new SerializedObject(lawnConfig);
            SerializedProperty density = lawn.FindProperty("visualDensity");
            SerializedProperty completionThreshold = lawn.FindProperty("completionThreshold");
            bool lawnChanged = false;
            if (Mathf.Approximately(density.floatValue, 0.92f))
            {
                density.floatValue = 0.995f;
                lawnChanged = true;
            }

            if (Mathf.Approximately(completionThreshold.floatValue, 0.9f))
            {
                completionThreshold.floatValue = 0.97f;
                lawnChanged = true;
            }

            if (lawnChanged)
            {
                lawn.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject camera = new SerializedObject(cameraConfig);
            bool cameraChanged = false;
            cameraChanged |= UpgradeVector(camera.FindProperty("offset"), new Vector3(6.8f, 10.5f, -8.5f), new Vector3(5.7f, 12.2f, -7.4f));
            cameraChanged |= UpgradeVector(camera.FindProperty("offset"), new Vector3(6.2f, 10.8f, -9.2f), new Vector3(5.7f, 12.2f, -7.4f));
            cameraChanged |= UpgradeVector(camera.FindProperty("lookTargetOffset"), new Vector3(0f, 0.4f, 2.2f), new Vector3(0f, 0.4f, 1.55f));
            cameraChanged |= UpgradeVector(camera.FindProperty("lookTargetOffset"), new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.4f, 1.55f));
            cameraChanged |= UpgradeFloat(camera.FindProperty("damping"), 0.14f, 0.16f);
            cameraChanged |= UpgradeFloat(camera.FindProperty("orthographicSize"), 9.4f, 8.6f);
            cameraChanged |= UpgradeFloat(camera.FindProperty("orthographicSize"), 9.1f, 8.6f);
            cameraChanged |= UpgradeVector2(camera.FindProperty("framingHalfExtents"), new Vector2(3.1f, 5.2f), new Vector2(2.55f, 4.3f));
            cameraChanged |= UpgradeFloat(camera.FindProperty("completionOrthographicSize"), 11.2f, 10.8f);
            if (cameraChanged)
            {
                camera.ApplyModifiedPropertiesWithoutUndo();
            }

        }

        private static bool UpgradeVector(SerializedProperty property, Vector3 previousDefault, Vector3 presentationDefault)
        {
            if (property.vector3Value != previousDefault)
            {
                return false;
            }

            property.vector3Value = presentationDefault;
            return true;
        }

        private static bool UpgradeFloat(SerializedProperty property, float previousDefault, float presentationDefault)
        {
            if (!Mathf.Approximately(property.floatValue, previousDefault))
            {
                return false;
            }

            property.floatValue = presentationDefault;
            return true;
        }

        private static bool UpgradeVector2(SerializedProperty property, Vector2 previousDefault, Vector2 presentationDefault)
        {
            if (property.vector2Value != previousDefault)
            {
                return false;
            }

            property.vector2Value = presentationDefault;
            return true;
        }

        private static float PerceivedValue(Color color)
        {
            return color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;
        }

        private static Shader RequireShader(string name)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
            {
                throw new InvalidOperationException($"Required URP shader was not found: {name}");
            }

            return shader;
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string next = $"{current}/{parts[index]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            List<GameObject> roots = FindRoots(scene, name);
            return roots.Count == 0 ? null : roots[0];
        }

        private static List<GameObject> FindRoots(Scene scene, string name)
        {
            List<GameObject> matches = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    matches.Add(root);
                }
            }

            return matches;
        }

        private static void EnsureBuildScene()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            bool prototypeFound = false;

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (existing.path == ScenePath)
                {
                    scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                    prototypeFound = true;
                    continue;
                }

                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(existing.path) != null)
                {
                    scenes.Add(existing);
                }
            }

            if (!prototypeFound)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ValidateSceneOrThrow(Scene scene)
        {
            List<GameObject> roots = FindRoots(scene, SceneRootName);
            if (roots.Count != 1)
            {
                throw new InvalidOperationException($"Scene requires exactly one '{SceneRootName}' root; found {roots.Count}.");
            }

            GameObject root = roots[0];
            LawnGridController lawn = RequireSingleComponent<LawnGridController>(root);
            LawnGridVisual lawnVisual = RequireSingleComponent<LawnGridVisual>(root);
            MowerMovementController mower = RequireSingleComponent<MowerMovementController>(root);
            MowerPresentation mowerPresentation = RequireSingleComponent<MowerPresentation>(root);
            MowerCutDetector detector = RequireSingleComponent<MowerCutDetector>(root);
            IsometricFollowCamera camera = RequireSingleComponent<IsometricFollowCamera>(root);
            MovementInputRouter input = RequireSingleComponent<MovementInputRouter>(root);
            VirtualJoystickInputSource joystick = RequireSingleComponent<VirtualJoystickInputSource>(root);
            PrototypeUIController ui = RequireSingleComponent<PrototypeUIController>(root);
            PrototypeDebugPanel debug = RequireSingleComponent<PrototypeDebugPanel>(root);
            PrototypeGameFlow flow = RequireSingleComponent<PrototypeGameFlow>(root);
            MowingFeedbackController feedback = RequireSingleComponent<MowingFeedbackController>(root);
            CanvasScaler scaler = RequireSingleComponent<CanvasScaler>(root);

            List<string> missing = new List<string>();
            AddMissing(missing, lawn, lawn != null && lawn.IsConfigured, nameof(LawnGridController));
            AddMissing(missing, lawnVisual, lawnVisual != null, nameof(LawnGridVisual));
            AddMissing(missing, mower, mower != null && mower.IsConfigured, nameof(MowerMovementController));
            AddMissing(missing, mowerPresentation, mowerPresentation != null && mowerPresentation.IsConfigured, nameof(MowerPresentation));
            AddMissing(missing, detector, detector != null && detector.IsConfigured, nameof(MowerCutDetector));
            AddMissing(missing, camera, camera != null && camera.IsConfigured, nameof(IsometricFollowCamera));
            AddMissing(missing, input, input != null && input.IsConfigured, nameof(MovementInputRouter));
            AddMissing(missing, joystick, joystick != null && joystick.IsConfigured, nameof(VirtualJoystickInputSource));
            AddMissing(missing, ui, ui != null && ui.IsConfigured, nameof(PrototypeUIController));
            AddMissing(missing, debug, debug != null && debug.IsConfigured, nameof(PrototypeDebugPanel));
            AddMissing(missing, flow, flow != null && flow.IsConfigured, nameof(PrototypeGameFlow));
            AddMissing(missing, feedback, feedback != null && feedback.IsConfigured, nameof(MowingFeedbackController));

            if (missing.Count > 0)
            {
                throw new InvalidOperationException($"Prototype scene has missing required references: {string.Join(", ", missing)}.");
            }

            if (!Mathf.Approximately(lawn.Config.CompletionThreshold, 0.97f) ||
                camera.CompletionBumpStrength > 0.04f ||
                camera.CompletionBumpDuration > 0.12f)
            {
                throw new InvalidOperationException("Prototype completion threshold or bounded camera feedback configuration is invalid.");
            }

            Transform topHud = RequireChild(root.transform, "PrototypeUI/SafeArea/TopHUD");
            Transform progressBar = RequireChild(topHud, "ProgressBar/Fill");
            Transform settingsPlaceholder = RequireChild(topHud, "PausePlaceholder");
            Transform safeArea = RequireChild(root.transform, "PrototypeUI/SafeArea");
            Transform debugPanel = RequireChild(safeArea, "DebugPanel");
            Transform joystickRoot = RequireChild(safeArea, "VirtualJoystick");
            Transform joystickHandle = RequireChild(joystickRoot, "Handle");
            Transform completionOverlay = RequireChild(root.transform, "PrototypeUI/CompletionOverlay");
            Transform mowAgainButton = RequireChild(completionOverlay, "CompletionSafeArea/CompletionCard/MowAgainButton");
            Transform completionBadge = RequireChild(completionOverlay, "CompletionSafeArea/CompletionCard/CompletionBadge");

            if (ui.ProgressText.transform.parent != topHud ||
                ui.ProgressFill.transform != progressBar ||
                ui.RestartButton.transform != mowAgainButton ||
                ui.CompletionBadgeText.transform != RequireChild(completionBadge, "Label") ||
                ui.CompletionPanel.transform != completionOverlay)
            {
                throw new InvalidOperationException("Prototype HUD serialized references do not match the required presentation hierarchy.");
            }

            if (ui.CompletionBadgeText.text != "Job Complete" ||
                completionOverlay.Find("CompletionSafeArea/CompletionCard/Stars") != null)
            {
                throw new InvalidOperationException("Prototype completion presentation requires one neutral completion badge and no automatic stars.");
            }

            foreach (Transform item in completionOverlay.GetComponentsInChildren<Transform>(true))
            {
                if (item.name.StartsWith("Star", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Prototype completion presentation contains a stale automatic star object.");
                }
            }

            if (settingsPlaceholder.GetComponent<Image>() == null ||
                RequireChild(settingsPlaceholder, "PauseBarLeft").GetComponent<Image>() == null ||
                RequireChild(settingsPlaceholder, "PauseBarRight").GetComponent<Image>() == null ||
                joystickRoot.GetComponent<Image>()?.sprite == null ||
                joystickHandle.GetComponent<Image>()?.sprite == null ||
                joystickRoot.GetComponent<CanvasGroup>() == null ||
                topHud.GetComponent<CanvasGroup>() == null)
            {
                throw new InvalidOperationException("Prototype HUD or joystick is missing a required visual reference.");
            }

            if (ui.CompletionPanel.activeSelf)
            {
                throw new InvalidOperationException("Completion overlay must be initially hidden.");
            }

            if (debug.EnabledForDevelopment)
            {
                throw new InvalidOperationException("Development diagnostics must be disabled by default.");
            }

            RectTransform topHudRect = (RectTransform)topHud;
            RectTransform debugRect = (RectTransform)debugPanel;
            if (debugRect.anchorMax.y >= topHudRect.anchorMin.y)
            {
                throw new InvalidOperationException("Development diagnostics overlap the production top HUD.");
            }

            Transform mowerModel = RequireChild(root.transform, "PushMower/MowerModel");
            RequireChild(mowerModel, "Deck");
            RequireChild(mowerModel, "Body");
            Transform wheels = RequireChild(mowerModel, "Wheels");
            RequireChild(wheels, "WheelFrontLeft");
            RequireChild(wheels, "WheelFrontRight");
            RequireChild(wheels, "WheelRearLeft");
            RequireChild(wheels, "WheelRearRight");
            if (wheels.childCount != 4)
            {
                throw new InvalidOperationException($"Procedural mower requires exactly four wheels; found {wheels.childCount}.");
            }

            RequireChild(mowerModel, "HandleAssembly");
            RequireChild(root.transform, "PushMower/CuttingOrigin");
            Transform blobShadow = RequireChild(root.transform, "PushMower/BlobShadow");
            foreach (Renderer renderer in RequireChild(root.transform, "PushMower").GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                {
                    throw new InvalidOperationException($"Mower presentation must use BlobShadow instead of real-time shadows: {renderer.name}");
                }
            }

            if (blobShadow.GetComponent<Renderer>() == null)
            {
                throw new InvalidOperationException("Mower BlobShadow requires a renderer.");
            }

            Transform environment = RequireChild(root.transform, "Environment");
            RequireChild(environment, "SurroundingGround");
            RequireChild(environment, "LawnBorder");
            RequireChild(environment, "Street");
            RequireChild(environment, "Sidewalk");
            RequireChild(environment, "Driveway");
            RequireChild(environment, "FenceSections");
            RequireChild(environment, "FlowerBed");
            RequireChild(environment, "Shrubs");
            RequireChild(environment, "Mailbox");
            Transform house = RequireChild(environment, "House");
            RequireChild(house, "HouseFacade");
            RequireChild(house, "FrontDoor");
            RequireChild(house, "WindowLeft");
            RequireChild(house, "WindowRight");
            RequireChild(house, "RoofOverhang");
            RequireChild(environment, "BackgroundSilhouettes");
            foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                if ((GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic) == 0)
                {
                    throw new InvalidOperationException($"Environment renderer is not marked for static batching: {renderer.name}");
                }
            }

            if (environment.GetComponentsInChildren<Collider>(true).Length != 0)
            {
                throw new InvalidOperationException("Decorative environment objects must not contain gameplay colliders.");
            }

            foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                {
                    throw new InvalidOperationException($"Environment renderer must not cast disruptive real-time shadows: {renderer.name}");
                }
            }

            Light directionalLight = RequireSingleComponent<Light>(root);
            if (directionalLight.type != LightType.Directional ||
                directionalLight.shadows != LightShadows.Soft ||
                directionalLight.shadowStrength > 0.55f)
            {
                throw new InvalidOperationException("Directional lighting must use restrained mobile soft shadows.");
            }

            if (root.GetComponentsInChildren<ParticleSystem>(true).Length != 1 ||
                root.GetComponentsInChildren<AudioSource>(true).Length != 1)
            {
                throw new InvalidOperationException("Prototype feedback requires exactly one particle system and one audio source.");
            }

            string projectSettingsPath = System.IO.Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset");
            bool portraitConfigured = System.IO.File.ReadAllText(projectSettingsPath).Contains("defaultScreenOrientation: 1");
            if (scaler.referenceResolution != new Vector2(1080f, 1920f) || !portraitConfigured)
            {
                throw new InvalidOperationException("Prototype must target 1080x1920 portrait orientation.");
            }

            string[] requiredMaterialPaths =
            {
                $"{MaterialFolder}/LawnBase.mat",
                GrassMaterialPath,
                $"{MaterialFolder}/Mower.mat",
                MowerDarkMaterialPath,
                MowerBlackMaterialPath,
                $"{MaterialFolder}/Boundary.mat",
                $"{MaterialFolder}/GrassParticle.mat",
                EnvironmentGroundMaterialPath,
                EnvironmentCreamMaterialPath,
                ShrubMaterialPath,
                StreetMaterialPath,
                ConcreteMaterialPath,
                HouseWallMaterialPath,
                WindowMaterialPath,
                SoilMaterialPath
            };
            foreach (string path in requiredMaterialPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
                {
                    throw new InvalidOperationException($"Prototype is missing required presentation material: {path}");
                }
            }

            Material grassMaterial = AssetDatabase.LoadAssetAtPath<Material>(GrassMaterialPath);
            float uncutValue = PerceivedValue(grassMaterial.GetColor("_UncutColor"));
            float cutValue = PerceivedValue(grassMaterial.GetColor("_CutColor"));
            float relativeDifference = (uncutValue - cutValue) / Mathf.Max(0.001f, uncutValue);
            if (relativeDifference < 0.12f || relativeDifference > 0.2f)
            {
                throw new InvalidOperationException("Grass material requires a readable but restrained cut-versus-uncut value difference.");
            }

            int eventSystemCount = 0;
            foreach (EventSystem eventSystem in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (eventSystem.gameObject.scene == scene)
                {
                    eventSystemCount++;
                }
            }

            if (eventSystemCount != 1)
            {
                throw new InvalidOperationException($"Prototype scene requires exactly one EventSystem; found {eventSystemCount}.");
            }

            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) != 0)
            {
                throw new InvalidOperationException("Prototype scene contains a missing MonoBehaviour script.");
            }

            bool sceneEnabled = false;
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (buildScene.path == ScenePath && buildScene.enabled)
                {
                    sceneEnabled = true;
                    break;
                }
            }

            if (!sceneEnabled)
            {
                throw new InvalidOperationException("Prototype scene is not enabled in Build Settings.");
            }
        }

        private static T RequireSingleComponent<T>(GameObject root) where T : Component
        {
            T[] components = root.GetComponentsInChildren<T>(true);
            if (components.Length != 1)
            {
                throw new InvalidOperationException($"Prototype requires exactly one {typeof(T).Name}; found {components.Length}.");
            }

            return components[0];
        }

        private static Transform RequireChild(Transform root, string path)
        {
            Transform child = root.Find(path);
            if (child == null)
            {
                throw new InvalidOperationException($"Prototype hierarchy is missing required object: {path}");
            }

            return child;
        }

        private static void MarkDirty(params Object[] objects)
        {
            foreach (Object item in objects)
            {
                if (item != null)
                {
                    EditorUtility.SetDirty(item);
                }
            }
        }

        private static void AddMissing(List<string> missing, Object component, bool configured, string name)
        {
            if (component == null)
            {
                missing.Add($"{name} component");
            }
            else if (!configured)
            {
                missing.Add($"{name} references");
            }
        }
    }
}
