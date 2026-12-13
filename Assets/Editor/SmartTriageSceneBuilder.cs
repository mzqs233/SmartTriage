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

namespace SmartTriage.EditorTools
{
    public static class SmartTriageSceneBuilder
    {
        [MenuItem("SmartTriage/Build Complete Scene")]
        public static void BuildScene()
        {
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

            var opaqueMat = CreateOrUpdateMaterial("Assets/Materials/AnatomyOpaque.mat", urpLit, false, 0.48f, 0.03f);
            var skinMat = CreateOrUpdateMaterial("Assets/Materials/AnatomySkinTransparent.mat", skinFresnel, true, 0.72f, 0.05f);
            if (skinFresnel.name == "SmartTriage/MedicalSkinFresnel")
            {
                skinMat.SetColor("_BaseColor", TriagePalette.SkinShell);
                skinMat.SetColor("_RimColor", TriagePalette.FromHex("#7DD3FC"));
                skinMat.SetFloat("_RimPower", 2.3f);
                skinMat.SetFloat("_RimStrength", 1.15f);
                EditorUtility.SetDirty(skinMat);
            }
            var pedestalMat = CreateOrUpdateMaterial("Assets/Materials/ClinicalPedestal.mat", urpLit, false, 0.65f, 0.35f);
            pedestalMat.SetColor("_BaseColor", TriagePalette.PedestalBase);

            var ringMat = CreateOrUpdateMaterial("Assets/Materials/ClinicalPedestalRing.mat", urpLit, false, 0.85f, 0.1f);
            ringMat.SetColor("_BaseColor", TriagePalette.PedestalRing);
            ringMat.EnableKeyword("_EMISSION");
            ringMat.SetColor("_EmissionColor", TriagePalette.PedestalRing * 1.6f);

            // 2. Build Clinical Holographic Pedestal
            var pedestal = new GameObject("ClinicalPedestal");
            var baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseCyl.name = "BaseDisc";
            baseCyl.transform.SetParent(pedestal.transform, false);
            baseCyl.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            baseCyl.transform.localScale = new Vector3(0.86f, 0.025f, 0.86f);
            baseCyl.GetComponent<MeshRenderer>().sharedMaterial = pedestalMat;
            Object.DestroyImmediate(baseCyl.GetComponent<Collider>());

            var ringDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringDisc.name = "GlowRing";
            ringDisc.transform.SetParent(pedestal.transform, false);
            ringDisc.transform.localPosition = new Vector3(0f, -0.002f, 0f);
            ringDisc.transform.localScale = new Vector3(0.76f, 0.003f, 0.76f);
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
                string objPath = $"Assets/Models/Anatomy/{partInfo.objFileName}.obj";
                Mesh mesh = LoadMeshFromObj(objPath);
                if (mesh == null)
                {
                    Debug.LogError($"[SmartTriageSceneBuilder] Missing mesh at {objPath}");
                    continue;
                }

                var partGo = new GameObject(partInfo.partId);
                partGo.transform.SetParent(rigGo.transform, false);

                var mf = partGo.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = partGo.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = partInfo.layer == AnatomyLayerType.SurfaceSkin
                    ? ShadowCastingMode.Off
                    : ShadowCastingMode.On;

                var mc = partGo.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;

                var ctrl = partGo.AddComponent<AnatomyPartController>();
                Material mat = partInfo.layer == AnatomyLayerType.SurfaceSkin ? skinMat : opaqueMat;
                Color c = ResolveTissueColor(partInfo.visualKind);
                ctrl.Initialize(partInfo, mat, c);
                builtParts.Add(ctrl);
            }
            bodyCtrl.RegisterParts(rigGo.transform, builtParts);

            // 4. Camera Controller
            var cam = Camera.main;
            if (cam != null)
            {
                var camCtrl = cam.GetComponent<TriageCameraController>() ?? cam.gameObject.AddComponent<TriageCameraController>();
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
            uiCtrl.BindRuntimeReferences(bodyCtrl, cam != null ? cam.GetComponent<TriageCameraController>() : null, aiClient, cnFont);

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
