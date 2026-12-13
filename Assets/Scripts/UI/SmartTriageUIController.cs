using System;
using System.Collections.Generic;
using System.Text;
using SmartTriage.AI;
using SmartTriage.Anatomy;
using SmartTriage.Cam;
using SmartTriage.Core;
using SmartTriage.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SmartTriage.UI
{
    /// <summary>
    /// Drives the complete SmartTriage uGUI interface:
    /// top navigation bar, exploded layer selector, symptom picker, department recommendation card,
    /// and the draggable expandable DeepSeek/Custom-API AI consultation assistant.
    /// </summary>
    public class SmartTriageUIController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private AnatomyBodyController bodyController;
        [SerializeField] private TriageCameraController cameraController;
        [SerializeField] private CustomAIClient aiClient;
        [SerializeField] private TMP_FontAsset uiFont;

        // Top Bar
        private TextMeshProUGUI _breadcrumbText;
        private readonly List<UnityEngine.UI.Button> _layerFilterButtons = new List<UnityEngine.UI.Button>();
        private readonly List<UnityEngine.UI.Image> _layerFilterBgs = new List<UnityEngine.UI.Image>();

        // Bottom-Left Tooltip & Exploded Layer Navigator
        private TextMeshProUGUI _hoverTipText;
        private GameObject _explodedLayerPanel;
        private Transform _explodedLayerListRoot;
        private TextMeshProUGUI _explodedRegionHeader;

        // Right Triage Drawer
        private TextMeshProUGUI _selectedRegionBadge;
        private TextMeshProUGUI _selectedPartTitle;
        private TextMeshProUGUI _selectedPartDesc;
        private Transform _symptomChipContainer;
        private TMP_InputField _customSymptomInput;
        private readonly List<UnityEngine.UI.Button> _severityBtns = new List<UnityEngine.UI.Button>();
        private readonly List<UnityEngine.UI.Button> _durationBtns = new List<UnityEngine.UI.Button>();
        private GameObject _resultCardRoot;
        private UnityEngine.UI.Image _urgencyBannerBg;
        private TextMeshProUGUI _urgencyBannerText;
        private TextMeshProUGUI _primaryDeptText;
        private TextMeshProUGUI _secondaryDeptText;
        private TextMeshProUGUI _reasoningText;
        private TextMeshProUGUI _prepAdviceText;

        // AI Assistant Bubble & Drawer
        private DraggableAssistantBubble _aiBubble;
        private TextMeshProUGUI _aiProviderBadge;
        private GameObject _chatViewRoot;
        private GameObject _settingsViewRoot;
        private UnityEngine.UI.ScrollRect _chatScrollRect;
        private RectTransform _chatContentRect;
        private TMP_InputField _chatInput;
        private UnityEngine.UI.Button _chatSendBtn;
        private TextMeshProUGUI _aiStatusText;

        // API Settings Fields
        private TMP_InputField _endpointInput;
        private TMP_InputField _apiKeyInput;
        private TMP_InputField _modelInput;
        private TMP_InputField _systemPromptInput;
        private TextMeshProUGUI _settingsStatusText;

        // Runtime Triage State
        private readonly HashSet<SymptomOption> _selectedSymptoms = new HashSet<SymptomOption>();
        private readonly Dictionary<SymptomOption, UnityEngine.UI.Image> _symptomBtnImages = new Dictionary<SymptomOption, UnityEngine.UI.Image>();
        private int _severityLevel = 1; // 0=轻度, 1=中度, 2=剧烈
        private int _durationIndex = 0;
        private static readonly string[] SeverityLabels = { "轻度不适", "中度影响", "剧烈疼痛" };
        private static readonly string[] DurationLabels = { "刚出现/急性", "1~3天", "1周以上", "长期反复" };
        private TriageResult _lastResult;

        private RectTransform _rootCanvasRect;

        public void BindRuntimeReferences(
            AnatomyBodyController body,
            TriageCameraController cam,
            CustomAIClient client,
            TMP_FontAsset font)
        {
            bodyController = body;
            cameraController = cam;
            aiClient = client;
            uiFont = font;
        }

        private void Start()
        {
            if (bodyController == null) bodyController = FindAnyObjectByType<AnatomyBodyController>();
            if (cameraController == null) cameraController = FindAnyObjectByType<TriageCameraController>();
            if (aiClient == null) aiClient = FindAnyObjectByType<CustomAIClient>();

            if (uiFont == null && TMP_Settings.defaultFontAsset != null)
                uiFont = TMP_Settings.defaultFontAsset;

            BuildCanvasHierarchy();
            SubscribeEvents();
            RefreshOverviewUI();
            AddWelcomeAIMessage();
        }

        private void OnDestroy()
        {
            if (bodyController != null)
            {
                bodyController.OnRegionChanged -= HandleRegionChanged;
                bodyController.OnPartSelected -= HandlePartSelected;
                bodyController.OnPartHovered -= HandlePartHovered;
            }
        }

        private void SubscribeEvents()
        {
            if (bodyController == null) return;
            bodyController.OnRegionChanged += HandleRegionChanged;
            bodyController.OnPartSelected += HandlePartSelected;
            bodyController.OnPartHovered += HandlePartHovered;
        }

        // =========================================================================
        // HIERARCHY CONSTRUCTION
        // =========================================================================
        private void BuildCanvasHierarchy()
        {
            // Destroy any pre-existing UI children under our Canvas if rebuilt
            var existingCanvas = GetComponent<Canvas>();
            if (existingCanvas == null)
                existingCanvas = gameObject.AddComponent<Canvas>();
            existingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            existingCanvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            _rootCanvasRect = GetComponent<RectTransform>();

            // Clear old children
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildTopBar();
            BuildBottomLeftPanel();
            BuildRightTriageDrawer();
            BuildFloatingAIAssistant();
        }

        private void BuildTopBar()
        {
            var bar = CreatePanel("TopBar", _rootCanvasRect, TriagePalette.UiSurface, true);
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -12f);
            rt.sizeDelta = new Vector2(-32f, 64f);

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Title block
            var title = CreateText("AppTitle", bar.transform, "SmartTriage · 智能3D医疗导诊", 19, FontStyles.Bold, TriagePalette.UiTextPrimary);
            SetLayoutElement(title.gameObject, prefW: 325f, prefH: 40f);

            // Breadcrumb
            _breadcrumbText = CreateText("Breadcrumb", bar.transform, "当前视角：全身总览（点击任意部位分层展开）", 15, FontStyles.Normal, TriagePalette.UiAccentSky);
            var bcLe = SetLayoutElement(_breadcrumbText.gameObject, flexW: 1f, prefH: 36f);
            bcLe.minWidth = 180f;

            // Camera View Buttons
            CreatePillButton("ViewOverview", bar.transform, "全身总览", TriagePalette.UiCard, 92f, 38f, () =>
            {
                bodyController?.ResetToOverview();
                cameraController?.SetOverviewPreset(14f, 10f);
            });
            CreatePillButton("ViewFront", bar.transform, "正面", TriagePalette.UiCard, 66f, 38f, () => cameraController?.SetOverviewPreset(0f, 8f));
            CreatePillButton("ViewBack", bar.transform, "背面", TriagePalette.UiCard, 66f, 38f, () => cameraController?.SetOverviewPreset(180f, 10f));

            // Divider
            var div = CreateImage("Divider", bar.transform, TriagePalette.UiBorder);
            SetLayoutElement(div.gameObject, prefW: 2f, prefH: 28f);

            // Layer filter buttons
            _layerFilterButtons.Clear();
            _layerFilterBgs.Clear();
            string[] layerNames = { "全部图层", "表层皮肤", "骨骼支架", "深层脏器" };
            int[] layerVals = { -1, 0, 1, 2 };
            for (int i = 0; i < layerNames.Length; i++)
            {
                int filterVal = layerVals[i];
                int idx = i;
                var btn = CreatePillButton($"LayerBtn_{idx}", bar.transform, layerNames[i],
                    idx == 0 ? TriagePalette.UiAccentTeal : TriagePalette.UiCard, 88f, 38f, () =>
                    {
                        bodyController?.SetLayerFilter(filterVal);
                        UpdateLayerFilterVisuals(idx);
                    });
                _layerFilterButtons.Add(btn);
                _layerFilterBgs.Add(btn.GetComponent<UnityEngine.UI.Image>());
            }
        }

        private void BuildBottomLeftPanel()
        {
            var container = new GameObject("LeftOverlay", typeof(RectTransform));
            container.transform.SetParent(_rootCanvasRect, false);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(18f, 18f);
            rt.sizeDelta = new Vector2(335f, 100f);

            var vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.LowerLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            container.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Exploded Layer Selector Panel (visible when a region is clicked)
            _explodedLayerPanel = CreatePanel("ExplodedLayerCard", container.transform, TriagePalette.UiSurface, true);
            var cardVlg = _explodedLayerPanel.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(14, 14, 12, 12);
            cardVlg.spacing = 8f;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            var hdrRow = new GameObject("HeaderRow", typeof(RectTransform));
            hdrRow.transform.SetParent(_explodedLayerPanel.transform, false);
            var hdrHlg = hdrRow.AddComponent<HorizontalLayoutGroup>();
            hdrHlg.spacing = 8f;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;
            SetLayoutElement(hdrRow, prefH: 34f);

            _explodedRegionHeader = CreateText("ExplodedTitle", hdrRow.transform, "部位分层展开", 17, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            SetLayoutElement(_explodedRegionHeader.gameObject, flexW: 1f, prefH: 32f);

            CreatePillButton("BackOverviewBtn", hdrRow.transform, "收起总览", TriagePalette.UiCardHover, 86f, 32f, () =>
            {
                bodyController?.ResetToOverview();
                cameraController?.SetOverviewPreset(14f, 10f);
            }, fontSize: 13);

            var subHint = CreateText("ExplodeHint", _explodedLayerPanel.transform, "点击解剖层卡片或直接点选3D结构：", 13, FontStyles.Normal, TriagePalette.UiTextSecondary);
            SetLayoutElement(subHint.gameObject, prefH: 22f);

            var listGo = new GameObject("LayerList", typeof(RectTransform));
            listGo.transform.SetParent(_explodedLayerPanel.transform, false);
            var listVlg = listGo.AddComponent<VerticalLayoutGroup>();
            listVlg.spacing = 6f;
            listVlg.childControlWidth = true;
            listVlg.childControlHeight = true;
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;
            _explodedLayerListRoot = listGo.transform;

            _explodedLayerPanel.SetActive(false);

            // Hover & Controls Tooltip Pill
            var tipPanel = CreatePanel("HoverTooltip", container.transform, TriagePalette.UiSurface, true);
            var tipHlg = tipPanel.AddComponent<HorizontalLayoutGroup>();
            tipHlg.padding = new RectOffset(14, 14, 10, 10);
            tipHlg.childControlWidth = true;
            tipHlg.childControlHeight = true;
            tipHlg.childForceExpandWidth = true;
            tipHlg.childForceExpandHeight = false;
            var tipLe = SetLayoutElement(tipPanel, prefH: 56f);
            tipLe.flexibleHeight = 0f;

            _hoverTipText = CreateText("HoverTipText", tipPanel.transform,
                "操作提示：鼠标左/右键拖拽旋转 · 滚轮缩放 · 点击人体部位分层展开", 14, FontStyles.Normal, TriagePalette.UiTextPrimary);
        }

        private void BuildRightTriageDrawer()
        {
            var drawer = CreatePanel("TriageDrawer", _rootCanvasRect, TriagePalette.UiSurface, true);
            var rt = drawer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-18f, -40f);
            rt.sizeDelta = new Vector2(460f, -108f);

            // ScrollView filling drawer so content never overflows or clips
            var (scroll, content) = CreateScrollView("TriageScroll", drawer.transform, new Vector2(12f, 12f), new Vector2(-12f, -12f));
            var contentVlg = content.GetComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 12f;
            contentVlg.padding = new RectOffset(4, 8, 4, 12);

            // 1. Anatomy Location Card
            var locCard = CreatePanel("LocationCard", content, TriagePalette.UiCard, true);
            var locVlg = locCard.AddComponent<VerticalLayoutGroup>();
            locVlg.padding = new RectOffset(14, 14, 12, 12);
            locVlg.spacing = 6f;
            locVlg.childControlWidth = true;
            locVlg.childControlHeight = true;
            locVlg.childForceExpandWidth = true;
            locVlg.childForceExpandHeight = false;

            _selectedRegionBadge = CreateText("RegionBadge", locCard.transform, "STEP 1 · 部位精确定位", 14, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            SetLayoutElement(_selectedRegionBadge.gameObject, prefH: 22f);

            _selectedPartTitle = CreateText("PartTitle", locCard.transform, "请点击左侧 3D 人体模型选择不适部位", 20, FontStyles.Bold, TriagePalette.UiTextPrimary);

            _selectedPartDesc = CreateText("PartDesc", locCard.transform,
                "点击大部位后模型将自动分层展开（皮肤、骨骼、深层脏器），方便您精确点选内部位置。", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);

            // 2. Symptoms Selection & Description Card
            var symCard = CreatePanel("SymptomCard", content, TriagePalette.UiCard, true);
            var symVlg = symCard.AddComponent<VerticalLayoutGroup>();
            symVlg.padding = new RectOffset(14, 14, 12, 12);
            symVlg.spacing = 10f;
            symVlg.childControlWidth = true;
            symVlg.childControlHeight = true;
            symVlg.childForceExpandWidth = true;
            symVlg.childForceExpandHeight = false;

            var symHdr = CreateText("SymHeader", symCard.transform, "STEP 2 · 选择或输入相关症状", 15, FontStyles.Bold, TriagePalette.UiAccentSky);
            SetLayoutElement(symHdr.gameObject, prefH: 24f);

            var chipsGo = new GameObject("SymptomChips", typeof(RectTransform));
            chipsGo.transform.SetParent(symCard.transform, false);
            var chipsVlg = chipsGo.AddComponent<VerticalLayoutGroup>();
            chipsVlg.spacing = 6f;
            chipsVlg.childControlWidth = true;
            chipsVlg.childControlHeight = true;
            chipsVlg.childForceExpandWidth = true;
            chipsVlg.childForceExpandHeight = false;
            _symptomChipContainer = chipsGo.transform;

            var noteLbl = CreateText("NoteLbl", symCard.transform, "补充症状描述（可选）：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            SetLayoutElement(noteLbl.gameObject, prefH: 22f);

            _customSymptomInput = CreateInputField("CustomSymptomInput", symCard.transform,
                "例如：饭后右上腹闷痛、伴有低烧38℃、持续两天...", 72f, true);

            // Severity Row
            var sevLbl = CreateText("SevLbl", symCard.transform, "不适程度：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            SetLayoutElement(sevLbl.gameObject, prefH: 20f);
            var sevRow = CreateHorizontalRow("SeverityRow", symCard.transform, 34f, 8f);
            _severityBtns.Clear();
            for (int i = 0; i < SeverityLabels.Length; i++)
            {
                int idx = i;
                var b = CreatePillButton($"Sev_{i}", sevRow.transform, SeverityLabels[i],
                    i == _severityLevel ? TriagePalette.UiAccentTeal : TriagePalette.UiInputBg, 0f, 34f, () =>
                    {
                        _severityLevel = idx;
                        RefreshSegmentButtons(_severityBtns, _severityLevel);
                    }, flexW: 1f);
                _severityBtns.Add(b);
            }

            // Duration Row
            var durLbl = CreateText("DurLbl", symCard.transform, "持续时间：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            SetLayoutElement(durLbl.gameObject, prefH: 20f);
            var durRow = CreateHorizontalRow("DurationRow", symCard.transform, 34f, 6f);
            _durationBtns.Clear();
            for (int i = 0; i < DurationLabels.Length; i++)
            {
                int idx = i;
                var b = CreatePillButton($"Dur_{i}", durRow.transform, DurationLabels[i],
                    i == _durationIndex ? TriagePalette.UiAccentTeal : TriagePalette.UiInputBg, 0f, 34f, () =>
                    {
                        _durationIndex = idx;
                        RefreshSegmentButtons(_durationBtns, _durationIndex);
                    }, flexW: 1f, fontSize: 13);
                _durationBtns.Add(b);
            }

            // Analyze Button
            var analyzeBtn = CreatePillButton("AnalyzeTriageBtn", symCard.transform, "智能分诊并推荐就诊科室",
                TriagePalette.UiAccentTeal, 0f, 44f, RunTriageEvaluation, flexW: 1f, fontSize: 16, bold: true);

            // 3. Triage Recommendation Result Card
            _resultCardRoot = CreatePanel("TriageResultCard", content, TriagePalette.UiCard, true);
            var resVlg = _resultCardRoot.AddComponent<VerticalLayoutGroup>();
            resVlg.padding = new RectOffset(14, 14, 12, 12);
            resVlg.spacing = 8f;
            resVlg.childControlWidth = true;
            resVlg.childControlHeight = true;
            resVlg.childForceExpandWidth = true;
            resVlg.childForceExpandHeight = false;

            var resHdr = CreateText("ResHeader", _resultCardRoot.transform, "STEP 3 · 智能导诊推荐结果", 15, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            SetLayoutElement(resHdr.gameObject, prefH: 22f);

            var bannerGo = CreatePanel("UrgencyBanner", _resultCardRoot.transform, TriagePalette.UrgencyRoutine, false);
            var bHlg = bannerGo.AddComponent<HorizontalLayoutGroup>();
            bHlg.padding = new RectOffset(12, 12, 6, 6);
            bHlg.childControlWidth = true;
            bHlg.childControlHeight = true;
            SetLayoutElement(bannerGo, prefH: 34f);
            _urgencyBannerBg = bannerGo.GetComponent<UnityEngine.UI.Image>();
            _urgencyBannerText = CreateText("UrgencyText", bannerGo.transform, "常规门诊 · 可按预约时段挂号", 14, FontStyles.Bold, Color.white);

            var deptLbl = CreateText("DeptCaption", _resultCardRoot.transform, "建议优先挂号科室：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            SetLayoutElement(deptLbl.gameObject, prefH: 20f);

            _primaryDeptText = CreateText("PrimaryDept", _resultCardRoot.transform, "请选择部位与症状后点击分析", 24, FontStyles.Bold, TriagePalette.UiAccentTealHover);

            _secondaryDeptText = CreateText("SecondaryDept", _resultCardRoot.transform, "", 14, FontStyles.Normal, TriagePalette.UiAccentSky);

            _reasoningText = CreateText("ReasoningText", _resultCardRoot.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextPrimary);

            _prepAdviceText = CreateText("PrepAdviceText", _resultCardRoot.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);

            CreatePillButton("AskAIBtn", _resultCardRoot.transform, "发送病情给 AI 问诊助手获取深度建议",
                TriagePalette.UiCardHover, 0f, 38f, SendCurrentContextToAI, flexW: 1f, fontSize: 14, bold: true);

            _resultCardRoot.SetActive(false);
        }

        private void BuildFloatingAIAssistant()
        {
            // 1. Expandable Chat Drawer
            var drawer = CreatePanel("AIAssistantDrawer", _rootCanvasRect, TriagePalette.UiSurface, true);
            var drawerRt = drawer.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0.5f, 0.5f);
            drawerRt.anchorMax = new Vector2(0.5f, 0.5f);
            drawerRt.pivot = new Vector2(0.5f, 0.5f);
            drawerRt.sizeDelta = new Vector2(440f, 560f);

            // Header
            var header = CreatePanel("AIHeader", drawer.transform, TriagePalette.UiCard, false);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 54f);

            var hHlg = header.AddComponent<HorizontalLayoutGroup>();
            hHlg.padding = new RectOffset(12, 10, 8, 8);
            hHlg.spacing = 6f;
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var aiTitle = CreateText("AITitle", header.transform, "AI 问诊助手", 17, FontStyles.Bold, TriagePalette.UiTextPrimary);
            SetLayoutElement(aiTitle.gameObject, prefW: 105f, prefH: 34f);

            _aiProviderBadge = CreateText("ProviderBadge", header.transform, "本地模式", 12, FontStyles.Normal, TriagePalette.UiAccentTealHover);
            SetLayoutElement(_aiProviderBadge.gameObject, flexW: 1f, prefH: 30f);

            CreatePillButton("SyncPartBtn", header.transform, "同步", TriagePalette.UiInputBg, 58f, 32f, SendCurrentContextToAI, fontSize: 13);
            CreatePillButton("ApiSettingsBtn", header.transform, "API设置", TriagePalette.UiAccentTeal, 74f, 32f, ToggleAISettingsView, fontSize: 13, bold: true);
            CreatePillButton("CollapseAIBtn", header.transform, "收起", TriagePalette.UiCardHover, 52f, 32f, () => _aiBubble.SetExpanded(false), fontSize: 13);

            // Chat View Container
            _chatViewRoot = new GameObject("ChatView", typeof(RectTransform));
            _chatViewRoot.transform.SetParent(drawer.transform, false);
            var cvRt = _chatViewRoot.GetComponent<RectTransform>();
            cvRt.anchorMin = Vector2.zero;
            cvRt.anchorMax = Vector2.one;
            cvRt.offsetMin = new Vector2(10f, 10f);
            cvRt.offsetMax = new Vector2(-10f, -60f);

            var (scroll, content) = CreateScrollView("ChatScroll", _chatViewRoot.transform, new Vector2(0f, 102f), Vector2.zero);
            _chatScrollRect = scroll;
            _chatContentRect = content;
            var cVlg = content.GetComponent<VerticalLayoutGroup>();
            cVlg.spacing = 10f;
            cVlg.padding = new RectOffset(6, 8, 8, 8);

            // Quick prompts row
            var quickRow = CreateHorizontalRow("QuickPrompts", _chatViewRoot.transform, 32f, 6f);
            var qRt = quickRow.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0f, 0f);
            qRt.anchorMax = new Vector2(1f, 0f);
            qRt.pivot = new Vector2(0.5f, 0f);
            qRt.anchoredPosition = new Vector2(0f, 60f);
            qRt.sizeDelta = new Vector2(0f, 32f);

            CreatePillButton("QP1", quickRow.transform, "解读当前症状", TriagePalette.UiCard, 0f, 30f, () => SubmitAIMessage("请结合我选中的人体部位和症状，详细分析可能的常见原因与挂号建议。"), flexW: 1f, fontSize: 12);
            CreatePillButton("QP2", quickRow.transform, "就诊前注意", TriagePalette.UiCard, 0f, 30f, () => SubmitAIMessage("去医院挂号就诊前，我需要做哪些准备或空腹检查吗？"), flexW: 1f, fontSize: 12);
            CreatePillButton("QP3", quickRow.transform, "是否需急诊", TriagePalette.UiCard, 0f, 30f, () => SubmitAIMessage("出现哪些伴随信号说明我应该立刻去急诊科？"), flexW: 1f, fontSize: 12);

            // Input Row
            var inputRow = new GameObject("ChatInputRow", typeof(RectTransform));
            inputRow.transform.SetParent(_chatViewRoot.transform, false);
            var irRt = inputRow.GetComponent<RectTransform>();
            irRt.anchorMin = new Vector2(0f, 0f);
            irRt.anchorMax = new Vector2(1f, 0f);
            irRt.pivot = new Vector2(0.5f, 0f);
            irRt.anchoredPosition = Vector2.zero;
            irRt.sizeDelta = new Vector2(0f, 50f);

            var irHlg = inputRow.AddComponent<HorizontalLayoutGroup>();
            irHlg.spacing = 8f;
            irHlg.childControlWidth = true;
            irHlg.childControlHeight = true;
            irHlg.childForceExpandWidth = false;
            irHlg.childForceExpandHeight = false;

            _chatInput = CreateInputField("ChatInput", inputRow.transform, "描述您的不适，让 AI 协助导诊...", 48f, false);
            SetLayoutElement(_chatInput.gameObject, flexW: 1f, prefH: 48f);
            _chatInput.onSubmit.AddListener(_ => OnClickSendChat());

            _chatSendBtn = CreatePillButton("SendChatBtn", inputRow.transform, "发送", TriagePalette.UiAccentTeal, 76f, 48f, OnClickSendChat, fontSize: 15, bold: true);

            // Settings View Container (Custom API Configuration)
            BuildAISettingsView(drawer.transform);

            // 2. Draggable Circular Floating Bubble — place cleanly to the left of TriageDrawer near bottom
            Canvas.ForceUpdateCanvases();
            Vector2 cSize = _rootCanvasRect.rect.size;
            float bx = cSize.x * 0.5f - 540f;
            float by = -cSize.y * 0.5f + 72f;

            var bubbleGo = new GameObject("FloatingAIBubble", typeof(RectTransform));
            bubbleGo.transform.SetParent(_rootCanvasRect, false);
            var bRt = bubbleGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f);
            bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(bx, by);
            bRt.sizeDelta = new Vector2(82f, 82f);

            var shadow = bubbleGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var bgImg = bubbleGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = RuntimeUISprites.Circle;
            bgImg.color = TriagePalette.UiAccentTeal;

            // Outer animated pulse ring
            var ringGo = new GameObject("PulseRing", typeof(RectTransform));
            ringGo.transform.SetParent(bubbleGo.transform, false);
            var ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = new Vector2(-8f, -8f);
            ringRt.offsetMax = new Vector2(8f, 8f);
            var ringImg = ringGo.AddComponent<UnityEngine.UI.Image>();
            ringImg.sprite = RuntimeUISprites.CircleRing;
            ringImg.color = new Color(TriagePalette.UiAccentSky.r, TriagePalette.UiAccentSky.g, TriagePalette.UiAccentSky.b, 0.65f);
            ringImg.raycastTarget = false;

            var bubbleLbl = CreateText("BubbleIconText", bubbleGo.transform, "AI\n问诊", 19, FontStyles.Bold, Color.white);
            bubbleLbl.alignment = TextAlignmentOptions.Center;
            bubbleLbl.raycastTarget = false;
            var lblRt = bubbleLbl.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;

            _aiBubble = bubbleGo.AddComponent<DraggableAssistantBubble>();
            _aiBubble.Setup(drawerRt, _rootCanvasRect, ringRt);

            RefreshAIProviderBadge();
        }

        private void BuildAISettingsView(Transform drawerParent)
        {
            _settingsViewRoot = new GameObject("SettingsView", typeof(RectTransform));
            _settingsViewRoot.transform.SetParent(drawerParent, false);
            var svRt = _settingsViewRoot.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero;
            svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(14f, 12f);
            svRt.offsetMax = new Vector2(-14f, -64f);

            var (scroll, content) = CreateScrollView("SettingsScroll", _settingsViewRoot.transform, Vector2.zero, Vector2.zero);
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(4, 8, 6, 10);

            var intro = CreateText("CfgIntro", content, "自定义大模型 API（兼容 DeepSeek / OpenAI / 本地 Ollama）", 15, FontStyles.Bold, TriagePalette.UiAccentSky);
            SetLayoutElement(intro.gameObject, prefH: 26f);

            // One-click presets row
            var presetRow = CreateHorizontalRow("PresetRow", content, 32f, 6f);
            CreatePillButton("PresetDeepSeek", presetRow.transform, "DeepSeek", TriagePalette.UiCardHover, 0f, 32f, () =>
            {
                _endpointInput.text = "https://api.deepseek.com/chat/completions";
                _modelInput.text = "deepseek-chat";
                _settingsStatusText.text = "已填入 DeepSeek 官方配置，请填写您的 API Key 后保存。";
            }, flexW: 1f, fontSize: 13);
            CreatePillButton("PresetR1", presetRow.transform, "DeepSeek-R1", TriagePalette.UiCardHover, 0f, 32f, () =>
            {
                _endpointInput.text = "https://api.deepseek.com/chat/completions";
                _modelInput.text = "deepseek-reasoner";
                _settingsStatusText.text = "已填入 DeepSeek-R1 配置，请填写您的 API Key 后保存。";
            }, flexW: 1f, fontSize: 13);
            CreatePillButton("PresetOpenAI", presetRow.transform, "OpenAI", TriagePalette.UiCardHover, 0f, 32f, () =>
            {
                _endpointInput.text = "https://api.openai.com/v1/chat/completions";
                _modelInput.text = "gpt-4o-mini";
                _settingsStatusText.text = "已填入 OpenAI 标准配置。";
            }, flexW: 1f, fontSize: 13);
            CreatePillButton("PresetOllama", presetRow.transform, "Ollama", TriagePalette.UiCardHover, 0f, 32f, () =>
            {
                _endpointInput.text = "http://localhost:11434/v1/chat/completions";
                _modelInput.text = "qwen2.5:7b";
                _settingsStatusText.text = "已填入本地 Ollama 配置（无需 API Key）。";
            }, flexW: 1f, fontSize: 13);

            SetLayoutElement(CreateText("LblUrl", content, "API 接口地址 (Endpoint URL)：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary).gameObject, prefH: 20f);
            _endpointInput = CreateInputField("EndpointInput", content, "https://api.deepseek.com/chat/completions", 40f, false);

            SetLayoutElement(CreateText("LblKey", content, "API Key：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary).gameObject, prefH: 20f);
            var keyRow = CreateHorizontalRow("KeyRow", content, 40f, 6f);
            _apiKeyInput = CreateInputField("ApiKeyInput", keyRow.transform, "sk-xxxxxxxxxxxxxxxxxxxxxxxx", 40f, false);
            SetLayoutElement(_apiKeyInput.gameObject, flexW: 1f, prefH: 40f);
            _apiKeyInput.contentType = TMP_InputField.ContentType.Password;
            TextMeshProUGUI toggleKeyTxt = null;
            var toggleKeyBtn = CreatePillButton("ToggleKeyBtn", keyRow.transform, "显示", TriagePalette.UiCardHover, 58f, 40f, () =>
            {
                bool isPwd = _apiKeyInput.contentType == TMP_InputField.ContentType.Password;
                _apiKeyInput.contentType = isPwd ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
                _apiKeyInput.ForceLabelUpdate();
                if (toggleKeyTxt != null) toggleKeyTxt.text = isPwd ? "隐藏" : "显示";
            }, fontSize: 13);
            toggleKeyTxt = toggleKeyBtn.GetComponentInChildren<TextMeshProUGUI>();

            SetLayoutElement(CreateText("LblModel", content, "模型名称 (Model)：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary).gameObject, prefH: 20f);
            _modelInput = CreateInputField("ModelInput", content, "deepseek-chat", 40f, false);

            SetLayoutElement(CreateText("LblSys", content, "系统角色提示词 (System Prompt)：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary).gameObject, prefH: 20f);
            _systemPromptInput = CreateInputField("SysPromptInput", content, "自定义医疗导诊助手系统提示词...", 96f, true);

            _settingsStatusText = CreateText("CfgStatus", content, "提示：配置将安全保存在本机，不会上传第三方。", 13, FontStyles.Normal, TriagePalette.UiTextSecondary);

            var btnRow = CreateHorizontalRow("CfgBtnRow", content, 40f, 8f);
            CreatePillButton("TestApiBtn", btnRow.transform, "测试连通性", TriagePalette.UiCardHover, 0f, 38f, OnClickTestAPI, flexW: 1f, fontSize: 14);
            CreatePillButton("SaveApiBtn", btnRow.transform, "保存并返回对话", TriagePalette.UiAccentTeal, 0f, 38f, OnClickSaveAPI, flexW: 1f, fontSize: 14, bold: true);

            _settingsViewRoot.SetActive(false);
        }

        // =========================================================================
        // EVENT HANDLERS & STATE SYNC
        // =========================================================================
        private void HandleRegionChanged(BodyRegionId? regionId)
        {
            if (!regionId.HasValue)
            {
                RefreshOverviewUI();
                return;
            }

            var region = AnatomyDatabase.GetRegion(regionId.Value);
            cameraController?.FocusOnRegion(region);

            _breadcrumbText.text = $"当前定位：{region.displayName}（已分层展开，点击精细部位）";
            _explodedRegionHeader.text = $"{region.displayName} · 分层结构";
            _explodedLayerPanel.SetActive(true);

            PopulateExplodedLayerCards(regionId.Value);
        }

        private void HandlePartSelected(AnatomicalPartInfo part)
        {
            if (part == null)
            {
                RefreshOverviewUI();
                return;
            }

            var region = AnatomyDatabase.GetRegion(part.regionId);
            _breadcrumbText.text = $"当前定位：{region.displayName} > {part.displayName}";
            _selectedRegionBadge.text = $"STEP 1 · {region.displayName} · {GetLayerChineseName(part.layer)}";
            _selectedPartTitle.text = part.displayName;
            _selectedPartDesc.text = part.description;

            PopulateExplodedLayerCards(part.regionId);
            PopulateSymptomChips(part);
            _resultCardRoot.SetActive(false);
            _lastResult = null;
            RebuildParentLayouts(_symptomChipContainer);
        }

        private void HandlePartHovered(AnatomicalPartInfo hovered)
        {
            if (hovered == null)
            {
                _hoverTipText.text = bodyController != null && bodyController.ExpandedRegion.HasValue
                    ? "已分层展开：点击精细器官/骨骼定位症状 · 右键拖拽旋转视角"
                    : "操作提示：左/右键拖拽旋转 · 滚轮缩放 · 点击任意人体部位分层展开";
                return;
            }

            var region = AnatomyDatabase.GetRegion(hovered.regionId);
            bool expanded = bodyController != null && bodyController.ExpandedRegion == hovered.regionId;
            _hoverTipText.text = expanded
                ? $"精细部位：{hovered.displayName}（点击选定此位置）"
                : $"人体区域：{region.displayName} · {hovered.displayName}（点击分层展开）";
        }

        private void RefreshOverviewUI()
        {
            _breadcrumbText.text = "当前视角：全身总览（点击任意人体部位分层展开）";
            _explodedLayerPanel.SetActive(false);
            _selectedRegionBadge.text = "STEP 1 · 部位精确定位";
            _selectedPartTitle.text = "请点击左侧 3D 人体模型选择不适部位";
            _selectedPartDesc.text = "点击头部、胸部、腹部、脊柱或四肢后，该部位将自动分层展开（表层皮肤、骨骼支架、深层脏器），便于精细选点。";
            ClearChildren(_symptomChipContainer);
            _selectedSymptoms.Clear();
            _symptomBtnImages.Clear();
            _resultCardRoot.SetActive(false);
            _lastResult = null;
        }

        private void PopulateExplodedLayerCards(BodyRegionId regionId)
        {
            ClearChildren(_explodedLayerListRoot);
            var parts = AnatomyDatabase.GetPartsInRegion(regionId);
            foreach (var part in parts)
            {
                bool isSel = bodyController != null && bodyController.SelectedPart != null && bodyController.SelectedPart.partId == part.partId;
                Color bg = isSel ? TriagePalette.UiAccentTeal : TriagePalette.UiCard;
                string tag = GetLayerShortTag(part.layer);
                var pCapture = part;
                CreatePillButton($"LayerItem_{part.partId}", _explodedLayerListRoot,
                    $"[{tag}] {part.displayName}", bg, 0f, 36f, () =>
                    {
                        bodyController?.SelectPartById(pCapture.partId);
                    }, flexW: 1f, fontSize: 14, alignLeft: true);
            }
            RebuildParentLayouts(_explodedLayerListRoot);
        }

        private void PopulateSymptomChips(AnatomicalPartInfo part)
        {
            ClearChildren(_symptomChipContainer);
            _selectedSymptoms.Clear();
            _symptomBtnImages.Clear();

            if (part == null || part.symptoms == null) return;
            foreach (var sym in part.symptoms)
            {
                var symCapture = sym;
                string prefix = sym.isRedFlag ? "[急] " : "+ ";
                var btn = CreatePillButton($"Sym_{sym.label}", _symptomChipContainer,
                    prefix + sym.label, TriagePalette.UiInputBg, 0f, 38f, () => ToggleSymptomChip(symCapture),
                    flexW: 1f, fontSize: 14, alignLeft: true);
                _symptomBtnImages[symCapture] = btn.GetComponent<UnityEngine.UI.Image>();
            }
            RebuildParentLayouts(_symptomChipContainer);
        }

        private void ToggleSymptomChip(SymptomOption sym)
        {
            if (_selectedSymptoms.Contains(sym))
                _selectedSymptoms.Remove(sym);
            else
                _selectedSymptoms.Add(sym);

            if (_symptomBtnImages.TryGetValue(sym, out var img) && img != null)
            {
                bool active = _selectedSymptoms.Contains(sym);
                img.color = active
                    ? (sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal)
                    : TriagePalette.UiInputBg;
            }
        }

        private void RunTriageEvaluation()
        {
            var part = bodyController != null ? bodyController.SelectedPart : null;
            string customText = _customSymptomInput != null ? _customSymptomInput.text : "";

            if (part == null && string.IsNullOrWhiteSpace(customText))
            {
                _resultCardRoot.SetActive(true);
                _urgencyBannerBg.color = TriagePalette.UrgencyPrompt;
                _urgencyBannerText.text = "请先在左侧人体模型点击部位，或在上方输入框填写症状";
                _primaryDeptText.text = "待定位部位 / 症状";
                _secondaryDeptText.text = "";
                _reasoningText.text = "";
                _prepAdviceText.text = "";
                return;
            }

            var selectedList = new List<SymptomOption>(_selectedSymptoms);
            _lastResult = TriageEngine.Evaluate(
                part,
                selectedList,
                customText,
                _severityLevel,
                DurationLabels[_durationIndex]);

            _resultCardRoot.SetActive(true);
            _urgencyBannerBg.color = _lastResult.urgency switch
            {
                TriageUrgency.Emergency => TriagePalette.UrgencyEmergency,
                TriageUrgency.Prompt => TriagePalette.UrgencyPrompt,
                _ => TriagePalette.UrgencyRoutine
            };
            _urgencyBannerText.text = _lastResult.urgencyLabel;
            _primaryDeptText.text = _lastResult.primaryDepartment;
            _secondaryDeptText.text = _lastResult.secondaryDepartments.Count > 0
                ? $"备选关联科室：{string.Join("  /  ", _lastResult.secondaryDepartments)}"
                : "暂无额外备选科室";
            _reasoningText.text = $"分诊依据：{_lastResult.reasoning}";
            _prepAdviceText.text = $"就诊准备：{_lastResult.prepAdvice}";
            RebuildParentLayouts(_resultCardRoot.transform);
        }

        private string BuildClinicalContextSummary()
        {
            var sb = new StringBuilder();
            var part = bodyController != null ? bodyController.SelectedPart : null;
            if (part != null)
            {
                var region = AnatomyDatabase.GetRegion(part.regionId);
                sb.AppendLine($"- 部位大区：{region.displayName}");
                sb.AppendLine($"- 精细位置：{part.displayName}（{part.englishName}）");
            }
            if (_selectedSymptoms.Count > 0)
            {
                var names = new List<string>();
                foreach (var s in _selectedSymptoms) names.Add(s.label);
                sb.AppendLine($"- 勾选症状：{string.Join("、", names)}");
            }
            if (_customSymptomInput != null && !string.IsNullOrWhiteSpace(_customSymptomInput.text))
                sb.AppendLine($"- 补充自述：{_customSymptomInput.text.Trim()}");

            sb.AppendLine($"- 严重程度：{SeverityLabels[_severityLevel]}；持续时间：{DurationLabels[_durationIndex]}");
            if (_lastResult != null)
                sb.AppendLine($"- 本地分诊初筛推荐科室：{_lastResult.primaryDepartment}（{_lastResult.urgencyLabel}）");

            return sb.ToString();
        }

        private void SendCurrentContextToAI()
        {
            if (!_aiBubble.IsExpanded)
                _aiBubble.SetExpanded(true);

            if (_settingsViewRoot.activeSelf)
                ToggleAISettingsView();

            string ctx = BuildClinicalContextSummary();
            if (string.IsNullOrWhiteSpace(ctx))
            {
                AppendChatBubble(false, "您还没有在3D人体模型上选择部位或填写症状，也可以直接告诉我您的身体哪里不舒服。");
                return;
            }

            SubmitAIMessage("请根据我目前选中的部位和症状，给我一份就诊科室建议和注意事项。");
        }

        // =========================================================================
        // AI ASSISTANT CHAT & SETTINGS
        // =========================================================================
        private void AddWelcomeAIMessage()
        {
            AppendChatBubble(false,
                "您好！我是您的智能导诊助手。\n" +
                "• 您可以点击并拖动我的圆形图标到屏幕任意位置。\n" +
                "• 选中3D人体部位和症状后，点“发送病情给AI”即可获得详细就医建议。\n" +
                "• 点击右上角【API设置】可接入 DeepSeek 或任意兼容接口。");
        }

        private void OnClickSendChat()
        {
            if (_chatInput == null) return;
            string text = _chatInput.text;
            if (string.IsNullOrWhiteSpace(text)) return;
            _chatInput.text = "";
            SubmitAIMessage(text.Trim());
        }

        private void SubmitAIMessage(string message)
        {
            if (aiClient == null) return;
            if (aiClient.IsRequestInFlight)
            {
                AppendChatBubble(false, "正在等待上一条回复，请稍候...");
                return;
            }

            AppendChatBubble(true, message);
            var thinkingBubble = AppendChatBubble(false, "正在思考并分析导诊建议...");

            if (_chatSendBtn != null) _chatSendBtn.interactable = false;

            aiClient.SendUserMessage(message, BuildClinicalContextSummary(), (ok, reply) =>
            {
                if (_chatSendBtn != null) _chatSendBtn.interactable = true;
                if (thinkingBubble != null)
                    Destroy(thinkingBubble);
                AppendChatBubble(false, ok ? reply : $"[请求提示] {reply}");
            });
        }

        private GameObject AppendChatBubble(bool isUser, string text)
        {
            var row = new GameObject(isUser ? "UserMsg" : "AIMsg", typeof(RectTransform));
            row.transform.SetParent(_chatContentRect, false);
            var rHlg = row.AddComponent<HorizontalLayoutGroup>();
            rHlg.padding = isUser ? new RectOffset(46, 4, 2, 2) : new RectOffset(4, 46, 2, 2);
            rHlg.childControlWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childForceExpandHeight = false;

            var card = CreatePanel("Bubble", row.transform,
                isUser ? TriagePalette.ChatUserBubble : TriagePalette.ChatAiBubble, false);
            var cVlg = card.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(12, 12, 9, 9);
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            var msgTmp = CreateText("MsgText", card.transform, text, 14, FontStyles.Normal, Color.white);
            msgTmp.textWrappingMode = TextWrappingModes.Normal;

            RebuildParentLayouts(row.transform);
            if (_chatScrollRect != null)
                _chatScrollRect.verticalNormalizedPosition = 0f;

            return row;
        }

        private void ToggleAISettingsView()
        {
            bool showSettings = !_settingsViewRoot.activeSelf;
            _settingsViewRoot.SetActive(showSettings);
            _chatViewRoot.SetActive(!showSettings);

            if (showSettings && aiClient != null)
            {
                _endpointInput.text = aiClient.Config.endpointUrl;
                _apiKeyInput.text = aiClient.Config.apiKey;
                _modelInput.text = aiClient.Config.modelName;
                _systemPromptInput.text = aiClient.Config.systemPrompt;
            }
        }

        private void ApplySettingsInputsToClient()
        {
            if (aiClient == null) return;
            var cfg = new AIConfig
            {
                endpointUrl = _endpointInput.text,
                apiKey = _apiKeyInput.text,
                modelName = _modelInput.text,
                systemPrompt = _systemPromptInput.text,
                temperature = aiClient.Config.temperature
            };
            aiClient.SaveConfig(cfg);
            RefreshAIProviderBadge();
        }

        private void OnClickTestAPI()
        {
            ApplySettingsInputsToClient();
            _settingsStatusText.color = TriagePalette.UiAccentSky;
            _settingsStatusText.text = "正在测试接口连通性...";
            RebuildParentLayouts(_settingsStatusText.transform);
            aiClient.TestConnection((ok, msg) =>
            {
                _settingsStatusText.color = ok ? TriagePalette.UrgencyRoutine : TriagePalette.UrgencyEmergency;
                _settingsStatusText.text = msg;
                RebuildParentLayouts(_settingsStatusText.transform);
            });
        }

        private void OnClickSaveAPI()
        {
            ApplySettingsInputsToClient();
            _settingsStatusText.color = TriagePalette.UrgencyRoutine;
            _settingsStatusText.text = "配置已保存。";
            ToggleAISettingsView();
        }

        private void RefreshAIProviderBadge()
        {
            if (_aiProviderBadge == null || aiClient == null) return;
            if (!aiClient.HasValidApiKey() && !aiClient.Config.endpointUrl.Contains("localhost"))
            {
                _aiProviderBadge.text = "本地预问诊";
                _aiProviderBadge.color = TriagePalette.UiTextSecondary;
            }
            else
            {
                _aiProviderBadge.text = string.IsNullOrWhiteSpace(aiClient.Config.modelName)
                    ? "自定义API"
                    : aiClient.Config.modelName;
                _aiProviderBadge.color = TriagePalette.UiAccentTealHover;
            }
        }

        // =========================================================================
        // UI HELPER BUILDERS
        // =========================================================================
        private void UpdateLayerFilterVisuals(int activeIndex)
        {
            for (int i = 0; i < _layerFilterBgs.Count; i++)
            {
                if (_layerFilterBgs[i] != null)
                    _layerFilterBgs[i].color = i == activeIndex ? TriagePalette.UiAccentTeal : TriagePalette.UiCard;
            }
        }

        private static void RefreshSegmentButtons(List<UnityEngine.UI.Button> buttons, int activeIdx)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                var img = buttons[i].GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                    img.color = i == activeIdx ? TriagePalette.UiAccentTeal : TriagePalette.UiInputBg;
            }
        }

        private GameObject CreatePanel(string name, Transform parent, Color color, bool withBorder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = RuntimeUISprites.RoundedRect;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;

            if (withBorder)
            {
                var ol = go.AddComponent<UnityEngine.UI.Outline>();
                ol.effectColor = new Color(TriagePalette.UiBorder.r, TriagePalette.UiBorder.g, TriagePalette.UiBorder.b, 0.85f);
                ol.effectDistance = new Vector2(1.2f, -1.2f);
            }
            return go;
        }

        private UnityEngine.UI.Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string content, float size, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (uiFont != null) tmp.font = uiFont;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private UnityEngine.UI.Button CreatePillButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            float width,
            float height,
            Action onClick,
            float flexW = 0f,
            int fontSize = 14,
            bool bold = false,
            bool alignLeft = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = RuntimeUISprites.RoundedRect;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cols = btn.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cols.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cols;
            btn.onClick.AddListener(() => onClick?.Invoke());

            SetLayoutElement(go, prefW: width > 0 ? width : -1f, prefH: height, flexW: flexW > 0 ? flexW : -1f);

            var txt = CreateText("Label", go.transform, label, fontSize, bold ? FontStyles.Bold : FontStyles.Normal, Color.white);
            txt.alignment = alignLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            var tRt = txt.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(alignLeft ? 12f : 6f, 2f);
            tRt.offsetMax = new Vector2(alignLeft ? -10f : -6f, -2f);

            return btn;
        }

        private TMP_InputField CreateInputField(string name, Transform parent, string placeholder, float height, bool multiLine)
        {
            var go = CreatePanel(name, parent, TriagePalette.UiInputBg, true);
            SetLayoutElement(go, prefH: height);

            var viewport = new GameObject("Text Area", typeof(RectTransform));
            viewport.transform.SetParent(go.transform, false);
            viewport.AddComponent<RectMask2D>();
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(10f, 6f);
            vpRt.offsetMax = new Vector2(-10f, -6f);

            var ph = CreateText("Placeholder", viewport.transform, placeholder, 14, FontStyles.Normal, TriagePalette.UiTextMuted);
            ph.alignment = multiLine ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            var phRt = ph.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = Vector2.zero;
            phRt.offsetMax = Vector2.zero;

            var txt = CreateText("Text", viewport.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextPrimary);
            txt.alignment = multiLine ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            var tRt = txt.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            var input = go.AddComponent<TMP_InputField>();
            input.textViewport = vpRt;
            input.textComponent = txt;
            input.placeholder = ph;
            input.lineType = multiLine ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            if (uiFont != null) input.fontAsset = uiFont;

            return input;
        }

        private (UnityEngine.UI.ScrollRect, RectTransform) CreateScrollView(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
        {
            var svGo = new GameObject(name, typeof(RectTransform));
            svGo.transform.SetParent(parent, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero;
            svRt.anchorMax = Vector2.one;
            svRt.offsetMin = offsetMin;
            svRt.offsetMax = offsetMax;

            var scroll = svGo.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 28f;

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svGo.transform, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;
            var vpImg = vpGo.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f); // Receives drag/wheel events inside Viewport
            vpGo.AddComponent<RectMask2D>();

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpGo.transform, false);
            var cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0f, 0f);

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = cRt;

            return (scroll, cRt);
        }

        private static void RebuildParentLayouts(Transform leaf)
        {
            Canvas.ForceUpdateCanvases();
            Transform cur = leaf;
            for (int i = 0; i < 4 && cur != null; i++)
            {
                if (cur is RectTransform rt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                cur = cur.parent;
            }
            Canvas.ForceUpdateCanvases();
        }

        private static GameObject CreateHorizontalRow(string name, Transform parent, float height, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            SetLayoutElement(go, prefH: height);
            return go;
        }

        private static LayoutElement SetLayoutElement(GameObject go, float prefW = -1f, float prefH = -1f, float flexW = -1f)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (prefW >= 0f) le.preferredWidth = prefW;
            if (prefH >= 0f) le.preferredHeight = prefH;
            if (flexW >= 0f) le.flexibleWidth = flexW;
            return le;
        }

        private static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
        }

        private static string GetLayerChineseName(AnatomyLayerType layer) => layer switch
        {
            AnatomyLayerType.SurfaceSkin => "表层皮肤与浅表组织",
            AnatomyLayerType.Skeletal => "骨骼与支架层",
            AnatomyLayerType.DeepOrgan => "深层脏器 / 精细结构",
            _ => "解剖结构"
        };

        private static string GetLayerShortTag(AnatomyLayerType layer) => layer switch
        {
            AnatomyLayerType.SurfaceSkin => "表层",
            AnatomyLayerType.Skeletal => "骨骼",
            AnatomyLayerType.DeepOrgan => "深层",
            _ => "部位"
        };
    }
}
