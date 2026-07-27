using System;
using System.Collections.Generic;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Gameplay.Trimming;
using LawnEmpire.Input;
using LawnEmpire.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor
{
    public static class Milestone3B1Builder
    {
        public const string Job2ScenePath = "Assets/_Game/Scenes/Job_Residential_02.unity";
        public const string Job2Id = "residential_curb_appeal_02";

        private const string DataFolder = "Assets/_Game/Data/Milestone3B1";
        private const string Job1ScenePath = VerticalSliceFoundationBuilder.JobScenePath;
        private const string PrototypeScenePath = VerticalSliceFoundationBuilder.PrototypeScenePath;
        private const string Job1RootName = "JobResidential01";
        private const string Job2RootName = "JobResidential02";

        [MenuItem("Tools/Lawn Empire/Build Milestone 3B1")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                BuildFromCommandLine();
            }
        }

        public static void BuildFromCommandLine()
        {
            VerticalSliceFoundationBuilder.BuildFromCommandLine();
            StringTrimmerAssetBuilder.BuildFromCommandLine();
            EnsureFolder(DataFolder);
            BuildData(
                out JobDefinition job1,
                out JobDefinition job2,
                out ToolDefinition mowerTool,
                out ToolDefinition trimmerTool,
                out EdgePathDefinition edgePaths,
                out TrimmerConfig trimmerConfig);
            UpgradeHub();
            UpgradeJob1(job1, mowerTool);
            BuildJob2(job2, mowerTool, trimmerTool, edgePaths, trimmerConfig);
            EnsureBuildScenes();
            AssetDatabase.SaveAssets();
            ValidateGeneratedContent();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(Job2ScenePath);
            Debug.Log("Built Lawn Empire Milestone 3B1 multi-task edge-trimming slice.");
        }

        public static void BuildTwiceAndValidateFromCommandLine()
        {
            BuildFromCommandLine();
            BuildFromCommandLine();
            ValidateGeneratedContent();
            Debug.Log("Lawn Empire Milestone 3B1 two-run idempotency validation passed.");
        }

        public static void ValidateFromCommandLine()
        {
            ValidateGeneratedContent();
            Debug.Log("Lawn Empire Milestone 3B1 validation passed.");
        }

        private static void BuildData(
            out JobDefinition job1,
            out JobDefinition job2,
            out ToolDefinition mowerTool,
            out ToolDefinition trimmerTool,
            out EdgePathDefinition edgePaths,
            out TrimmerConfig trimmerConfig)
        {
            mowerTool = GetOrCreateAsset<ToolDefinition>($"{DataFolder}/Tool_Mower.asset");
            trimmerTool = GetOrCreateAsset<ToolDefinition>($"{DataFolder}/Tool_StringTrimmer.asset");
            mowerTool.Configure("tool_mower", "Lawn Mower", "MOWER");
            trimmerTool.Configure("tool_string_trimmer", "String Trimmer", "TRIMMER");

            job1 = RequireAsset<JobDefinition>("Assets/_Game/Data/VerticalSlice/Job_Residential_01.asset");
            job1.Configure(
                job1.StableId,
                job1.DisplayTitle,
                job1.Customer,
                job1.Property,
                job1.SceneName,
                new[]
                {
                    new JobTaskEntry("mow_front_lawn", "Mowing", JobTaskType.MowLawn, mowerTool, 1f)
                },
                job1.Reward,
                job1.StarCriteria,
                1,
                0,
                string.Empty,
                true);

            CustomerDefinition customer = GetOrCreateAsset<CustomerDefinition>($"{DataFolder}/Customer_JordanLee.asset");
            PropertyDefinition property = GetOrCreateAsset<PropertyDefinition>($"{DataFolder}/Property_OakviewCurbside.asset");
            JobRewardDefinition reward = GetOrCreateAsset<JobRewardDefinition>($"{DataFolder}/Reward_Residential_02.asset");
            JobStarCriteria criteria = GetOrCreateAsset<JobStarCriteria>($"{DataFolder}/StarCriteria_Residential_02.asset");
            job2 = GetOrCreateAsset<JobDefinition>($"{DataFolder}/Job_Residential_02.asset");
            edgePaths = GetOrCreateAsset<EdgePathDefinition>($"{DataFolder}/EdgePaths_OakviewCurbside.asset");
            trimmerConfig = GetOrCreateAsset<TrimmerConfig>($"{DataFolder}/TrimmerConfig.asset");

            customer.Configure("customer_jordan_lee", "Jordan Lee");
            property.Configure(
                "property_oakview_curbside",
                "Oakview Curbside Yard",
                "A suburban front yard with untidy sidewalk, driveway, flower-bed, curb, and fence edges.");
            reward.Configure(160, 20, 60, 30, 3);
            criteria.Configure(240f, 310f);
            edgePaths.Configure(
                new[]
                {
                    new EdgePath("sidewalk", new[] { new Vector3(-5.7f, 0f, -8.15f), new Vector3(5.7f, 0f, -8.15f) }),
                    new EdgePath("driveway", new[] { new Vector3(3.6f, 0f, -8.3f), new Vector3(3.6f, 0f, 6.8f) }),
                    new EdgePath("curb", new[] { new Vector3(-5.7f, 0f, -7.75f), new Vector3(5.7f, 0f, -7.75f) }),
                    new EdgePath("flower_bed", new[] { new Vector3(-4.2f, 0f, 6.7f), new Vector3(1.8f, 0f, 6.7f) }),
                    new EdgePath("fence_sections", new[]
                    {
                        new Vector3(-5.7f, 0f, -1.5f),
                        new Vector3(-5.7f, 0f, 5.5f),
                        new Vector3(-3.7f, 0f, 5.5f)
                    })
                },
                0.45f,
                0.95f);
            trimmerConfig.Configure(5.5f, 18f, 540f, 0.52f);
            job2.Configure(
                Job2Id,
                "Curb Appeal Cleanup",
                customer,
                property,
                "Job_Residential_02",
                new[]
                {
                    new JobTaskEntry("mow_curb_appeal_lawn", "Mowing", JobTaskType.MowLawn, mowerTool, 1f),
                    new JobTaskEntry("trim_curb_appeal_edges", "Edge Trimming", JobTaskType.TrimEdges, trimmerTool, 0.95f)
                },
                reward,
                criteria,
                1,
                20,
                VerticalSliceFoundationBuilder.JobId,
                true);

            JobCatalog catalog = RequireAsset<JobCatalog>("Assets/_Game/Data/VerticalSlice/JobCatalog.asset");
            catalog.Configure(new[] { job1, job2 });
            MarkDirty(
                mowerTool,
                trimmerTool,
                job1,
                customer,
                property,
                reward,
                criteria,
                job2,
                edgePaths,
                trimmerConfig,
                catalog);
        }

        private static void UpgradeHub()
        {
            Scene scene = EditorSceneManager.OpenScene(VerticalSliceFoundationBuilder.CompanyHubScenePath, OpenSceneMode.Single);
            GameObject root = RequireRoot(scene, "CompanyHubRoot");
            Transform safeArea = RequireChild(root.transform, "CompanyHubUI/SafeArea");
            RectTransform first = RequireChild(safeArea, "AvailableJobCard").GetComponent<RectTransform>();
            first.anchorMin = new Vector2(0.055f, 0.48f);
            first.anchorMax = new Vector2(0.945f, 0.705f);
            first.offsetMin = Vector2.zero;
            first.offsetMax = Vector2.zero;

            GameObject secondObject = Object.Instantiate(first.gameObject, safeArea, false);
            secondObject.name = "AvailableJobCard2";
            RectTransform second = secondObject.GetComponent<RectTransform>();
            second.anchorMin = new Vector2(0.055f, 0.24f);
            second.anchorMax = new Vector2(0.945f, 0.465f);
            second.offsetMin = Vector2.zero;
            second.offsetMax = Vector2.zero;
            RequireChild(second, "StartJobButton").name = "StartJob2Button";

            CompanyJobCardView firstView = CreateCardView(first);
            CompanyJobCardView secondView = CreateCardView(second);
            CompanyHubController controller = RequireSingle<CompanyHubController>(root);
            controller.Configure(
                RequireChild(safeArea, "CompanySummary/CompanyLevel").GetComponent<Text>(),
                RequireChild(safeArea, "CompanySummary/Reputation").GetComponent<Text>(),
                RequireChild(safeArea, "CompanySummary/ReputationBar/Fill").GetComponent<Image>(),
                RequireChild(safeArea, "CompanySummary/Cash").GetComponent<Text>(),
                new[] { firstView, secondView });
            MarkDirty(controller);
            SaveScene(scene, VerticalSliceFoundationBuilder.CompanyHubScenePath);
        }

        private static CompanyJobCardView CreateCardView(Transform card)
        {
            CompanyJobCardView view = new CompanyJobCardView();
            view.Configure(
                RequireChild(card, "Customer").GetComponent<Text>(),
                RequireChild(card, "JobTitle").GetComponent<Text>(),
                RequireChild(card, "PropertyDescription").GetComponent<Text>(),
                RequireChild(card, "Payment").GetComponent<Text>(),
                RequireChild(card, "Difficulty").GetComponent<Text>(),
                RequireChild(card, "BestStars").GetComponent<Text>(),
                RequireChild(card, "AvailableLabel").GetComponent<Text>(),
                card.GetComponentInChildren<Button>(true));
            return view;
        }

        private static void UpgradeJob1(JobDefinition job, ToolDefinition mowerTool)
        {
            Scene scene = EditorSceneManager.OpenScene(Job1ScenePath, OpenSceneMode.Single);
            GameObject root = RequireRoot(scene, Job1RootName);
            ConfigureCommercialJob(root, job, mowerTool, null, null, null);
            SaveScene(scene, Job1ScenePath);
        }

        private static void BuildJob2(
            JobDefinition job,
            ToolDefinition mowerTool,
            ToolDefinition trimmerTool,
            EdgePathDefinition edgePaths,
            TrimmerConfig trimmerConfig)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Scene job1 = EditorSceneManager.OpenScene(Job1ScenePath, OpenSceneMode.Additive);
            GameObject source = RequireRoot(job1, Job1RootName);
            SceneManager.SetActiveScene(scene);
            GameObject root = Object.Instantiate(source);
            root.name = Job2RootName;
            SceneManager.MoveGameObjectToScene(root, scene);
            EditorSceneManager.CloseScene(job1, true);

            ConfigureCommercialJob(root, job, mowerTool, trimmerTool, edgePaths, trimmerConfig);
            AddJob2PropertyPresentation(root.transform);
            SaveScene(scene, Job2ScenePath);
        }

        private static void ConfigureCommercialJob(
            GameObject root,
            JobDefinition job,
            ToolDefinition mowerTool,
            ToolDefinition trimmerTool,
            EdgePathDefinition edgePaths,
            TrimmerConfig trimmerConfig)
        {
            PrototypeGameFlow flow = RequireSingle<PrototypeGameFlow>(root);
            LawnGridController lawn = RequireSingle<LawnGridController>(root);
            MowerMovementController mower = RequireSingle<MowerMovementController>(root);
            IsometricFollowCamera camera = RequireSingle<IsometricFollowCamera>(root);
            JobHudController hud = RequireSingle<JobHudController>(root);
            JobResultUIController result = RequireSingle<JobResultUIController>(root);
            MovementInputRouter input = RequireSingle<MovementInputRouter>(root);
            flow.SetPrototypeCompletionPresentation(false);

            MowingJobTaskController mowingTask = root.GetComponent<MowingJobTaskController>();
            if (mowingTask == null)
            {
                mowingTask = root.AddComponent<MowingJobTaskController>();
            }

            JobTaskEntry mow = job.RequiredTasks[0];
            mowingTask.Configure(
                mow.StableTaskId,
                mow.DisplayName,
                mowerTool,
                flow,
                lawn,
                mower,
                mower.gameObject);

            EdgeTrimmingTaskController trimmingTask = root.GetComponent<EdgeTrimmingTaskController>();
            if (job.RequiredTasks.Length > 1)
            {
                if (trimmingTask == null)
                {
                    trimmingTask = root.AddComponent<EdgeTrimmingTaskController>();
                }

                BuildTrimmer(
                    root.transform,
                    job.RequiredTasks[1],
                    trimmerTool,
                    edgePaths,
                    trimmerConfig,
                    input,
                    trimmingTask);
            }
            else if (trimmingTask != null)
            {
                Object.DestroyImmediate(trimmingTask);
                trimmingTask = null;
            }

            JobTaskCoordinator coordinator = root.GetComponent<JobTaskCoordinator>();
            if (coordinator == null)
            {
                coordinator = root.AddComponent<JobTaskCoordinator>();
            }

            MonoBehaviour[] tasks = trimmingTask == null
                ? new MonoBehaviour[] { mowingTask }
                : new MonoBehaviour[] { mowingTask, trimmingTask };
            coordinator.Configure(job, tasks);
            ConfigureHud(hud);
            JobSceneController scene = RequireSingle<JobSceneController>(root);
            scene.Configure(job, flow, lawn, mower, coordinator, mowingTask, trimmingTask, camera, hud, result);
            RequireChild(root.transform, "PrototypeUI/SafeArea/TopHUD/JobLabel").GetComponent<Text>().text =
                job.Property.DisplayName;
            MarkDirty(flow, mowingTask, trimmingTask, coordinator, hud, scene);
        }

        private static void ConfigureHud(JobHudController hud)
        {
            RectTransform panel = hud.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(0.08f, 0.77f);
            panel.anchorMax = new Vector2(0.92f, 0.91f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text title = RequireChild(panel, "JobTitle").GetComponent<Text>();
            Text elapsed = RequireChild(panel, "ElapsedTime").GetComponent<Text>();
            Text distance = RequireChild(panel, "Distance").GetComponent<Text>();
            SetStretch(title.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.65f, 1f));
            SetStretch(elapsed.rectTransform, new Vector2(0.66f, 0.68f), new Vector2(0.82f, 1f));
            SetStretch(distance.rectTransform, new Vector2(0.82f, 0.68f), new Vector2(0.97f, 1f));
            Text taskName = GetOrCreateText("TaskName", panel, font, 25, TextAnchor.MiddleLeft);
            Text taskIndex = GetOrCreateText("TaskIndex", panel, font, 23, TextAnchor.MiddleCenter);
            Text taskProgress = GetOrCreateText("TaskProgress", panel, font, 22, TextAnchor.MiddleLeft);
            Text overall = GetOrCreateText("OverallProgress", panel, font, 22, TextAnchor.MiddleCenter);
            Text tool = GetOrCreateText("ToolLabel", panel, font, 22, TextAnchor.MiddleRight);
            Text transition = GetOrCreateText("TaskTransition", panel, font, 34, TextAnchor.MiddleCenter);
            SetStretch(taskName.rectTransform, new Vector2(0.04f, 0.36f), new Vector2(0.68f, 0.68f));
            SetStretch(taskIndex.rectTransform, new Vector2(0.68f, 0.36f), new Vector2(0.97f, 0.68f));
            SetStretch(taskProgress.rectTransform, new Vector2(0.04f, 0.03f), new Vector2(0.36f, 0.36f));
            SetStretch(overall.rectTransform, new Vector2(0.36f, 0.03f), new Vector2(0.7f, 0.36f));
            SetStretch(tool.rectTransform, new Vector2(0.7f, 0.03f), new Vector2(0.97f, 0.36f));
            SetStretch(transition.rectTransform, Vector2.zero, Vector2.one);
            transition.gameObject.SetActive(false);
            Color forest = new Color(0.035f, 0.14f, 0.075f);
            foreach (Text text in new[] { title, elapsed, distance, taskName, taskIndex, taskProgress, overall, tool, transition })
            {
                text.color = forest;
            }

            hud.Configure(
                title,
                elapsed,
                distance,
                taskName,
                taskIndex,
                taskProgress,
                overall,
                tool,
                transition,
                hud.GetComponent<CanvasGroup>());
        }

        private static void BuildTrimmer(
            Transform root,
            JobTaskEntry task,
            ToolDefinition tool,
            EdgePathDefinition edgePaths,
            TrimmerConfig config,
            MovementInputRouter input,
            EdgeTrimmingTaskController taskController)
        {
            Transform existing = root.Find("EdgeTrimmingGameplay");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Material grass = RequireAsset<Material>("Assets/_Game/Art/Prototype/Shrub.mat");

            GameObject gameplay = new GameObject("EdgeTrimmingGameplay");
            gameplay.transform.SetParent(root, false);
            GameObject visualObject = new GameObject("EdgeVisualBatch", typeof(MeshFilter), typeof(MeshRenderer));
            visualObject.transform.SetParent(gameplay.transform, false);
            EdgeVisualController visuals = visualObject.AddComponent<EdgeVisualController>();
            visuals.Configure(edgePaths, grass);

            GameObject trimmer = new GameObject("TrimmerTool", typeof(Rigidbody), typeof(CapsuleCollider));
            trimmer.transform.SetParent(gameplay.transform, false);
            trimmer.transform.localPosition = new Vector3(0f, 0.24f, -6f);
            CapsuleCollider collider = trimmer.GetComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.12f, 0f);
            collider.radius = 0.24f;
            collider.height = 0.5f;
            TrimmerMovementController movement = trimmer.AddComponent<TrimmerMovementController>();
            movement.Configure(config, input);

            GameObject visualPrefab = RequireAsset<GameObject>(StringTrimmerAssetBuilder.PrefabPath);
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, trimmer.transform);
            visual.name = "StringTrimmerRoot";
            visual.transform.localPosition = new Vector3(0f, -0.2f, 0.17f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Transform presentationRoot = RequireDescendant(visual.transform, "PresentationRoot");
            Transform head = RequireDescendant(visual.transform, "CuttingHeadPivot");
            Transform guard = RequireDescendant(visual.transform, "ProtectiveGuard");
            Transform shaft = RequireDescendant(visual.transform, "LowerShaft");
            Transform motor = RequireDescendant(visual.transform, "MotorHousing");
            Transform grip = RequireDescendant(visual.transform, "RearGrip");
            Transform ground = RequireDescendant(visual.transform, "GroundContactReference");
            TrimmerPresentation presentation = trimmer.AddComponent<TrimmerPresentation>();
            presentation.Configure(head, guard, shaft, motor, grip, ground);
            EdgeTrimDetector detector = trimmer.AddComponent<EdgeTrimDetector>();
            detector.Configure(head, config, movement, visuals);
            taskController.Configure(
                task.StableTaskId,
                task.DisplayName,
                tool,
                edgePaths,
                gameplay,
                movement,
                detector,
                RequireSingle<VirtualJoystickInputSource>(root.gameObject));
            gameplay.SetActive(false);
            MarkDirty(visuals, movement, presentation, detector, taskController);
        }

        private static Transform RequireDescendant(Transform root, string name)
        {
            foreach (Transform descendant in root.GetComponentsInChildren<Transform>(true))
            {
                if (descendant.name == name)
                {
                    return descendant;
                }
            }

            throw new InvalidOperationException($"Required String Trimmer transform missing: {name}");
        }

        private static void AddJob2PropertyPresentation(Transform root)
        {
            Transform existing = root.Find("Job2PropertyPresentation");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Material concrete = RequireAsset<Material>("Assets/_Game/Art/Prototype/Concrete.mat");
            Material soil = RequireAsset<Material>("Assets/_Game/Art/Prototype/Soil.mat");
            Material shrub = RequireAsset<Material>("Assets/_Game/Art/Prototype/Shrub.mat");
            GameObject presentation = new GameObject("Job2PropertyPresentation");
            presentation.transform.SetParent(root, false);
            Primitive("Sidewalk", PrimitiveType.Cube, presentation.transform, new Vector3(0f, -0.08f, -8.55f), new Vector3(12.8f, 0.12f, 0.8f), concrete);
            Primitive("Driveway", PrimitiveType.Cube, presentation.transform, new Vector3(4.8f, -0.08f, -1f), new Vector3(2.2f, 0.12f, 16f), concrete);
            Primitive("FlowerBed", PrimitiveType.Cube, presentation.transform, new Vector3(-1.2f, -0.03f, 7.2f), new Vector3(6.2f, 0.16f, 1.1f), soil);
            for (int index = 0; index < 5; index++)
            {
                Primitive(
                    $"FlowerShrub{index + 1}",
                    PrimitiveType.Sphere,
                    presentation.transform,
                    new Vector3(-3.6f + index * 1.2f, 0.22f, 7.2f),
                    new Vector3(0.55f, 0.42f, 0.55f),
                    shrub);
            }
        }

        private static GameObject Primitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = scale;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = gameObject.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            return gameObject;
        }

        private static void EnsureBuildScenes()
        {
            string[] required =
            {
                VerticalSliceFoundationBuilder.BootScenePath,
                VerticalSliceFoundationBuilder.CompanyHubScenePath,
                Job1ScenePath,
                Job2ScenePath,
                PrototypeScenePath
            };
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in required)
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (Array.IndexOf(required, existing.path) < 0 &&
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(existing.path) != null)
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ValidateGeneratedContent()
        {
            JobCatalog catalog = RequireAsset<JobCatalog>("Assets/_Game/Data/VerticalSlice/JobCatalog.asset");
            JobDefinition job2 = RequireAsset<JobDefinition>($"{DataFolder}/Job_Residential_02.asset");
            if (catalog.Jobs.Length != 2 ||
                catalog.FindById(Job2Id) != job2 ||
                job2.RequiredTasks.Length != 2 ||
                job2.RequiredTasks[1].TaskType != JobTaskType.TrimEdges)
            {
                throw new InvalidOperationException("Milestone 3B1 requires exactly two configured commercial jobs.");
            }

            Scene hub = EditorSceneManager.OpenScene(VerticalSliceFoundationBuilder.CompanyHubScenePath, OpenSceneMode.Single);
            GameObject hubRoot = RequireRoot(hub, "CompanyHubRoot");
            CompanyHubController hubController = RequireSingle<CompanyHubController>(hubRoot);
            if (!hubController.IsConfigured || hubRoot.GetComponentsInChildren<EventSystem>(true).Length != 1)
            {
                throw new InvalidOperationException("Company Hub two-job configuration is invalid.");
            }

            ValidateJobScene(Job1ScenePath, Job1RootName, 1, false);
            ValidateJobScene(Job2ScenePath, Job2RootName, 2, true);
            Scene prototype = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            GameObject prototypeRoot = RequireRoot(prototype, "MowingPrototype");
            if (!RequireSingle<PrototypeGameFlow>(prototypeRoot).PresentsPrototypeCompletion)
            {
                throw new InvalidOperationException("Prototype_Mowing no longer preserves the Milestone 2 baseline.");
            }

            string[] expected =
            {
                VerticalSliceFoundationBuilder.BootScenePath,
                VerticalSliceFoundationBuilder.CompanyHubScenePath,
                Job1ScenePath,
                Job2ScenePath,
                PrototypeScenePath
            };
            for (int index = 0; index < expected.Length; index++)
            {
                if (EditorBuildSettings.scenes.Length <= index ||
                    EditorBuildSettings.scenes[index].path != expected[index] ||
                    !EditorBuildSettings.scenes[index].enabled)
                {
                    throw new InvalidOperationException("Milestone 3B1 Build Settings scene order is invalid.");
                }
            }
        }

        private static void ValidateJobScene(string path, string rootName, int taskCount, bool trimming)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject root = RequireRoot(scene, rootName);
            JobSceneController sceneController = RequireSingle<JobSceneController>(root);
            JobTaskCoordinator coordinator = RequireSingle<JobTaskCoordinator>(root);
            if (!sceneController.IsConfigured ||
                !coordinator.IsConfigured ||
                coordinator.TaskCount != 0 ||
                root.GetComponentsInChildren<MowingJobTaskController>(true).Length != 1 ||
                root.GetComponentsInChildren<EdgeTrimmingTaskController>(true).Length != (trimming ? 1 : 0) ||
                root.GetComponentsInChildren<Camera>(true).Length != 1 ||
                root.GetComponentsInChildren<EventSystem>(true).Length != 1)
            {
                throw new InvalidOperationException($"{rootName} has invalid or duplicate runtime systems.");
            }

            if (trimming &&
                (root.GetComponentsInChildren<EdgeVisualController>(true).Length != 1 ||
                 root.GetComponentsInChildren<TrimmerMovementController>(true).Length != 1 ||
                 root.GetComponentsInChildren<EdgeTrimDetector>(true).Length != 1))
            {
                throw new InvalidOperationException("Job 2 edge-trimming systems are incomplete or duplicated.");
            }

            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) != 0 ||
                sceneController.SceneJob.RequiredTasks.Length != taskCount)
            {
                throw new InvalidOperationException($"{rootName} contains missing scripts or invalid task data.");
            }
        }

        private static Text GetOrCreateText(
            string name,
            Transform parent,
            Font font,
            int fontSize,
            TextAnchor alignment)
        {
            Transform existing = parent.Find(name);
            Text text;
            if (existing == null)
            {
                GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
                gameObject.transform.SetParent(parent, false);
                text = gameObject.GetComponent<Text>();
            }
            else
            {
                text = existing.GetComponent<Text>();
            }

            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static void SetStretch(RectTransform rect, Vector2 minimum, Vector2 maximum)
        {
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Scene SaveScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException($"Could not save scene: {path}");
            }

            return scene;
        }

        private static GameObject RequireRoot(Scene scene, string name)
        {
            GameObject result = null;
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    result = root;
                    count++;
                }
            }

            if (count != 1)
            {
                throw new InvalidOperationException($"Scene requires exactly one {name}; found {count}.");
            }

            return result;
        }

        private static Transform RequireChild(Transform root, string path)
        {
            Transform child = root.Find(path);
            if (child == null)
            {
                throw new InvalidOperationException($"Missing generated object: {path}");
            }

            return child;
        }

        private static T RequireSingle<T>(GameObject root) where T : Component
        {
            T[] components = root.GetComponentsInChildren<T>(true);
            if (components.Length != 1)
            {
                throw new InvalidOperationException($"{root.name} requires one {typeof(T).Name}; found {components.Length}.");
            }

            return components[0];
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
                throw new InvalidOperationException($"Missing required asset: {path}");
            }

            return asset;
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
    }
}
