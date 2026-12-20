using System.Collections.Generic;
using SmartTriage.AI;
using SmartTriage.Anatomy;
using SmartTriage.Cam;
using SmartTriage.Core;
using SmartTriage.Data;
using SmartTriage.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SmartTriage.EditorTools
{
    public static class SmartTriageSceneBuilder
    {
        [MenuItem("SmartTriage/Build Complete Scene")]
        public static void BuildScene()
        {
            PlayerSettings.productName = "交互式人体科普和智能导诊系统";
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SmartTriage.unity", OpenSceneMode.Single);

            // Clean old generated objects if re-running
            DestroyIfExists("HumanAnatomyRoot");
            DestroyIfExists("ClinicalPedestal");
            DestroyIfExists("SmartTriageCanvas");
            DestroyIfExists("EventSystem");

            // 1. Create URP Materials
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new System.Exception("Universal Render Pipeline/Lit shader not found.");

            var skinFresnel = Shader.Find("SmartTriage/MedicalSkinFresnel") ?? urpLit;

            var opaqueMat = CreateOrUpdateMaterial("Assets/Materials/AnatomyOpaque.mat", urpLit, false, 0.44f, 0.02f);
            var skinMat = CreateOrUpdateMaterial("Assets/Materials/AnatomySkinTransparent.mat", skinFresnel, true, 0.68f, 0.02f);
            if (skinFresnel.name == "SmartTriage/MedicalSkinFresnel")
            {
                skinMat.SetColor("_BaseColor", TriagePalette.SkinShell);
                skinMat.SetColor("_RimColor", TriagePalette.SkinRimTint);
                skinMat.SetFloat("_RimPower", 2.0f);
                skinMat.SetFloat("_RimStrength", 0.88f);
                EditorUtility.SetDirty(skinMat);
            }
            var pedestalMat = CreateOrUpdateMaterial("Assets/Materials/ClinicalPedestal.mat", urpLit, false, 0.35f, 0.02f);
            pedestalMat.SetColor("_BaseColor", TriagePalette.PedestalBase);
            pedestalMat.DisableKeyword("_EMISSION");
            pedestalMat.SetColor("_EmissionColor", Color.black);

            var ringMat = CreateOrUpdateMaterial("Assets/Materials/ClinicalPedestalRing.mat", urpLit, false, 0.42f, 0.02f);
            ringMat.SetColor("_BaseColor", TriagePalette.PedestalRing);
            ringMat.DisableKeyword("_EMISSION");
            ringMat.SetColor("_EmissionColor", Color.black);

            // 1b. Configure Bright Calm Clinical Studio Lighting & Camera Backdrop
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = TriagePalette.FromHex("#F4FAF9");
            RenderSettings.ambientEquatorColor = TriagePalette.FromHex("#E6F0EE");
            RenderSettings.ambientGroundColor = TriagePalette.FromHex("#D6E4E2");
            RenderSettings.ambientIntensity = 1.05f;

            var keyLightGo = GameObject.Find("KeyLight");
            if (keyLightGo != null && keyLightGo.TryGetComponent<Light>(out var keyLight))
            {
                keyLight.color = TriagePalette.FromHex("#FFFDF9");
                keyLight.intensity = 1.15f;
            }
            var rimLightGo = GameObject.Find("RimFillLight");
            if (rimLightGo != null && rimLightGo.TryGetComponent<Light>(out var rimLight))
            {
                rimLight.color = TriagePalette.FromHex("#DDF2EF");
                rimLight.intensity = 0.72f;
            }

            // Tune Global Volume post-processing for bright, true-to-color clinical studio rendering
            var globalVolGo = GameObject.Find("Global Volume");
            if (globalVolGo != null && globalVolGo.TryGetComponent<Volume>(out var volume) && volume.sharedProfile != null)
            {
                if (volume.sharedProfile.TryGet<Tonemapping>(out var tone))
                {
                    tone.active = false;
                }
                if (volume.sharedProfile.TryGet<Vignette>(out var vig))
                {
                    vig.active = false;
                }
                if (volume.sharedProfile.TryGet<Bloom>(out var bloom))
                {
                    bloom.active = false;
                }
                if (volume.sharedProfile.TryGet<ColorAdjustments>(out var ca))
                {
                    ca.active = true;
                    ca.postExposure.Override(0f);
                    ca.contrast.Override(2f);
                    ca.saturation.Override(3f);
                }
                EditorUtility.SetDirty(volume.sharedProfile);
            }

            // 2. Build Matte Ceramic Clinical Pedestal (soft hospital studio aesthetic, no neon glow)
            var pedestal = new GameObject("ClinicalPedestal");
            var baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseCyl.name = "BaseDisc";
            baseCyl.transform.SetParent(pedestal.transform, false);
            baseCyl.transform.localPosition = new Vector3(0f, -0.024f, 0f);
            baseCyl.transform.localScale = new Vector3(0.84f, 0.024f, 0.84f);
            baseCyl.GetComponent<MeshRenderer>().sharedMaterial = pedestalMat;
            Object.DestroyImmediate(baseCyl.GetComponent<Collider>());

            var ringDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringDisc.name = "GlowRing";
            ringDisc.transform.SetParent(pedestal.transform, false);
            ringDisc.transform.localPosition = new Vector3(0f, -0.001f, 0f);
            ringDisc.transform.localScale = new Vector3(0.74f, 0.002f, 0.74f);
            ringDisc.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            Object.DestroyImmediate(ringDisc.GetComponent<Collider>());

            // 3. Build Human Anatomy Hierarchy
            var rootGo = new GameObject("HumanAnatomyRoot");
            var bodyCtrl = rootGo.AddComponent<AnatomyBodyController>();
            var rigGo = new GameObject("AnatomyRig");
            rigGo.transform.SetParent(rootGo.transform, false);

            var builtParts = new List<AnatomyPartController>();
            foreach (var partInfo in AnatomyDatabase.Parts)
            {
                string malePath = $"Assets/Models/Anatomy/{partInfo.objFileName}.obj";
                string femalePath = $"Assets/Models/Anatomy/Female/{partInfo.objFileName}.obj";
                EnsureMeshReadable(malePath);
                EnsureMeshReadable(femalePath);
                Mesh maleMesh = LoadMeshFromObj(malePath);
                Mesh femaleMesh = LoadMeshFromObj(femalePath);
                if (maleMesh == null)
                {
                    Debug.LogError($"[SmartTriageSceneBuilder] Missing male mesh at {malePath}");
                    continue;
                }
                if (femaleMesh == null)
                {
                    Debug.LogWarning($"[SmartTriageSceneBuilder] Missing female mesh at {femalePath}, falling back to male mesh.");
                    femaleMesh = maleMesh;
                }

                var partGo = new GameObject(partInfo.partId);
                partGo.transform.SetParent(rigGo.transform, false);

                var mf = partGo.AddComponent<MeshFilter>();
                mf.sharedMesh = maleMesh;

                var mr = partGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = partInfo.layer == AnatomyLayerType.SurfaceSkin
                    ? ShadowCastingMode.Off
                    : ShadowCastingMode.On;

                // Dual pre-baked MeshColliders so toggling Male/Female never requires runtime PhysX mesh cooking
                var maleMc = partGo.AddComponent<MeshCollider>();
                maleMc.sharedMesh = maleMesh;
                maleMc.enabled = true;

                var femaleMc = partGo.AddComponent<MeshCollider>();
                femaleMc.sharedMesh = femaleMesh;
                femaleMc.enabled = false;

                var ctrl = partGo.AddComponent<AnatomyPartController>();
                ctrl.SetGenderAssets(maleMesh, femaleMesh, maleMc, femaleMc);
                Material mat = partInfo.layer == AnatomyLayerType.SurfaceSkin ? skinMat : opaqueMat;
                Color c = ResolveTissueColor(partInfo.visualKind);
                ctrl.Initialize(partInfo, mat, c);
                builtParts.Add(ctrl);
            }
            bodyCtrl.RegisterParts(rigGo.transform, builtParts);

            // 4. Camera Controller & Bright Clinical Studio Backdrop
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = TriagePalette.VoidNavy; // Bright clinical mint-white (#EEF5F4)
                var camCtrl = cam.GetComponent<TriageCameraController>();
                if (camCtrl == null)
                    camCtrl = cam.gameObject.AddComponent<TriageCameraController>();
                camCtrl.SetBodyController(bodyCtrl);
            }

            // 5. EventSystem with Input System Module
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 6. SmartTriage UI Canvas + AI Client
            var canvasGo = new GameObject("SmartTriageCanvas");
            var aiClient = canvasGo.AddComponent<CustomAIClient>();
            var uiCtrl = canvasGo.AddComponent<SmartTriageUIController>();
            var cnFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SimHei_SDF.asset");
            var enFont = EnsureSegoeUIFontAsset(cnFont);
            uiCtrl.BindRuntimeReferences(bodyCtrl, cam != null ? cam.GetComponent<TriageCameraController>() : null, aiClient, cnFont, enFont);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/SmartTriage.unity");
            Debug.Log($"[SmartTriageSceneBuilder] Built SmartTriage scene with {builtParts.Count} anatomical parts.");
        }

        private static Material CreateOrUpdateMaterial(string path, Shader shader, bool transparent, float smoothness, float metallic)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetFloat("_Cull", 2f); // Back-face cull for clean glass-skin silhouette
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureMeshReadable(string assetPath)
        {
            if (AssetImporter.GetAtPath(assetPath) is ModelImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static TMP_FontAsset EnsureSegoeUIFontAsset(TMP_FontAsset zhFallback)
        {
            const string sdfPath = "Assets/Fonts/SegoeUI_SDF.asset";
            const string ttfPath = "Assets/Fonts/SegoeUI.ttf";

            var enFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
            if (enFont == null)
            {
                var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (sourceFont == null)
                {
                    Debug.LogWarning($"[SmartTriageSceneBuilder] Missing {ttfPath}, falling back to LiberationSans SDF.");
                    enFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                }
                else
                {
                    enFont = TMP_FontAsset.CreateFontAsset(
                        sourceFont,
                        90,
                        9,
                        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                        1024,
                        1024,
                        AtlasPopulationMode.Dynamic,
                        true);
                    enFont.name = "SegoeUI_SDF";
                    AssetDatabase.CreateAsset(enFont, sdfPath);
                    if (enFont.atlasTexture != null)
                    {
                        enFont.atlasTexture.name = "SegoeUI_SDF Atlas";
                        AssetDatabase.AddObjectToAsset(enFont.atlasTexture, enFont);
                    }
                    if (enFont.material != null)
                    {
                        enFont.material.name = "SegoeUI_SDF Material";
                        AssetDatabase.AddObjectToAsset(enFont.material, enFont);
                    }
                    Debug.Log($"[SmartTriageSceneBuilder] Created dynamic TMP font asset: {sdfPath}");
                }
            }

            if (enFont != null && zhFallback != null)
            {
                if (enFont.fallbackFontAssetTable == null)
                    enFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!enFont.fallbackFontAssetTable.Contains(zhFallback))
                {
                    enFont.fallbackFontAssetTable.Add(zhFallback);
                    EditorUtility.SetDirty(enFont);
                }
            }

            return enFont;
        }

        private static Mesh LoadMeshFromObj(string assetPath)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            foreach (var obj in assets)
            {
                if (obj is Mesh m) return m;
            }
            return null;
        }

        private static Color ResolveTissueColor(TissueVisualKind kind) => kind switch
        {
            TissueVisualKind.SkinShell => TriagePalette.SkinShell,
            TissueVisualKind.Bone => TriagePalette.BoneIvory,
            TissueVisualKind.Heart => TriagePalette.HeartCrimson,
            TissueVisualKind.Lung => TriagePalette.LungCoral,
            TissueVisualKind.Brain => TriagePalette.BrainGold,
            TissueVisualKind.Eye => TriagePalette.EyeSclera,
            TissueVisualKind.ENT => TriagePalette.EntTeal,
            TissueVisualKind.Liver => TriagePalette.LiverMahogany,
            TissueVisualKind.Stomach => TriagePalette.StomachTerracotta,
            TissueVisualKind.Intestine => TriagePalette.IntestineRose,
            TissueVisualKind.Kidney => TriagePalette.KidneyPlum,
            TissueVisualKind.Pelvis => TriagePalette.PelvisSlate,
            TissueVisualKind.Joint => TriagePalette.JointCartilage,
            _ => Color.white
        };

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
                Object.DestroyImmediate(go);
        }
    }
}
