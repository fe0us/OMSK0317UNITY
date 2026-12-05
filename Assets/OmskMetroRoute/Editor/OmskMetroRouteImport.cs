using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmskMetroRoute.Editor
{
    internal sealed class OmskMetroRouteAssetSettings : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.EndsWith("/OmskMetroRoute/OmskMetroRoute.fbx", StringComparison.Ordinal))
                return;

            var settings = (ModelImporter)assetImporter;
            settings.globalScale = 1f;
            settings.useFileScale = true;
            settings.importAnimation = false;
            settings.importCameras = false;
            settings.importLights = false;
            settings.importNormals = ModelImporterNormals.Import;
            settings.importTangents = ModelImporterTangents.CalculateMikk;
            settings.generateSecondaryUV = true;
            settings.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            settings.materialLocation = ModelImporterMaterialLocation.InPrefab;
            settings.addCollider = false;
            settings.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/OmskMetroRoute/Textures/"))
                return;

            var settings = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            settings.wrapMode = name.Contains("_Clamp_") || name.StartsWith("AnomBoard_", StringComparison.Ordinal) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            settings.maxTextureSize = 4096;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.mipmapEnabled = true;
            if (name.EndsWith("_N", StringComparison.Ordinal))
            {
                settings.textureType = TextureImporterType.NormalMap;
                settings.convertToNormalmap = false;
            }
            if (name.EndsWith("_M", StringComparison.Ordinal))
                settings.sRGBTexture = false;
            if (name.Contains("Footprint") || name.IndexOf("foot", StringComparison.OrdinalIgnoreCase) >= 0)
                settings.alphaIsTransparency = true;
            if (name.Contains("Signage_Atlas") || name.Contains("Print_Atlas") || name.Contains("Wall_Posters"))
                settings.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }

    internal static class OmskMetroRoutePrefab
    {
        private const string ModelFile = "OmskMetroRoute.fbx";
        private const string PrefabFile = "OmskMetroRoute.prefab";

        [Serializable]
        private sealed class Surface
        {
            public string key;
            public string label;
            public string diffuse;
            public string normal;
            public string mask;
            public string emissionTexture;
            public float[] rgb;
            public float alpha;
            public float roughness;
            public float normalStrength;
            public float metallic;
            public float[] emission;
            public bool transparent;
            public bool doubleSided;
        }

        [Serializable]
        private sealed class MaterialManifest
        {
            public Surface[] materials;
        }

        [InitializeOnLoadMethod]
        private static void ScheduleFirstInstall()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                    return;
                string folder = FindFolder();
                if (folder != null && AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + PrefabFile) == null)
                    Build(folder);
            };
        }

        [MenuItem("Tools/Omsk Metro Route/Build Prefab")]
        private static void BuildFromMenu()
        {
            string folder = FindFolder();
            if (folder == null)
            {
                Debug.LogError("Omsk Metro Route: OmskMetroRoute.fbx was not found in Assets/OmskMetroRoute.");
                return;
            }

            Build(folder);
        }

        [MenuItem("Tools/Omsk Metro Route/Set Selected Lights To Baked")]
        private static void SetSelectedLightsToBaked()
        {
            var lights = Selection.gameObjects.SelectMany(o => o.GetComponentsInChildren<Light>(true)).Distinct().ToArray();
            Undo.RecordObjects(lights, "Set Omsk Metro Lights To Baked");
            foreach (Light light in lights)
            {
                light.lightmapBakeType = LightmapBakeType.Baked;
                light.shadows = LightShadows.Soft;
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
                EditorUtility.SetDirty(light);
            }
        }

        private static string FindFolder()
        {
            const string standard = "Assets/OmskMetroRoute";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(standard + "/" + ModelFile) != null)
                return standard;

            string path = AssetDatabase.FindAssets("OmskMetroRoute t:Model")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/OmskMetroRoute/" + ModelFile, StringComparison.Ordinal));
            return path == null ? null : path.Substring(0, path.Length - ModelFile.Length - 1);
        }

        private static void Build(string folder)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool urp = pipeline != null && pipeline.GetType().Name.Contains("UniversalRenderPipelineAsset");
            if (pipeline != null && !urp)
            {
                Debug.LogWarning("Omsk Metro Route: prefab setup supports Built-in and URP. Import the FBX and assign the supplied textures for other pipelines.");
                return;
            }

            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null)
            {
                Debug.LogError("Omsk Metro Route: the Lit shader for the current render pipeline was not found.");
                return;
            }

            string materialsFolder = folder + "/Materials";
            if (!AssetDatabase.IsValidFolder(materialsFolder))
                AssetDatabase.CreateFolder(folder, "Materials");

            var manifestFile = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/MaterialsManifest.json");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + ModelFile);
            if (model == null || manifestFile == null)
            {
                Debug.LogError("Omsk Metro Route: FBX model or the material manifest is missing.");
                return;
            }

            var manifest = JsonUtility.FromJson<MaterialManifest>(manifestFile.text);
            Dictionary<string, Surface> surfaces = manifest.materials.ToDictionary(item => item.key);

            foreach (var item in manifest.materials)
                if (!string.IsNullOrEmpty(item.label))
                {
                    surfaces[item.label] = item;
                    surfaces[item.label.TrimEnd()] = item;
                }

            var prefabRoot = new GameObject("OmskMetroRoute");
            try
            {
                GameObject geometry = Object.Instantiate(model);
                if (PrefabUtility.IsPartOfPrefabInstance(geometry))
                    PrefabUtility.UnpackPrefabInstance(geometry, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                geometry.name = "Geometry";
                geometry.transform.SetParent(prefabRoot.transform, false);
                var materialCache = new Dictionary<string, Material>();
                foreach (MeshFilter filter in prefabRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (renderer == null)
                        continue;
                    if (filter.name.StartsWith("COL_", StringComparison.Ordinal))
                    {
                        if (filter.name == "COL_ServiceDoorLeaf")
                        {
                            Bounds bounds = filter.sharedMesh.bounds;
                            var leaf = filter.gameObject.AddComponent<BoxCollider>();
                            leaf.center = bounds.center;
                            leaf.size = bounds.size;
                        }
                        else
                        {
                            var collider = filter.gameObject.AddComponent<MeshCollider>();
                            collider.sharedMesh = filter.sharedMesh;
                        }
                        GameObjectUtility.SetStaticEditorFlags(filter.gameObject, (StaticEditorFlags)0);
                        Object.DestroyImmediate(renderer);
                        Object.DestroyImmediate(filter);
                        continue;
                    }

                    Material[] slots = renderer.sharedMaterials;
                    bool castsShadow = true;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        string key = slots[i] != null ? slots[i].name : "";
                        if (key == "Default-Material") continue;
                        if (!surfaces.ContainsKey(key))
                            key = System.Text.RegularExpressions.Regex.Replace(key, @"\.\d{3}$", "").TrimEnd('_', ' ');
                        if (!surfaces.TryGetValue(key, out Surface surface))
                        {
                            Debug.LogWarning("Omsk Metro Route: missing material mapping for " + key, filter);
                            continue;
                        }
                        key = surface.key;
                        if (surface.transparent)
                            castsShadow = false;
                        if (!materialCache.TryGetValue(key, out Material material))
                        {
                            material = SetupMaterial(folder, materialsFolder, surface, shader, urp);
                            materialCache.Add(key, material);
                        }
                        slots[i] = material;
                    }
                    renderer.sharedMaterials = slots;
                    if (!castsShadow)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (!IsMoving(filter.transform))
                    {
                        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                        if (castsShadow)
                            flags |= StaticEditorFlags.ContributeGI;
                        GameObjectUtility.SetStaticEditorFlags(filter.gameObject, flags);
                    }
                }

                Transform[] markers = prefabRoot.GetComponentsInChildren<Transform>(true);
                Transform spawn = markers.FirstOrDefault(t => t.name == "Spawn_Player");
                Transform look = markers.FirstOrDefault(t => t.name == "LOOK_Spawn");
                if (spawn != null && look != null)
                    spawn.rotation = Quaternion.LookRotation(look.position - spawn.position, Vector3.up);

                BuildFinish(prefabRoot.transform, markers);
                AddEyeTracking(markers);
                AddServiceDoor(markers);

                Transform shutter = markers.FirstOrDefault(t => t.name == "Interactive_Shutter");
                if (shutter != null)
                {
                    var pivot = new GameObject("Interactive_Shutter");
                    pivot.transform.SetParent(prefabRoot.transform, false);
                    pivot.transform.position = shutter.position;
                    shutter.name = "Shutter_Panel";
                    shutter.SetParent(pivot.transform, true);
                }
                foreach (Transform marker in markers)
                {
                    if (!marker.name.StartsWith("LightMarker_", StringComparison.Ordinal))
                        continue;
                    bool outside = marker.name.Contains("Outside");
                    bool serviceRoom = marker.name.StartsWith("LightMarker_ServiceRoom", StringComparison.Ordinal);
                    bool warm = marker.name.Contains("Warm") || outside;
                    var light = marker.gameObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = warm || serviceRoom ? new Color(1f, .87f, .68f) : new Color(.83f, .91f, 1f);
                    light.intensity = outside ? 1.8f : 1.15f;
                    light.range = outside ? 13f : serviceRoom ? 3.65f : 5.3f;
                    light.shadows = serviceRoom ? LightShadows.Soft : LightShadows.None;
                }
                var daylight = new GameObject("Entrance_Fill");
                daylight.transform.SetParent(prefabRoot.transform, false);
                var exit = markers.FirstOrDefault(t => t.name == "Exit_A");
                if (exit != null)
                    daylight.transform.position = exit.position + Vector3.up * 4f;
                var fill = daylight.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(.72f, .83f, 1f);
                fill.intensity = 1.5f;
                fill.range = 18f;
                fill.shadows = LightShadows.None;

                string path = folder + "/" + PrefabFile;
                var prefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                AssetDatabase.SaveAssets();
                if (prefab != null)
                    Debug.Log("Omsk Metro Route: prefab is ready at " + path, prefab);
            }
            finally
            {
                Object.DestroyImmediate(prefabRoot);
            }
        }

        private static void BuildFinish(Transform root, Transform[] markers)
        {
            Transform finish = markers.FirstOrDefault(t => t.name == "Route_B");
            Transform approach = markers.FirstOrDefault(t => t.name == "Loop_Arrive_B");
            Transform start = markers.FirstOrDefault(t => t.name == "Loop_Arrive_A");
            if (finish == null || approach == null || start == null)
            {
                Debug.LogWarning("Omsk Metro Route: markers are incomplete for the finish.");
                return;
            }

            var gate = new GameObject("Finish B");
            gate.transform.SetParent(root, false);
            gate.transform.position = finish.position;
            gate.transform.rotation = Quaternion.LookRotation(finish.position - approach.position, Vector3.up);
            var trigger = gate.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.62f, 0f);
            trigger.size = new Vector3(2.39f, 3.24f, .28f);
            var body = gate.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            gate.AddComponent<RouteFinish>().arrival = start;
        }

        private static void AddEyeTracking(Transform[] markers)
        {
            Transform poster = markers.FirstOrDefault(t => t.name == "ANOM_OmskEyePoster");
            if (poster == null)
                return;

            Transform Child(string name) =>
                markers.FirstOrDefault(t => t.name == name && t.IsChildOf(poster));

            Transform left = Child("Pupil_L");
            Transform right = Child("Pupil_R");
            Transform leftHome = Child("PupilHome_L");
            Transform rightHome = Child("PupilHome_R");
            Transform axisRight = Child("EyeAxis_Right");
            Transform axisUp = Child("EyeAxis_Up");
            Transform axisFront = Child("EyeAxis_Front");
            if (left == null || right == null || leftHome == null || rightHome == null ||
                axisRight == null || axisUp == null || axisFront == null)
            {
                Debug.LogWarning("Omsk Metro Route: the eye poster is missing a pupil or direction marker.", poster);
                return;
            }

            var tracking = poster.gameObject.AddComponent<EyePosterTracking>();
            tracking.Bind(left, right, leftHome, rightHome, axisRight, axisUp, axisFront);
        }

        private static void AddServiceDoor(Transform[] markers)
        {
            Transform hinge = markers.FirstOrDefault(t => t.name == "ANOM_ServiceDoor");
            Transform closed = markers.FirstOrDefault(t => t.name == "ServiceDoor_ClosedTip");
            Transform open = markers.FirstOrDefault(t => t.name == "ServiceDoor_OpenTip");
            if (hinge == null || closed == null || open == null)
                return;

            Vector3 axis = Vector3.up;
            Vector3 from = Vector3.ProjectOnPlane(closed.position - hinge.position, axis);
            Vector3 to = Vector3.ProjectOnPlane(open.position - hinge.position, axis);
            float openAngle = Vector3.SignedAngle(from, to, axis);
            Vector3 axisInParent = hinge.parent.InverseTransformDirection(axis).normalized;

            var body = hinge.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            hinge.gameObject.AddComponent<ServiceDoorMotion>().Bind(axisInParent, openAngle);
        }

        private static bool IsMoving(Transform node)
        {
            for (Transform current = node; current != null; current = current.parent)
            {
                if (current.name == "Interactive_Shutter" || current.name.StartsWith("ANOM_", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static Material SetupMaterial(string folder, string outFolder, Surface surface, Shader shader, bool urp)
        {
            string path = outFolder + "/" + surface.key + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            if (created)
                material = new Material(shader) { name = surface.key };
            else
                material.shader = shader;

            var color = new Color(surface.rgb[0], surface.rgb[1], surface.rgb[2], surface.alpha);
            var emission = new Color(surface.emission[0], surface.emission[1], surface.emission[2]);
            material.SetTexture(urp ? "_BaseMap" : "_MainTex", LoadTexture(folder, surface.diffuse));
            material.SetColor(urp ? "_BaseColor" : "_Color", color);
            Texture2D normal = LoadTexture(folder, surface.normal);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", surface.normalStrength);
            if (surface.label == "M_Ceiling")
            {
                material.SetFloat("_SpecularHighlights", 0f);
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            SetKeyword(material, "_NORMALMAP", normal != null);
            material.SetFloat("_Metallic", surface.metallic);
            Texture2D mask = LoadTexture(folder, surface.mask);
            material.SetTexture("_MetallicGlossMap", mask);
            SetKeyword(material, urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP", mask != null);
            material.SetFloat(urp ? "_Smoothness" : "_Glossiness", mask == null ? 1 - surface.roughness : 1f);
            if (!urp)
                material.SetFloat("_GlossMapScale", 1f);
            if (urp && surface.doubleSided)
                material.SetFloat("_Cull", (float)CullMode.Off);

            bool emits = emission.maxColorComponent > 0.0001f;
            material.SetColor("_EmissionColor", emission);
            Texture2D emissionMap = LoadTexture(folder, surface.emissionTexture);
            material.SetTexture("_EmissionMap", emissionMap != null ? emissionMap : Texture2D.whiteTexture);
            SetKeyword(material, "_EMISSION", emits);
            material.globalIlluminationFlags = emits ?
                MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            SetupSurface(material, urp, false, surface.transparent);

            if (created)
                AssetDatabase.CreateAsset(material, path);
            else
                EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadTexture(string folder, string name) =>
            string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Textures/" + name);

        private static void SetupSurface(Material material, bool urp, bool clip, bool transparent)
        {
            if (urp)
            {
                material.SetFloat("_Surface", transparent ? 1f : 0f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_AlphaClip", clip ? 1f : 0f);
                SetKeyword(material, "_SURFACE_TYPE_TRANSPARENT", transparent);
            }
            else
            {
                material.SetFloat("_Mode", transparent ? 2f : clip ? 1f : 0f);
                SetKeyword(material, "_ALPHABLEND_ON", transparent);
            }

            material.SetFloat("_Cutoff", .32f);
            SetKeyword(material, "_ALPHATEST_ON", clip);
            material.SetFloat("_SrcBlend", (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            material.SetFloat("_DstBlend", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            material.SetOverrideTag("RenderType", transparent ? "Transparent" : clip ? "TransparentCutout" : "Opaque");
            material.renderQueue = (int)(transparent ? RenderQueue.Transparent : clip ? RenderQueue.AlphaTest : RenderQueue.Geometry);
        }

        private static void SetKeyword(Material material, string name, bool enabled)
        {
            if (enabled)
                material.EnableKeyword(name);
            else
                material.DisableKeyword(name);
        }
    }
}
