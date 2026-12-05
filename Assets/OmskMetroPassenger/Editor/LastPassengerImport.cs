using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmskMetroPassenger.Editor
{
    internal sealed class PassengerImportSettings : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.EndsWith("/OmskMetroPassenger/LastPassenger.fbx", StringComparison.Ordinal))
                return;
            Configure((ModelImporter)assetImporter);
        }

        internal static void Configure(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.optimizeGameObjects = false;
            importer.preserveHierarchy = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.globalScale = 1f;
            importer.useFileScale = true;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/OmskMetroPassenger/Textures/"))
                return;
            var settings = (TextureImporter)assetImporter;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.mipmapEnabled = true;
            settings.maxTextureSize = 1024;
            if (assetPath.EndsWith("_Mask.png", StringComparison.Ordinal))
            {
                settings.sRGBTexture = false;
                settings.alphaSource = TextureImporterAlphaSource.FromInput;
                settings.alphaIsTransparency = false;
            }
            if (assetPath.EndsWith("_R.png", StringComparison.Ordinal))
                settings.sRGBTexture = false;
        }
    }

    internal static class LastPassengerImport
    {
        private const string AssetFolder = "Assets/OmskMetroPassenger";
        private const string ModelPath = AssetFolder + "/LastPassenger.fbx";
        private const string PrefabPath = AssetFolder + "/LastPassenger.prefab";
        private const string ControllerPath = AssetFolder + "/LastPassenger.controller";
        private const string MaterialFolder = AssetFolder + "/Materials";

        [Serializable]
        private sealed class Surface
        {
            public string key;
            public string label;
            public string baseTexture;
            public string maskTexture;
            public float[] rgb;
            public float metallic;
            public float roughness;
        }

        [Serializable]
        private sealed class Surfaces
        {
            public Surface[] materials;
        }

        [InitializeOnLoadMethod]
        private static void BuildOnFirstImport()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                    return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null &&
                    AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) != null)
                    BuildPrefab();
            };
        }

        [MenuItem("Tools/Omsk Metro Route/Build Last Passenger")]
        private static void BuildPrefab()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetFolder + "/PassengerMaterials.json");
            if (importer == null || manifest == null)
            {
                Debug.LogError("Last Passenger: copy Assets/OmskMetroPassenger into the project.");
                return;
            }

            if (importer.animationType != ModelImporterAnimationType.Generic || !importer.importAnimation ||
                importer.optimizeGameObjects || !importer.preserveHierarchy)
            {
                PassengerImportSettings.Configure(importer);
                importer.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var clip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(a => !a.name.StartsWith("__preview__", StringComparison.Ordinal))
                .OrderByDescending(a => a.name.Contains("Passenger_HeadTurn"))
                .ThenByDescending(a => a.length)
                .FirstOrDefault();

            if (model == null || clip == null)
            {
                Debug.LogError("Last Passenger: model or head-turn clip is missing.");
                return;
            }

            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool urp = pipeline != null && pipeline.GetType().Name.Contains("UniversalRenderPipelineAsset");
            if (pipeline != null && !urp)
            {
                Debug.LogError("Last Passenger: automatic materials are available for Built-in and URP.");
                return;
            }
            var shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null)
            {
                Debug.LogError("Last Passenger: the project's Lit shader is missing.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder(AssetFolder, "Materials");
            var definitions = JsonUtility.FromJson<Surfaces>(manifest.text).materials;
            var materials = definitions.ToDictionary(d => d.key, d => BuildMaterial(d, shader, urp));

            var root = new GameObject("LastPassenger");
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
                body.transform.SetParent(root.transform, false);
                body.name = "Model";
                Transform[] all = body.GetComponentsInChildren<Transform>(true);
                Transform neck = all.FirstOrDefault(b => b.name == "neck");
                Transform head = all.FirstOrDefault(b => b.name == "head");
                Transform guide = all.FirstOrDefault(b => b.name == "Passenger_Forward");
                if (neck == null || head == null || guide == null)
                {
                    Debug.LogError("Last Passenger: a head bone or direction marker is missing.");
                    return;
                }

                foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] slots = renderer.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        if (slots[i] != null && materials.TryGetValue(slots[i].name, out Material replacement))
                            slots[i] = replacement;
                    }
                    renderer.sharedMaterials = slots;
                }

                var animator = body.GetComponent<Animator>();
                if (animator == null)
                    animator = body.AddComponent<Animator>();
                animator.runtimeAnimatorController = BuildController(clip);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                root.AddComponent<PassengerHeadMotion>().Bind(animator, neck, head, guide);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Last Passenger: prefab built at " + PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AnimatorController BuildController(AnimationClip clip)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            var machine = controller.layers[0].stateMachine;
            var waiting = AddOrFindState(machine, "Waiting");
            waiting.motion = clip;
            waiting.speed = 0f;
            var turning = AddOrFindState(machine, "HeadTurn");
            turning.motion = clip;
            turning.speed = 1f;
            machine.defaultState = waiting;
            EditorUtility.SetDirty(waiting);
            EditorUtility.SetDirty(turning);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState AddOrFindState(AnimatorStateMachine machine, string name)
        {
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            return state != null ? state : machine.AddState(name);
        }

        private static Material BuildMaterial(Surface surface, Shader shader, bool urp)
        {
            string path = MaterialFolder + "/" + surface.key + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = surface.key };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor(urp ? "_BaseColor" : "_Color",
                new Color(surface.rgb[0], surface.rgb[1], surface.rgb[2], 1f));
            material.SetTexture(urp ? "_BaseMap" : "_MainTex", Texture(surface.baseTexture));
            var mask = Texture(surface.maskTexture);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetFloat("_Metallic", surface.metallic);
            material.SetFloat(urp ? "_Smoothness" : "_Glossiness", mask == null ? 1f - surface.roughness : 1f);
            if (!urp)
                material.SetFloat("_GlossMapScale", 1f);
            string keyword = urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP";
            if (mask == null)
                material.DisableKeyword(keyword);
            else
                material.EnableKeyword(keyword);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Texture(string name)
        {
            return string.IsNullOrEmpty(name) ? null :
                AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder + "/Textures/" + name);
        }
    }
}
