using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor
{
    public static class StringTrimmerAssetBuilder
    {
        public const string OutputFolder = "Assets/_Game/Art/Equipment/StringTrimmer";
        public const string PrefabPath = OutputFolder + "/StringTrimmer.prefab";
        public const string MetadataPath = OutputFolder + "/StringTrimmerMetadata.json";
        public const string ReviewScenePath = "Assets/_Game/Temp/StringTrimmerReview.unity";

        private const string MaterialsFolder = OutputFolder + "/Materials";
        private const string MeshesFolder = OutputFolder + "/Meshes";
        private static readonly Vector3 SourceCenter = new Vector3(0f, 0.55f, -0.65f);

        [MenuItem("Tools/Lawn Empire/Assets/Build String Trimmer")]
        public static void BuildFromMenu()
        {
            BuildFromCommandLine();
        }

        [MenuItem("Tools/Lawn Empire/Assets/Build String Trimmer Review Scene")]
        public static void BuildReviewSceneFromMenu()
        {
            BuildReviewSceneFromCommandLine();
        }

        public static void BuildFromCommandLine()
        {
            EnsureFolder(OutputFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(MeshesFolder);

            Dictionary<string, Material> materials = BuildMaterials();
            Dictionary<string, Mesh> meshes = BuildMeshes();
            BuildPrefab(materials, meshes, out int[] triangleCounts);
            WriteMetadata(triangleCounts);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"Built native String Trimmer prefab. Triangles: " +
                $"LOD0 {triangleCounts[0]}, LOD1 {triangleCounts[1]}, LOD2 {triangleCounts[2]}.");
        }

        public static void BuildReviewSceneFromCommandLine()
        {
            BuildFromCommandLine();
            EnsureFolder("Assets/_Game/Temp");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject prefab = RequireAsset<GameObject>(PrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "StringTrimmerRoot";

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "StudioGround";
            ground.transform.position = new Vector3(0f, -0.012f, -0.65f);
            ground.transform.localScale = new Vector3(0.45f, 1f, 0.45f);
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/_Game/Art/Prototype/EnvironmentCream.mat");

            GameObject cameraObject = new GameObject("ReviewCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.82f, 0.84f, 0.84f);
            camera.transform.position = new Vector3(2.35f, 1.72f, 2.2f);
            camera.transform.rotation =
                Quaternion.LookRotation(SourceCenter - camera.transform.position, Vector3.up);

            CreateLight("KeyLight", new Vector3(42f, -38f, 0f), 1.15f, new Color(1f, 0.93f, 0.84f));
            CreateLight("FillLight", new Vector3(58f, 132f, 0f), 0.58f, new Color(0.76f, 0.86f, 1f));
            CreateLight("RimLight", new Vector3(24f, 205f, 0f), 0.8f, new Color(1f, 0.75f, 0.54f));

            EditorSceneManager.SaveScene(scene, ReviewScenePath);
            Selection.activeGameObject = instance;
            Debug.Log($"Built ignored String Trimmer review scene at {ReviewScenePath}.");
        }

        public static int[] GetTriangleCounts(GameObject prefab)
        {
            LODGroup group = prefab.GetComponent<LODGroup>();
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
                        counts[lodIndex] += filter.sharedMesh.triangles.Length / 3;
                    }
                }
            }

            return counts;
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader is required for String Trimmer materials.");
            }

            return new Dictionary<string, Material>
            {
                ["OrangePaintedPolymer"] = EnsureMaterial(
                    "OrangePaintedPolymer", shader, new Color32(0xEF, 0x6A, 0x24, 0xFF), 0.02f, 0.62f),
                ["GraphitePolymer"] = EnsureMaterial(
                    "GraphitePolymer", shader, new Color32(0x30, 0x35, 0x3A, 0xFF), 0.05f, 0.42f),
                ["MatteBlackRubber"] = EnsureMaterial(
                    "MatteBlackRubber", shader, new Color32(0x15, 0x17, 0x19, 0xFF), 0f, 0.14f),
                ["BrushedMetal"] = EnsureMaterial(
                    "BrushedMetal", shader, new Color32(0xA9, 0xB0, 0xB4, 0xFF), 0.72f, 0.68f),
                ["DarkMechanicalMetal"] = EnsureMaterial(
                    "DarkMechanicalMetal", shader, new Color32(0x24, 0x28, 0x2B, 0xFF), 0.66f, 0.66f),
                ["CuttingLine"] = EnsureMaterial(
                    "CuttingLine", shader, new Color32(0xD8, 0xED, 0x69, 0xD1), 0f, 0.35f, true)
            };
        }

        private static Dictionary<string, Mesh> BuildMeshes()
        {
            Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>
            {
                ["Box"] = EnsureMesh("Box", CreateBoxMesh()),
                ["Cylinder0"] = EnsureMesh("Cylinder_LOD0", CreateCylinderMesh(48)),
                ["Cylinder1"] = EnsureMesh("Cylinder_LOD1", CreateCylinderMesh(28)),
                ["Cylinder2"] = EnsureMesh("Cylinder_LOD2", CreateCylinderMesh(12)),
                ["Capsule0"] = EnsureMesh("Capsule_LOD0", CreateCapsuleMesh(48, 16)),
                ["Capsule1"] = EnsureMesh("Capsule_LOD1", CreateCapsuleMesh(28, 10)),
                ["Capsule2"] = EnsureMesh("Capsule_LOD2", CreateCapsuleMesh(12, 4)),
                ["Guard0"] = EnsureMesh("ProtectiveGuard_LOD0", CreateGuardMesh(40)),
                ["Guard1"] = EnsureMesh("ProtectiveGuard_LOD1", CreateGuardMesh(28)),
                ["Guard2"] = EnsureMesh("ProtectiveGuard_LOD2", CreateGuardMesh(12)),
                ["GuardRail0"] = EnsureMesh("ProtectiveGuardRail_LOD0", CreateGuardRailMesh(40, 12)),
                ["GuardRail1"] = EnsureMesh("ProtectiveGuardRail_LOD1", CreateGuardRailMesh(24, 8)),
                ["GuardRail2"] = EnsureMesh("ProtectiveGuardRail_LOD2", CreateGuardRailMesh(12, 4)),
                ["Handle0"] = EnsureMesh("FrontAssistHandle_LOD0", CreateHandleMesh(32, 16)),
                ["Handle1"] = EnsureMesh("FrontAssistHandle_LOD1", CreateHandleMesh(24, 12)),
                ["Handle2"] = EnsureMesh("FrontAssistHandle_LOD2", CreateHandleMesh(12, 6))
            };
            return meshes;
        }

        private static void BuildPrefab(
            Dictionary<string, Material> materials,
            Dictionary<string, Mesh> meshes,
            out int[] triangleCounts)
        {
            GameObject root = new GameObject("StringTrimmerRoot");
            List<Renderer>[] lodRenderers =
            {
                new List<Renderer>(),
                new List<Renderer>(),
                new List<Renderer>()
            };

            try
            {
                Transform presentation = Child(
                    root.transform,
                    "PresentationRoot",
                    Vector3.zero,
                    new Vector3(-2f, 0f, 0f));
                Transform rear = Child(presentation, "RearAssembly");
                Transform battery = Child(rear, "BatteryPack", new Vector3(0f, 0.89f, -1.39f), new Vector3(-8f, 0f, 0f));
                AddGeometry(battery, "Core", meshes, "Box", materials["GraphitePolymer"], new Vector3(0.18f, 0.13f, 0.10f), lodRenderers);
                AddGeometry(battery, "LowerRail", meshes, "Box", materials["GraphitePolymer"], new Vector3(0.14f, 0.026f, 0.112f), lodRenderers, new Vector3(0f, -0.07f, 0f));
                AddGeometry(battery, "RearBumper", meshes, "Cylinder", materials["MatteBlackRubber"], new Vector3(0.12f, 0.025f, 0.12f), lodRenderers, new Vector3(0f, 0f, -0.052f), new Vector3(90f, 0f, 0f));
                AddGeometry(battery, "LeftAccent", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.024f, 0.095f, 0.09f), lodRenderers, new Vector3(-0.096f, 0f, 0f));
                AddGeometry(battery, "RightAccent", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.024f, 0.095f, 0.09f), lodRenderers, new Vector3(0.096f, 0f, 0f));

                Transform batterySocket = Child(rear, "BatterySocket", new Vector3(0f, 0.94f, -1.32f), new Vector3(-8f, 0f, 0f));
                AddGeometry(batterySocket, "Socket", meshes, "Box", materials["DarkMechanicalMetal"], new Vector3(0.15f, 0.07f, 0.13f), lodRenderers);
                AddGeometry(batterySocket, "Latch", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.08f, 0.025f, 0.045f), lodRenderers, new Vector3(0f, 0.038f, -0.02f), maxLod: 1);

                Transform motor = Child(rear, "MotorHousing", new Vector3(0f, 0.96f, -1.2f), new Vector3(90f, 0f, 0f));
                AddGeometry(motor, "Body", meshes, "Capsule", materials["GraphitePolymer"], new Vector3(0.21f, 0.195f, 0.21f), lodRenderers);
                AddGeometry(motor, "FrontEndCap", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.19f, 0.026f, 0.19f), lodRenderers, new Vector3(0f, 0.196f, 0f));
                AddGeometry(motor, "RearEndCap", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.19f, 0.026f, 0.19f), lodRenderers, new Vector3(0f, -0.196f, 0f));
                AddGeometry(motor, "LeftAccent", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.028f, 0.20f, 0.12f), lodRenderers, new Vector3(-0.112f, 0f, 0f));
                AddGeometry(motor, "RightAccent", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.028f, 0.20f, 0.12f), lodRenderers, new Vector3(0.112f, 0f, 0f));

                Transform grip = Child(rear, "RearGrip", new Vector3(0f, 0.9f, -1.02f), new Vector3(68f, 0f, 0f));
                AddGeometry(grip, "Grip", meshes, "Capsule", materials["MatteBlackRubber"], new Vector3(0.075f, 0.125f, 0.07f), lodRenderers);
                AddGeometry(grip, "GripCollar", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.09f, 0.026f, 0.09f), lodRenderers, new Vector3(0f, 0.115f, 0f));

                Transform trigger = Child(rear, "Trigger", new Vector3(0f, 0.846f, -0.98f), new Vector3(-18f, 0f, 0f));
                AddGeometry(trigger, "TriggerPad", meshes, "Box", materials["OrangePaintedPolymer"], new Vector3(0.042f, 0.068f, 0.026f), lodRenderers, maxLod: 1);

                Transform shaftAssembly = Child(presentation, "ShaftAssembly");
                Transform upperShaft = Child(shaftAssembly, "UpperShaft", new Vector3(0f, 0.735f, -0.79f), new Vector3(134.2f, 0f, 0f));
                AddGeometry(upperShaft, "Tube", meshes, "Cylinder", materials["BrushedMetal"], new Vector3(0.042f, 0.474f, 0.042f), lodRenderers);
                Transform coupling = Child(shaftAssembly, "ShaftCoupling", new Vector3(0f, 0.5705f, -0.6195f), new Vector3(126.4f, 0f, 0f));
                AddGeometry(coupling, "Sleeve", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.075f, 0.16f, 0.075f), lodRenderers);
                AddGeometry(coupling, "OrangeBand", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.082f, 0.038f, 0.082f), lodRenderers);
                Transform lowerShaft = Child(shaftAssembly, "LowerShaft", new Vector3(0f, 0.365f, -0.2975f), new Vector3(122.5f, 0f, 0f));
                AddGeometry(lowerShaft, "Tube", meshes, "Cylinder", materials["BrushedMetal"], new Vector3(0.04f, 0.764f, 0.04f), lodRenderers);

                Transform assistHandle = Child(shaftAssembly, "FrontAssistHandle", new Vector3(0f, 0.65f, -0.61f), new Vector3(-48f, 0f, 0f));
                AddGeometry(assistHandle, "Loop", meshes, "Handle", materials["MatteBlackRubber"], Vector3.one, lodRenderers);
                AddGeometry(assistHandle, "Mount", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.084f, 0.07f, 0.084f), lodRenderers, new Vector3(0f, -0.075f, 0f), new Vector3(90f, 0f, 0f));

                Transform cuttingAssembly = Child(presentation, "CuttingAssembly");
                Transform headPivot = Child(cuttingAssembly, "CuttingHeadPivot", new Vector3(0f, 0.075f, 0.11f));
                Transform head = Child(headPivot, "CuttingHead", new Vector3(0f, 0.052f, 0f));
                AddGeometry(head, "Body", meshes, "Capsule", materials["GraphitePolymer"], new Vector3(0.196f, 0.0715f, 0.196f), lodRenderers);
                AddGeometry(head, "LowerCap", meshes, "Cylinder", materials["DarkMechanicalMetal"], new Vector3(0.17f, 0.024f, 0.17f), lodRenderers, new Vector3(0f, -0.068f, 0f));
                AddGeometry(head, "OrangeBand", meshes, "Cylinder", materials["OrangePaintedPolymer"], new Vector3(0.202f, 0.026f, 0.202f), lodRenderers, new Vector3(0f, 0.052f, 0f));

                Transform cuttingLine = Child(headPivot, "CuttingLineDisc", new Vector3(0f, 0.012f, 0f));
                AddGeometry(cuttingLine, "LineX", meshes, "Box", materials["CuttingLine"], new Vector3(0.38f, 0.006f, 0.012f), lodRenderers, castShadows: false);
                AddGeometry(cuttingLine, "LineZ", meshes, "Box", materials["CuttingLine"], new Vector3(0.012f, 0.006f, 0.38f), lodRenderers, castShadows: false);

                Transform guard = Child(headPivot, "ProtectiveGuard", new Vector3(0f, 0.095f, -0.015f), new Vector3(0f, 4f, 0f));
                AddGeometry(guard, "Shell", meshes, "Guard", materials["OrangePaintedPolymer"], Vector3.one, lodRenderers);
                AddGeometry(guard, "OuterRail", meshes, "GuardRail", materials["MatteBlackRubber"], Vector3.one, lodRenderers);
                Child(headPivot, "DebrisSocket", new Vector3(-0.135f, 0.08f, -0.075f));

                Child(root.transform, "GroundContactReference");
                Transform collisionProxy = Child(root.transform, "CollisionProxy", new Vector3(0f, 0.52f, -0.65f), new Vector3(51f, 0f, 0f));
                CapsuleCollider proxy = collisionProxy.gameObject.AddComponent<CapsuleCollider>();
                proxy.radius = 0.11f;
                proxy.height = 1.62f;
                proxy.direction = 1;
                proxy.isTrigger = true;
                proxy.enabled = false;

                LODGroup group = root.AddComponent<LODGroup>();
                LOD[] lods =
                {
                    new LOD(0.22f, lodRenderers[0].ToArray()) { fadeTransitionWidth = 0.05f },
                    new LOD(0.08f, lodRenderers[1].ToArray()) { fadeTransitionWidth = 0.05f },
                    new LOD(0.01f, lodRenderers[2].ToArray()) { fadeTransitionWidth = 0.05f }
                };
                group.fadeMode = LODFadeMode.CrossFade;
                group.animateCrossFading = false;
                group.localReferencePoint = SourceCenter;
                group.size = 1.8f;
                group.SetLODs(lods);
                group.RecalculateBounds();

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success || savedPrefab == null)
                {
                    throw new InvalidOperationException($"Failed to save String Trimmer prefab at {PrefabPath}.");
                }

                savedPrefab.name = "StringTrimmerRoot";
                EditorUtility.SetDirty(savedPrefab);
                triangleCounts = GetTriangleCounts(savedPrefab);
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
            float smoothness,
            bool transparent = false)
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
            material.enableInstancing = true;
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material.SetFloat("_Surface", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.One);
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                material.SetFloat("_ZWrite", 1f);
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Opaque");
                material.renderQueue = -1;
            }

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
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex + 3);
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
                if (top)
                {
                    triangles.Add(center);
                    triangles.Add(center + index + 1);
                    triangles.Add(center + index + 2);
                }
                else
                {
                    triangles.Add(center);
                    triangles.Add(center + index + 2);
                    triangles.Add(center + index + 1);
                }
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
                float centerY = point.y > 0.5f ? 0.5f : point.y < -0.5f ? -0.5f : point.y;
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

        private static Mesh CreateGuardMesh(int segments)
        {
            const float innerRadius = 0.065f;
            const float outerRadius = 0.222f;
            const float halfHeight = 0.015f;
            const float startDegrees = -40f;
            const float sweepDegrees = 260f;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int index = 0; index <= segments; index++)
            {
                float ratio = index / (float)segments;
                float angle = (startDegrees + sweepDegrees * ratio) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices.Add(new Vector3(cos * innerRadius, halfHeight, sin * innerRadius));
                vertices.Add(new Vector3(cos * outerRadius, halfHeight, sin * outerRadius));
                vertices.Add(new Vector3(cos * innerRadius, -halfHeight, sin * innerRadius));
                vertices.Add(new Vector3(cos * outerRadius, -halfHeight, sin * outerRadius));
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);
                normals.Add(Vector3.down);
                normals.Add(Vector3.down);
                uvs.Add(new Vector2(ratio, 0f));
                uvs.Add(new Vector2(ratio, 1f));
                uvs.Add(new Vector2(ratio, 0f));
                uvs.Add(new Vector2(ratio, 1f));
            }

            for (int index = 0; index < segments; index++)
            {
                int current = index * 4;
                int next = current + 4;
                AddQuad(triangles, current, next, current + 1, next + 1);
                AddQuad(triangles, current + 2, current + 3, next + 2, next + 3);
                AddQuad(triangles, current, current + 2, next, next + 2);
                AddQuad(triangles, current + 1, next + 1, current + 3, next + 3);
            }

            AddQuad(triangles, 0, 1, 2, 3);
            int end = segments * 4;
            AddQuad(triangles, end, end + 2, end + 1, end + 3);
            Mesh mesh = CreateMesh(vertices, normals, uvs, triangles);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh CreateGuardRailMesh(int pathSegments, int radialSegments)
        {
            const float radius = 0.232f;
            const float tubeRadius = 0.012f;
            const float startDegrees = -40f;
            const float sweepDegrees = 260f;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int pathIndex = 0; pathIndex <= pathSegments; pathIndex++)
            {
                float pathRatio = pathIndex / (float)pathSegments;
                float pathAngle = (startDegrees + sweepDegrees * pathRatio) * Mathf.Deg2Rad;
                Vector3 center = new Vector3(
                    Mathf.Cos(pathAngle) * radius,
                    -0.003f,
                    Mathf.Sin(pathAngle) * radius);
                Vector3 radialNormal = new Vector3(Mathf.Cos(pathAngle), 0f, Mathf.Sin(pathAngle));
                for (int radial = 0; radial <= radialSegments; radial++)
                {
                    float radialRatio = radial / (float)radialSegments;
                    float angle = radialRatio * Mathf.PI * 2f;
                    Vector3 normal =
                        radialNormal * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                    vertices.Add(center + normal * tubeRadius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(radialRatio, pathRatio));
                }
            }

            int stride = radialSegments + 1;
            for (int pathIndex = 0; pathIndex < pathSegments; pathIndex++)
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

        private static Mesh CreateHandleMesh(int pathSegments, int radialSegments)
        {
            List<Vector3> path = new List<Vector3>();
            path.Add(new Vector3(-0.12f, -0.075f, 0f));
            path.Add(new Vector3(-0.12f, 0f, 0f));
            for (int index = 0; index <= pathSegments; index++)
            {
                float angle = Mathf.PI - index / (float)pathSegments * Mathf.PI;
                path.Add(new Vector3(Mathf.Cos(angle) * 0.12f, Mathf.Sin(angle) * 0.15f, 0f));
            }

            path.Add(new Vector3(0.12f, -0.075f, 0f));
            const float tubeRadius = 0.019f;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int pathIndex = 0; pathIndex < path.Count; pathIndex++)
            {
                Vector3 before = path[Mathf.Max(0, pathIndex - 1)];
                Vector3 after = path[Mathf.Min(path.Count - 1, pathIndex + 1)];
                Vector3 tangent = (after - before).normalized;
                Vector3 planarNormal = new Vector3(-tangent.y, tangent.x, 0f).normalized;
                for (int radial = 0; radial <= radialSegments; radial++)
                {
                    float ratio = radial / (float)radialSegments;
                    float angle = ratio * Mathf.PI * 2f;
                    Vector3 normal =
                        planarNormal * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle);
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

        private static void WriteMetadata(int[] triangleCounts)
        {
            string json =
                "{\n" +
                "  \"source\": \"AssetSource/ThreeJS/StringTrimmer\",\n" +
                "  \"sourceQuality\": \"FINAL APPROVED\",\n" +
                "  \"unityUnitsPerMetre\": 1.0,\n" +
                "  \"upAxis\": \"+Y\",\n" +
                "  \"forwardAxis\": \"+Z\",\n" +
                "  \"origin\": \"GroundContactReference\",\n" +
                $"  \"prefab\": \"{PrefabPath}\",\n" +
                $"  \"lodTriangles\": [{triangleCounts[0]}, {triangleCounts[1]}, {triangleCounts[2]}],\n" +
                "  \"gameplayOwnership\": \"None; visual prefab only\",\n" +
                "  \"collisionProxy\": \"Disabled authoring proxy; gameplay collider remains authoritative\"\n" +
                "}\n";
            File.WriteAllText(MetadataPath, json);
            AssetDatabase.ImportAsset(MetadataPath, ImportAssetOptions.ForceUpdate);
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
                throw new InvalidOperationException($"Required asset missing: {path}");
            }

            return asset;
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
