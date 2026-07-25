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
            string outputPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LawnEmpire-M2-Android.apk");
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

        private static void BuildInternal()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(MaterialFolder);

            LawnPrototypeConfig lawnConfig = GetOrCreateAsset<LawnPrototypeConfig>($"{DataFolder}/LawnPrototypeConfig.asset");
            MowerConfig mowerConfig = GetOrCreateAsset<MowerConfig>($"{DataFolder}/MowerConfig.asset");
            CameraConfig cameraConfig = GetOrCreateAsset<CameraConfig>($"{DataFolder}/CameraConfig.asset");
            FeedbackConfig feedbackConfig = GetOrCreateAsset<FeedbackConfig>($"{DataFolder}/FeedbackConfig.asset");

            Shader litShader = RequireShader("Universal Render Pipeline/Lit");
            Shader particleShader = RequireShader("Universal Render Pipeline/Particles/Unlit");
            Material lawnBaseMaterial = GetOrCreateMaterial($"{MaterialFolder}/LawnBase.mat", litShader, new Color(0.18f, 0.42f, 0.12f));
            Material grassMaterial = GetOrCreateMaterial($"{MaterialFolder}/Grass.mat", litShader, new Color(0.24f, 0.62f, 0.16f));
            Material mowerMaterial = GetOrCreateMaterial($"{MaterialFolder}/Mower.mat", litShader, new Color(0.95f, 0.35f, 0.08f));
            Material boundaryMaterial = GetOrCreateMaterial($"{MaterialFolder}/Boundary.mat", litShader, new Color(0.58f, 0.52f, 0.42f));
            Material particleMaterial = GetOrCreateMaterial($"{MaterialFolder}/GrassParticle.mat", particleShader, new Color(0.35f, 0.8f, 0.18f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            lawnConfig = RequireAsset<LawnPrototypeConfig>($"{DataFolder}/LawnPrototypeConfig.asset");
            mowerConfig = RequireAsset<MowerConfig>($"{DataFolder}/MowerConfig.asset");
            cameraConfig = RequireAsset<CameraConfig>($"{DataFolder}/CameraConfig.asset");
            feedbackConfig = RequireAsset<FeedbackConfig>($"{DataFolder}/FeedbackConfig.asset");
            lawnBaseMaterial = RequireAsset<Material>($"{MaterialFolder}/LawnBase.mat");
            grassMaterial = RequireAsset<Material>($"{MaterialFolder}/Grass.mat");
            mowerMaterial = RequireAsset<Material>($"{MaterialFolder}/Mower.mat");
            boundaryMaterial = RequireAsset<Material>($"{MaterialFolder}/Boundary.mat");
            particleMaterial = RequireAsset<Material>($"{MaterialFolder}/GrassParticle.mat");

            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject oldRoot = FindRoot(scene, SceneRootName);
            if (oldRoot != null)
            {
                Object.DestroyImmediate(oldRoot);
            }

            GameObject root = new GameObject(SceneRootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            LawnGridController lawn = BuildLawn(root.transform, lawnConfig, lawnBaseMaterial, grassMaterial, boundaryMaterial);
            BuildLighting(root.transform);

            GameObject inputRoot = new GameObject("Input");
            inputRoot.transform.SetParent(root.transform, false);
            KeyboardMovementInputSource keyboard = inputRoot.AddComponent<KeyboardMovementInputSource>();
            MovementInputRouter inputRouter = inputRoot.AddComponent<MovementInputRouter>();

            MowerMovementController mower = BuildMower(root.transform, mowerConfig, mowerMaterial, inputRouter, out Transform cuttingOrigin);
            IsometricFollowCamera camera = BuildCamera(root.transform, cameraConfig, mower.transform);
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
            flow.Configure(lawnConfig, lawn, mower, cutDetector, ui, feedback);
            debugPanel.Configure(debugPanel.GetComponentInChildren<Text>(), lawn, mower, flow, true);

            MarkDirty(inputRouter, mower, cutDetector, flow, debugPanel, eventSystem);
            EnsureBuildScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateSceneOrThrow(scene);
            Selection.activeGameObject = FindRoot(scene, SceneRootName);
            Debug.Log($"Built Lawn Empire mowing prototype at {ScenePath}.");
        }

        private static LawnGridController BuildLawn(
            Transform parent,
            LawnPrototypeConfig config,
            Material lawnBaseMaterial,
            Material grassMaterial,
            Material boundaryMaterial)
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
            BuildBoundaries(lawnRoot.transform, config, boundaryMaterial);
            MarkDirty(controller, visual);
            return controller;
        }

        private static void BuildBoundaries(Transform parent, LawnPrototypeConfig config, Material material)
        {
            GameObject boundaries = new GameObject("BoundaryColliders");
            boundaries.transform.SetParent(parent, false);
            const float thickness = 0.45f;
            const float height = 0.65f;
            float halfWidth = config.Width * 0.5f;
            float halfLength = config.Length * 0.5f;

            CreateCube("LeftBoundary", boundaries.transform, new Vector3(-halfWidth - thickness * 0.5f, height * 0.5f, 0f), new Vector3(thickness, height, config.Length + thickness * 2f), material, true);
            CreateCube("RightBoundary", boundaries.transform, new Vector3(halfWidth + thickness * 0.5f, height * 0.5f, 0f), new Vector3(thickness, height, config.Length + thickness * 2f), material, true);
            CreateCube("BackBoundary", boundaries.transform, new Vector3(0f, height * 0.5f, halfLength + thickness * 0.5f), new Vector3(config.Width, height, thickness), material, true);
            CreateCube("FrontBoundary", boundaries.transform, new Vector3(0f, height * 0.5f, -halfLength - thickness * 0.5f), new Vector3(config.Width, height, thickness), material, true);
        }

        private static MowerMovementController BuildMower(
            Transform parent,
            MowerConfig config,
            Material material,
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
            rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            BoxCollider collider = mowerRoot.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.35f, 0f);
            collider.size = new Vector3(1.05f, 0.65f, 1.45f);

            CreateCube("MowerBody", mowerRoot.transform, new Vector3(0f, 0.32f, 0f), new Vector3(1f, 0.55f, 1.35f), material, false);
            CreateCube("Handle", mowerRoot.transform, new Vector3(0f, 0.95f, -0.75f), new Vector3(0.12f, 1.5f, 0.12f), material, false).transform.localRotation = Quaternion.Euler(35f, 0f, 0f);

            GameObject originObject = new GameObject("CuttingOrigin");
            originObject.transform.SetParent(mowerRoot.transform, false);
            originObject.transform.localPosition = new Vector3(0f, 0.08f, 0.55f);
            cuttingOrigin = originObject.transform;

            MowerMovementController movement = mowerRoot.AddComponent<MowerMovementController>();
            movement.Configure(config, input);
            MarkDirty(rigidbody, collider, movement);
            return movement;
        }

        private static IsometricFollowCamera BuildCamera(Transform parent, CameraConfig config, Transform target)
        {
            GameObject cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = config.OrthographicSize;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            IsometricFollowCamera follow = cameraObject.AddComponent<IsometricFollowCamera>();
            follow.Configure(config, target);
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
            feedback.Configure(config, particles, audioSource, camera);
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

            RectTransform progressPanel = CreateRect("ProgressPanel", safeArea, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.97f), Vector2.zero, Vector2.zero);
            Image progressPanelImage = progressPanel.gameObject.AddComponent<Image>();
            progressPanelImage.color = new Color(0.04f, 0.07f, 0.04f, 0.86f);
            Text progressText = CreateText("ProgressText", progressPanel, font, "Mowed 0%", 38, TextAnchor.MiddleCenter);
            SetStretch(progressText.rectTransform, new Vector2(0f, 0.42f), Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, -8f));

            RectTransform barBackground = CreateRect("ProgressBar", progressPanel, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.38f), Vector2.zero, Vector2.zero);
            Image barBackgroundImage = barBackground.gameObject.AddComponent<Image>();
            barBackgroundImage.color = new Color(0.2f, 0.24f, 0.2f, 1f);
            RectTransform fillRect = CreateRect("Fill", barBackground, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.color = new Color(0.42f, 0.82f, 0.25f, 1f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            RectTransform completionPanel = CreateRect("CompletionPanel", safeArea, new Vector2(0.1f, 0.34f), new Vector2(0.9f, 0.66f), Vector2.zero, Vector2.zero);
            Image completionBackground = completionPanel.gameObject.AddComponent<Image>();
            completionBackground.color = new Color(0.04f, 0.09f, 0.04f, 0.94f);
            Text completionTitle = CreateText("Title", completionPanel, font, "Yard Complete", 58, TextAnchor.MiddleCenter);
            SetStretch(completionTitle.rectTransform, new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);

            RectTransform restartRect = CreateRect("RestartButton", completionPanel, new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.42f), Vector2.zero, Vector2.zero);
            Image restartImage = restartRect.gameObject.AddComponent<Image>();
            restartImage.color = new Color(0.34f, 0.72f, 0.22f, 1f);
            Button restartButton = restartRect.gameObject.AddComponent<Button>();
            Text restartLabel = CreateText("Label", restartRect, font, "Restart", 42, TextAnchor.MiddleCenter);
            SetStretch(restartLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform joystickBackground = CreateRect("VirtualJoystick", safeArea, Vector2.zero, Vector2.zero, new Vector2(80f, 90f), new Vector2(340f, 350f));
            Image joystickBackgroundImage = joystickBackground.gameObject.AddComponent<Image>();
            joystickBackgroundImage.color = new Color(1f, 1f, 1f, 0.2f);
            RectTransform joystickHandle = CreateRect("Handle", joystickBackground, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-55f, -55f), new Vector2(55f, 55f));
            Image joystickHandleImage = joystickHandle.gameObject.AddComponent<Image>();
            joystickHandleImage.color = new Color(1f, 1f, 1f, 0.65f);
            joystick = joystickBackground.gameObject.AddComponent<VirtualJoystickInputSource>();
            joystick.Configure(joystickBackground, joystickHandle, 75f);

            RectTransform debugRect = CreateRect("DebugPanel", safeArea, new Vector2(0.54f, 0.7f), new Vector2(0.94f, 0.84f), Vector2.zero, Vector2.zero);
            Image debugBackground = debugRect.gameObject.AddComponent<Image>();
            debugBackground.color = new Color(0f, 0f, 0f, 0.55f);
            Text debugText = CreateText("DebugText", debugRect, font, string.Empty, 24, TextAnchor.MiddleLeft);
            SetStretch(debugText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-12f, -10f));
            debugPanel = debugRect.gameObject.AddComponent<PrototypeDebugPanel>();

            ui = canvasObject.AddComponent<PrototypeUIController>();
            ui.Configure(progressText, fill, completionPanel.gameObject, restartButton);
            completionPanel.gameObject.SetActive(false);

            eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            MarkDirty(canvas, scaler, ui, joystick, debugPanel, restartButton);
        }

        private static void BuildLighting(Transform parent)
        {
            GameObject lightObject = new GameObject("DirectionalLight", typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localRotation = Quaternion.Euler(45f, -35f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.2f, 0.16f);
            MarkDirty(light);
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

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetStretch(rect, anchorMin, anchorMax, offsetMin, offsetMax);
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
            return text;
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
            if (material != null)
            {
                return material;
            }

            material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else
            {
                material.color = color;
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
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
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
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
            GameObject root = FindRoot(scene, SceneRootName);
            if (root == null)
            {
                throw new InvalidOperationException($"Scene is missing required root '{SceneRootName}'.");
            }

            LawnGridController lawn = root.GetComponentInChildren<LawnGridController>(true);
            MowerMovementController mower = root.GetComponentInChildren<MowerMovementController>(true);
            MowerCutDetector detector = root.GetComponentInChildren<MowerCutDetector>(true);
            IsometricFollowCamera camera = root.GetComponentInChildren<IsometricFollowCamera>(true);
            MovementInputRouter input = root.GetComponentInChildren<MovementInputRouter>(true);
            VirtualJoystickInputSource joystick = root.GetComponentInChildren<VirtualJoystickInputSource>(true);
            PrototypeUIController ui = root.GetComponentInChildren<PrototypeUIController>(true);
            PrototypeGameFlow flow = root.GetComponentInChildren<PrototypeGameFlow>(true);

            List<string> missing = new List<string>();
            AddMissing(missing, lawn, lawn != null && lawn.IsConfigured, nameof(LawnGridController));
            AddMissing(missing, mower, mower != null && mower.IsConfigured, nameof(MowerMovementController));
            AddMissing(missing, detector, detector != null && detector.IsConfigured, nameof(MowerCutDetector));
            AddMissing(missing, camera, camera != null && camera.IsConfigured, nameof(IsometricFollowCamera));
            AddMissing(missing, input, input != null && input.IsConfigured, nameof(MovementInputRouter));
            AddMissing(missing, joystick, joystick != null && joystick.IsConfigured, nameof(VirtualJoystickInputSource));
            AddMissing(missing, ui, ui != null && ui.IsConfigured, nameof(PrototypeUIController));
            AddMissing(missing, flow, flow != null && flow.IsConfigured, nameof(PrototypeGameFlow));

            if (missing.Count > 0)
            {
                throw new InvalidOperationException($"Prototype scene has missing required references: {string.Join(", ", missing)}.");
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
