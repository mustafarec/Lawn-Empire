using System;
using System.Collections.Generic;
using System.IO;
using LawnEmpire.Data.Jobs;
using LawnEmpire.Gameplay.Jobs;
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
    public static class VerticalSliceFoundationBuilder
    {
        public const string BootScenePath = "Assets/_Game/Scenes/Boot.unity";
        public const string CompanyHubScenePath = "Assets/_Game/Scenes/CompanyHub.unity";
        public const string JobScenePath = "Assets/_Game/Scenes/Job_Residential_01.unity";
        public const string PrototypeScenePath = MowingPrototypeBuilder.ScenePath;
        public const string JobId = "residential_mowing_01";

        private const string DataFolder = "Assets/_Game/Data/VerticalSlice";
        private const string BootRootName = "BootRoot";
        private const string HubRootName = "CompanyHubRoot";
        private const string JobRootName = "JobResidential01";
        private const string PrototypeRootName = "MowingPrototype";
        private const string SaveFileName = "lawn-empire-profile.json";

        [MenuItem("Tools/Lawn Empire/Build Vertical Slice Foundation")]
        public static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                BuildInternal();
            }
        }

        [MenuItem("Tools/Lawn Empire/Validate Vertical Slice Foundation")]
        public static void ValidateFromMenu()
        {
            ValidateGeneratedContent();
            Debug.Log("Lawn Empire Milestone 3A validation passed.");
        }

        [MenuItem("Tools/Lawn Empire/Development/Reset Local Save")]
        public static void ResetLocalSaveFromMenu()
        {
            if (!EditorUtility.DisplayDialog(
                    "Reset Lawn Empire Save",
                    "Delete the local development profile and its backup?",
                    "Reset",
                    "Cancel"))
            {
                return;
            }

            ResetLocalSaveForAutomation();
        }

        public static void ResetLocalSaveForAutomation()
        {
            string path = Path.Combine(Application.persistentDataPath, SaveFileName);
            new JsonLocalSaveService(path).Delete();
            Debug.Log($"Reset Lawn Empire development save at {path}.");
        }

        public static void BuildFromCommandLine()
        {
            BuildInternal();
        }

        public static void BuildTwiceAndValidateFromCommandLine()
        {
            BuildInternal();
            BuildInternal();
            ValidateGeneratedContent();
            Debug.Log("Lawn Empire Milestone 3A two-run idempotency validation passed.");
        }

        public static void ValidateFromCommandLine()
        {
            ValidateGeneratedContent();
            Debug.Log("Lawn Empire Milestone 3A validation passed.");
        }

        public static void BuildAndroidValidationFromCommandLine()
        {
            string outputPath = Path.Combine(Path.GetTempPath(), "LawnEmpire-M3A-Android.apk");
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { BootScenePath, CompanyHubScenePath, JobScenePath, PrototypeScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Android validation build failed: {report.summary.result}.");
            }

            Debug.Log($"Milestone 3A Android validation build succeeded: {outputPath} ({report.summary.totalSize} bytes).");
        }

        private static void BuildInternal()
        {
            EnsureFolder(DataFolder);
            CustomerDefinition customer = GetOrCreateAsset<CustomerDefinition>($"{DataFolder}/Customer_MayaThompson.asset");
            PropertyDefinition property = GetOrCreateAsset<PropertyDefinition>($"{DataFolder}/Property_MapleStreet.asset");
            JobRewardDefinition reward = GetOrCreateAsset<JobRewardDefinition>($"{DataFolder}/Reward_Residential_01.asset");
            JobStarCriteria starCriteria = GetOrCreateAsset<JobStarCriteria>($"{DataFolder}/StarCriteria_Residential_01.asset");
            JobDefinition job = GetOrCreateAsset<JobDefinition>($"{DataFolder}/Job_Residential_01.asset");
            JobCatalog catalog = GetOrCreateAsset<JobCatalog>($"{DataFolder}/JobCatalog.asset");
            CompanyProgressionConfig progression = GetOrCreateAsset<CompanyProgressionConfig>($"{DataFolder}/CompanyProgression.asset");

            customer.Configure("customer_maya_thompson", "Maya Thompson");
            property.Configure(
                "property_maple_street_front_yard",
                "Maple Street Front Yard",
                "A tidy suburban front yard that needs its first professional mow.");
            reward.Configure(120, 15, 50, 20, 2);
            starCriteria.Configure(150f, 170f);
            job.Configure(
                JobId,
                "Front Yard Revival",
                customer,
                property,
                "Job_Residential_01",
                new[] { new JobTaskEntry("mow_front_lawn", JobTaskType.MowLawn, 1f) },
                reward,
                starCriteria,
                1,
                0,
                true);
            catalog.Configure(new[] { job });
            progression.Configure(new[] { 0, 60 });
            MarkDirty(customer, property, reward, starCriteria, job, catalog, progression);
            AssetDatabase.SaveAssets();

            BuildBootScene(catalog, progression);
            BuildCompanyHubScene();
            BuildJobScene(job);
            EnsureBuildScenes();
            AssetDatabase.SaveAssets();
            ValidateGeneratedContent();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(CompanyHubScenePath);
            Debug.Log("Built Lawn Empire Milestone 3A vertical slice foundation.");
        }

        private static void BuildBootScene(JobCatalog catalog, CompanyProgressionConfig progression)
        {
            Scene scene = OpenOrCreateScene(BootScenePath);
            ReplaceGeneratedRoot(scene, BootRootName);
            GameObject root = new GameObject(BootRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            GameAppController app = root.AddComponent<GameAppController>();
            app.Configure(catalog, progression, "CompanyHub", "Boot", SaveFileName);
            BootController boot = root.AddComponent<BootController>();
            boot.Configure(app);
            MarkDirty(app, boot);
            SaveScene(scene, BootScenePath);
        }

        private static void BuildCompanyHubScene()
        {
            Scene scene = OpenOrCreateScene(CompanyHubScenePath);
            EventSystem preservedEventSystem = FindSceneEventSystem(scene);
            if (preservedEventSystem != null)
            {
                preservedEventSystem.transform.SetParent(null, true);
            }

            ReplaceGeneratedRoot(scene, HubRootName);
            GameObject root = new GameObject(HubRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            if (preservedEventSystem != null)
            {
                preservedEventSystem.transform.SetParent(root.transform, false);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite rounded = RequireBuiltinSprite("UI/Skin/UISprite.psd");
            Color forest = new Color(0.035f, 0.14f, 0.075f);
            Color green = new Color(0.18f, 0.58f, 0.25f);
            Color cream = new Color(0.98f, 0.93f, 0.82f);
            Color orange = new Color(0.95f, 0.36f, 0.08f);

            RectTransform canvasRect = CreateCanvas("CompanyHubUI", root.transform);
            Image background = canvasRect.gameObject.AddComponent<Image>();
            background.color = forest;
            background.raycastTarget = false;
            RectTransform safeArea = CreateRect("SafeArea", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform garageBackdrop = CreateRect(
                "GarageYardBackdrop",
                safeArea,
                new Vector2(0f, 0.72f),
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            Image backdropImage = garageBackdrop.gameObject.AddComponent<Image>();
            backdropImage.color = new Color(0.1f, 0.3f, 0.16f);
            backdropImage.raycastTarget = false;
            RectTransform garageDoor = CreateRect(
                "GarageDoor",
                garageBackdrop,
                new Vector2(0.12f, 0.06f),
                new Vector2(0.88f, 0.62f),
                Vector2.zero,
                Vector2.zero);
            Image garageDoorImage = garageDoor.gameObject.AddComponent<Image>();
            garageDoorImage.sprite = rounded;
            garageDoorImage.type = Image.Type.Sliced;
            garageDoorImage.color = new Color(cream.r, cream.g, cream.b, 0.26f);
            garageDoorImage.raycastTarget = false;

            Text title = CreateText("Title", safeArea, font, "LAWN EMPIRE", 64, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            SetStretch(title.rectTransform, new Vector2(0.06f, 0.89f), new Vector2(0.76f, 0.975f), Vector2.zero, Vector2.zero);
            Text subtitle = CreateText(
                "Subtitle",
                safeArea,
                font,
                "Build your lawn-care company, one yard at a time.",
                27,
                TextAnchor.MiddleLeft);
            subtitle.color = new Color(1f, 1f, 1f, 0.78f);
            SetStretch(subtitle.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.9f), Vector2.zero, Vector2.zero);

            RectTransform summary = CreatePanel(
                "CompanySummary",
                safeArea,
                new Vector2(0.055f, 0.735f),
                new Vector2(0.945f, 0.835f),
                cream,
                rounded);
            Text levelText = CreateText("CompanyLevel", summary, font, "Company Level 1", 34, TextAnchor.MiddleLeft);
            levelText.color = forest;
            levelText.fontStyle = FontStyle.Bold;
            SetStretch(levelText.rectTransform, new Vector2(0.05f, 0.48f), new Vector2(0.58f, 0.92f), Vector2.zero, Vector2.zero);
            Text reputationText = CreateText("Reputation", summary, font, "0 REP", 25, TextAnchor.MiddleLeft);
            reputationText.color = green;
            SetStretch(reputationText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.58f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform reputationBar = CreatePanel(
                "ReputationBar",
                summary,
                new Vector2(0.31f, 0.16f),
                new Vector2(0.65f, 0.34f),
                new Color(forest.r, forest.g, forest.b, 0.16f),
                rounded);
            RectTransform reputationFillRect = CreateRect(
                "Fill",
                reputationBar,
                Vector2.zero,
                Vector2.one,
                new Vector2(3f, 3f),
                new Vector2(-3f, -3f));
            Image reputationFill = reputationFillRect.gameObject.AddComponent<Image>();
            reputationFill.sprite = rounded;
            reputationFill.type = Image.Type.Filled;
            reputationFill.fillMethod = Image.FillMethod.Horizontal;
            reputationFill.color = green;
            reputationFill.fillAmount = 0f;
            Text cashText = CreateText("Cash", summary, font, "$0", 46, TextAnchor.MiddleRight);
            cashText.color = forest;
            cashText.fontStyle = FontStyle.Bold;
            SetStretch(cashText.rectTransform, new Vector2(0.66f, 0.12f), new Vector2(0.94f, 0.88f), Vector2.zero, Vector2.zero);

            RectTransform jobCard = CreatePanel(
                "AvailableJobCard",
                safeArea,
                new Vector2(0.055f, 0.265f),
                new Vector2(0.945f, 0.705f),
                cream,
                rounded);
            AddShadow(jobCard.gameObject, new Color(0f, 0f, 0f, 0.26f), new Vector2(0f, -8f));
            Text available = CreateText("AvailableLabel", jobCard, font, "AVAILABLE RESIDENTIAL JOB", 24, TextAnchor.MiddleLeft);
            available.color = green;
            available.fontStyle = FontStyle.Bold;
            SetStretch(available.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero);
            Text customerText = CreateText("Customer", jobCard, font, "Customer", 30, TextAnchor.MiddleLeft);
            customerText.color = new Color(forest.r, forest.g, forest.b, 0.72f);
            SetStretch(customerText.rectTransform, new Vector2(0.06f, 0.75f), new Vector2(0.9f, 0.86f), Vector2.zero, Vector2.zero);
            Text jobTitle = CreateText("JobTitle", jobCard, font, "Job Title", 50, TextAnchor.MiddleLeft);
            jobTitle.color = forest;
            jobTitle.fontStyle = FontStyle.Bold;
            SetStretch(jobTitle.rectTransform, new Vector2(0.06f, 0.61f), new Vector2(0.94f, 0.77f), Vector2.zero, Vector2.zero);
            Text description = CreateText("PropertyDescription", jobCard, font, string.Empty, 27, TextAnchor.UpperLeft);
            description.color = new Color(forest.r, forest.g, forest.b, 0.8f);
            SetStretch(description.rectTransform, new Vector2(0.06f, 0.4f), new Vector2(0.94f, 0.61f), Vector2.zero, Vector2.zero);
            Text payment = CreateText("Payment", jobCard, font, string.Empty, 27, TextAnchor.MiddleLeft);
            payment.color = forest;
            payment.fontStyle = FontStyle.Bold;
            SetStretch(payment.rectTransform, new Vector2(0.06f, 0.31f), new Vector2(0.55f, 0.41f), Vector2.zero, Vector2.zero);
            Text difficulty = CreateText("Difficulty", jobCard, font, string.Empty, 25, TextAnchor.MiddleRight);
            difficulty.color = forest;
            SetStretch(difficulty.rectTransform, new Vector2(0.48f, 0.31f), new Vector2(0.94f, 0.41f), Vector2.zero, Vector2.zero);
            Text bestStars = CreateText("BestStars", jobCard, font, string.Empty, 25, TextAnchor.MiddleLeft);
            bestStars.color = new Color(0.72f, 0.48f, 0.05f);
            SetStretch(bestStars.rectTransform, new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.31f), Vector2.zero, Vector2.zero);
            Button startButton = CreateButton(
                "StartJobButton",
                jobCard,
                font,
                "START JOB",
                38,
                new Vector2(0.06f, 0.045f),
                new Vector2(0.94f, 0.2f),
                green,
                rounded);

            CreateLockedPlaceholder("LockedJobA", safeArea, font, "COMING NEXT", new Vector2(0.055f, 0.075f), new Vector2(0.485f, 0.225f), rounded);
            CreateLockedPlaceholder("LockedJobB", safeArea, font, "LEVEL 2", new Vector2(0.515f, 0.075f), new Vector2(0.945f, 0.225f), rounded);

            CompanyHubController controller = canvasRect.gameObject.AddComponent<CompanyHubController>();
            controller.Configure(
                levelText,
                reputationText,
                reputationFill,
                cashText,
                customerText,
                jobTitle,
                description,
                payment,
                difficulty,
                bestStars,
                startButton);
            EnsureEventSystem(root.transform);
            MarkDirty(controller, startButton);
            SaveScene(scene, CompanyHubScenePath);
        }

        private static void BuildJobScene(JobDefinition job)
        {
            Scene jobScene = OpenOrCreateScene(JobScenePath);
            ReplaceGeneratedRoot(jobScene, JobRootName);

            Scene prototypeScene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Additive);
            GameObject prototypeRoot = FindRoot(prototypeScene, PrototypeRootName);
            if (prototypeRoot == null)
            {
                throw new InvalidOperationException($"Prototype scene is missing '{PrototypeRootName}'.");
            }

            SceneManager.SetActiveScene(jobScene);
            GameObject root = Object.Instantiate(prototypeRoot);
            root.name = JobRootName;
            SceneManager.MoveGameObjectToScene(root, jobScene);
            EventSystem prototypeEventSystem = FindSceneEventSystem(prototypeScene);
            if (prototypeEventSystem == null)
            {
                throw new InvalidOperationException("Prototype scene is missing its configured EventSystem.");
            }

            GameObject eventSystemClone = Object.Instantiate(prototypeEventSystem.gameObject);
            eventSystemClone.name = "EventSystem";
            SceneManager.MoveGameObjectToScene(eventSystemClone, jobScene);
            eventSystemClone.transform.SetParent(root.transform, false);
            EditorSceneManager.CloseScene(prototypeScene, true);
            EnsureEventSystem(root.transform);

            PrototypeGameFlow flow = RequireSingle<PrototypeGameFlow>(root);
            LawnGridController lawn = RequireSingle<LawnGridController>(root);
            MowerMovementController mower = RequireSingle<MowerMovementController>(root);
            PrototypeUIController prototypeUi = RequireSingle<PrototypeUIController>(root);
            flow.SetPrototypeCompletionPresentation(false);
            prototypeUi.RestartButton.interactable = false;

            Transform canvas = RequireChild(root.transform, "PrototypeUI");
            Transform safeArea = RequireChild(canvas, "SafeArea");
            Text prototypeJobLabel = RequireChild(safeArea, "TopHUD/JobLabel").GetComponent<Text>();
            prototypeJobLabel.text = "Maple Street";
            BuildJobHud(safeArea, job, out JobHudController jobHud);
            BuildJobResultUi(canvas, out JobResultUIController resultUi);

            JobSceneController sceneController = root.AddComponent<JobSceneController>();
            sceneController.Configure(job, flow, lawn, mower, jobHud, resultUi);
            MarkDirty(flow, prototypeUi, jobHud, resultUi, sceneController);
            SaveScene(jobScene, JobScenePath);
        }

        private static void BuildJobHud(Transform safeArea, JobDefinition job, out JobHudController controller)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite rounded = RequireBuiltinSprite("UI/Skin/UISprite.psd");
            Color forest = new Color(0.035f, 0.14f, 0.075f);
            Color cream = new Color(0.98f, 0.93f, 0.82f, 0.94f);
            RectTransform panel = CreatePanel(
                "JobMetrics",
                safeArea,
                new Vector2(0.18f, 0.855f),
                new Vector2(0.82f, 0.91f),
                cream,
                rounded);
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
            Text title = CreateText("JobTitle", panel, font, job.DisplayTitle, 24, TextAnchor.MiddleLeft);
            title.color = forest;
            title.fontStyle = FontStyle.Bold;
            SetStretch(title.rectTransform, new Vector2(0.04f, 0f), new Vector2(0.52f, 1f), Vector2.zero, Vector2.zero);
            Text elapsed = CreateText("ElapsedTime", panel, font, "00:00", 28, TextAnchor.MiddleCenter);
            elapsed.color = forest;
            elapsed.fontStyle = FontStyle.Bold;
            SetStretch(elapsed.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.75f, 1f), Vector2.zero, Vector2.zero);
            Text distance = CreateText("Distance", panel, font, "0 m", 27, TextAnchor.MiddleRight);
            distance.color = forest;
            SetStretch(distance.rectTransform, new Vector2(0.73f, 0f), new Vector2(0.96f, 1f), Vector2.zero, Vector2.zero);
            controller = panel.gameObject.AddComponent<JobHudController>();
            controller.Configure(title, elapsed, distance, group);
        }

        private static void BuildJobResultUi(Transform canvas, out JobResultUIController controller)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite rounded = RequireBuiltinSprite("UI/Skin/UISprite.psd");
            Color forest = new Color(0.035f, 0.14f, 0.075f);
            Color green = new Color(0.18f, 0.58f, 0.25f);
            Color cream = new Color(0.98f, 0.93f, 0.82f);
            Color orange = new Color(0.95f, 0.36f, 0.08f);

            RectTransform overlay = CreateRect("JobResultOverlay", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image backdrop = overlay.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.01f, 0.025f, 0.018f, 0.76f);
            CanvasGroup canvasGroup = overlay.gameObject.AddComponent<CanvasGroup>();
            RectTransform safeArea = CreateRect("SafeArea", overlay, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            RectTransform card = CreatePanel(
                "ResultCard",
                safeArea,
                new Vector2(0.065f, 0.105f),
                new Vector2(0.935f, 0.895f),
                cream,
                rounded);
            AddShadow(card.gameObject, new Color(0f, 0f, 0f, 0.38f), new Vector2(0f, -10f));

            Text title = CreateText("Title", card, font, "JOB COMPLETE", 56, TextAnchor.MiddleCenter);
            title.color = forest;
            title.fontStyle = FontStyle.Bold;
            SetStretch(title.rectTransform, new Vector2(0.06f, 0.89f), new Vector2(0.94f, 0.98f), Vector2.zero, Vector2.zero);
            Text completion = CreateText("Completion", card, font, "100% Lawn Complete", 35, TextAnchor.MiddleCenter);
            completion.color = green;
            completion.fontStyle = FontStyle.Bold;
            SetStretch(completion.rectTransform, new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.9f), Vector2.zero, Vector2.zero);

            RectTransform starsRoot = CreateRect("EarnedStars", card, new Vector2(0.2f, 0.72f), new Vector2(0.8f, 0.83f), Vector2.zero, Vector2.zero);
            Text[] stars = new Text[3];
            for (int index = 0; index < stars.Length; index++)
            {
                stars[index] = CreateText($"Star{index + 1}", starsRoot, font, "★", 72, TextAnchor.MiddleCenter);
                SetStretch(
                    stars[index].rectTransform,
                    new Vector2(index / 3f, 0f),
                    new Vector2((index + 1) / 3f, 1f),
                    Vector2.zero,
                    Vector2.zero);
            }

            Text elapsed = CreateResultLine("ElapsedTime", card, font, 0.655f, 0.715f);
            Text distance = CreateResultLine("MowerDistance", card, font, 0.595f, 0.655f);
            Text parTime = CreateResultLine("ParTime", card, font, 0.525f, 0.585f);
            Text distanceTarget = CreateResultLine("DistanceTarget", card, font, 0.465f, 0.525f);
            Text baseReward = CreateResultLine("BaseReward", card, font, 0.385f, 0.445f);
            Text performanceBonus = CreateResultLine("PerformanceBonus", card, font, 0.33f, 0.39f);
            Text firstBonus = CreateResultLine("FirstCompletionBonus", card, font, 0.275f, 0.335f);
            Text totalCash = CreateResultLine("TotalCash", card, font, 0.205f, 0.275f);
            totalCash.fontSize = 33;
            totalCash.fontStyle = FontStyle.Bold;
            totalCash.color = green;
            Text reputation = CreateResultLine("Reputation", card, font, 0.155f, 0.215f);
            Text newBest = CreateText("NewBest", card, font, "NEW BEST", 25, TextAnchor.MiddleCenter);
            newBest.color = orange;
            newBest.fontStyle = FontStyle.Bold;
            SetStretch(newBest.rectTransform, new Vector2(0.08f, 0.105f), new Vector2(0.92f, 0.16f), Vector2.zero, Vector2.zero);

            Button replay = CreateButton(
                "ReplayJobButton",
                card,
                font,
                "REPLAY JOB",
                29,
                new Vector2(0.06f, 0.025f),
                new Vector2(0.47f, 0.1f),
                new Color(forest.r, forest.g, forest.b, 0.92f),
                rounded);
            Button returnButton = CreateButton(
                "ReturnToCompanyButton",
                card,
                font,
                "RETURN TO COMPANY",
                29,
                new Vector2(0.5f, 0.025f),
                new Vector2(0.94f, 0.1f),
                green,
                rounded);

            controller = overlay.gameObject.AddComponent<JobResultUIController>();
            controller.Configure(
                overlay.gameObject,
                canvasGroup,
                card,
                completion,
                elapsed,
                distance,
                parTime,
                distanceTarget,
                baseReward,
                performanceBonus,
                firstBonus,
                totalCash,
                reputation,
                newBest,
                stars,
                replay,
                returnButton);
            overlay.gameObject.SetActive(false);
        }

        private static Text CreateResultLine(string name, Transform parent, Font font, float minY, float maxY)
        {
            Text text = CreateText(name, parent, font, string.Empty, 26, TextAnchor.MiddleLeft);
            text.color = new Color(0.035f, 0.14f, 0.075f);
            SetStretch(text.rectTransform, new Vector2(0.09f, minY), new Vector2(0.91f, maxY), Vector2.zero, Vector2.zero);
            return text;
        }

        private static void CreateLockedPlaceholder(
            string name,
            Transform parent,
            Font font,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Sprite rounded)
        {
            RectTransform panel = CreatePanel(
                name,
                parent,
                anchorMin,
                anchorMax,
                new Color(0.96f, 0.92f, 0.84f, 0.55f),
                rounded);
            Text text = CreateText("Label", panel, font, $"LOCKED\n{label}", 25, TextAnchor.MiddleCenter);
            text.color = new Color(0.12f, 0.22f, 0.15f, 0.72f);
            text.fontStyle = FontStyle.Bold;
        }

        private static RectTransform CreateCanvas(string name, Transform parent)
        {
            GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject.GetComponent<RectTransform>();
        }

        private static RectTransform CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            Sprite rounded)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            return rect;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Font font,
            string label,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            Sprite rounded)
        {
            RectTransform rect = CreatePanel(name, parent, anchorMin, anchorMax, color, rounded);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            Text text = CreateText("Label", rect, font, label, fontSize, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            AddShadow(rect.gameObject, new Color(0f, 0f, 0f, 0.2f), new Vector2(0f, -4f));
            return button;
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetStretch(rect, anchorMin, anchorMax, offsetMin, offsetMax);
            return rect;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string value,
            int fontSize,
            TextAnchor alignment)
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

        private static void EnsureEventSystem(Transform parent)
        {
            EventSystem[] existing = parent.GetComponentsInChildren<EventSystem>(true);
            if (existing.Length == 1)
            {
                return;
            }

            if (existing.Length > 1)
            {
                throw new InvalidOperationException($"'{parent.name}' contains duplicate EventSystems.");
            }

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(parent, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static void EnsureBuildScenes()
        {
            string[] required = { BootScenePath, CompanyHubScenePath, JobScenePath, PrototypeScenePath };
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in required)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    throw new InvalidOperationException($"Required build scene was not generated: {path}");
                }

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
            JobDefinition job = RequireAsset<JobDefinition>($"{DataFolder}/Job_Residential_01.asset");
            JobCatalog catalog = RequireAsset<JobCatalog>($"{DataFolder}/JobCatalog.asset");
            CompanyProgressionConfig progression = RequireAsset<CompanyProgressionConfig>($"{DataFolder}/CompanyProgression.asset");
            if (!job.IsConfigured ||
                catalog.FindById(JobId) != job ||
                CompanyLevelCalculator.CalculateLevel(0, progression.ReputationThresholds) != 1 ||
                CompanyLevelCalculator.CalculateLevel(60, progression.ReputationThresholds) != 2)
            {
                throw new InvalidOperationException("Vertical slice data assets are incomplete or inconsistent.");
            }

            Scene boot = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            GameObject bootRoot = RequireOnlyRoot(boot, BootRootName);
            RequireConfigured<GameAppController>(bootRoot, component => component.IsConfigured);
            RequireConfigured<BootController>(bootRoot, component => component.IsConfigured);
            ValidateNoMissingScripts(bootRoot);

            Scene hub = EditorSceneManager.OpenScene(CompanyHubScenePath, OpenSceneMode.Single);
            GameObject hubRoot = RequireOnlyRoot(hub, HubRootName);
            RequireConfigured<CompanyHubController>(hubRoot, component => component.IsConfigured);
            RequireChild(hubRoot.transform, "CompanyHubUI/SafeArea/AvailableJobCard/StartJobButton");
            RequireChild(hubRoot.transform, "CompanyHubUI/SafeArea/LockedJobA");
            RequireChild(hubRoot.transform, "CompanyHubUI/SafeArea/LockedJobB");
            RequireSingle<EventSystem>(hubRoot);
            ValidateNoMissingScripts(hubRoot);

            Scene jobScene = EditorSceneManager.OpenScene(JobScenePath, OpenSceneMode.Single);
            GameObject jobRoot = RequireOnlyRoot(jobScene, JobRootName);
            JobSceneController sceneController = RequireConfigured<JobSceneController>(jobRoot, component => component.IsConfigured);
            PrototypeGameFlow flow = RequireSingle<PrototypeGameFlow>(jobRoot);
            LawnGridController lawn = RequireSingle<LawnGridController>(jobRoot);
            if (sceneController.SceneJob != job ||
                flow.PresentsPrototypeCompletion ||
                !Mathf.Approximately(lawn.Config.CompletionThreshold, 0.97f))
            {
                throw new InvalidOperationException("Residential job scene has invalid job, completion, or prototype-presentation configuration.");
            }

            RequireConfigured<JobHudController>(jobRoot, component => component.IsConfigured);
            RequireConfigured<JobResultUIController>(jobRoot, component => component.IsConfigured);
            RequireChild(jobRoot.transform, "PrototypeUI/JobResultOverlay/SafeArea/ResultCard/EarnedStars/Star1");
            RequireChild(jobRoot.transform, "PrototypeUI/JobResultOverlay/SafeArea/ResultCard/ReplayJobButton");
            RequireChild(jobRoot.transform, "PrototypeUI/JobResultOverlay/SafeArea/ResultCard/ReturnToCompanyButton");
            RequireSingle<EventSystem>(jobRoot);
            ValidateNoMissingScripts(jobRoot);

            Scene prototype = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            GameObject prototypeRoot = RequireOnlyRoot(prototype, PrototypeRootName);
            PrototypeGameFlow prototypeFlow = RequireSingle<PrototypeGameFlow>(prototypeRoot);
            if (!prototypeFlow.PresentsPrototypeCompletion)
            {
                throw new InvalidOperationException("Prototype_Mowing must retain its neutral completion presentation.");
            }

            string[] requiredScenes = { BootScenePath, CompanyHubScenePath, JobScenePath, PrototypeScenePath };
            for (int index = 0; index < requiredScenes.Length; index++)
            {
                if (EditorBuildSettings.scenes.Length <= index ||
                    EditorBuildSettings.scenes[index].path != requiredScenes[index] ||
                    !EditorBuildSettings.scenes[index].enabled)
                {
                    throw new InvalidOperationException("Vertical slice scenes are missing or out of order in Build Settings.");
                }
            }
        }

        private static Scene OpenOrCreateScene(string path)
        {
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        private static void SaveScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException($"Could not save generated scene: {path}");
            }
        }

        private static void ReplaceGeneratedRoot(Scene scene, string rootName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static GameObject RequireOnlyRoot(Scene scene, string rootName)
        {
            GameObject match = null;
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                {
                    match = root;
                    count++;
                }
            }

            if (count != 1)
            {
                throw new InvalidOperationException($"Scene requires exactly one '{rootName}' root; found {count}.");
            }

            return match;
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                {
                    return root;
                }
            }

            return null;
        }

        private static EventSystem FindSceneEventSystem(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                EventSystem eventSystem = root.GetComponentInChildren<EventSystem>(true);
                if (eventSystem != null)
                {
                    return eventSystem;
                }
            }

            return null;
        }

        private static T RequireConfigured<T>(GameObject root, Func<T, bool> isConfigured) where T : Component
        {
            T component = RequireSingle<T>(root);
            if (!isConfigured(component))
            {
                throw new InvalidOperationException($"{typeof(T).Name} has missing serialized references.");
            }

            return component;
        }

        private static T RequireSingle<T>(GameObject root) where T : Component
        {
            T[] components = root.GetComponentsInChildren<T>(true);
            if (components.Length != 1)
            {
                throw new InvalidOperationException($"'{root.name}' requires exactly one {typeof(T).Name}; found {components.Length}.");
            }

            return components[0];
        }

        private static Transform RequireChild(Transform root, string path)
        {
            Transform child = root.Find(path);
            if (child == null)
            {
                throw new InvalidOperationException($"Generated hierarchy is missing: {path}");
            }

            return child;
        }

        private static void ValidateNoMissingScripts(GameObject root)
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) != 0)
            {
                throw new InvalidOperationException($"'{root.name}' contains a missing MonoBehaviour script.");
            }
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
                throw new InvalidOperationException($"Required generated asset is missing: {path}");
            }

            return asset;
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

        private static void SetStretch(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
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
