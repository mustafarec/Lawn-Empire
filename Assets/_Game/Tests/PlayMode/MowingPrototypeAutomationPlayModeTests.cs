using System.Collections;
using LawnEmpire.Gameplay.Lawn;
using LawnEmpire.Gameplay.Player;
using LawnEmpire.Gameplay.Tools;
using LawnEmpire.Input;
using LawnEmpire.Services;
using LawnEmpire.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LawnEmpire.Tests.PlayMode
{
    public sealed class MowingPrototypeAutomationPlayModeTests
    {
        private const string SceneName = "Prototype_Mowing";

        [UnityTest]
        public IEnumerator VirtualJoystickCompletesRestartsAndCompletesAgain()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            Vector3 startPosition = context.Mower.transform.position;
            Quaternion startRotation = context.Mower.transform.rotation;
            AutomationJoystickDriver driver = new AutomationJoystickDriver(context.Joystick, EventSystem.current);

            try
            {
                RunObservation firstRun = new RunObservation(context.Flow.State, context.Lawn.Grid.Progress);
                yield return MowToCompletion(context, driver, firstRun);
                AssertCompletedOnce(context, firstRun);
                Assert.That(firstRun.MaximumSpeed, Is.GreaterThanOrEqualTo(context.Mower.ConfiguredMaximumForwardSpeed * 0.7f), "The mower did not reach a reasonable fraction of its configured speed.");

                int completedCutCells = context.Lawn.Grid.CutCells;
                for (int index = 0; index < 8; index++)
                {
                    driver.SetDirection(Vector2.right);
                    yield return new WaitForFixedUpdate();
                    Observe(context, firstRun);
                }

                Assert.That(context.Lawn.Grid.CutCells, Is.EqualTo(completedCutCells));
                Assert.That(firstRun.CompletionTransitions, Is.EqualTo(1));

                driver.Stop();
                context.Flow.RestartPrototype();
                Physics.SyncTransforms();
                AssertReset(context, startPosition, startRotation);

                RunObservation secondRun = new RunObservation(context.Flow.State, context.Lawn.Grid.Progress);
                yield return MowToCompletion(context, driver, secondRun);
                AssertCompletedOnce(context, secondRun);
            }
            finally
            {
                driver.Stop();
            }
        }

        [UnityTest]
        public IEnumerator RestartBoundaryFeedbackAndUiStressRemainStable()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            int particleCount = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int audioCount = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int uiCount = Object.FindObjectsByType<PrototypeUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int inputCount = Object.FindObjectsByType<MovementInputRouter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int transformCount = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int rendererCount = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            for (int index = 0; index < 25; index++)
            {
                context.Flow.RestartPrototype();
                Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Playing));
                Assert.That(context.Mower.InputEnabled, Is.True);
                AssertAllCellsUncut(context.Lawn);
            }

            AssertBoundaryCutting(context);
            context.Flow.RestartPrototype();

            MowingFeedbackController feedback = Object.FindFirstObjectByType<MowingFeedbackController>();
            Assert.That(feedback, Is.Not.Null);
            Assert.That(feedback.GetComponent<AudioSource>().clip, Is.Null);
            Assert.DoesNotThrow(() => feedback.ReportCut(2, context.Lawn.GetCellWorldCenter(0, 0)));
            Assert.DoesNotThrow(() => new NoOpHapticFeedback().PlayLightImpact());

            PrototypeDebugPanel[] debugPanels = Object.FindObjectsByType<PrototypeDebugPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(debugPanels, Has.Length.EqualTo(1));
            PrototypeDebugPanel debug = debugPanels[0];
            Assert.That(debug, Is.Not.Null);
            yield return null;
            Assert.That(debug.gameObject.activeSelf, Is.False);

            Assert.That(Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(particleCount));
            Assert.That(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(audioCount));
            Assert.That(Object.FindObjectsByType<PrototypeUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(uiCount));
            Assert.That(Object.FindObjectsByType<MovementInputRouter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(inputCount));
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(transformCount));
            Assert.That(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(rendererCount));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PortraitSafeAreaContainsProgressAndJoystick()
        {
            yield return LoadPrototype();
            CanvasScaler scaler = Object.FindFirstObjectByType<CanvasScaler>();
            SafeAreaFitter safeAreaFitter = Object.FindFirstObjectByType<SafeAreaFitter>();
            VirtualJoystickInputSource joystick = Object.FindFirstObjectByType<VirtualJoystickInputSource>();
            PrototypeUIController ui = Object.FindFirstObjectByType<PrototypeUIController>();

            Assert.That(scaler, Is.Not.Null);
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1080f, 1920f)));
            Assert.That(safeAreaFitter, Is.Not.Null);
            Assert.That(joystick, Is.Not.Null);
            Assert.That(ui, Is.Not.Null);

            Canvas.ForceUpdateCanvases();
            RectTransform safeArea = safeAreaFitter.GetComponent<RectTransform>();
            RectTransform topHud = ui.transform.Find("SafeArea/TopHUD")?.GetComponent<RectTransform>();
            Assert.That(topHud, Is.Not.Null);
            AssertRectIsInside(safeArea, joystick.GetComponent<RectTransform>());
            AssertRectIsInside(safeArea, topHud);
            Assert.That(safeArea.anchorMin.x, Is.InRange(0f, 1f));
            Assert.That(safeArea.anchorMin.y, Is.InRange(0f, 1f));
            Assert.That(safeArea.anchorMax.x, Is.InRange(0f, 1f));
            Assert.That(safeArea.anchorMax.y, Is.InRange(0f, 1f));
        }

        [UnityTest]
        public IEnumerator CutMaskTracksSuccessfulCutsAndRestartWithoutReplacingLogicalProgress()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            LawnGridVisual visual = RequireSingle<LawnGridVisual>();
            Texture2D originalMask = visual.CutMask;

            Assert.That(visual.CutMask, Is.Not.Null);
            Assert.That(visual.CutMask.width, Is.EqualTo(context.Lawn.Grid.WidthCells));
            Assert.That(visual.CutMask.height, Is.EqualTo(context.Lawn.Grid.LengthCells));
            Assert.That(visual.CutMask.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(visual.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.LessThan(context.Lawn.Grid.TotalCells * 2));
            for (int z = 0; z < context.Lawn.Grid.LengthCells; z++)
            {
                for (int x = 0; x < context.Lawn.Grid.WidthCells; x++)
                {
                    Assert.That(visual.IsMaskCut(x, z), Is.False, $"Mask cell ({x}, {z}) did not initialize uncut.");
                }
            }

            int applyCount = visual.MaskApplyCount;
            Assert.That(context.Lawn.TryCutCell(2, 3, out _), Is.True);
            Assert.That(context.Lawn.TryCutCell(3, 3, out _), Is.True);
            context.Lawn.CommitCutBatch(2);

            Assert.That(context.Lawn.Grid.IsCut(2, 3), Is.True);
            Assert.That(context.Lawn.Grid.IsCut(3, 3), Is.True);
            Assert.That(context.Lawn.Grid.Progress, Is.EqualTo(2f / context.Lawn.Grid.TotalCells));
            Assert.That(visual.IsMaskCut(2, 3), Is.True);
            Assert.That(visual.IsMaskCut(3, 3), Is.True);
            Assert.That(visual.IsMaskCut(4, 3), Is.False);
            Assert.That(visual.MaskApplyCount, Is.EqualTo(applyCount + 1));

            context.Flow.RestartPrototype();
            Assert.That(context.Lawn.Grid.Progress, Is.Zero);
            Assert.That(visual.CutMask, Is.SameAs(originalMask));
            Assert.That(visual.IsMaskCut(2, 3), Is.False);
            Assert.That(visual.IsMaskCut(3, 3), Is.False);
            Assert.That(visual.MaskApplyCount, Is.EqualTo(applyCount + 2));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ThresholdCleanupPresentsExactlyOneLogicalHundredPercentCompletion()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            IsometricFollowCamera followCamera = RequireSingle<IsometricFollowCamera>();
            int completionEvents = 0;
            context.Flow.CompletionPresented += () => completionEvents++;

            Assert.That(context.Lawn.Config.CompletionThreshold, Is.EqualTo(0.97f).Within(0.0001f));
            int targetCutCells = Mathf.CeilToInt(context.Lawn.Grid.TotalCells * context.Lawn.Config.CompletionThreshold);
            int newlyCut = 0;
            for (int z = 0; z < context.Lawn.Grid.LengthCells && newlyCut < targetCutCells - 1; z++)
            {
                for (int x = 0; x < context.Lawn.Grid.WidthCells && newlyCut < targetCutCells - 1; x++)
                {
                    if (context.Lawn.TryCutCell(x, z, out _))
                    {
                        newlyCut++;
                    }
                }
            }

            context.Lawn.CommitCutBatch(newlyCut);
            Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Playing));
            Assert.That(context.Mower.InputEnabled, Is.True);

            bool reachedThreshold = false;
            for (int z = 0; z < context.Lawn.Grid.LengthCells && !reachedThreshold; z++)
            {
                for (int x = 0; x < context.Lawn.Grid.WidthCells; x++)
                {
                    if (context.Lawn.TryCutCell(x, z, out _))
                    {
                        context.Lawn.CommitCutBatch(1);
                        reachedThreshold = true;
                        break;
                    }
                }
            }

            Assert.That(reachedThreshold, Is.True);
            Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Completing));
            Assert.That(context.Mower.InputEnabled, Is.False);
            float completionTimeout = Time.realtimeSinceStartup + 3f;
            while (context.Flow.State != PrototypeState.Completed && Time.realtimeSinceStartup < completionTimeout)
            {
                yield return null;
            }

            Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Completed));
            Assert.That(context.Lawn.Grid.CutCells, Is.EqualTo(context.Lawn.Grid.TotalCells));
            Assert.That(context.Lawn.Grid.Progress, Is.EqualTo(1f));
            Assert.That(context.Ui.ProgressText.text, Is.EqualTo("100%"));
            Assert.That(context.Ui.CompletionPercentageText.text, Is.EqualTo("100%"));
            Assert.That(context.Ui.IsCompletionVisible, Is.True);
            Assert.That(context.Flow.CompletionPresentationCount, Is.EqualTo(1));
            Assert.That(completionEvents, Is.EqualTo(1));
            Assert.That(followCamera.CompletionOverviewActive, Is.True);
            Assert.That(followCamera.CompletionActivationCount, Is.EqualTo(1));
            Assert.That(followCamera.CompletionBumpStrength, Is.InRange(0f, 0.04f));
            Assert.That(followCamera.CompletionBumpDuration, Is.InRange(0.01f, 0.12f));
            Assert.That(followCamera.IsFeedbackActive, Is.False);

            context.Lawn.CommitCutBatch(0);
            yield return null;
            Assert.That(context.Flow.CompletionPresentationCount, Is.EqualTo(1));
            Assert.That(completionEvents, Is.EqualTo(1));
            Assert.That(followCamera.CompletionActivationCount, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NormalCutFeedbackDoesNotShakeTheCamera()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            IsometricFollowCamera followCamera = RequireSingle<IsometricFollowCamera>();
            MowerCutDetector detector = RequireSingle<MowerCutDetector>();

            Assert.That(followCamera.IsFeedbackActive, Is.False);
            Assert.That(detector.CutAt(context.Lawn.GetCellWorldCenter(2, 2)), Is.GreaterThan(0));
            yield return null;
            Assert.That(followCamera.IsFeedbackActive, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CameraFocusAndJoystickPresentationStayInsideConfiguredBoundaries()
        {
            yield return LoadPrototype();
            PrototypeContext context = CreateContext();
            IsometricFollowCamera followCamera = RequireSingle<IsometricFollowCamera>();
            CanvasGroup joystickVisual = context.Joystick.GetComponent<CanvasGroup>();

            context.Mower.ResetTo(new Vector3(100f, context.Mower.transform.position.y, 100f), Quaternion.identity);
            yield return null;
            Assert.That(followCamera.IsCurrentFocusInsideFramingBounds, Is.True);

            Assert.That(joystickVisual, Is.Not.Null);
            Assert.That(joystickVisual.alpha, Is.EqualTo(context.Joystick.IdleOpacity).Within(0.001f));
            PointerEventData pointer = new PointerEventData(EventSystem.current);
            context.Joystick.OnPointerDown(pointer);
            Assert.That(context.Joystick.IsActivePresentation, Is.True);
            Assert.That(joystickVisual.alpha, Is.EqualTo(context.Joystick.ActiveOpacity).Within(0.001f));
            context.Joystick.OnPointerUp(pointer);
            Assert.That(context.Joystick.ReadMovement(), Is.EqualTo(Vector2.zero));
            Assert.That(context.Joystick.IsActivePresentation, Is.False);
            Assert.That(joystickVisual.alpha, Is.EqualTo(context.Joystick.IdleOpacity).Within(0.001f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PresentationHierarchyReferencesAndDefaultsAreValid()
        {
            yield return LoadPrototype();
            GameObject root = FindPrototypeRoot();
            PrototypeUIController ui = RequireSingle<PrototypeUIController>();
            VirtualJoystickInputSource joystick = RequireSingle<VirtualJoystickInputSource>();
            PrototypeDebugPanel debug = RequireSingle<PrototypeDebugPanel>();
            MowerPresentation mowerPresentation = RequireSingle<MowerPresentation>();
            LawnGridVisual lawnVisual = RequireSingle<LawnGridVisual>();

            Assert.That(ui.IsConfigured, Is.True);
            Assert.That(ui.IsCompletionVisible, Is.False);
            Assert.That(ui.CompletionBadgeText.text, Is.EqualTo("Job Complete"));
            Assert.That(debug.IsConfigured, Is.True);
            Assert.That(debug.EnabledForDevelopment, Is.False);
            Assert.That(debug.gameObject.activeSelf, Is.False);
            Assert.That(mowerPresentation.IsConfigured, Is.True);

            Transform topHud = RequireChild(root.transform, "PrototypeUI/SafeArea/TopHUD");
            Assert.That(ui.ProgressText.transform.parent, Is.EqualTo(topHud));
            Assert.That(ui.ProgressFill.transform, Is.EqualTo(RequireChild(topHud, "ProgressBar/Fill")));
            Assert.That(topHud.GetComponent<CanvasGroup>(), Is.Not.Null);
            Text jobLabel = RequireChild(topHud, "JobLabel").GetComponent<Text>();
            Assert.That(jobLabel.fontSize, Is.GreaterThanOrEqualTo(27));
            Assert.That(ui.ProgressText.fontSize, Is.GreaterThanOrEqualTo(60));
            RectTransform progressBar = RequireChild(topHud, "ProgressBar").GetComponent<RectTransform>();
            Assert.That(progressBar.anchorMax.y - progressBar.anchorMin.y, Is.GreaterThanOrEqualTo(0.3f));
            Transform pause = RequireChild(topHud, "PausePlaceholder");
            RequireChild(pause, "PauseBarLeft");
            RequireChild(pause, "PauseBarRight");

            Transform completionCard = RequireChild(root.transform, "PrototypeUI/CompletionOverlay/CompletionSafeArea/CompletionCard");
            Assert.That(ui.CompletionBadgeText.transform, Is.EqualTo(RequireChild(completionCard, "CompletionBadge/Label")));
            Assert.That(completionCard.Find("Stars"), Is.Null);
            foreach (Transform item in completionCard.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(item.name.StartsWith("Star"), Is.False, "Automatic star presentation must not remain in the prototype.");
            }

            RectTransform joystickRect = joystick.GetComponent<RectTransform>();
            RectTransform joystickHandle = RequireChild(joystickRect, "Handle").GetComponent<RectTransform>();
            Assert.That(joystick.IsConfigured, Is.True);
            Assert.That(joystickRect.GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(joystickHandle.GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(Mathf.Abs(joystickRect.rect.width - joystickRect.rect.height), Is.LessThan(0.01f));
            Assert.That(Mathf.Abs(joystickHandle.rect.width - joystickHandle.rect.height), Is.LessThan(0.01f));

            Transform mowerModel = RequireChild(root.transform, "PushMower/MowerModel");
            AssertRendererMaterial(RequireChild(mowerModel, "Deck"));
            AssertRendererMaterial(RequireChild(mowerModel, "Body"));
            Transform wheels = RequireChild(mowerModel, "Wheels");
            Assert.That(wheels.childCount, Is.EqualTo(4));
            AssertRendererMaterial(RequireChild(wheels, "WheelFrontLeft"));
            AssertRendererMaterial(RequireChild(wheels, "WheelFrontRight"));
            AssertRendererMaterial(RequireChild(wheels, "WheelRearLeft"));
            AssertRendererMaterial(RequireChild(wheels, "WheelRearRight"));
            RequireChild(mowerModel, "HandleAssembly");
            RequireChild(root.transform, "PushMower/CuttingOrigin");
            AssertRendererMaterial(RequireChild(root.transform, "PushMower/BlobShadow"));
            foreach (Renderer renderer in RequireChild(root.transform, "PushMower").GetComponentsInChildren<Renderer>(true))
            {
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            }

            Transform environment = RequireChild(root.transform, "Environment");
            string[] environmentChildren =
            {
                "SurroundingGround",
                "LawnBorder",
                "Street",
                "Sidewalk",
                "Driveway",
                "FenceSections",
                "FlowerBed",
                "Shrubs",
                "Mailbox",
                "House",
                "BackgroundSilhouettes"
            };
            foreach (string childName in environmentChildren)
            {
                RequireChild(environment, childName);
            }

            Transform house = RequireChild(environment, "House");
            RequireChild(house, "HouseFacade");
            RequireChild(house, "FrontDoor");
            RequireChild(house, "WindowLeft");
            RequireChild(house, "WindowRight");
            RequireChild(house, "RoofOverhang");

            Renderer[] environmentRenderers = environment.GetComponentsInChildren<Renderer>(true);
            Assert.That(environmentRenderers, Is.Not.Empty);
            Assert.That(environment.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (Renderer renderer in environmentRenderers)
            {
                Assert.That(renderer.sharedMaterial, Is.Not.Null, $"{renderer.name} is missing its shared material.");
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            }

            Assert.That(lawnVisual.GetComponent<MeshRenderer>().sharedMaterial, Is.Not.Null);
            Material grassMaterial = lawnVisual.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(grassMaterial.shader.name, Is.EqualTo("Lawn Empire/Grass Vertex Color"));
            float uncutValue = PerceivedValue(grassMaterial.GetColor("_UncutColor"));
            float cutValue = PerceivedValue(grassMaterial.GetColor("_CutColor"));
            Assert.That((uncutValue - cutValue) / uncutValue, Is.InRange(0.12f, 0.2f));
            Light[] lights = root.GetComponentsInChildren<Light>(true);
            Assert.That(lights, Has.Length.EqualTo(1));
            Assert.That(lights[0].shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(lights[0].shadowStrength, Is.LessThanOrEqualTo(0.55f));
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None), Has.Length.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        private static IEnumerator LoadPrototype()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        private static PrototypeContext CreateContext()
        {
            PrototypeContext context = new PrototypeContext
            {
                Flow = Object.FindFirstObjectByType<PrototypeGameFlow>(),
                Lawn = Object.FindFirstObjectByType<LawnGridController>(),
                Mower = Object.FindFirstObjectByType<MowerMovementController>(),
                Joystick = Object.FindFirstObjectByType<VirtualJoystickInputSource>(),
                Ui = Object.FindFirstObjectByType<PrototypeUIController>()
            };

            Assert.That(context.Flow, Is.Not.Null);
            Assert.That(context.Lawn, Is.Not.Null);
            Assert.That(context.Mower, Is.Not.Null);
            Assert.That(context.Joystick, Is.Not.Null);
            Assert.That(context.Ui, Is.Not.Null);
            Assert.That(context.Lawn.Grid.TotalCells, Is.GreaterThanOrEqualTo(1000));
            return context;
        }

        private static T RequireSingle<T>() where T : Component
        {
            T[] components = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(components, Has.Length.EqualTo(1), $"Expected exactly one {typeof(T).Name}.");
            return components[0];
        }

        private static GameObject FindPrototypeRoot()
        {
            GameObject found = null;
            int count = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "MowingPrototype")
                {
                    continue;
                }

                found = root;
                count++;
            }

            Assert.That(count, Is.EqualTo(1));
            return found;
        }

        private static Transform RequireChild(Transform root, string path)
        {
            Transform child = root.Find(path);
            Assert.That(child, Is.Not.Null, $"Missing required presentation object: {path}");
            return child;
        }

        private static void AssertRendererMaterial(Transform item)
        {
            Renderer renderer = item.GetComponent<Renderer>();
            Assert.That(renderer, Is.Not.Null, $"{item.name} is missing a renderer.");
            Assert.That(renderer.sharedMaterial, Is.Not.Null, $"{item.name} is missing a shared material.");
        }

        private static float PerceivedValue(Color color)
        {
            return color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f;
        }

        private static IEnumerator MowToCompletion(PrototypeContext context, AutomationJoystickDriver driver, RunObservation observation)
        {
            const float side = 5.2f;
            const float minZ = -8.2f;
            const float maxZ = 8.2f;
            const int rows = 21;

            yield return DriveTo(context, driver, observation, new Vector3(-side, context.Mower.transform.position.y, minZ));
            for (int row = 0; row < rows && context.Flow.State == PrototypeState.Playing; row++)
            {
                float progress = rows == 1 ? 0f : (float)row / (rows - 1);
                float z = Mathf.Lerp(minZ, maxZ, progress);
                float x = row % 2 == 0 ? side : -side;
                yield return DriveTo(context, driver, observation, new Vector3(x, context.Mower.transform.position.y, z));
            }

            driver.Stop();
            float completionTimeout = Time.realtimeSinceStartup + 3f;
            while (context.Flow.State != PrototypeState.Completed && Time.realtimeSinceStartup < completionTimeout)
            {
                yield return null;
                Observe(context, observation);
            }
        }

        private static IEnumerator DriveTo(PrototypeContext context, AutomationJoystickDriver driver, RunObservation observation, Vector3 target)
        {
            const float arrivalDistance = 0.35f;
            const int maximumFixedSteps = 3000;
            int fixedSteps = 0;

            while (context.Flow.State == PrototypeState.Playing)
            {
                Vector3 delta = target - context.Mower.transform.position;
                Vector2 movement = new Vector2(delta.x, delta.z);
                if (movement.magnitude <= arrivalDistance)
                {
                    break;
                }

                Assert.That(fixedSteps++, Is.LessThan(maximumFixedSteps), "Automated mower driver did not reach its waypoint.");
                driver.SetDirection(movement.normalized);
                yield return new WaitForFixedUpdate();
                Observe(context, observation);
            }

            driver.Stop();
            yield return new WaitForFixedUpdate();
            Observe(context, observation);
        }

        private static void Observe(PrototypeContext context, RunObservation observation)
        {
            float progress = context.Lawn.Grid.Progress;
            Assert.That(progress, Is.GreaterThanOrEqualTo(observation.LastProgress - 0.0001f));
            if (observation.LastState != PrototypeState.Completed && context.Flow.State == PrototypeState.Completed)
            {
                observation.CompletionTransitions++;
            }

            observation.LastProgress = progress;
            observation.LastState = context.Flow.State;
            observation.MaximumSpeed = Mathf.Max(observation.MaximumSpeed, context.Mower.CurrentSpeed);
        }

        private static void AssertCompletedOnce(PrototypeContext context, RunObservation observation)
        {
            Assert.That(context.Lawn.Grid.Progress, Is.GreaterThanOrEqualTo(context.Lawn.Config.CompletionThreshold));
            Assert.That(context.Lawn.Grid.Progress, Is.EqualTo(1f));
            Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Completed));
            Assert.That(observation.CompletionTransitions, Is.EqualTo(1));
            Assert.That(context.Mower.InputEnabled, Is.False);
            Assert.That(context.Ui.IsCompletionVisible, Is.True);
            Assert.That(context.Ui.IsGameplayPresentationVisible, Is.False);
            Assert.That(context.Ui.CompletionPercentageText.text, Is.EqualTo("100%"));
            Assert.That(context.Flow.CompletionPresentationCount, Is.EqualTo(1));
        }

        private static void AssertReset(PrototypeContext context, Vector3 startPosition, Quaternion startRotation)
        {
            Assert.That(context.Flow.State, Is.EqualTo(PrototypeState.Playing));
            Assert.That(context.Lawn.Grid.Progress, Is.Zero);
            AssertAllCellsUncut(context.Lawn);
            Rigidbody mowerBody = context.Mower.GetComponent<Rigidbody>();
            Assert.That(Vector3.Distance(mowerBody.position, startPosition), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(mowerBody.rotation, startRotation), Is.LessThan(0.01f));
            Assert.That(context.Mower.InputEnabled, Is.True);
            Assert.That(context.Ui.IsCompletionVisible, Is.False);
            Assert.That(context.Ui.IsGameplayPresentationVisible, Is.True);
        }

        private static void AssertAllCellsUncut(LawnGridController lawn)
        {
            for (int z = 0; z < lawn.Grid.LengthCells; z++)
            {
                for (int x = 0; x < lawn.Grid.WidthCells; x++)
                {
                    Assert.That(lawn.Grid.IsCut(x, z), Is.False, $"Cell ({x}, {z}) remained cut after reset.");
                }
            }
        }

        private static void AssertBoundaryCutting(PrototypeContext context)
        {
            MowerCutDetector detector = Object.FindFirstObjectByType<MowerCutDetector>();
            Assert.That(detector, Is.Not.Null);

            Vector3[] corners =
            {
                context.Lawn.GetCellWorldCenter(0, 0),
                context.Lawn.GetCellWorldCenter(context.Lawn.Grid.WidthCells - 1, 0),
                context.Lawn.GetCellWorldCenter(0, context.Lawn.Grid.LengthCells - 1),
                context.Lawn.GetCellWorldCenter(context.Lawn.Grid.WidthCells - 1, context.Lawn.Grid.LengthCells - 1)
            };

            foreach (Vector3 corner in corners)
            {
                context.Flow.RestartPrototype();
                Assert.That(detector.CutAt(corner), Is.GreaterThan(0));
            }

            context.Flow.RestartPrototype();
            Vector3 partiallyOutside = context.Lawn.transform.TransformPoint(new Vector3(-context.Lawn.Config.Width * 0.5f - 0.15f, 0f, 0f));
            Assert.That(detector.CutAt(partiallyOutside), Is.GreaterThan(0));
            Assert.That(detector.CutAt(partiallyOutside), Is.Zero);

            Vector3 fullyOutside = context.Lawn.transform.TransformPoint(new Vector3(-context.Lawn.Config.Width, 0f, 0f));
            Assert.That(detector.CutAt(fullyOutside), Is.Zero);
        }

        private static void AssertRectIsInside(RectTransform parent, RectTransform child)
        {
            Vector3[] corners = new Vector3[4];
            child.GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Vector3 local = parent.InverseTransformPoint(corner);
                Assert.That(local.x, Is.InRange(parent.rect.xMin - 0.01f, parent.rect.xMax + 0.01f));
                Assert.That(local.y, Is.InRange(parent.rect.yMin - 0.01f, parent.rect.yMax + 0.01f));
            }
        }

        private sealed class PrototypeContext
        {
            public PrototypeGameFlow Flow;
            public LawnGridController Lawn;
            public MowerMovementController Mower;
            public VirtualJoystickInputSource Joystick;
            public PrototypeUIController Ui;
        }

        private sealed class RunObservation
        {
            public RunObservation(PrototypeState state, float progress)
            {
                LastState = state;
                LastProgress = progress;
            }

            public PrototypeState LastState;
            public float LastProgress;
            public int CompletionTransitions;
            public float MaximumSpeed;
        }

        private sealed class AutomationJoystickDriver
        {
            private readonly VirtualJoystickInputSource _joystick;
            private readonly RectTransform _background;
            private readonly PointerEventData _pointerEvent;

            public AutomationJoystickDriver(VirtualJoystickInputSource joystick, EventSystem eventSystem)
            {
                _joystick = joystick;
                _background = joystick.GetComponent<RectTransform>();
                _pointerEvent = new PointerEventData(eventSystem);
            }

            public void SetDirection(Vector2 direction)
            {
                Vector2 clamped = Vector2.ClampMagnitude(direction, 1f);
                float radius = Mathf.Min(_background.rect.width, _background.rect.height) * 0.45f;
                Vector3 worldPoint = _background.TransformPoint(clamped * radius);
                _pointerEvent.position = RectTransformUtility.WorldToScreenPoint(null, worldPoint);
                _joystick.OnDrag(_pointerEvent);
            }

            public void Stop()
            {
                _joystick.OnPointerUp(_pointerEvent);
            }
        }
    }
}
