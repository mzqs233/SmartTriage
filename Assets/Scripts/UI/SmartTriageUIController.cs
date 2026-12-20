using System;
using System.Collections.Generic;
using System.Text;
using SmartTriage.AI;
using SmartTriage.Anatomy;
using SmartTriage.Cam;
using SmartTriage.Core;
using SmartTriage.Data;
using SmartTriage.Hospital;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmartTriage.UI
{
    /// <summary>
    /// Calm Mint-Teal & Warm Clinical White uGUI interface adapted for both touchscreen kiosks/tablets
    /// and desktop workstations: minimal top header with 3-step clinical stepper, left floating vertical
    /// view/layer/zoom dock, touch-sized right full-height triage panel with sticky CTA footer, and
    /// draggable floating AI consultation capsule.
    /// </summary>
    public class SmartTriageUIController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private AnatomyBodyController bodyController;
        [SerializeField] private TriageCameraController cameraController;
        [SerializeField] private CustomAIClient aiClient;
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private TMP_FontAsset enUiFont;
        private TMP_FontAsset ActiveFont => AppLocalization.IsEnglish && enUiFont != null ? enUiFont : uiFont;

        // Top Bar & 3-Step Clinical Stepper + Gender/Language Toggles
        private readonly UnityEngine.UI.Image[] _stepCircles = new UnityEngine.UI.Image[3];
        private readonly TextMeshProUGUI[] _stepNumbers = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _stepLabels = new TextMeshProUGUI[3];
        private readonly UnityEngine.UI.Image[] _stepConnectors = new UnityEngine.UI.Image[2];
        private readonly List<StyledButtonRef> _genderBtns = new List<StyledButtonRef>();
        private readonly List<StyledButtonRef> _langBtns = new List<StyledButtonRef>();
        private readonly List<Action> _localizedRefreshers = new List<Action>();
        private readonly Dictionary<string, TextMeshProUGUI> _modalSiblingRoomTexts = new Dictionary<string, TextMeshProUGUI>();
        private bool _modalDeptIsEmergency;

        // Right Drawer Dual Mode: Smart Triage vs Medical Science
        private enum RightPanelMode { Triage, Science }
        private RightPanelMode _panelMode = RightPanelMode.Triage;
        private StyledButtonRef _tabTriageBtn;
        private StyledButtonRef _tabScienceBtn;
        private GameObject _triageFooter;
        private UnityEngine.UI.ScrollRect _scienceScrollRect;
        private RectTransform _scienceContentRect;
        private GameObject _scienceFooter;
        private int _selectedQuizAnswer = -1;
        private string _lastQuizPartId = "";

        // Interactive 4-Step Onboarding Walkthrough
        private GameObject _onboardingOverlay;
        private readonly UnityEngine.UI.Image[] _onboardDots = new UnityEngine.UI.Image[4];
        private TextMeshProUGUI _onboardStepBadge;
        private TextMeshProUGUI _onboardTitle;
        private TextMeshProUGUI _onboardBody;
        private StyledButtonRef _onboardPrevBtn;
        private StyledButtonRef _onboardNextBtn;
        private StyledButtonRef _onboardScienceShortcutBtn;
        private int _onboardStepIndex;
        private bool _hasAutoShownGuide;

        // Left Vertical Control Dock
        private readonly List<StyledButtonRef> _viewPresetBtns = new List<StyledButtonRef>();
        private readonly List<StyledButtonRef> _layerFilterBtns = new List<StyledButtonRef>();

        // Bottom-Left Tooltip & Exploded Layer Navigator
        private TextMeshProUGUI _hoverTipText;
        private GameObject _explodedLayerPanel;
        private Transform _explodedLayerListRoot;
        private TextMeshProUGUI _explodedRegionHeader;

        // Right Triage Panel
        private UnityEngine.UI.ScrollRect _triageScrollRect;
        private TextMeshProUGUI _selectedRegionTag;
        private TextMeshProUGUI _selectedPartTitle;
        private TextMeshProUGUI _selectedPartDesc;
        private readonly Dictionary<BodyRegionId, StyledButtonRef> _quickRegionBtns = new Dictionary<BodyRegionId, StyledButtonRef>();
        private Transform _symptomChipContainer;
        private TMP_InputField _customSymptomInput;
        private readonly List<StyledButtonRef> _severityBtns = new List<StyledButtonRef>();
        private readonly List<StyledButtonRef> _durationBtns = new List<StyledButtonRef>();
        private GameObject _resultCardRoot;
        private UnityEngine.UI.Image _urgencyBannerBg;
        private TextMeshProUGUI _urgencyBannerText;
        private TextMeshProUGUI _primaryDeptText;
        private TextMeshProUGUI _secondaryDeptText;
        private TextMeshProUGUI _reasoningText;
        private TextMeshProUGUI _prepAdviceText;

        // AI Assistant Capsule & Drawer
        private DraggableAssistantBubble _aiBubble;
        private TextMeshProUGUI _aiProviderBadge;
        private GameObject _chatViewRoot;
        private GameObject _settingsViewRoot;
        private UnityEngine.UI.ScrollRect _chatScrollRect;
        private RectTransform _chatContentRect;
        private TMP_InputField _chatInput;
        private UnityEngine.UI.Button _chatSendBtn;
        private TMP_InputField _endpointInput;
        private TMP_InputField _apiKeyInput;
        private TMP_InputField _modelInput;
        private TMP_InputField _systemPromptInput;
        private TextMeshProUGUI _settingsStatusText;

        // Runtime Triage State
        private readonly HashSet<SymptomOption> _selectedSymptoms = new HashSet<SymptomOption>();
        private readonly Dictionary<SymptomOption, StyledButtonRef> _symptomBtnRefs = new Dictionary<SymptomOption, StyledButtonRef>();
        private int _severityLevel = 1;
        private int _durationIndex = 0;
        private TriageResult _lastResult;

        // Triage Result Modal Popup & 3D Virtual Hospital Map
        private Hospital3DMapController _hospitalMap;
        private GameObject _triageModalOverlay;
        private UnityEngine.UI.Image _modalUrgencyBg;
        private TextMeshProUGUI _modalUrgencyText;
        private TextMeshProUGUI _modalPrimaryDeptText;
        private TextMeshProUGUI _modalFloorRoomText;
        private TextMeshProUGUI _modalZoneDeptText;
        private TextMeshProUGUI _modalRouteHintText;
        private Transform _modalDeptSwitchRoot;
        private TextMeshProUGUI _modalReasoningText;
        private TextMeshProUGUI _modalPrepText;
        private RawImage _modalMapRawImage;
        private RectTransform _modalMapViewportRt;
        private RectTransform _modalRoomPinRt;
        private UnityEngine.UI.Image _modalRoomPinBg;
        private TextMeshProUGUI _modalRoomPinText;
        private RectTransform _modalEntrancePinRt;
        private RectTransform _modalElevatorPinRt;
        private readonly Dictionary<string, RectTransform> _modalSiblingRoomTags = new Dictionary<string, RectTransform>();
        private readonly List<StyledButtonRef> _modalFloorBtns = new List<StyledButtonRef>();
        private readonly List<StyledButtonRef> _modalDeptSwitchBtns = new List<StyledButtonRef>();
        private readonly List<bool> _modalDeptSwitchIsEmergency = new List<bool>();
        private HospitalRoomInfo _modalActiveRoom;

        private RectTransform _rootCanvasRect;

        private const float TopBarHeight = 76f;
        private const float RightDrawerWidth = 512f;

        private class StyledButtonRef
        {
            public UnityEngine.UI.Button Button;
            public UnityEngine.UI.Image Background;
            public UnityEngine.UI.Image Border;
            public TextMeshProUGUI Label;
        }

        public void BindRuntimeReferences(
            AnatomyBodyController body,
            TriageCameraController cam,
            CustomAIClient client,
            TMP_FontAsset font,
            TMP_FontAsset englishFont = null)
        {
            bodyController = body;
            cameraController = cam;
            aiClient = client;
            uiFont = font;
            enUiFont = englishFont;
        }

        private void Start()
        {
            if (bodyController == null) bodyController = FindAnyObjectByType<AnatomyBodyController>();
            if (cameraController == null) cameraController = FindAnyObjectByType<TriageCameraController>();
            if (aiClient == null) aiClient = FindAnyObjectByType<CustomAIClient>();

            if (uiFont == null && TMP_Settings.defaultFontAsset != null)
                uiFont = TMP_Settings.defaultFontAsset;

            // Touch-friendly drag threshold so finger taps inside ScrollRects reliably click buttons
            if (EventSystem.current != null && EventSystem.current.pixelDragThreshold < 20)
                EventSystem.current.pixelDragThreshold = 20;

            // Ensure bright calm clinical backdrop at runtime even if scene was loaded before rebuild
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = TriagePalette.VoidNavy;
            }

            BuildCanvasHierarchy();
            SubscribeEvents();
            RefreshOverviewUI();
            AddWelcomeAIMessage();
            if (!_hasAutoShownGuide)
            {
                _hasAutoShownGuide = true;
                OpenOnboardingGuide(0);
            }
        }

        private void OnDestroy()
        {
            if (bodyController != null)
            {
                bodyController.OnRegionChanged -= HandleRegionChanged;
                bodyController.OnPartSelected -= HandlePartSelected;
                bodyController.OnPartHovered -= HandlePartHovered;
                bodyController.OnGenderChanged -= HandleGenderChanged;
            }
            AppLocalization.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void SubscribeEvents()
        {
            if (bodyController != null)
            {
                bodyController.OnRegionChanged += HandleRegionChanged;
                bodyController.OnPartSelected += HandlePartSelected;
                bodyController.OnPartHovered += HandlePartHovered;
                bodyController.OnGenderChanged += HandleGenderChanged;
            }
            AppLocalization.OnLanguageChanged += HandleLanguageChanged;
        }

        // =========================================================================
        // HIERARCHY CONSTRUCTION (CALM MINT-TEAL & WARM CLINICAL WHITE + TOUCH)
        // =========================================================================
        private void BuildCanvasHierarchy()
        {
            var existingCanvas = GetComponent<Canvas>();
            if (existingCanvas == null)
                existingCanvas = gameObject.AddComponent<Canvas>();
            existingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            existingCanvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            _rootCanvasRect = GetComponent<RectTransform>();
            _localizedRefreshers.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildTopBar();
            BuildLeftControlDock();
            BuildBottomLeftOverlay();
            BuildRightTriageDrawer();
            BuildFloatingAIAssistant();
            BuildTriageResultModal();
            BuildOnboardingGuide();
        }

        private void Update()
        {
            UpdateModalMapFloatingPins();
        }

        private void BuildTopBar()
        {
            var bar = new GameObject("TopBar", typeof(RectTransform));
            bar.transform.SetParent(_rootCanvasRect, false);
            var barImg = bar.AddComponent<UnityEngine.UI.Image>();
            barImg.color = TriagePalette.UiSurface;

            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, TopBarHeight);

            // Subtle hairline bottom border
            var bottomLine = CreateImage("TopBarDivider", bar.transform, TriagePalette.UiBorder);
            var blRt = bottomLine.GetComponent<RectTransform>();
            blRt.anchorMin = new Vector2(0f, 0f);
            blRt.anchorMax = new Vector2(1f, 0f);
            blRt.pivot = new Vector2(0.5f, 0f);
            blRt.anchoredPosition = Vector2.zero;
            blRt.sizeDelta = new Vector2(0f, 1.5f);

            // Left Brand Group (Medical Cross Emblem + App Title)
            var brandGo = new GameObject("BrandGroup", typeof(RectTransform));
            brandGo.transform.SetParent(bar.transform, false);
            var bRt = brandGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(22f, 0f);
            bRt.sizeDelta = new Vector2(420f, 52f);

            var bHlg = brandGo.AddComponent<HorizontalLayoutGroup>();
            bHlg.spacing = 12f;
            bHlg.childAlignment = TextAnchor.MiddleLeft;
            bHlg.childControlWidth = true;
            bHlg.childControlHeight = true;
            bHlg.childForceExpandWidth = false;
            bHlg.childForceExpandHeight = false;

            var iconBg = new GameObject("BrandIconBg", typeof(RectTransform));
            iconBg.transform.SetParent(brandGo.transform, false);
            var iconBgImg = iconBg.AddComponent<UnityEngine.UI.Image>();
            iconBgImg.sprite = RuntimeUISprites.RoundedRect;
            iconBgImg.type = UnityEngine.UI.Image.Type.Sliced;
            iconBgImg.color = TriagePalette.UiAccentTealSoft;
            iconBgImg.raycastTarget = false;
            SetLayoutElement(iconBg, prefW: 42f, prefH: 42f);

            var crossGo = new GameObject("MedicalCross", typeof(RectTransform));
            crossGo.transform.SetParent(iconBg.transform, false);
            var crossImg = crossGo.AddComponent<UnityEngine.UI.Image>();
            crossImg.sprite = RuntimeUISprites.MedicalCrossIcon;
            crossImg.color = TriagePalette.UiAccentTeal;
            crossImg.raycastTarget = false;
            var crossRt = crossGo.GetComponent<RectTransform>();
            crossRt.anchorMin = Vector2.zero;
            crossRt.anchorMax = Vector2.one;
            crossRt.offsetMin = new Vector2(6f, 6f);
            crossRt.offsetMax = new Vector2(-6f, -6f);

            var title = CreateText("AppTitle", brandGo.transform, "交互式人体科普和智能导诊系统", 19, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(title, "交互式人体科普和智能导诊系统", "Interactive Anatomy & Smart Triage");
            title.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(title.gameObject, prefW: 360f, prefH: 42f);

            // Center 3-Step Clinical Stepper
            var stepperGo = new GameObject("ClinicalStepper", typeof(RectTransform));
            stepperGo.transform.SetParent(bar.transform, false);
            var sRt = stepperGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(-62f, 0f);
            sRt.sizeDelta = new Vector2(460f, 44f);

            var sHlg = stepperGo.AddComponent<HorizontalLayoutGroup>();
            sHlg.spacing = 8f;
            sHlg.childAlignment = TextAnchor.MiddleCenter;
            sHlg.childControlWidth = true;
            sHlg.childControlHeight = true;
            sHlg.childForceExpandWidth = false;
            sHlg.childForceExpandHeight = false;

            string[] stepTitlesZh = { "定位部位", "描述症状", "科室推荐" };
            string[] stepTitlesEn = { "Locate", "Symptoms", "Result" };
            for (int i = 0; i < 3; i++)
            {
                var stepItem = new GameObject($"Step_{i + 1}", typeof(RectTransform));
                stepItem.transform.SetParent(stepperGo.transform, false);
                var itemHlg = stepItem.AddComponent<HorizontalLayoutGroup>();
                itemHlg.spacing = 6f;
                itemHlg.childAlignment = TextAnchor.MiddleCenter;
                itemHlg.childControlWidth = true;
                itemHlg.childControlHeight = true;
                itemHlg.childForceExpandWidth = false;
                itemHlg.childForceExpandHeight = false;
                SetLayoutElement(stepItem, prefW: 112f, prefH: 36f);

                var circleGo = new GameObject("Circle", typeof(RectTransform));
                circleGo.transform.SetParent(stepItem.transform, false);
                var circleImg = circleGo.AddComponent<UnityEngine.UI.Image>();
                circleImg.sprite = RuntimeUISprites.Circle;
                circleImg.raycastTarget = false;
                SetLayoutElement(circleGo, prefW: 26f, prefH: 26f);

                var numTmp = CreateText("Num", circleGo.transform, (i + 1).ToString(), 14, FontStyles.Bold, Color.white);
                numTmp.alignment = TextAlignmentOptions.Center;
                StretchFull(numTmp.GetComponent<RectTransform>());

                var lblTmp = CreateText("Label", stepItem.transform, stepTitlesZh[i], 14, FontStyles.Bold, TriagePalette.UiTextSecondary);
                BindLoc(lblTmp, stepTitlesZh[i], stepTitlesEn[i]);
                lblTmp.alignment = TextAlignmentOptions.MidlineLeft;
                SetLayoutElement(lblTmp.gameObject, prefW: 78f, prefH: 32f);

                _stepCircles[i] = circleImg;
                _stepNumbers[i] = numTmp;
                _stepLabels[i] = lblTmp;

                if (i < 2)
                {
                    var conn = CreateImage($"Conn_{i}", stepperGo.transform, TriagePalette.UiBorder);
                    SetLayoutElement(conn.gameObject, prefW: 24f, prefH: 2f);
                    _stepConnectors[i] = conn;
                }
            }

            // Right Controls Group: Guide Button + Gender Pill + Language Pill + Reset View
            var rightGroup = new GameObject("TopBarRightControls", typeof(RectTransform));
            rightGroup.transform.SetParent(bar.transform, false);
            var rgRt = rightGroup.GetComponent<RectTransform>();
            rgRt.anchorMin = new Vector2(1f, 0.5f);
            rgRt.anchorMax = new Vector2(1f, 0.5f);
            rgRt.pivot = new Vector2(1f, 0.5f);
            rgRt.anchoredPosition = new Vector2(-20f, 0f);
            rgRt.sizeDelta = new Vector2(536f, 46f);

            var rgHlg = rightGroup.AddComponent<HorizontalLayoutGroup>();
            rgHlg.spacing = 8f;
            rgHlg.childAlignment = TextAnchor.MiddleRight;
            rgHlg.childControlWidth = true;
            rgHlg.childControlHeight = true;
            rgHlg.childForceExpandWidth = false;
            rgHlg.childForceExpandHeight = false;

            // Onboarding Guide Button
            var guideBtn = CreateStyledButton(
                "GuideBtn",
                rightGroup.transform,
                "操作引导",
                TriagePalette.UiAccentTealSoft,
                TriagePalette.UiAccentTealBorder,
                TriagePalette.UiAccentTealHover,
                92f,
                40f,
                () => OpenOnboardingGuide(0),
                usePill: true,
                fontSize: 13,
                bold: true);
            BindLoc(guideBtn.Label, "操作引导", "Guide");

            // Gender Segmented Pill
            var genderPill = CreateRoundedCard("GenderTogglePill", rightGroup.transform, TriagePalette.UiCard, TriagePalette.UiBorder, usePill: true, withShadow: false);
            var gpHlg = genderPill.AddComponent<HorizontalLayoutGroup>();
            gpHlg.padding = new RectOffset(3, 3, 3, 3);
            gpHlg.spacing = 2f;
            gpHlg.childControlWidth = true;
            gpHlg.childControlHeight = true;
            gpHlg.childForceExpandWidth = false;
            gpHlg.childForceExpandHeight = true;
            SetLayoutElement(genderPill, prefW: 146f, prefH: 40f);

            _genderBtns.Clear();
            var maleBtn = CreateStyledButton("GenderMaleBtn", genderPill.transform, "男", TriagePalette.UiAccentTeal, Color.clear, Color.white, 69f, 34f,
                () => bodyController?.SetGender(BodyGender.Male), usePill: true, fontSize: 13, bold: true);
            BindLoc(maleBtn.Label, "男", "Male");
            var femaleBtn = CreateStyledButton("GenderFemaleBtn", genderPill.transform, "女", Color.clear, Color.clear, TriagePalette.UiTextSecondary, 69f, 34f,
                () => bodyController?.SetGender(BodyGender.Female), usePill: true, fontSize: 13, bold: false);
            BindLoc(femaleBtn.Label, "女", "Female");
            _genderBtns.Add(maleBtn);
            _genderBtns.Add(femaleBtn);
            UpdateGenderToggleVisuals(bodyController != null ? bodyController.CurrentGender : BodyGender.Male);

            // Language Segmented Pill
            var langPill = CreateRoundedCard("LangTogglePill", rightGroup.transform, TriagePalette.UiCard, TriagePalette.UiBorder, usePill: true, withShadow: false);
            var lpHlg = langPill.AddComponent<HorizontalLayoutGroup>();
            lpHlg.padding = new RectOffset(3, 3, 3, 3);
            lpHlg.spacing = 2f;
            lpHlg.childControlWidth = true;
            lpHlg.childControlHeight = true;
            lpHlg.childForceExpandWidth = false;
            lpHlg.childForceExpandHeight = true;
            SetLayoutElement(langPill, prefW: 118f, prefH: 40f);

            _langBtns.Clear();
            var zhBtn = CreateStyledButton("LangZhBtn", langPill.transform, "中文", TriagePalette.UiAccentTeal, Color.clear, Color.white, 56f, 34f,
                () => AppLocalization.SetLanguage(AppLanguage.ZhCN), usePill: true, fontSize: 13, bold: true);
            var enBtn = CreateStyledButton("LangEnBtn", langPill.transform, "EN", Color.clear, Color.clear, TriagePalette.UiTextSecondary, 54f, 34f,
                () => AppLocalization.SetLanguage(AppLanguage.EnUS), usePill: true, fontSize: 13, bold: false);
            _langBtns.Add(zhBtn);
            _langBtns.Add(enBtn);
            UpdateLangToggleVisuals(AppLocalization.Current);

            // Reset View Button
            var resetBtn = CreateStyledButton(
                "ResetViewBtn",
                rightGroup.transform,
                "重置视角",
                TriagePalette.UiSurface,
                TriagePalette.UiBorder,
                TriagePalette.UiTextPrimary,
                108f,
                40f,
                () =>
                {
                    bodyController?.ResetToOverview();
                    cameraController?.SetOverviewPreset(10f, 8f);
                    UpdateViewPresetVisuals(0);
                    UpdateLayerFilterVisuals(0);
                },
                usePill: false,
                fontSize: 14,
                bold: false);
            BindLoc(resetBtn.Label, "重置视角", "Reset");

            UpdateStepperState(0);
        }

        private void BuildLeftControlDock()
        {
            var dock = new GameObject("LeftControlDock", typeof(RectTransform));
            dock.transform.SetParent(_rootCanvasRect, false);
            var dRt = dock.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0.5f);
            dRt.anchorMax = new Vector2(0f, 0.5f);
            dRt.pivot = new Vector2(0f, 0.5f);
            dRt.anchoredPosition = new Vector2(24f, -12f);
            dRt.sizeDelta = new Vector2(142f, 480f);

            var dVlg = dock.AddComponent<VerticalLayoutGroup>();
            dVlg.spacing = 16f;
            dVlg.childAlignment = TextAnchor.MiddleCenter;
            dVlg.childControlWidth = true;
            dVlg.childControlHeight = true;
            dVlg.childForceExpandWidth = true;
            dVlg.childForceExpandHeight = false;
            dock.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Card 1: View Presets (总览 / 正面 / 背面)
            var viewCard = CreateElevatedCard("ViewPresetCard", dock.transform, TriagePalette.UiSurface, padding: 8, spacing: 6f);
            _viewPresetBtns.Clear();
            string[] viewNames = { "总览", "正面", "背面" };
            string[] viewNamesEn = { "Overview", "Front", "Back" };
            Action[] viewActions =
            {
                () => { bodyController?.ResetToOverview(); cameraController?.SetOverviewPreset(10f, 8f); },
                () => cameraController?.SetOverviewPreset(0f, 8f),
                () => cameraController?.SetOverviewPreset(180f, 10f)
            };

            for (int i = 0; i < viewNames.Length; i++)
            {
                int idx = i;
                var btn = CreateStyledButton(
                    $"ViewBtn_{idx}",
                    viewCard.transform,
                    viewNames[i],
                    idx == 0 ? TriagePalette.UiAccentTealSoft : TriagePalette.UiSurface,
                    Color.clear,
                    idx == 0 ? TriagePalette.UiAccentTeal : TriagePalette.UiTextPrimary,
                    0f,
                    50f,
                    () =>
                    {
                        viewActions[idx]?.Invoke();
                        UpdateViewPresetVisuals(idx);
                    },
                    flexW: 1f,
                    fontSize: 15,
                    bold: idx == 0);
                BindLoc(btn.Label, viewNames[idx], viewNamesEn[idx]);
                _viewPresetBtns.Add(btn);
            }

            // Card 2: Anatomical Layer Filters (全部图层 / 表层皮肤 / 骨骼支架 / 深层脏器)
            var layerCard = CreateElevatedCard("LayerFilterCard", dock.transform, TriagePalette.UiSurface, padding: 8, spacing: 6f);
            _layerFilterBtns.Clear();
            string[] layerNames = { "全部图层", "表层皮肤", "骨骼支架", "深层脏器" };
            string[] layerNamesEn = { "All Layers", "Skin", "Skeleton", "Organs" };
            int[] layerVals = { -1, 0, 1, 2 };

            for (int i = 0; i < layerNames.Length; i++)
            {
                int idx = i;
                int filterVal = layerVals[i];
                var btn = CreateStyledButton(
                    $"LayerBtn_{idx}",
                    layerCard.transform,
                    layerNames[i],
                    idx == 0 ? TriagePalette.UiAccentTeal : TriagePalette.UiSurface,
                    Color.clear,
                    idx == 0 ? TriagePalette.UiTextOnAccent : TriagePalette.UiTextPrimary,
                    0f,
                    50f,
                    () =>
                    {
                        bodyController?.SetLayerFilter(filterVal);
                        UpdateLayerFilterVisuals(idx);
                    },
                    flexW: 1f,
                    fontSize: 15,
                    bold: idx == 0);
                BindLoc(btn.Label, layerNames[idx], layerNamesEn[idx]);
                _layerFilterBtns.Add(btn);
            }

            // Card 3: One-Hand Touch Zoom Controls (- / +)
            var zoomCard = CreateElevatedCard("ZoomControlCard", dock.transform, TriagePalette.UiSurface, padding: 6, spacing: 0f);
            var zoomRow = CreateHorizontalRow("ZoomRow", zoomCard.transform, 46f, 6f);
            CreateStyledButton(
                "ZoomOutBtn",
                zoomRow.transform,
                "－",
                TriagePalette.UiCard,
                Color.clear,
                TriagePalette.UiTextPrimary,
                0f,
                46f,
                () => cameraController?.AdjustZoom(0.35f),
                flexW: 1f,
                fontSize: 22,
                bold: true);
            CreateStyledButton(
                "ZoomInBtn",
                zoomRow.transform,
                "＋",
                TriagePalette.UiCard,
                Color.clear,
                TriagePalette.UiTextPrimary,
                0f,
                46f,
                () => cameraController?.AdjustZoom(-0.35f),
                flexW: 1f,
                fontSize: 22,
                bold: true);
        }

        private void BuildBottomLeftOverlay()
        {
            // 1. Standalone Exploded Layer Selector Card — placed to the right of LeftControlDock (x=168)
            //    and cleanly above the bottom hint pill (y=80) so it NEVER overlaps LeftControlDock.
            _explodedLayerPanel = CreateElevatedCard("ExplodedLayerCard", _rootCanvasRect, TriagePalette.UiSurface, padding: 14, spacing: 8f);
            var expRt = _explodedLayerPanel.GetComponent<RectTransform>();
            expRt.anchorMin = new Vector2(0f, 0f);
            expRt.anchorMax = new Vector2(0f, 0f);
            expRt.pivot = new Vector2(0f, 0f);
            expRt.anchoredPosition = new Vector2(182f, 80f);
            expRt.sizeDelta = new Vector2(336f, 200f);
            _explodedLayerPanel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var hdrRow = CreateHorizontalRow("HeaderRow", _explodedLayerPanel.transform, 40f, 8f);
            _explodedRegionHeader = CreateText("ExplodedTitle", hdrRow.transform, "部位分层展开", 16, FontStyles.Bold, TriagePalette.UiAccentTeal);
            _explodedRegionHeader.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(_explodedRegionHeader.gameObject, flexW: 1f, prefH: 38f);

            var backBtn = CreateStyledButton(
                "BackOverviewBtn",
                hdrRow.transform,
                "收起总览",
                TriagePalette.UiCard,
                TriagePalette.UiBorder,
                TriagePalette.UiTextPrimary,
                96f,
                40f,
                () =>
                {
                    bodyController?.ResetToOverview();
                    cameraController?.SetOverviewPreset(10f, 8f);
                    UpdateViewPresetVisuals(0);
                },
                fontSize: 13,
                bold: true);
            BindLoc(backBtn.Label, "收起总览", "Collapse");

            var subHint = CreateText("ExplodeHint", _explodedLayerPanel.transform, "点击下方解剖层或直接点选 3D 结构：", 13, FontStyles.Normal, TriagePalette.UiTextSecondary);
            BindLoc(subHint, "点击下方解剖层或直接点选 3D 结构：", "Select a layer below or tap the 3D part:");
            SetLayoutElement(subHint.gameObject, prefH: 20f);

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

            // 2. Bottom-Left Touch & Mouse Hint Capsule Pill
            var container = new GameObject("LeftBottomOverlay", typeof(RectTransform));
            container.transform.SetParent(_rootCanvasRect, false);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(24f, 20f);
            rt.sizeDelta = new Vector2(420f, 46f);

            var tipPanel = CreateRoundedCard("HoverTooltip", container.transform, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: true, withShadow: true);
            StretchFull(tipPanel.GetComponent<RectTransform>());
            var tipHlg = tipPanel.AddComponent<HorizontalLayoutGroup>();
            tipHlg.padding = new RectOffset(18, 18, 10, 10);
            tipHlg.childAlignment = TextAnchor.MiddleLeft;
            tipHlg.childControlWidth = true;
            tipHlg.childControlHeight = true;
            tipHlg.childForceExpandWidth = true;
            tipHlg.childForceExpandHeight = false;

            _hoverTipText = CreateText("HoverTipText", tipPanel.transform,
                "单指拖动旋转 · 双指捏合缩放 · 点击部位展开", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            _hoverTipText.alignment = TextAlignmentOptions.MidlineLeft;
            _hoverTipText.textWrappingMode = TextWrappingModes.NoWrap;
            _hoverTipText.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void BuildRightTriageDrawer()
        {
            var drawer = new GameObject("TriageDrawer", typeof(RectTransform));
            drawer.transform.SetParent(_rootCanvasRect, false);
            var drawerImg = drawer.AddComponent<UnityEngine.UI.Image>();
            drawerImg.color = TriagePalette.UiSurface;

            var rt = drawer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -TopBarHeight * 0.5f);
            rt.sizeDelta = new Vector2(RightDrawerWidth, -TopBarHeight);

            // Left hairline divider separating 3D viewport from right triage panel
            var leftDiv = CreateImage("DrawerLeftBorder", drawer.transform, TriagePalette.UiBorder);
            var ldRt = leftDiv.GetComponent<RectTransform>();
            ldRt.anchorMin = new Vector2(0f, 0f);
            ldRt.anchorMax = new Vector2(0f, 1f);
            ldRt.pivot = new Vector2(0f, 0.5f);
            ldRt.anchoredPosition = Vector2.zero;
            ldRt.sizeDelta = new Vector2(1.5f, 0f);

            // Dual-Mode Segmented Tabs at top of Right Drawer (智能导诊 | 医学科普)
            const float tabBarHeight = 60f;
            var tabBar = new GameObject("RightModeTabBar", typeof(RectTransform));
            tabBar.transform.SetParent(drawer.transform, false);
            var tbRt = tabBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = Vector2.zero;
            tbRt.sizeDelta = new Vector2(0f, tabBarHeight);

            var tabPillBg = CreateRoundedCard("ModeTabsPill", tabBar.transform, TriagePalette.UiCard, TriagePalette.UiBorder, usePill: true, withShadow: false);
            var tpRt = tabPillBg.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0f, 0.5f);
            tpRt.anchorMax = new Vector2(1f, 0.5f);
            tpRt.pivot = new Vector2(0.5f, 0.5f);
            tpRt.offsetMin = new Vector2(24f, -21f);
            tpRt.offsetMax = new Vector2(-24f, 21f);
            var tpHlg = tabPillBg.AddComponent<HorizontalLayoutGroup>();
            tpHlg.padding = new RectOffset(4, 4, 4, 4);
            tpHlg.spacing = 6f;
            tpHlg.childControlWidth = true;
            tpHlg.childControlHeight = true;
            tpHlg.childForceExpandWidth = true;
            tpHlg.childForceExpandHeight = true;

            _tabTriageBtn = CreateStyledButton("TabTriageBtn", tabPillBg.transform, "智能导诊",
                TriagePalette.UiAccentTeal, Color.clear, Color.white, 0f, 34f,
                () => SwitchRightPanelMode(RightPanelMode.Triage), flexW: 1f, usePill: true, fontSize: 15, bold: true);
            BindLoc(_tabTriageBtn.Label, "智能导诊", "Smart Triage");

            _tabScienceBtn = CreateStyledButton("TabScienceBtn", tabPillBg.transform, "医学科普",
                Color.clear, Color.clear, TriagePalette.UiTextSecondary, 0f, 34f,
                () => SwitchRightPanelMode(RightPanelMode.Science), flexW: 1f, usePill: true, fontSize: 15, bold: false);
            BindLoc(_tabScienceBtn.Label, "医学科普", "Medical Science");

            var tabDiv = CreateImage("TabBarDivider", tabBar.transform, TriagePalette.UiDivider);
            var tdBarRt = tabDiv.GetComponent<RectTransform>();
            tdBarRt.anchorMin = new Vector2(0f, 0f);
            tdBarRt.anchorMax = new Vector2(1f, 0f);
            tdBarRt.pivot = new Vector2(0.5f, 0f);
            tdBarRt.anchoredPosition = Vector2.zero;
            tdBarRt.sizeDelta = new Vector2(0f, 1.5f);

            // ScrollView above sticky footer
            float footerHeight = 94f;
            var (scroll, content) = CreateScrollView("TriageScroll", drawer.transform,
                new Vector2(24f, footerHeight + 6f), new Vector2(-20f, -(tabBarHeight + 6f)));
            _triageScrollRect = scroll;
            var contentVlg = content.GetComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 16f;
            contentVlg.padding = new RectOffset(4, 10, 6, 18);

            // =================================================================
            // SECTION 1: 部位精确定位
            // =================================================================
            var sec1 = CreateSectionContainer("SectionLocation", content, 10f);
            CreateSectionHeader(sec1.transform, "部位精确定位", "Body Area", out _selectedRegionTag);

            _selectedPartTitle = CreateText("PartTitle", sec1.transform, "请点击左侧 3D 人体模型选择不适部位", 22, FontStyles.Bold, TriagePalette.UiTextPrimary);
            _selectedPartDesc = CreateText("PartDesc", sec1.transform,
                "支持自由旋转与缩放，点选对应解剖区域或下方快捷入口即可开启分层评估。", 15, FontStyles.Normal, TriagePalette.UiTextSecondary);

            // Touch-Friendly Quick Region Pills (2 clean rows of 3 large touch buttons)
            var quickLbl = CreateText("QuickRegionLbl", sec1.transform, "快捷部位入口（触控直达）：", 14, FontStyles.Bold, TriagePalette.UiTextSecondary);
            BindLoc(quickLbl, "快捷部位入口（触控直达）：", "Quick Region Access:");
            SetLayoutElement(quickLbl.gameObject, prefH: 22f);

            _quickRegionBtns.Clear();
            var quickRow1 = CreateHorizontalRow("QuickRegionRow1", sec1.transform, 46f, 8f);
            var quickRow2 = CreateHorizontalRow("QuickRegionRow2", sec1.transform, 46f, 8f);
            (BodyRegionId id, string labelZh, string labelEn, Transform row)[] quickRegions =
            {
                (BodyRegionId.HeadNeck, "头颈部", "Head/Neck", quickRow1.transform),
                (BodyRegionId.Thorax,   "胸部",   "Chest",     quickRow1.transform),
                (BodyRegionId.Abdomen,  "腹部",   "Abdomen",   quickRow1.transform),
                (BodyRegionId.SpineBack,"脊柱腰背","Spine/Back", quickRow2.transform),
                (BodyRegionId.RightArm, "上肢",   "Arms",      quickRow2.transform),
                (BodyRegionId.RightLeg, "下肢",   "Legs",      quickRow2.transform)
            };
            foreach (var qr in quickRegions)
            {
                var capturedId = qr.id;
                var qBtn = CreateStyledButton(
                    $"Quick_{qr.id}",
                    qr.row,
                    qr.labelZh,
                    TriagePalette.UiSurface,
                    TriagePalette.UiBorder,
                    TriagePalette.UiTextPrimary,
                    0f,
                    46f,
                    () => bodyController?.SelectRegionExplicitly(capturedId),
                    flexW: 1f,
                    usePill: true,
                    fontSize: 15,
                    bold: false);
                BindLoc(qBtn.Label, qr.labelZh, qr.labelEn);
                _quickRegionBtns[capturedId] = qBtn;
            }

            CreateHorizontalDivider(content);

            // =================================================================
            // SECTION 2: 症状与体征评估
            // =================================================================
            var sec2 = CreateSectionContainer("SectionSymptoms", content, 12f);
            CreateSectionHeader(sec2.transform, "症状与体征评估", "Symptoms", out _);

            var chipsGo = new GameObject("SymptomChips", typeof(RectTransform));
            chipsGo.transform.SetParent(sec2.transform, false);
            var chipsVlg = chipsGo.AddComponent<VerticalLayoutGroup>();
            chipsVlg.spacing = 8f;
            chipsVlg.childControlWidth = true;
            chipsVlg.childControlHeight = true;
            chipsVlg.childForceExpandWidth = true;
            chipsVlg.childForceExpandHeight = false;
            _symptomChipContainer = chipsGo.transform;

            _customSymptomInput = CreateInputField("CustomSymptomInput", sec2.transform,
                "例如：饭后右上腹闷痛、伴有低烧38℃、持续两天...", 96f, true);
            BindPlaceholder(_customSymptomInput,
                "例如：饭后右上腹闷痛、伴有低烧38℃、持续两天...",
                "e.g. upper right abdominal pain after meals, low fever, 2 days...");

            // Severity Selector
            var sevLbl = CreateText("SevLbl", sec2.transform, "症状严重程度", 15, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(sevLbl, "症状严重程度", "Severity");
            SetLayoutElement(sevLbl.gameObject, prefH: 24f);
            var sevRow = CreateHorizontalRow("SeverityRow", sec2.transform, 46f, 10f);
            _severityBtns.Clear();
            for (int i = 0; i < TriageEngine.SeverityLabelsZh.Length; i++)
            {
                int idx = i;
                var b = CreateStyledButton(
                    $"Sev_{i}",
                    sevRow.transform,
                    TriageEngine.SeverityLabelsZh[i],
                    TriagePalette.UiSurface,
                    TriagePalette.UiBorder,
                    TriagePalette.UiTextPrimary,
                    0f,
                    46f,
                    () =>
                    {
                        _severityLevel = idx;
                        RefreshSegmentButtons(_severityBtns, _severityLevel);
                    },
                    flexW: 1f,
                    usePill: true,
                    fontSize: 15,
                    bold: false);
                BindLoc(b.Label, TriageEngine.SeverityLabelsZh[idx], TriageEngine.SeverityLabelsEn[idx]);
                _severityBtns.Add(b);
            }
            RefreshSegmentButtons(_severityBtns, _severityLevel);

            // Duration Selector
            var durLbl = CreateText("DurLbl", sec2.transform, "持续时间", 15, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(durLbl, "持续时间", "Duration");
            SetLayoutElement(durLbl.gameObject, prefH: 24f);
            var durRow = CreateHorizontalRow("DurationRow", sec2.transform, 46f, 8f);
            _durationBtns.Clear();
            for (int i = 0; i < TriageEngine.DurationLabelsZh.Length; i++)
            {
                int idx = i;
                var b = CreateStyledButton(
                    $"Dur_{i}",
                    durRow.transform,
                    TriageEngine.DurationLabelsZh[i],
                    TriagePalette.UiSurface,
                    TriagePalette.UiBorder,
                    TriagePalette.UiTextPrimary,
                    0f,
                    46f,
                    () =>
                    {
                        _durationIndex = idx;
                        RefreshSegmentButtons(_durationBtns, _durationIndex);
                    },
                    flexW: 1f,
                    usePill: true,
                    fontSize: 13,
                    bold: false);
                BindLoc(b.Label, TriageEngine.DurationLabelsZh[idx], TriageEngine.DurationLabelsEn[idx]);
                _durationBtns.Add(b);
            }
            RefreshSegmentButtons(_durationBtns, _durationIndex);

            // =================================================================
            // SECTION 3: 智能导诊推荐结果 (revealed on evaluate)
            // =================================================================
            _resultCardRoot = CreateRoundedCard("TriageResultCard", content, TriagePalette.UiSurfaceTint, TriagePalette.UiBorder, usePill: false, withShadow: false);
            var resVlg = _resultCardRoot.AddComponent<VerticalLayoutGroup>();
            resVlg.padding = new RectOffset(16, 16, 16, 16);
            resVlg.spacing = 10f;
            resVlg.childControlWidth = true;
            resVlg.childControlHeight = true;
            resVlg.childForceExpandWidth = true;
            resVlg.childForceExpandHeight = false;

            CreateSectionHeader(_resultCardRoot.transform, "智能导诊推荐结果", "Recommendation", out _);

            var bannerGo = CreateRoundedCard("UrgencyBanner", _resultCardRoot.transform, TriagePalette.UrgencyRoutine, Color.clear, usePill: true, withShadow: false);
            var bHlg = bannerGo.AddComponent<HorizontalLayoutGroup>();
            bHlg.padding = new RectOffset(14, 14, 8, 8);
            bHlg.childAlignment = TextAnchor.MiddleLeft;
            bHlg.childControlWidth = true;
            bHlg.childControlHeight = true;
            SetLayoutElement(bannerGo, prefH: 38f);
            _urgencyBannerBg = bannerGo.GetComponent<UnityEngine.UI.Image>();
            _urgencyBannerText = CreateText("UrgencyText", bannerGo.transform, "常规门诊 · 预约就诊", 14, FontStyles.Bold, Color.white);

            var deptLbl = CreateText("DeptCaption", _resultCardRoot.transform, "建议优先挂号科室：", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);
            BindLoc(deptLbl, "建议优先挂号科室：", "Recommended Department:");
            SetLayoutElement(deptLbl.gameObject, prefH: 20f);

            _primaryDeptText = CreateText("PrimaryDept", _resultCardRoot.transform, "请选择部位与症状后点击分析", 24, FontStyles.Bold, TriagePalette.UiAccentTeal);
            _secondaryDeptText = CreateText("SecondaryDept", _resultCardRoot.transform, "", 15, FontStyles.Normal, TriagePalette.UiAccentSky);
            _reasoningText = CreateText("ReasoningText", _resultCardRoot.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextPrimary);
            _prepAdviceText = CreateText("PrepAdviceText", _resultCardRoot.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);

            var openMapBtn = CreateStyledButton(
                "OpenMapModalBtn",
                _resultCardRoot.transform,
                "查看弹窗与 3D 医院科室导航地图",
                TriagePalette.UiAccentTeal,
                Color.clear,
                TriagePalette.UiTextOnAccent,
                0f,
                46f,
                () =>
                {
                    if (_lastResult != null) OpenTriageResultModal(_lastResult);
                },
                flexW: 1f,
                usePill: false,
                fontSize: 15,
                bold: true);
            BindLoc(openMapBtn.Label, "查看弹窗与 3D 医院科室导航地图", "Open 3D Hospital Floor Map");

            var askAiBtn = CreateStyledButton(
                "AskAIBtn",
                _resultCardRoot.transform,
                "发送病情给 AI 导诊助手获取深度建议",
                TriagePalette.UiAccentTealSoft,
                TriagePalette.UiAccentTealBorder,
                TriagePalette.UiAccentTealHover,
                0f,
                46f,
                SendCurrentContextToAI,
                flexW: 1f,
                usePill: false,
                fontSize: 14,
                bold: true);
            BindLoc(askAiBtn.Label, "发送病情给 AI 导诊助手获取深度建议", "Ask AI Assistant for Advice");

            var finishCardBtn = CreateStyledButton(
                "FinishTriageCardBtn",
                _resultCardRoot.transform,
                "结束导诊 · 恢复初始模式",
                TriagePalette.UiSurface,
                TriagePalette.UiBorder,
                TriagePalette.UiTextPrimary,
                0f,
                42f,
                FinishTriageAndResetToInitial,
                flexW: 1f,
                usePill: false,
                fontSize: 14,
                bold: false);
            BindLoc(finishCardBtn.Label, "结束导诊 · 恢复初始模式", "Finish & Reset to Start");

            _resultCardRoot.SetActive(false);

            // =================================================================
            // STICKY FOOTER WITH PRIMARY TOUCH CTA BUTTON
            // =================================================================
            var footer = new GameObject("TriageFooter", typeof(RectTransform));
            footer.transform.SetParent(drawer.transform, false);
            _triageFooter = footer;
            var fImg = footer.AddComponent<UnityEngine.UI.Image>();
            fImg.color = TriagePalette.UiSurface;
            var fRt = footer.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(0f, footerHeight);

            var topDiv = CreateImage("FooterTopBorder", footer.transform, TriagePalette.UiDivider);
            var tdRt = topDiv.GetComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0f, 1f);
            tdRt.anchorMax = new Vector2(1f, 1f);
            tdRt.pivot = new Vector2(0.5f, 1f);
            tdRt.anchoredPosition = Vector2.zero;
            tdRt.sizeDelta = new Vector2(0f, 1.5f);

            var analyzeBtn = CreateStyledButton(
                "AnalyzeTriageBtn",
                footer.transform,
                "智能分诊并推荐就诊科室",
                TriagePalette.UiAccentTeal,
                Color.clear,
                TriagePalette.UiTextOnAccent,
                0f,
                56f,
                RunTriageEvaluation,
                usePill: false,
                fontSize: 18,
                bold: true);
            BindLoc(analyzeBtn.Label, "智能分诊并推荐就诊科室", "Get Department Recommendation");
            var aRt = analyzeBtn.Button.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0.5f);
            aRt.anchorMax = new Vector2(1f, 0.5f);
            aRt.pivot = new Vector2(0.5f, 0.5f);
            aRt.anchoredPosition = Vector2.zero;
            aRt.offsetMin = new Vector2(28f, -28f);
            aRt.offsetMax = new Vector2(-28f, 28f);

            // Build Medical Popular Science tab view inside the same drawer
            BuildMedicalScienceView(drawer.transform, tabBarHeight, footerHeight);
            UpdateRightModeTabVisuals();
        }

        private void BuildFloatingAIAssistant()
        {
            // 1. Expandable Light Clinical Chat Drawer
            var drawer = CreateRoundedCard("AIAssistantDrawer", _rootCanvasRect, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: false, withShadow: true);
            var drawerRt = drawer.GetComponent<RectTransform>();
            drawerRt.anchorMin = new Vector2(0.5f, 0.5f);
            drawerRt.anchorMax = new Vector2(0.5f, 0.5f);
            drawerRt.pivot = new Vector2(0.5f, 0.5f);
            drawerRt.sizeDelta = new Vector2(468f, 600f);

            // Header
            var header = CreateRoundedCard("AIHeader", drawer.transform, TriagePalette.UiSurfaceTint, Color.clear, usePill: false, withShadow: false);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 62f);

            var hdrLine = CreateImage("AIHeaderDivider", header.transform, TriagePalette.UiDivider);
            var hlRt = hdrLine.GetComponent<RectTransform>();
            hlRt.anchorMin = new Vector2(0f, 0f);
            hlRt.anchorMax = new Vector2(1f, 0f);
            hlRt.pivot = new Vector2(0.5f, 0f);
            hlRt.anchoredPosition = Vector2.zero;
            hlRt.sizeDelta = new Vector2(0f, 1.5f);

            var hHlg = header.AddComponent<HorizontalLayoutGroup>();
            hHlg.padding = new RectOffset(14, 12, 10, 10);
            hHlg.spacing = 8f;
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var aiTitle = CreateText("AITitle", header.transform, "AI 导诊助手", 17, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(aiTitle, "AI 导诊助手", "AI Assistant");
            aiTitle.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(aiTitle.gameObject, prefW: 112f, prefH: 36f);

            _aiProviderBadge = CreateText("ProviderBadge", header.transform, "本地预问诊", 13, FontStyles.Normal, TriagePalette.UiAccentTeal);
            _aiProviderBadge.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(_aiProviderBadge.gameObject, flexW: 1f, prefH: 32f);

            var syncBtn = CreateStyledButton("SyncPartBtn", header.transform, "同步", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 62f, 40f, SendCurrentContextToAI, fontSize: 13);
            BindLoc(syncBtn.Label, "同步", "Sync");
            var apiBtn = CreateStyledButton("ApiSettingsBtn", header.transform, "API设置", TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, TriagePalette.UiAccentTealHover, 82f, 40f, ToggleAISettingsView, fontSize: 13, bold: true);
            BindLoc(apiBtn.Label, "API设置", "API");
            var closeAiBtn = CreateStyledButton("CollapseAIBtn", header.transform, "收起", TriagePalette.UiCard, Color.clear, TriagePalette.UiTextSecondary, 58f, 40f, () => _aiBubble.SetExpanded(false), fontSize: 13);
            BindLoc(closeAiBtn.Label, "收起", "Hide");

            // Chat View Container
            _chatViewRoot = new GameObject("ChatView", typeof(RectTransform));
            _chatViewRoot.transform.SetParent(drawer.transform, false);
            var cvRt = _chatViewRoot.GetComponent<RectTransform>();
            cvRt.anchorMin = Vector2.zero;
            cvRt.anchorMax = Vector2.one;
            cvRt.offsetMin = new Vector2(12f, 12f);
            cvRt.offsetMax = new Vector2(-12f, -68f);

            var (scroll, content) = CreateScrollView("ChatScroll", _chatViewRoot.transform, new Vector2(0f, 114f), Vector2.zero);
            _chatScrollRect = scroll;
            _chatContentRect = content;
            var cVlg = content.GetComponent<VerticalLayoutGroup>();
            cVlg.spacing = 10f;
            cVlg.padding = new RectOffset(6, 10, 8, 8);

            // Touch-Friendly Quick Prompts Row
            var quickRow = CreateHorizontalRow("QuickPrompts", _chatViewRoot.transform, 40f, 8f);
            var qRt = quickRow.GetComponent<RectTransform>();
            qRt.anchorMin = new Vector2(0f, 0f);
            qRt.anchorMax = new Vector2(1f, 0f);
            qRt.pivot = new Vector2(0.5f, 0f);
            qRt.anchoredPosition = new Vector2(0f, 64f);
            qRt.sizeDelta = new Vector2(0f, 40f);

            var qp1 = CreateStyledButton("QP1", quickRow.transform, "器官科普讲解", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f,
                () => SubmitAIMessage(AppLocalization.T("请用简洁3项科普我当前选中的器官或部位：核心功能、日常养护、常见误区。", "Explain the selected organ concisely in 3 blocks: Function, Daily Care, and Myth vs Fact.")),
                flexW: 1f, usePill: true, fontSize: 13);
            BindLoc(qp1.Label, "器官科普讲解", "Organ Info");
            var qp2 = CreateStyledButton("QP2", quickRow.transform, "解读当前症状", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f,
                () => SubmitAIMessage(AppLocalization.T("请结合我选中的人体部位和症状，用简洁4项给出建议。", "Based on my selected body part and symptoms, give concise 4-block triage guidance.")),
                flexW: 1f, usePill: true, fontSize: 13);
            BindLoc(qp2.Label, "解读当前症状", "Analyze");
            var qp3 = CreateStyledButton("QP3", quickRow.transform, "是否需急诊", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f,
                () => SubmitAIMessage(AppLocalization.T("出现哪些红旗信号需要立刻急诊？", "Which red-flag symptoms require immediate ER care?")),
                flexW: 1f, usePill: true, fontSize: 13);
            BindLoc(qp3.Label, "是否需急诊", "ER Signs");

            // Input Row
            var inputRow = new GameObject("ChatInputRow", typeof(RectTransform));
            inputRow.transform.SetParent(_chatViewRoot.transform, false);
            var irRt = inputRow.GetComponent<RectTransform>();
            irRt.anchorMin = new Vector2(0f, 0f);
            irRt.anchorMax = new Vector2(1f, 0f);
            irRt.pivot = new Vector2(0.5f, 0f);
            irRt.anchoredPosition = Vector2.zero;
            irRt.sizeDelta = new Vector2(0f, 54f);

            var irHlg = inputRow.AddComponent<HorizontalLayoutGroup>();
            irHlg.spacing = 8f;
            irHlg.childControlWidth = true;
            irHlg.childControlHeight = true;
            irHlg.childForceExpandWidth = false;
            irHlg.childForceExpandHeight = false;

            _chatInput = CreateInputField("ChatInput", inputRow.transform, "描述您的不适，让 AI 协助导诊...", 52f, false);
            BindPlaceholder(_chatInput, "描述您的不适，让 AI 协助导诊...", "Describe your symptoms...");
            SetLayoutElement(_chatInput.gameObject, flexW: 1f, prefH: 52f);
            _chatInput.onSubmit.AddListener(_ => OnClickSendChat());

            var sendBtnRef = CreateStyledButton("SendChatBtn", inputRow.transform, "发送", TriagePalette.UiAccentTeal, Color.clear, Color.white, 84f, 52f, OnClickSendChat, fontSize: 16, bold: true);
            BindLoc(sendBtnRef.Label, "发送", "Send");
            _chatSendBtn = sendBtnRef.Button;

            BuildAISettingsView(drawer.transform);

            // 2. Draggable Clinical White Capsule Button — neatly tucked bottom-right of 3D viewport beside TriageDrawer
            Canvas.ForceUpdateCanvases();
            Vector2 cSize = _rootCanvasRect.rect.size;
            if (cSize.x < 100f) cSize = new Vector2(1920f, 1080f);
            float capsuleW = 214f;
            float capsuleH = 58f;
            float bx = cSize.x * 0.5f - RightDrawerWidth - capsuleW * 0.5f - 26f;
            float by = -cSize.y * 0.5f + 49f;

            var bubbleGo = CreateRoundedCard("FloatingAIBubble", _rootCanvasRect, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: true, withShadow: true);
            var bRt = bubbleGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f);
            bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(bx, by);
            bRt.sizeDelta = new Vector2(capsuleW, capsuleH);

            var capHlg = bubbleGo.AddComponent<HorizontalLayoutGroup>();
            capHlg.padding = new RectOffset(14, 18, 8, 8);
            capHlg.spacing = 10f;
            capHlg.childAlignment = TextAnchor.MiddleCenter;
            capHlg.childControlWidth = true;
            capHlg.childControlHeight = true;
            capHlg.childForceExpandWidth = false;
            capHlg.childForceExpandHeight = false;

            // Left Circular Teal Icon Badge with subtle breathing ring
            var iconWrap = new GameObject("AIIconBadge", typeof(RectTransform));
            iconWrap.transform.SetParent(bubbleGo.transform, false);
            var iwImg = iconWrap.AddComponent<UnityEngine.UI.Image>();
            iwImg.sprite = RuntimeUISprites.Circle;
            iwImg.color = TriagePalette.UiAccentTealSoft;
            iwImg.raycastTarget = false;
            SetLayoutElement(iconWrap, prefW: 38f, prefH: 38f);

            var ringGo = new GameObject("PulseRing", typeof(RectTransform));
            ringGo.transform.SetParent(iconWrap.transform, false);
            var ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = new Vector2(-4f, -4f);
            ringRt.offsetMax = new Vector2(4f, 4f);
            var ringImg = ringGo.AddComponent<UnityEngine.UI.Image>();
            ringImg.sprite = RuntimeUISprites.CircleRing;
            ringImg.color = new Color(TriagePalette.UiAccentTeal.r, TriagePalette.UiAccentTeal.g, TriagePalette.UiAccentTeal.b, 0.45f);
            ringImg.raycastTarget = false;

            var chatIconGo = new GameObject("ChatIcon", typeof(RectTransform));
            chatIconGo.transform.SetParent(iconWrap.transform, false);
            var chatIconImg = chatIconGo.AddComponent<UnityEngine.UI.Image>();
            chatIconImg.sprite = RuntimeUISprites.ChatBubbleIcon;
            chatIconImg.color = TriagePalette.UiAccentTeal;
            chatIconImg.raycastTarget = false;
            var ciRt = chatIconGo.GetComponent<RectTransform>();
            ciRt.anchorMin = Vector2.zero;
            ciRt.anchorMax = Vector2.one;
            ciRt.offsetMin = new Vector2(7f, 7f);
            ciRt.offsetMax = new Vector2(-7f, -7f);

            var bubbleLbl = CreateText("BubbleIconText", bubbleGo.transform, "AI 导诊助手", 16, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(bubbleLbl, "AI 导诊助手", "AI Assistant");
            bubbleLbl.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(bubbleLbl.gameObject, prefW: 130f, prefH: 36f);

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
            svRt.offsetMax = new Vector2(-14f, -70f);

            var (scroll, content) = CreateScrollView("SettingsScroll", _settingsViewRoot.transform, Vector2.zero, Vector2.zero);
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(4, 10, 6, 12);

            var intro = CreateText("CfgIntro", content, "自定义大模型 API（兼容 DeepSeek / OpenAI / 本地 Ollama）", 15, FontStyles.Bold, TriagePalette.UiAccentTeal);
            BindLoc(intro, "自定义大模型 API（兼容 DeepSeek / OpenAI / 本地 Ollama）", "Custom LLM API (DeepSeek / OpenAI / Ollama)");
            SetLayoutElement(intro.gameObject, prefH: 26f);

            var presetRow = CreateHorizontalRow("PresetRow", content, 40f, 6f);
            CreateStyledButton("PresetDeepSeek", presetRow.transform, "DeepSeek", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f, () =>
            {
                _endpointInput.text = "https://api.deepseek.com/chat/completions";
                _modelInput.text = "deepseek-chat";
                _settingsStatusText.text = "已填入 DeepSeek 官方配置，请填写您的 API Key 后保存。";
            }, flexW: 1f, usePill: true, fontSize: 13);
            CreateStyledButton("PresetR1", presetRow.transform, "DeepSeek-R1", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f, () =>
            {
                _endpointInput.text = "https://api.deepseek.com/chat/completions";
                _modelInput.text = "deepseek-reasoner";
                _settingsStatusText.text = "已填入 DeepSeek-R1 配置，请填写您的 API Key 后保存。";
            }, flexW: 1f, usePill: true, fontSize: 13);
            CreateStyledButton("PresetOpenAI", presetRow.transform, "OpenAI", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f, () =>
            {
                _endpointInput.text = "https://api.openai.com/v1/chat/completions";
                _modelInput.text = "gpt-4o-mini";
                _settingsStatusText.text = "已填入 OpenAI 标准配置。";
            }, flexW: 1f, usePill: true, fontSize: 13);
            CreateStyledButton("PresetOllama", presetRow.transform, "Ollama", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 40f, () =>
            {
                _endpointInput.text = "http://localhost:11434/v1/chat/completions";
                _modelInput.text = "qwen2.5:7b";
                _settingsStatusText.text = "已填入本地 Ollama 配置（无需 API Key）。";
            }, flexW: 1f, usePill: true, fontSize: 13);

            SetLayoutElement(CreateText("LblUrl", content, "API 接口地址 (Endpoint URL)：", 14, FontStyles.Bold, TriagePalette.UiTextSecondary).gameObject, prefH: 22f);
            _endpointInput = CreateInputField("EndpointInput", content, "https://api.deepseek.com/chat/completions", 46f, false);

            SetLayoutElement(CreateText("LblKey", content, "API Key：", 14, FontStyles.Bold, TriagePalette.UiTextSecondary).gameObject, prefH: 22f);
            var keyRow = CreateHorizontalRow("KeyRow", content, 46f, 6f);
            _apiKeyInput = CreateInputField("ApiKeyInput", keyRow.transform, "sk-xxxxxxxxxxxxxxxxxxxxxxxx", 46f, false);
            SetLayoutElement(_apiKeyInput.gameObject, flexW: 1f, prefH: 46f);
            _apiKeyInput.contentType = TMP_InputField.ContentType.Password;
            TextMeshProUGUI toggleKeyTxt = null;
            var toggleKeyBtn = CreateStyledButton("ToggleKeyBtn", keyRow.transform, "显示", TriagePalette.UiCard, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 66f, 46f, () =>
            {
                bool isPwd = _apiKeyInput.contentType == TMP_InputField.ContentType.Password;
                _apiKeyInput.contentType = isPwd ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
                _apiKeyInput.ForceLabelUpdate();
                if (toggleKeyTxt != null) toggleKeyTxt.text = isPwd ? "隐藏" : "显示";
            }, fontSize: 14);
            toggleKeyTxt = toggleKeyBtn.Label;

            SetLayoutElement(CreateText("LblModel", content, "模型名称 (Model)：", 14, FontStyles.Bold, TriagePalette.UiTextSecondary).gameObject, prefH: 22f);
            _modelInput = CreateInputField("ModelInput", content, "deepseek-chat", 46f, false);

            SetLayoutElement(CreateText("LblSys", content, "系统角色提示词 (System Prompt)：", 14, FontStyles.Bold, TriagePalette.UiTextSecondary).gameObject, prefH: 22f);
            _systemPromptInput = CreateInputField("SysPromptInput", content, "自定义医疗导诊助手系统提示词...", 96f, true);

            _settingsStatusText = CreateText("CfgStatus", content, "提示：配置将安全保存在本机，不会上传第三方。", 13, FontStyles.Normal, TriagePalette.UiTextSecondary);

            var btnRow = CreateHorizontalRow("CfgBtnRow", content, 46f, 10f);
            var testApiBtn = CreateStyledButton("TestApiBtn", btnRow.transform, "测试连通性", TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary, 0f, 46f, OnClickTestAPI, flexW: 1f, fontSize: 15);
            BindLoc(testApiBtn.Label, "测试连通性", "Test API");
            var saveApiBtn = CreateStyledButton("SaveApiBtn", btnRow.transform, "保存并返回对话", TriagePalette.UiAccentTeal, Color.clear, Color.white, 0f, 46f, OnClickSaveAPI, flexW: 1f, fontSize: 15, bold: true);
            BindLoc(saveApiBtn.Label, "保存并返回对话", "Save & Return");

            _settingsViewRoot.SetActive(false);
        }

        // =========================================================================
        // EVENT HANDLERS & STATE SYNC
        // =========================================================================
        private void HandleGenderChanged(BodyGender gender)
        {
            UpdateGenderToggleVisuals(gender);
            if (bodyController != null && bodyController.SelectedPart != null)
            {
                PopulateSymptomChips(bodyController.SelectedPart, preserveSelected: true);
            }
        }

        private void HandleLanguageChanged(AppLanguage lang)
        {
            UpdateLangToggleVisuals(lang);
            ApplyActiveFontToAllUI();
            foreach (var refresh in _localizedRefreshers)
                refresh?.Invoke();

            // Refresh dynamic sibling room number labels inside 3D hospital map
            foreach (var room in HospitalDirectory.Rooms)
            {
                if (_modalSiblingRoomTexts.TryGetValue(room.roomId, out var rTxt) && rTxt != null)
                    rTxt.text = room.LocalizedRoomNumber;
            }

            if (bodyController != null && bodyController.SelectedPart != null)
            {
                var part = bodyController.SelectedPart;
                var region = AnatomyDatabase.GetRegion(part.regionId);
                _explodedRegionHeader.text = AppLocalization.T($"{region.displayName} · 分层结构", $"{region.LocalizedName} · Layers");
                if (_selectedRegionTag != null)
                    _selectedRegionTag.text = $"{region.LocalizedName} · {GetLayerName(part.layer)}";
                _selectedPartTitle.text = part.LocalizedName;
                _selectedPartDesc.text = part.LocalizedDescription;
                PopulateExplodedLayerCards(part.regionId);
                PopulateSymptomChips(part, preserveSelected: true);
            }
            else
            {
                RefreshOverviewUI();
            }

            HandlePartHovered(bodyController != null ? bodyController.HoveredPart : null);
            RefreshAIProviderBadge();

            if (_lastResult != null)
            {
                TriageEngine.RefreshLocalizedText(_lastResult);
                RenderResultCard(_lastResult);
                if (_triageModalOverlay != null && _triageModalOverlay.activeSelf)
                {
                    PopulateModalContent(_lastResult, _modalActiveRoom != null ? _modalActiveRoom.departmentName : _lastResult.primaryDepartment, _modalDeptIsEmergency);
                }
            }

            if (_settingsViewRoot != null && _settingsViewRoot.activeSelf && aiClient != null && CustomAIClient.IsDefaultPrompt(_systemPromptInput.text))
            {
                _systemPromptInput.text = aiClient.GetEffectiveSystemPrompt();
            }

            RefreshMedicalScienceView();
            if (_onboardingOverlay != null && _onboardingOverlay.activeSelf)
                UpdateOnboardingStep(_onboardStepIndex);

            if (_rootCanvasRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_rootCanvasRect);
        }

        private void ApplyActiveFontToAllUI()
        {
            var font = ActiveFont;
            if (font == null) return;

            var allTexts = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null && allTexts[i].font != font)
                    allTexts[i].font = font;
            }

            var allInputs = GetComponentsInChildren<TMP_InputField>(true);
            for (int i = 0; i < allInputs.Length; i++)
            {
                if (allInputs[i] != null && allInputs[i].fontAsset != font)
                    allInputs[i].fontAsset = font;
            }
        }

        private void UpdateGenderToggleVisuals(BodyGender gender)
        {
            int activeIdx = gender == BodyGender.Female ? 1 : 0;
            for (int i = 0; i < _genderBtns.Count; i++)
            {
                bool active = i == activeIdx;
                var b = _genderBtns[i];
                if (b.Background != null) b.Background.color = active ? TriagePalette.UiAccentTeal : Color.clear;
                if (b.Label != null)
                {
                    b.Label.color = active ? Color.white : TriagePalette.UiTextSecondary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void UpdateLangToggleVisuals(AppLanguage lang)
        {
            int activeIdx = lang == AppLanguage.EnUS ? 1 : 0;
            for (int i = 0; i < _langBtns.Count; i++)
            {
                bool active = i == activeIdx;
                var b = _langBtns[i];
                if (b.Background != null) b.Background.color = active ? TriagePalette.UiAccentTeal : Color.clear;
                if (b.Label != null)
                {
                    b.Label.color = active ? Color.white : TriagePalette.UiTextSecondary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void BindLoc(TextMeshProUGUI tmp, string zh, string en)
        {
            if (tmp == null) return;
            tmp.text = AppLocalization.T(zh, en);
            _localizedRefreshers.Add(() =>
            {
                if (tmp != null) tmp.text = AppLocalization.T(zh, en);
            });
        }

        private void BindPlaceholder(TMP_InputField input, string zh, string en)
        {
            if (input == null || !(input.placeholder is TextMeshProUGUI ph)) return;
            ph.text = AppLocalization.T(zh, en);
            _localizedRefreshers.Add(() =>
            {
                if (ph != null) ph.text = AppLocalization.T(zh, en);
            });
        }

        private void HandleRegionChanged(BodyRegionId? regionId)
        {
            if (!regionId.HasValue)
            {
                RefreshOverviewUI();
                return;
            }

            var region = AnatomyDatabase.GetRegion(regionId.Value);
            cameraController?.FocusOnRegion(region);

            _explodedRegionHeader.text = AppLocalization.T($"{region.displayName} · 分层结构", $"{region.LocalizedName} · Layers");
            _explodedLayerPanel.SetActive(true);
            UpdateQuickRegionVisuals(regionId.Value);
            UpdateStepperState(1);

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
            if (_selectedRegionTag != null)
                _selectedRegionTag.text = $"{region.LocalizedName} · {GetLayerName(part.layer)}";
            _selectedPartTitle.text = part.LocalizedName;
            _selectedPartDesc.text = part.LocalizedDescription;

            UpdateQuickRegionVisuals(part.regionId);
            UpdateStepperState(1);
            PopulateExplodedLayerCards(part.regionId);
            PopulateSymptomChips(part, preserveSelected: false);
            _resultCardRoot.SetActive(false);
            _lastResult = null;
            _selectedQuizAnswer = -1;
            _lastQuizPartId = "";
            RefreshMedicalScienceView();
            RebuildParentLayouts(_symptomChipContainer);
        }

        private void HandlePartHovered(AnatomicalPartInfo hovered)
        {
            if (hovered == null)
            {
                _hoverTipText.text = bodyController != null && bodyController.ExpandedRegion.HasValue
                    ? AppLocalization.T("已分层展开：点击精细器官/骨骼 · 拖动旋转视角", "Expanded: tap organ/bone · drag to rotate")
                    : AppLocalization.T("拖动旋转 · 滚轮/双指缩放 · 点击部位展开", "Drag to rotate · scroll/pinch to zoom · click part");
                return;
            }

            var region = AnatomyDatabase.GetRegion(hovered.regionId);
            bool expanded = bodyController != null && bodyController.ExpandedRegion == hovered.regionId;
            _hoverTipText.text = expanded
                ? AppLocalization.T($"精细部位：{hovered.displayName}（点击选定）", $"Part: {hovered.LocalizedName} (click)")
                : AppLocalization.T($"区域：{region.displayName} · {hovered.displayName}", $"{region.LocalizedName} · {hovered.LocalizedName}");
        }

        private void RefreshOverviewUI()
        {
            _explodedLayerPanel.SetActive(false);
            if (_selectedRegionTag != null)
                _selectedRegionTag.text = AppLocalization.T("未选择", "None");
            _selectedPartTitle.text = AppLocalization.T("请点击左侧 3D 人体模型选择不适部位", "Tap a body region on the 3D model");
            _selectedPartDesc.text = AppLocalization.T("支持自由旋转与缩放，点选区域或快捷入口即可分层评估。", "Rotate & zoom freely; tap a region or quick button to explode layers.");
            ClearChildren(_symptomChipContainer);
            _selectedSymptoms.Clear();
            _symptomBtnRefs.Clear();
            _resultCardRoot.SetActive(false);
            _lastResult = null;
            UpdateQuickRegionVisuals(null);
            UpdateStepperState(0);
            _selectedQuizAnswer = -1;
            _lastQuizPartId = "";
            RefreshMedicalScienceView();
        }

        private void UpdateStepperState(int activeStepIndex)
        {
            for (int i = 0; i < 3; i++)
            {
                bool isActive = i == activeStepIndex;
                bool isDone = i < activeStepIndex;

                if (_stepCircles[i] != null)
                {
                    _stepCircles[i].color = isActive
                        ? TriagePalette.UiAccentTeal
                        : (isDone ? TriagePalette.UiAccentTealSoft : TriagePalette.UiCard);
                }
                if (_stepNumbers[i] != null)
                {
                    _stepNumbers[i].color = isActive
                        ? TriagePalette.UiTextOnAccent
                        : (isDone ? TriagePalette.UiAccentTeal : TriagePalette.UiTextMuted);
                }
                if (_stepLabels[i] != null)
                {
                    _stepLabels[i].color = isActive
                        ? TriagePalette.UiAccentTeal
                        : (isDone ? TriagePalette.UiTextPrimary : TriagePalette.UiTextMuted);
                    _stepLabels[i].fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
                }
                if (i < 2 && _stepConnectors[i] != null)
                {
                    _stepConnectors[i].color = i < activeStepIndex
                        ? TriagePalette.UiAccentTealBorder
                        : TriagePalette.UiBorder;
                }
            }
        }

        private void UpdateViewPresetVisuals(int activeIndex)
        {
            for (int i = 0; i < _viewPresetBtns.Count; i++)
            {
                bool active = i == activeIndex;
                var b = _viewPresetBtns[i];
                if (b.Background != null)
                    b.Background.color = active ? TriagePalette.UiAccentTealSoft : TriagePalette.UiSurface;
                if (b.Label != null)
                {
                    b.Label.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void UpdateLayerFilterVisuals(int activeIndex)
        {
            for (int i = 0; i < _layerFilterBtns.Count; i++)
            {
                bool active = i == activeIndex;
                var b = _layerFilterBtns[i];
                if (b.Background != null)
                    b.Background.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiSurface;
                if (b.Label != null)
                {
                    b.Label.color = active ? TriagePalette.UiTextOnAccent : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void UpdateQuickRegionVisuals(BodyRegionId? selectedRegion)
        {
            foreach (var kv in _quickRegionBtns)
            {
                bool active = selectedRegion.HasValue && (kv.Key == selectedRegion.Value
                    || (kv.Key == BodyRegionId.RightArm && selectedRegion.Value == BodyRegionId.LeftArm)
                    || (kv.Key == BodyRegionId.RightLeg && selectedRegion.Value == BodyRegionId.LeftLeg));

                var b = kv.Value;
                if (b.Background != null)
                    b.Background.color = active ? TriagePalette.UiAccentTealSoft : TriagePalette.UiSurface;
                if (b.Border != null)
                    b.Border.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiBorder;
                if (b.Label != null)
                {
                    b.Label.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void PopulateExplodedLayerCards(BodyRegionId regionId)
        {
            ClearChildren(_explodedLayerListRoot);
            var parts = AnatomyDatabase.GetPartsInRegion(regionId);
            foreach (var part in parts)
            {
                bool isSel = bodyController != null && bodyController.SelectedPart != null && bodyController.SelectedPart.partId == part.partId;
                Color bg = isSel ? TriagePalette.UiAccentTealSoft : TriagePalette.UiSurface;
                Color border = isSel ? TriagePalette.UiAccentTeal : TriagePalette.UiBorder;
                Color txtCol = isSel ? TriagePalette.UiAccentTealHover : TriagePalette.UiTextPrimary;
                string tag = GetLayerShortTag(part.layer);
                var pCapture = part;
                CreateStyledButton(
                    $"LayerItem_{part.partId}",
                    _explodedLayerListRoot,
                    $"[{tag}]  {part.LocalizedName}",
                    bg,
                    border,
                    txtCol,
                    0f,
                    48f,
                    () => bodyController?.SelectPartById(pCapture.partId),
                    flexW: 1f,
                    usePill: false,
                    fontSize: 14,
                    bold: isSel,
                    alignLeft: true);
            }
            RebuildParentLayouts(_explodedLayerListRoot);
        }

        private void PopulateSymptomChips(AnatomicalPartInfo part, bool preserveSelected = false)
        {
            var prevSelected = preserveSelected ? new HashSet<SymptomOption>(_selectedSymptoms) : new HashSet<SymptomOption>();
            ClearChildren(_symptomChipContainer);
            _selectedSymptoms.Clear();
            _symptomBtnRefs.Clear();

            var gender = bodyController != null ? bodyController.CurrentGender : BodyGender.Male;
            var visibleSymptoms = AnatomyDatabase.GetVisibleSymptoms(part, gender);
            if (visibleSymptoms == null) return;

            foreach (var sym in visibleSymptoms)
            {
                var symCapture = sym;
                bool active = prevSelected.Contains(sym);
                if (active) _selectedSymptoms.Add(sym);

                string prefix = sym.isRedFlag ? AppLocalization.T("● [急症] ", "● [ER] ") : "+ ";
                var btn = CreateStyledButton(
                    $"Sym_{sym.label}",
                    _symptomChipContainer,
                    prefix + sym.LocalizedLabel,
                    active ? (sym.isRedFlag ? TriagePalette.UrgencyEmergencySoft : TriagePalette.UiAccentTealSoft) : TriagePalette.UiSurface,
                    active ? (sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal)
                           : (sym.isRedFlag ? new Color(0.86f, 0.15f, 0.15f, 0.45f) : TriagePalette.UiBorder),
                    active ? (sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTealHover)
                           : (sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiTextPrimary),
                    0f,
                    46f,
                    () => ToggleSymptomChip(symCapture),
                    flexW: 1f,
                    usePill: false,
                    fontSize: 14,
                    bold: active,
                    alignLeft: true);
                _symptomBtnRefs[symCapture] = btn;
            }
            RebuildParentLayouts(_symptomChipContainer);
        }

        private void ToggleSymptomChip(SymptomOption sym)
        {
            if (_selectedSymptoms.Contains(sym))
                _selectedSymptoms.Remove(sym);
            else
                _selectedSymptoms.Add(sym);

            if (_symptomBtnRefs.TryGetValue(sym, out var b) && b != null)
            {
                bool active = _selectedSymptoms.Contains(sym);
                if (active)
                {
                    b.Background.color = sym.isRedFlag ? TriagePalette.UrgencyEmergencySoft : TriagePalette.UiAccentTealSoft;
                    if (b.Border != null)
                        b.Border.color = sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
                    b.Label.color = sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTealHover;
                    b.Label.fontStyle = FontStyles.Bold;
                }
                else
                {
                    b.Background.color = TriagePalette.UiSurface;
                    if (b.Border != null)
                        b.Border.color = sym.isRedFlag ? new Color(0.86f, 0.15f, 0.15f, 0.45f) : TriagePalette.UiBorder;
                    b.Label.color = sym.isRedFlag ? TriagePalette.UrgencyEmergency : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = FontStyles.Normal;
                }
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
                _urgencyBannerText.text = AppLocalization.T("请先选择部位或输入症状", "Select a body part or enter symptoms first");
                _primaryDeptText.text = AppLocalization.T("待定位部位 / 症状", "Pending selection");
                _secondaryDeptText.text = "";
                _reasoningText.text = "";
                _prepAdviceText.text = "";
                RebuildParentLayouts(_resultCardRoot.transform);
                ScrollRightDrawerToBottom();
                return;
            }

            var selectedList = new List<SymptomOption>(_selectedSymptoms);
            _lastResult = TriageEngine.Evaluate(
                part,
                selectedList,
                customText,
                _severityLevel,
                _durationIndex);

            RenderResultCard(_lastResult);
            UpdateStepperState(2);
            ScrollRightDrawerToBottom();
            OpenTriageResultModal(_lastResult);
        }

        private void RenderResultCard(TriageResult res)
        {
            if (res == null) return;
            _resultCardRoot.SetActive(true);
            _urgencyBannerBg.color = res.urgency switch
            {
                TriageUrgency.Emergency => TriagePalette.UrgencyEmergency,
                TriageUrgency.Prompt => TriagePalette.UrgencyPrompt,
                _ => TriagePalette.UrgencyRoutine
            };
            _urgencyBannerText.text = res.urgencyLabel;
            _primaryDeptText.text = res.LocalizedPrimaryDepartment;
            _primaryDeptText.color = res.isEmergency ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
            var secLoc = res.GetLocalizedSecondaryDepartments();
            _secondaryDeptText.text = secLoc.Count > 0
                ? AppLocalization.T($"备选：{string.Join(" / ", secLoc)}", $"Backup: {string.Join(" / ", secLoc)}")
                : AppLocalization.T("无额外备选科室", "No backup department");
            _reasoningText.text = res.reasoning;
            _prepAdviceText.text = AppLocalization.T($"• 准备：{res.prepAdvice}", $"• Prep: {res.prepAdvice}");
            RebuildParentLayouts(_resultCardRoot.transform);
        }

        // =========================================================================
        // TRIAGE RESULT MODAL POPUP + 3D VIRTUAL HOSPITAL WAYFINDING MAP
        // =========================================================================
        private void BuildTriageResultModal()
        {
            _hospitalMap = GetComponent<Hospital3DMapController>();
            if (_hospitalMap == null)
                _hospitalMap = gameObject.AddComponent<Hospital3DMapController>();
            _hospitalMap.EnsureInitialized();

            // Full-screen translucent dimmed backdrop
            _triageModalOverlay = new GameObject("TriageResultModalOverlay", typeof(RectTransform));
            _triageModalOverlay.transform.SetParent(_rootCanvasRect, false);
            var ovRt = _triageModalOverlay.GetComponent<RectTransform>();
            StretchFull(ovRt);
            var ovImg = _triageModalOverlay.AddComponent<UnityEngine.UI.Image>();
            ovImg.color = new Color(0.05f, 0.12f, 0.14f, 0.62f);

            // Centered Modal Dialog Window (responsive percentage anchors so it fits any resolution cleanly)
            var modalCard = CreateRoundedCard("TriageResultModal", _triageModalOverlay.transform, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: false, withShadow: true);
            var mRt = modalCard.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.05f, 0.07f);
            mRt.anchorMax = new Vector2(0.95f, 0.93f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            // Header bar (66px)
            var header = CreateRoundedCard("ModalHeader", modalCard.transform, TriagePalette.UiSurfaceTint, Color.clear, usePill: false, withShadow: false);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 66f);

            var hdrDiv = CreateImage("ModalHeaderDivider", header.transform, TriagePalette.UiDivider);
            var hdRt = hdrDiv.GetComponent<RectTransform>();
            hdRt.anchorMin = new Vector2(0f, 0f);
            hdRt.anchorMax = new Vector2(1f, 0f);
            hdRt.pivot = new Vector2(0.5f, 0f);
            hdRt.anchoredPosition = Vector2.zero;
            hdRt.sizeDelta = new Vector2(0f, 1.5f);

            var hHlg = header.AddComponent<HorizontalLayoutGroup>();
            hHlg.padding = new RectOffset(24, 20, 12, 12);
            hHlg.spacing = 14f;
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var titleTmp = CreateText("ModalTitle", header.transform, "智能导诊结果 · 医院 3D 科室导航", 20, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(titleTmp, "智能导诊结果 · 医院 3D 科室导航", "Triage Result · 3D Hospital Map");
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(titleTmp.gameObject, prefW: 365f, prefH: 40f);

            // Urgency pill badge in header
            var urgPill = CreateRoundedCard("ModalUrgencyBadge", header.transform, TriagePalette.UrgencyRoutine, Color.clear, usePill: true, withShadow: false);
            var uHlg = urgPill.AddComponent<HorizontalLayoutGroup>();
            uHlg.padding = new RectOffset(14, 14, 6, 6);
            uHlg.childControlWidth = true;
            uHlg.childControlHeight = true;
            SetLayoutElement(urgPill, prefW: 255f, prefH: 34f);
            _modalUrgencyBg = urgPill.GetComponent<UnityEngine.UI.Image>();
            _modalUrgencyText = CreateText("ModalUrgencyText", urgPill.transform, "常规门诊 · 可按预约时段挂号", 14, FontStyles.Bold, Color.white);
            _modalUrgencyText.alignment = TextAlignmentOptions.Center;

            // Spacer
            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(header.transform, false);
            SetLayoutElement(spacer, flexW: 1f, prefH: 20f);

            var finishModalBtn = CreateStyledButton(
                "FinishTriageModalBtn",
                header.transform,
                "结束导诊",
                TriagePalette.UiAccentTeal,
                Color.clear,
                Color.white,
                110f,
                40f,
                FinishTriageAndResetToInitial,
                usePill: true,
                fontSize: 15,
                bold: true);
            BindLoc(finishModalBtn.Label, "结束导诊", "Finish");

            var closeModalBtn = CreateStyledButton(
                "CloseModalBtn",
                header.transform,
                "返回修改",
                TriagePalette.UiSurface,
                TriagePalette.UiBorder,
                TriagePalette.UiTextPrimary,
                104f,
                40f,
                CloseTriageResultModal,
                usePill: true,
                fontSize: 14,
                bold: false);
            BindLoc(closeModalBtn.Label, "返回修改", "Back");

            // Main Split Body: Left Triage Summary (430px) + Right 3D Virtual Hospital Map (flexW: 1)
            var body = new GameObject("ModalBody", typeof(RectTransform));
            body.transform.SetParent(modalCard.transform, false);
            var bodyRt = body.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(20f, 18f);
            bodyRt.offsetMax = new Vector2(-20f, -78f);

            var bodyHlg = body.AddComponent<HorizontalLayoutGroup>();
            bodyHlg.spacing = 18f;
            bodyHlg.childControlWidth = true;
            bodyHlg.childControlHeight = true;
            bodyHlg.childForceExpandWidth = false;
            bodyHlg.childForceExpandHeight = true;

            // --- LEFT COLUMN: Triage Department & Room Number Info ---
            var leftPanel = CreateRoundedCard("ModalLeftInfo", body.transform, TriagePalette.UiSurfaceTint, TriagePalette.UiDivider, usePill: false, withShadow: false);
            SetLayoutElement(leftPanel, prefW: 425f);

            var (_, leftContent) = CreateScrollView("ModalInfoScroll", leftPanel.transform, new Vector2(12f, 68f), new Vector2(-12f, -12f));
            var lcVlg = leftContent.GetComponent<VerticalLayoutGroup>();
            lcVlg.spacing = 14f;
            lcVlg.padding = new RectOffset(4, 8, 4, 10);

            var deptCap = CreateText("ModalDeptCap", leftContent, "建议优先挂号科室", 14, FontStyles.Bold, TriagePalette.UiTextSecondary);
            BindLoc(deptCap, "建议优先挂号科室", "Recommended Department");
            SetLayoutElement(deptCap.gameObject, prefH: 22f);

            _modalPrimaryDeptText = CreateText("ModalPrimaryDept", leftContent, "心血管内科", 28, FontStyles.Bold, TriagePalette.UiAccentTeal);

            // Prominent Floor & Room Location Plaque Card
            var roomPlaque = CreateRoundedCard("RoomLocationPlaque", leftContent, TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, usePill: false, withShadow: false);
            var rpVlg = roomPlaque.AddComponent<VerticalLayoutGroup>();
            rpVlg.padding = new RectOffset(16, 16, 14, 14);
            rpVlg.spacing = 6f;
            rpVlg.childControlWidth = true;
            rpVlg.childControlHeight = true;
            rpVlg.childForceExpandWidth = true;
            rpVlg.childForceExpandHeight = false;

            var plaqueTitle = CreateText("PlaqueCaption", roomPlaque.transform, "诊室精确位置（已在右侧 3D 地图高亮）", 13, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            BindLoc(plaqueTitle, "诊室精确位置（右侧橘色高亮）", "Room Location (Highlighted in Orange)");
            SetLayoutElement(plaqueTitle.gameObject, prefH: 20f);

            _modalFloorRoomText = CreateText("ModalFloorRoom", roomPlaque.transform, "2楼 · 201室", 26, FontStyles.Bold, TriagePalette.UiTextPrimary);
            _modalZoneDeptText = CreateText("ModalZoneDept", roomPlaque.transform, "门诊楼 2楼东区 · 心血管内科", 15, FontStyles.Bold, TriagePalette.UiAccentSky);
            _modalRouteHintText = CreateText("ModalRouteHint", roomPlaque.transform, "路线指引：从1楼门诊大厅乘中央电梯至2楼...", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);

            // Department Switcher Chips (Primary + Secondary Departments clickable to inspect on 3D map)
            var swCap = CreateText("ModalSwitchCap", leftContent, "切换查看关联科室在 3D 医院中的位置：", 13, FontStyles.Bold, TriagePalette.UiTextSecondary);
            BindLoc(swCap, "切换查看关联科室：", "Switch Department on 3D Map:");
            SetLayoutElement(swCap.gameObject, prefH: 20f);

            var swRoot = new GameObject("ModalDeptSwitchRoot", typeof(RectTransform));
            swRoot.transform.SetParent(leftContent, false);
            var swVlg = swRoot.AddComponent<VerticalLayoutGroup>();
            swVlg.spacing = 6f;
            swVlg.childControlWidth = true;
            swVlg.childControlHeight = true;
            swVlg.childForceExpandWidth = true;
            swVlg.childForceExpandHeight = false;
            _modalDeptSwitchRoot = swRoot.transform;

            // Reasoning & Prep Card
            var detailCard = CreateRoundedCard("ModalDetailCard", leftContent, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: false, withShadow: false);
            var dcVlg = detailCard.AddComponent<VerticalLayoutGroup>();
            dcVlg.padding = new RectOffset(14, 14, 12, 12);
            dcVlg.spacing = 8f;
            dcVlg.childControlWidth = true;
            dcVlg.childControlHeight = true;
            dcVlg.childForceExpandWidth = true;
            dcVlg.childForceExpandHeight = false;

            _modalReasoningText = CreateText("ModalReasoning", detailCard.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextPrimary);
            _modalPrepText = CreateText("ModalPrep", detailCard.transform, "", 14, FontStyles.Normal, TriagePalette.UiTextSecondary);

            // Sticky bottom action inside Left Column
            var modalAiBtn = CreateStyledButton(
                "ModalAskAIBtn",
                leftPanel.transform,
                "发给 AI 问诊助手获取深度建议",
                TriagePalette.UiAccentTeal,
                Color.clear,
                TriagePalette.UiTextOnAccent,
                0f,
                46f,
                () =>
                {
                    CloseTriageResultModal();
                    SendCurrentContextToAI();
                },
                usePill: false,
                fontSize: 15,
                bold: true);
            BindLoc(modalAiBtn.Label, "发给 AI 问诊助手获取深度建议", "Ask AI Assistant");
            var maiRt = modalAiBtn.Button.GetComponent<RectTransform>();
            maiRt.anchorMin = new Vector2(0f, 0f);
            maiRt.anchorMax = new Vector2(1f, 0f);
            maiRt.pivot = new Vector2(0.5f, 0f);
            maiRt.anchoredPosition = new Vector2(0f, 12f);
            maiRt.offsetMin = new Vector2(14f, 12f);
            maiRt.offsetMax = new Vector2(-14f, 58f);

            // --- RIGHT COLUMN: Interactive 3D Virtual Hospital Map ---
            var rightPanel = CreateRoundedCard("ModalRight3DMap", body.transform, TriagePalette.UiSurfaceTint, TriagePalette.UiBorder, usePill: false, withShadow: false);
            SetLayoutElement(rightPanel, flexW: 1f);

            // Map Toolbar (48px at top)
            var mapToolbar = new GameObject("MapToolbar", typeof(RectTransform));
            mapToolbar.transform.SetParent(rightPanel.transform, false);
            var mtRt = mapToolbar.GetComponent<RectTransform>();
            mtRt.anchorMin = new Vector2(0f, 1f);
            mtRt.anchorMax = new Vector2(1f, 1f);
            mtRt.pivot = new Vector2(0.5f, 1f);
            mtRt.anchoredPosition = Vector2.zero;
            mtRt.sizeDelta = new Vector2(0f, 52f);

            var mtHlg = mapToolbar.AddComponent<HorizontalLayoutGroup>();
            mtHlg.padding = new RectOffset(14, 14, 8, 8);
            mtHlg.spacing = 8f;
            mtHlg.childAlignment = TextAnchor.MiddleLeft;
            mtHlg.childControlWidth = true;
            mtHlg.childControlHeight = true;
            mtHlg.childForceExpandWidth = false;
            mtHlg.childForceExpandHeight = false;

            var mapTitle = CreateText("MapBarLabel", mapToolbar.transform, "虚拟 3D 医院楼层图", 16, FontStyles.Bold, TriagePalette.UiTextPrimary);
            BindLoc(mapTitle, "虚拟 3D 医院楼层图", "3D Hospital Map");
            mapTitle.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(mapTitle.gameObject, prefW: 162f, prefH: 34f);

            _modalFloorBtns.Clear();
            void AddFloorBtn(string btnName, string labelZh, string labelEn, float w, int idx, Action action)
            {
                var b = CreateStyledButton(
                    btnName, mapToolbar.transform, labelZh,
                    idx == 0 ? TriagePalette.UiAccentTeal : TriagePalette.UiSurface,
                    TriagePalette.UiBorder,
                    idx == 0 ? TriagePalette.UiTextOnAccent : TriagePalette.UiTextPrimary,
                    w, 34f, () =>
                    {
                        action();
                        UpdateModalFloorButtons(idx);
                    }, usePill: true, fontSize: 13, bold: idx == 0);
                BindLoc(b.Label, labelZh, labelEn);
                _modalFloorBtns.Add(b);
            }

            AddFloorBtn("MapModeFocus", "智能定位", "Focus", 82f, 0, () => _hospitalMap.SetViewMode(HospitalMapViewMode.FocusTargetFloor));
            AddFloorBtn("MapModeAll", "全景4层", "All 4F", 78f, 1, () => _hospitalMap.SetViewMode(HospitalMapViewMode.AllFloorsExploded));
            AddFloorBtn("MapFloor1", "1F", "1F", 46f, 2, () => _hospitalMap.SetViewMode(HospitalMapViewMode.SingleFloorOnly, 1));
            AddFloorBtn("MapFloor2", "2F", "2F", 46f, 3, () => _hospitalMap.SetViewMode(HospitalMapViewMode.SingleFloorOnly, 2));
            AddFloorBtn("MapFloor3", "3F", "3F", 46f, 4, () => _hospitalMap.SetViewMode(HospitalMapViewMode.SingleFloorOnly, 3));
            AddFloorBtn("MapFloor4", "4F", "4F", 46f, 5, () => _hospitalMap.SetViewMode(HospitalMapViewMode.SingleFloorOnly, 4));

            var mtSpacer = new GameObject("MapSpacer", typeof(RectTransform));
            mtSpacer.transform.SetParent(mapToolbar.transform, false);
            SetLayoutElement(mtSpacer, flexW: 1f, prefH: 20f);

            var mapResetBtn = CreateStyledButton(
                "MapResetCamBtn", mapToolbar.transform, "重置视角",
                TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary,
                84f, 34f, () => _hospitalMap.ResetOrbitView(), usePill: true, fontSize: 13);
            BindLoc(mapResetBtn.Label, "重置视角", "Reset");

            // 3D Map RenderTexture Viewport
            var vpFrame = CreateRoundedCard("MapViewportFrame", rightPanel.transform, TriagePalette.FromHex("#EBF3F2"), TriagePalette.UiBorder, usePill: false, withShadow: false);
            var vpRt = vpFrame.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(12f, 44f);
            vpRt.offsetMax = new Vector2(-12f, -54f);
            vpFrame.AddComponent<RectMask2D>();
            _modalMapViewportRt = vpRt;

            var rawGo = new GameObject("Hospital3DRawImage", typeof(RectTransform));
            rawGo.transform.SetParent(vpFrame.transform, false);
            StretchFull(rawGo.GetComponent<RectTransform>());
            _modalMapRawImage = rawGo.AddComponent<RawImage>();
            _modalMapRawImage.texture = _hospitalMap.MapRenderTexture;
            _modalMapRawImage.color = Color.white;
            var dragZone = rawGo.AddComponent<HospitalMapDragZone>();
            dragZone.Bind(_hospitalMap);

            // Sibling room number labels on the active floor (so every room shows its room number like 202室/203室)
            _modalSiblingRoomTags.Clear();
            _modalSiblingRoomTexts.Clear();
            foreach (var room in HospitalDirectory.Rooms)
            {
                var rTagGo = CreateRoundedCard($"RoomNumTag_{room.roomId}", vpFrame.transform, new Color(1f, 1f, 1f, 0.88f), TriagePalette.UiBorder, usePill: true, withShadow: false);
                var rRt = rTagGo.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.5f, 0.5f);
                rRt.anchorMax = new Vector2(0.5f, 0.5f);
                rRt.pivot = new Vector2(0.5f, 0.5f);
                rRt.sizeDelta = new Vector2(72f, 24f);
                rTagGo.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                var rTxt = CreateText("Num", rTagGo.transform, room.LocalizedRoomNumber, 12, FontStyles.Bold, TriagePalette.UiTextSecondary);
                rTxt.alignment = TextAlignmentOptions.Center;
                StretchFull(rTxt.GetComponent<RectTransform>());
                rTagGo.SetActive(false);
                _modalSiblingRoomTags[room.roomId] = rRt;
                _modalSiblingRoomTexts[room.roomId] = rTxt;
            }

            // Floating 1F Main Entrance Tag inside Viewport
            var entGo = CreateRoundedCard("ModalEntrancePin", vpFrame.transform, TriagePalette.UiSurface, TriagePalette.UiAccentSky, usePill: true, withShadow: false);
            _modalEntrancePinRt = entGo.GetComponent<RectTransform>();
            _modalEntrancePinRt.anchorMin = new Vector2(0.5f, 0.5f);
            _modalEntrancePinRt.anchorMax = new Vector2(0.5f, 0.5f);
            _modalEntrancePinRt.pivot = new Vector2(0.5f, 0.5f);
            _modalEntrancePinRt.sizeDelta = new Vector2(132f, 28f);
            entGo.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var entTxt = CreateText("EntrancePinText", entGo.transform, "1F 门诊大厅入口", 12, FontStyles.Bold, TriagePalette.UiAccentSky);
            BindLoc(entTxt, "1F 门诊大厅入口", "1F Main Lobby");
            entTxt.alignment = TextAlignmentOptions.Center;
            StretchFull(entTxt.GetComponent<RectTransform>());

            // Floating Central Elevator Tag inside Viewport
            var elevGo = CreateRoundedCard("ModalElevatorPin", vpFrame.transform, TriagePalette.UiSurface, TriagePalette.UiAccentSky, usePill: true, withShadow: false);
            _modalElevatorPinRt = elevGo.GetComponent<RectTransform>();
            _modalElevatorPinRt.anchorMin = new Vector2(0.5f, 0.5f);
            _modalElevatorPinRt.anchorMax = new Vector2(0.5f, 0.5f);
            _modalElevatorPinRt.pivot = new Vector2(0.5f, 0.5f);
            _modalElevatorPinRt.sizeDelta = new Vector2(96f, 26f);
            elevGo.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            var elevTxt = CreateText("ElevatorPinText", elevGo.transform, "中央电梯", 12, FontStyles.Bold, TriagePalette.UiAccentSky);
            BindLoc(elevTxt, "中央电梯", "Elevator");
            elevTxt.alignment = TextAlignmentOptions.Center;
            StretchFull(elevTxt.GetComponent<RectTransform>());

            // Floating 3D-tracked Target Room Callout Tag (on top of all room tags!)
            var pinGo = CreateRoundedCard("ModalRoomPinBadge", vpFrame.transform, TriagePalette.FromHex("#F97316"), Color.white, usePill: true, withShadow: false);
            _modalRoomPinRt = pinGo.GetComponent<RectTransform>();
            _modalRoomPinRt.anchorMin = new Vector2(0.5f, 0.5f);
            _modalRoomPinRt.anchorMax = new Vector2(0.5f, 0.5f);
            _modalRoomPinRt.pivot = new Vector2(0.5f, 0f);
            _modalRoomPinRt.sizeDelta = new Vector2(328f, 40f);
            _modalRoomPinBg = pinGo.GetComponent<UnityEngine.UI.Image>();
            _modalRoomPinBg.raycastTarget = false;

            _modalRoomPinText = CreateText("ModalRoomPinText", pinGo.transform, "2楼 201室 · 心血管内科", 14, FontStyles.Bold, Color.white);
            _modalRoomPinText.alignment = TextAlignmentOptions.Center;
            StretchFull(_modalRoomPinText.GetComponent<RectTransform>());

            // Legend Footer inside Right Panel (36px)
            var legendBar = new GameObject("MapLegendBar", typeof(RectTransform));
            legendBar.transform.SetParent(rightPanel.transform, false);
            var legRt = legendBar.GetComponent<RectTransform>();
            legRt.anchorMin = new Vector2(0f, 0f);
            legRt.anchorMax = new Vector2(1f, 0f);
            legRt.pivot = new Vector2(0.5f, 0f);
            legRt.anchoredPosition = new Vector2(0f, 6f);
            legRt.sizeDelta = new Vector2(-24f, 32f);

            var legTxt = CreateText("MapLegendText", legendBar.transform,
                "橘色高亮房间：目标就诊诊室   |   金色虚线：1F入口 -> 中央电梯 -> 目标诊室   |   拖拽画面可旋转3D楼层 · 滚轮缩放",
                13, FontStyles.Normal, TriagePalette.UiTextSecondary);
            BindLoc(legTxt,
                "橘色高亮房间：目标诊室   |   金色虚线：1F入口 → 电梯 → 目标诊室   |   拖拽旋转 · 滚轮缩放",
                "Orange room: Target clinic   |   Gold dashes: 1F Lobby → Elevator → Room   |   Drag to rotate · Scroll to zoom");
            legTxt.alignment = TextAlignmentOptions.MidlineLeft;
            StretchFull(legTxt.GetComponent<RectTransform>());

            _triageModalOverlay.SetActive(false);
        }

        public void OpenTriageResultModal(TriageResult result)
        {
            if (result == null || _triageModalOverlay == null) return;
            _lastResult = result;
            TriageEngine.RefreshLocalizedText(result);
            PopulateModalContent(result, result.primaryDepartment, result.isEmergency);
            _triageModalOverlay.SetActive(true);
            _triageModalOverlay.transform.SetAsLastSibling();
            _hospitalMap.SetMapRenderingActive(true);
        }

        private void PopulateModalContent(TriageResult result, string activeDeptZh, bool activeIsEmerg)
        {
            _modalUrgencyBg.color = result.urgency switch
            {
                TriageUrgency.Emergency => TriagePalette.UrgencyEmergency,
                TriageUrgency.Prompt => TriagePalette.UrgencyPrompt,
                _ => TriagePalette.UrgencyRoutine
            };
            _modalUrgencyText.text = result.urgencyLabel;
            _modalPrimaryDeptText.text = result.LocalizedPrimaryDepartment;
            _modalPrimaryDeptText.color = result.isEmergency ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
            _modalReasoningText.text = result.reasoning;
            _modalPrepText.text = AppLocalization.T($"• 准备：{result.prepAdvice}", $"• Prep: {result.prepAdvice}");

            ClearChildren(_modalDeptSwitchRoot);
            _modalDeptSwitchBtns.Clear();
            _modalDeptSwitchIsEmergency.Clear();
            var deptsToShow = new List<string> { result.primaryDepartment };
            if (result.secondaryDepartments != null)
            {
                foreach (var sec in result.secondaryDepartments)
                {
                    if (!string.IsNullOrWhiteSpace(sec) && !deptsToShow.Contains(sec))
                        deptsToShow.Add(sec);
                }
            }

            int selectedIdx = 0;
            for (int i = 0; i < deptsToShow.Count; i++)
            {
                int btnIdx = i;
                string dept = deptsToShow[i];
                if (dept == activeDeptZh) selectedIdx = i;
                var mappedRoom = HospitalDirectory.FindRoomForDepartment(dept);
                bool isPrimary = i == 0;
                bool isEmerg = (isPrimary && result.isEmergency) || dept.Contains("急诊");
                string tag = isPrimary ? AppLocalization.T("[首推]", "[Primary]") : AppLocalization.T("[备选]", "[Backup]");
                string labelText = $"{tag} {AppLocalization.TranslateDepartment(dept)}  ({mappedRoom.LocalizedFloorRoom})";
                var btnRef = CreateStyledButton(
                    $"ModalDeptChip_{i}",
                    _modalDeptSwitchRoot,
                    labelText,
                    TriagePalette.UiSurface,
                    TriagePalette.UiBorder,
                    TriagePalette.UiTextPrimary,
                    0f,
                    42f,
                    () =>
                    {
                        FocusHospitalMapOnDepartment(dept, isEmerg);
                        UpdateModalDeptSwitchVisuals(btnIdx);
                    },
                    flexW: 1f,
                    usePill: false,
                    fontSize: 13,
                    bold: isPrimary,
                    alignLeft: true);
                _modalDeptSwitchBtns.Add(btnRef);
                _modalDeptSwitchIsEmergency.Add(isEmerg);
            }

            FocusHospitalMapOnDepartment(activeDeptZh, activeIsEmerg);
            UpdateModalDeptSwitchVisuals(selectedIdx);
            RebuildParentLayouts(_modalDeptSwitchRoot);
        }

        private void UpdateModalDeptSwitchVisuals(int selectedIndex)
        {
            for (int i = 0; i < _modalDeptSwitchBtns.Count; i++)
            {
                bool active = i == selectedIndex;
                bool isEmerg = i < _modalDeptSwitchIsEmergency.Count && _modalDeptSwitchIsEmergency[i];
                var b = _modalDeptSwitchBtns[i];
                if (b == null) continue;

                if (active)
                {
                    if (b.Background != null)
                        b.Background.color = isEmerg ? TriagePalette.UrgencyEmergencySoft : TriagePalette.UiAccentTealSoft;
                    if (b.Border != null)
                        b.Border.color = isEmerg ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTeal;
                    if (b.Label != null)
                    {
                        b.Label.color = isEmerg ? TriagePalette.UrgencyEmergency : TriagePalette.UiAccentTealHover;
                        b.Label.fontStyle = FontStyles.Bold;
                    }
                }
                else
                {
                    if (b.Background != null)
                        b.Background.color = TriagePalette.UiSurface;
                    if (b.Border != null)
                        b.Border.color = TriagePalette.UiBorder;
                    if (b.Label != null)
                    {
                        b.Label.color = TriagePalette.UiTextPrimary;
                        b.Label.fontStyle = FontStyles.Normal;
                    }
                }
            }
        }

        public void CloseTriageResultModal()
        {
            if (_triageModalOverlay != null)
                _triageModalOverlay.SetActive(false);
            if (_hospitalMap != null)
                _hospitalMap.SetMapRenderingActive(false);
        }

        private void FocusHospitalMapOnDepartment(string departmentName, bool isEmergency)
        {
            _modalDeptIsEmergency = isEmergency;
            _modalActiveRoom = HospitalDirectory.FindRoomForDepartment(departmentName);
            _hospitalMap.HighlightRoom(_modalActiveRoom, isEmergency);
            UpdateModalFloorButtons(0);

            _modalFloorRoomText.text = _modalActiveRoom.LocalizedFloorRoom;
            _modalZoneDeptText.text = $"{_modalActiveRoom.LocalizedWingZone} · {_modalActiveRoom.LocalizedDepartmentName}";
            _modalRouteHintText.text = AppLocalization.T($"路线：{_modalActiveRoom.LocalizedRouteHint}", $"Route: {_modalActiveRoom.LocalizedRouteHint}");

            _modalRoomPinBg.color = isEmergency ? TriagePalette.FromHex("#EA580C") : TriagePalette.FromHex("#F97316");
            _modalRoomPinText.text = $"{_modalActiveRoom.LocalizedFloorRoom} · {_modalActiveRoom.LocalizedDepartmentName}";
        }

        private void UpdateModalFloorButtons(int activeIdx)
        {
            for (int i = 0; i < _modalFloorBtns.Count; i++)
            {
                bool active = i == activeIdx;
                var b = _modalFloorBtns[i];
                if (b.Background != null)
                    b.Background.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiSurface;
                if (b.Label != null)
                {
                    b.Label.color = active ? TriagePalette.UiTextOnAccent : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private void UpdateModalMapFloatingPins()
        {
            if (_triageModalOverlay == null || !_triageModalOverlay.activeSelf || _hospitalMap == null || _modalMapViewportRt == null)
                return;

            Vector2 vpSize = _modalMapViewportRt.rect.size;
            if (vpSize.x <= 1f || vpSize.y <= 1f) return;

            // Project sibling room numbers on the active floor (when not in AllFloorsExploded to avoid clutter)
            int activeFloorNum = _hospitalMap.ViewMode == HospitalMapViewMode.SingleFloorOnly
                ? _hospitalMap.IsolatedFloor
                : (_modalActiveRoom != null ? _modalActiveRoom.floor : 1);
            bool showSiblingNumbers = _hospitalMap.ViewMode != HospitalMapViewMode.AllFloorsExploded;

            foreach (var room in HospitalDirectory.Rooms)
            {
                if (!_modalSiblingRoomTags.TryGetValue(room.roomId, out var rRt) || rRt == null) continue;
                bool isTarget = _modalActiveRoom != null && room.roomId == _modalActiveRoom.roomId;
                bool shouldShow = showSiblingNumbers && !isTarget && room.floor == activeFloorNum
                                  && _hospitalMap.TryGetRoomViewportPos(room.roomId, out Vector2 rVp)
                                  && rVp.x > 0.04f && rVp.x < 0.96f && rVp.y > 0.04f && rVp.y < 0.96f;
                rRt.gameObject.SetActive(shouldShow);
                if (shouldShow && _hospitalMap.TryGetRoomViewportPos(room.roomId, out Vector2 posVp))
                {
                    rRt.anchoredPosition = new Vector2((posVp.x - 0.5f) * vpSize.x, (posVp.y - 0.5f) * vpSize.y);
                }
            }

            if (_modalElevatorPinRt != null)
            {
                bool visEl = _hospitalMap.TryGetElevatorViewportPos(out Vector2 vpEl);
                _modalElevatorPinRt.gameObject.SetActive(visEl);
                if (visEl)
                {
                    float lx = Mathf.Clamp((vpEl.x - 0.5f) * vpSize.x, -vpSize.x * 0.5f + 54f, vpSize.x * 0.5f - 54f);
                    float ly = Mathf.Clamp((vpEl.y - 0.5f) * vpSize.y, -vpSize.y * 0.5f + 22f, vpSize.y * 0.5f - 22f);
                    _modalElevatorPinRt.anchoredPosition = new Vector2(lx, ly);
                }
            }

            if (_modalRoomPinRt != null)
            {
                bool vis = _hospitalMap.TryGetTargetRoomViewportPos(out Vector2 vp01);
                _modalRoomPinRt.gameObject.SetActive(vis);
                if (vis)
                {
                    float lx = (vp01.x - 0.5f) * vpSize.x;
                    float ly = (vp01.y - 0.5f) * vpSize.y;
                    float halfW = _modalRoomPinRt.rect.width * 0.5f + 10f;
                    float maxH = vpSize.y * 0.5f - _modalRoomPinRt.rect.height - 10f;
                    lx = Mathf.Clamp(lx, -vpSize.x * 0.5f + halfW, vpSize.x * 0.5f - halfW);
                    ly = Mathf.Clamp(ly, -vpSize.y * 0.5f + 12f, maxH);
                    _modalRoomPinRt.anchoredPosition = new Vector2(lx, ly);
                }
            }

            if (_modalEntrancePinRt != null)
            {
                bool visE = _hospitalMap.TryGetEntranceViewportPos(out Vector2 vpE);
                _modalEntrancePinRt.gameObject.SetActive(visE);
                if (visE)
                {
                    float lx = (vpE.x - 0.5f) * vpSize.x;
                    float ly = (vpE.y - 0.5f) * vpSize.y;
                    lx = Mathf.Clamp(lx, -vpSize.x * 0.5f + 72f, vpSize.x * 0.5f - 72f);
                    ly = Mathf.Clamp(ly, -vpSize.y * 0.5f + 22f, vpSize.y * 0.5f - 22f);
                    _modalEntrancePinRt.anchoredPosition = new Vector2(lx, ly);
                }
            }
        }

        private void ScrollRightDrawerToBottom()
        {
            if (_triageScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                _triageScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private string BuildClinicalContextSummary()
        {
            var sb = new StringBuilder();
            bool en = AppLocalization.IsEnglish;
            var gender = bodyController != null ? bodyController.CurrentGender : BodyGender.Male;
            sb.AppendLine(en
                ? $"- Sex: {(gender == BodyGender.Female ? "Female" : "Male")}"
                : $"- 性别：{(gender == BodyGender.Female ? "女" : "男")}");

            var part = bodyController != null ? bodyController.SelectedPart : null;
            if (part != null)
            {
                var region = AnatomyDatabase.GetRegion(part.regionId);
                sb.AppendLine(en ? $"- Region: {region.LocalizedName}" : $"- 大区：{region.displayName}");
                sb.AppendLine(en ? $"- Part: {part.LocalizedName}" : $"- 位置：{part.displayName}");
            }
            if (_selectedSymptoms.Count > 0)
            {
                var names = new List<string>();
                foreach (var s in _selectedSymptoms) names.Add(s.LocalizedLabel);
                sb.AppendLine(en ? $"- Symptoms: {string.Join(", ", names)}" : $"- 症状：{string.Join("、", names)}");
            }
            if (_customSymptomInput != null && !string.IsNullOrWhiteSpace(_customSymptomInput.text))
                sb.AppendLine(en ? $"- Notes: {_customSymptomInput.text.Trim()}" : $"- 自述：{_customSymptomInput.text.Trim()}");

            string sev = en ? TriageEngine.SeverityLabelsEn[_severityLevel] : TriageEngine.SeverityLabelsZh[_severityLevel];
            string dur = en ? TriageEngine.DurationLabelsEn[_durationIndex] : TriageEngine.DurationLabelsZh[_durationIndex];
            sb.AppendLine(en ? $"- Level: {sev}; Duration: {dur}" : $"- 程度：{sev}；持续：{dur}");
            if (_lastResult != null)
                sb.AppendLine(en ? $"- Local Triage: {_lastResult.LocalizedPrimaryDepartment} ({_lastResult.urgencyLabel})"
                                 : $"- 初筛科室：{_lastResult.primaryDepartment}（{_lastResult.urgencyLabel}）");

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
            AppendChatBubble(false, AppLocalization.T(
                "您好！我是《交互式人体科普和智能导诊系统》AI助手。\n• 可点【器官科普讲解】学习功能、养护与误区\n• 选中症状后点【同步】获取简洁分诊建议\n• 点右上角【API设置】可接入 DeepSeek",
                "Hi! I'm the AI assistant for Interactive Anatomy & Smart Triage.\n• Tap [Organ Info] for science & daily care\n• Tap [Sync] after picking symptoms for triage\n• Open [API] to connect DeepSeek / OpenAI"));
        }

        private void ResetAIChatToWelcome()
        {
            if (aiClient != null)
                aiClient.ClearHistory();
            if (_chatContentRect != null)
                ClearChildren(_chatContentRect);
            if (_chatInput != null)
                _chatInput.text = "";
            AddWelcomeAIMessage();
        }

        // =========================================================================
        // MEDICAL POPULAR SCIENCE VIEW (36 ANATOMICAL PARTS + INTERACTIVE QUIZ)
        // =========================================================================
        private void BuildMedicalScienceView(Transform drawerParent, float tabBarHeight, float footerHeight)
        {
            var (sciScroll, sciContent) = CreateScrollView("ScienceScroll", drawerParent,
                new Vector2(24f, footerHeight + 6f), new Vector2(-20f, -(tabBarHeight + 6f)));
            _scienceScrollRect = sciScroll;
            _scienceContentRect = sciContent;
            var sVlg = sciContent.GetComponent<VerticalLayoutGroup>();
            sVlg.spacing = 12f;
            sVlg.padding = new RectOffset(4, 10, 6, 18);

            // Sticky Science Footer
            _scienceFooter = new GameObject("ScienceFooter", typeof(RectTransform));
            _scienceFooter.transform.SetParent(drawerParent, false);
            var sfImg = _scienceFooter.AddComponent<UnityEngine.UI.Image>();
            sfImg.color = TriagePalette.UiSurface;
            var sfRt = _scienceFooter.GetComponent<RectTransform>();
            sfRt.anchorMin = new Vector2(0f, 0f);
            sfRt.anchorMax = new Vector2(1f, 0f);
            sfRt.pivot = new Vector2(0.5f, 0f);
            sfRt.anchoredPosition = Vector2.zero;
            sfRt.sizeDelta = new Vector2(0f, footerHeight);

            var topDiv = CreateImage("SciFooterTopBorder", _scienceFooter.transform, TriagePalette.UiDivider);
            var tdRt = topDiv.GetComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0f, 1f);
            tdRt.anchorMax = new Vector2(1f, 1f);
            tdRt.pivot = new Vector2(0.5f, 1f);
            tdRt.anchoredPosition = Vector2.zero;
            tdRt.sizeDelta = new Vector2(0f, 1.5f);

            var row = CreateHorizontalRow("SciFooterRow", _scienceFooter.transform, 52f, 10f);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 0.5f);
            rowRt.anchorMax = new Vector2(1f, 0.5f);
            rowRt.pivot = new Vector2(0.5f, 0.5f);
            rowRt.offsetMin = new Vector2(24f, -26f);
            rowRt.offsetMax = new Vector2(-24f, 26f);

            var toTriageBtn = CreateStyledButton("SciToTriageBtn", row.transform, "该部位不适？去智能导诊",
                TriagePalette.UiAccentTeal, Color.clear, Color.white, 0f, 52f,
                () => SwitchRightPanelMode(RightPanelMode.Triage), flexW: 1.55f, usePill: false, fontSize: 15, bold: true);
            BindLoc(toTriageBtn.Label, "该部位不适？去智能导诊", "Check Symptoms → Triage");

            var askSciAiBtn = CreateStyledButton("SciAskAIBtn", row.transform, "AI 深入讲解",
                TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, TriagePalette.UiAccentTealHover, 0f, 52f,
                () =>
                {
                    if (!_aiBubble.IsExpanded) _aiBubble.SetExpanded(true);
                    if (_settingsViewRoot.activeSelf) ToggleAISettingsView();
                    var p = bodyController != null ? bodyController.SelectedPart : null;
                    string topic = p != null ? p.LocalizedName : AppLocalization.T("人体主要脏器", "major human organs");
                    SubmitAIMessage(AppLocalization.T(
                        $"请用简洁3项科普「{topic}」：核心功能、日常养护、常见误区。",
                        $"Give a concise 3-block science summary of '{topic}': Function, Daily Care, and Myth vs Fact."));
                }, flexW: 1f, usePill: false, fontSize: 14, bold: true);
            BindLoc(askSciAiBtn.Label, "AI 深入讲解", "Ask AI");

            _scienceScrollRect.gameObject.SetActive(false);
            _scienceFooter.SetActive(false);
            RefreshMedicalScienceView();
        }

        private void SwitchRightPanelMode(RightPanelMode mode)
        {
            _panelMode = mode;
            UpdateRightModeTabVisuals();
            bool isSci = mode == RightPanelMode.Science;

            if (_triageScrollRect != null) _triageScrollRect.gameObject.SetActive(!isSci);
            if (_triageFooter != null) _triageFooter.SetActive(!isSci);
            if (_scienceScrollRect != null) _scienceScrollRect.gameObject.SetActive(isSci);
            if (_scienceFooter != null) _scienceFooter.SetActive(isSci);

            if (isSci)
            {
                RefreshMedicalScienceView();
                if (_scienceScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    _scienceScrollRect.verticalNormalizedPosition = 1f;
                }
            }
        }

        private void UpdateRightModeTabVisuals()
        {
            bool isSci = _panelMode == RightPanelMode.Science;
            if (_tabTriageBtn != null)
            {
                _tabTriageBtn.Background.color = !isSci ? TriagePalette.UiAccentTeal : Color.clear;
                _tabTriageBtn.Label.color = !isSci ? Color.white : TriagePalette.UiTextSecondary;
                _tabTriageBtn.Label.fontStyle = !isSci ? FontStyles.Bold : FontStyles.Normal;
            }
            if (_tabScienceBtn != null)
            {
                _tabScienceBtn.Background.color = isSci ? TriagePalette.UiAccentTeal : Color.clear;
                _tabScienceBtn.Label.color = isSci ? Color.white : TriagePalette.UiTextSecondary;
                _tabScienceBtn.Label.fontStyle = isSci ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void RefreshMedicalScienceView()
        {
            if (_scienceContentRect == null) return;
            ClearChildren(_scienceContentRect);

            var part = bodyController != null ? bodyController.SelectedPart : null;
            bool en = AppLocalization.IsEnglish;

            if (part == null)
            {
                // Featured Popular Science Landing Overview
                var heroCard = CreateRoundedCard("SciHeroCard", _scienceContentRect, TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, usePill: false, withShadow: false);
                var hVlg = heroCard.AddComponent<VerticalLayoutGroup>();
                hVlg.padding = new RectOffset(16, 16, 14, 14);
                hVlg.spacing = 6f;
                hVlg.childControlWidth = true;
                hVlg.childControlHeight = true;
                hVlg.childForceExpandWidth = true;
                hVlg.childForceExpandHeight = false;

                CreateText("SciHeroTitle", heroCard.transform,
                    en ? "Interactive Human Science" : "交互式人体医学科普", 20, FontStyles.Bold, TriagePalette.UiAccentTealHover);
                CreateText("SciHeroDesc", heroCard.transform,
                    en ? "Tap any 3D body part to explore how it works, daily care habits, myths vs facts, and a quick quiz—or pick a featured organ below."
                       : "点击左侧任意 3D 部位即可查看生理功能、日常养护、常见误区辟谣与互动小测验；也可从下方热门专题直达。",
                    14, FontStyles.Normal, TriagePalette.UiTextPrimary);

                var featLbl = CreateText("FeatLbl", _scienceContentRect,
                    en ? "Featured Organ Guides:" : "热门器官科普专题：", 15, FontStyles.Bold, TriagePalette.UiTextPrimary);
                SetLayoutElement(featLbl.gameObject, prefH: 24f);

                foreach (string pid in MedicalScienceDatabase.FeaturedTopicPartIds)
                {
                    var pInfo = AnatomyDatabase.GetPart(pid);
                    var sci = MedicalScienceDatabase.GetScienceForPart(pid);
                    if (pInfo == null || sci == null) continue;
                    string capturedId = pid;
                    CreateStyledButton($"SciFeat_{pid}", _scienceContentRect,
                        $"{pInfo.LocalizedName}  ·  {sci.LocalizedSystem}",
                        TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary,
                        0f, 48f, () =>
                        {
                            bodyController?.SelectPartById(capturedId);
                            SwitchRightPanelMode(RightPanelMode.Science);
                        }, flexW: 1f, usePill: false, fontSize: 14, bold: true, alignLeft: true);
                }

                RebuildParentLayouts(_scienceContentRect);
                ApplyActiveFontToAllUI();
                return;
            }

            if (_lastQuizPartId != part.partId)
            {
                _lastQuizPartId = part.partId;
                _selectedQuizAnswer = -1;
            }

            var info = MedicalScienceDatabase.GetScienceForPart(part.partId);

            // Header: Part Title + System Badge
            var titleTmp = CreateText("SciPartTitle", _scienceContentRect, part.LocalizedName, 22, FontStyles.Bold, TriagePalette.UiTextPrimary);
            SetLayoutElement(titleTmp.gameObject, prefH: 30f);

            var sysRow = CreateHorizontalRow("SciSysRow", _scienceContentRect, 28f, 8f);
            sysRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            var sysBadge = CreateRoundedCard("SciSysBadge", sysRow.transform, TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, usePill: true, withShadow: false);
            var sbHlg = sysBadge.AddComponent<HorizontalLayoutGroup>();
            sbHlg.padding = new RectOffset(14, 14, 4, 4);
            sbHlg.childControlWidth = true;
            sbHlg.childControlHeight = true;
            sbHlg.childForceExpandWidth = false;
            SetLayoutElement(sysBadge, flexW: 0f, prefH: 26f);
            var sysTxt = CreateText("SysTxt", sysBadge.transform, info.LocalizedSystem, 12, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            sysTxt.alignment = TextAlignmentOptions.Center;
            sysTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Card 1: Fun Fact / Key Metric
            var factCard = CreateScienceBlockCard(en ? "Did You Know?" : "趣味冷知识", info.LocalizedFunFact,
                TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, TriagePalette.UiAccentTealHover);
            factCard.transform.SetParent(_scienceContentRect, false);

            // Card 2: Core Physiological Functions
            var fnCard = CreateScienceBlockCard(en ? "How It Works" : "核心生理功能", info.LocalizedFunctions,
                TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiAccentTeal);
            fnCard.transform.SetParent(_scienceContentRect, false);

            // Card 3: Common Conditions
            var condCard = CreateScienceBlockCard(en ? "Common Conditions" : "常见相关疾病", info.LocalizedConditions,
                TriagePalette.UiSurfaceTint, TriagePalette.UiDivider, TriagePalette.UiAccentSky);
            condCard.transform.SetParent(_scienceContentRect, false);

            // Card 4: Daily Care & Prevention
            var careCard = CreateScienceBlockCard(en ? "Daily Care & Prevention" : "日常科学养护", info.LocalizedDailyCare,
                TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiAccentTeal);
            careCard.transform.SetParent(_scienceContentRect, false);

            // Card 5: Myth vs. Fact
            var mythCard = CreateScienceBlockCard(en ? "Myth vs. Fact" : "常见误区辟谣", info.LocalizedMythFact,
                TriagePalette.UrgencyPromptSoft, new Color(0.85f, 0.47f, 0.02f, 0.40f), TriagePalette.UrgencyPrompt);
            mythCard.transform.SetParent(_scienceContentRect, false);

            // Card 6: Interactive Micro-Quiz
            if (info.quiz != null)
            {
                var qCard = CreateRoundedCard("SciQuizCard", _scienceContentRect, TriagePalette.UiSurface, TriagePalette.UiAccentTealBorder, usePill: false, withShadow: false);
                var qVlg = qCard.AddComponent<VerticalLayoutGroup>();
                qVlg.padding = new RectOffset(14, 14, 12, 12);
                qVlg.spacing = 8f;
                qVlg.childControlWidth = true;
                qVlg.childControlHeight = true;
                qVlg.childForceExpandWidth = true;
                qVlg.childForceExpandHeight = false;

                CreateText("QuizTag", qCard.transform, en ? "Quick Health Quiz" : "互动科普小测验", 13, FontStyles.Bold, TriagePalette.UiAccentTeal);
                CreateText("QuizQ", qCard.transform, info.quiz.LocalizedQuestion, 14, FontStyles.Bold, TriagePalette.UiTextPrimary);

                var opts = info.quiz.LocalizedOptions;
                for (int i = 0; i < opts.Length; i++)
                {
                    int optIdx = i;
                    bool answered = _selectedQuizAnswer >= 0;
                    bool isChosen = optIdx == _selectedQuizAnswer;
                    bool isCorrect = optIdx == info.quiz.correctIndex;

                    Color bg = TriagePalette.UiSurface;
                    Color border = TriagePalette.UiBorder;
                    Color txtCol = TriagePalette.UiTextPrimary;
                    string prefix = $"{(char)('A' + i)}. ";

                    if (answered)
                    {
                        if (isCorrect)
                        {
                            bg = TriagePalette.UrgencyRoutineSoft;
                            border = TriagePalette.UiAccentTeal;
                            txtCol = TriagePalette.UiAccentTealHover;
                            prefix = AppLocalization.T("[正确] ", "[OK] ");
                        }
                        else if (isChosen)
                        {
                            bg = TriagePalette.UrgencyEmergencySoft;
                            border = TriagePalette.UrgencyEmergency;
                            txtCol = TriagePalette.UrgencyEmergency;
                            prefix = AppLocalization.T("[错误] ", "[X] ");
                        }
                    }

                    CreateStyledButton($"QuizOpt_{i}", qCard.transform, prefix + opts[i],
                        bg, border, txtCol, 0f, 40f,
                        () =>
                        {
                            _selectedQuizAnswer = optIdx;
                            RefreshMedicalScienceView();
                        }, flexW: 1f, usePill: false, fontSize: 13, bold: answered && (isCorrect || isChosen), alignLeft: true);
                }

                if (_selectedQuizAnswer >= 0)
                {
                    bool right = _selectedQuizAnswer == info.quiz.correctIndex;
                    string statusPrefix = right
                        ? AppLocalization.T("回答正确！", "Correct! ")
                        : AppLocalization.T("答错了：", "Not quite: ");
                    var expTxt = CreateText("QuizExp", qCard.transform, statusPrefix + info.quiz.LocalizedExplanation,
                        13, FontStyles.Normal, right ? TriagePalette.UiAccentTealHover : TriagePalette.UiTextPrimary);
                    expTxt.textWrappingMode = TextWrappingModes.Normal;
                }
            }

            RebuildParentLayouts(_scienceContentRect);
            ApplyActiveFontToAllUI();
        }

        private GameObject CreateScienceBlockCard(string title, string body, Color fill, Color border, Color titleColor)
        {
            var card = new GameObject($"SciCard_{title}", typeof(RectTransform));
            var img = card.AddComponent<UnityEngine.UI.Image>();
            img.sprite = RuntimeUISprites.RoundedRect;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = fill;
            if (border.a > 0.01f)
                AttachCrispBorder(card.transform, border, false);

            var vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 12);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateText("Heading", card.transform, title, 13, FontStyles.Bold, titleColor);
            CreateText("Body", card.transform, body, 14, FontStyles.Normal, TriagePalette.UiTextPrimary);
            return card;
        }

        // =========================================================================
        // FINISH TRIAGE -> RESET TO INITIAL MODE
        // =========================================================================
        public void FinishTriageAndResetToInitial()
        {
            CloseTriageResultModal();

            if (_customSymptomInput != null)
                _customSymptomInput.text = "";
            _selectedSymptoms.Clear();
            _severityLevel = 1;
            _durationIndex = 0;
            RefreshSegmentButtons(_severityBtns, _severityLevel);
            RefreshSegmentButtons(_durationBtns, _durationIndex);
            _lastResult = null;
            if (_resultCardRoot != null)
                _resultCardRoot.SetActive(false);

            bodyController?.ResetToOverview();
            cameraController?.SetOverviewPreset(10f, 8f);
            UpdateViewPresetVisuals(0);
            UpdateLayerFilterVisuals(0);

            SwitchRightPanelMode(RightPanelMode.Triage);
            if (_triageScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                _triageScrollRect.verticalNormalizedPosition = 1f;
            }

            if (_aiBubble != null && _aiBubble.IsExpanded)
                _aiBubble.SetExpanded(false);
            ResetAIChatToWelcome();

            if (_hoverTipText != null)
                _hoverTipText.text = AppLocalization.T("本次导诊已结束，已恢复初始状态", "Triage finished — reset to initial mode");
        }

        // =========================================================================
        // INTERACTIVE 4-STEP ONBOARDING WALKTHROUGH
        // =========================================================================
        private void BuildOnboardingGuide()
        {
            _onboardingOverlay = new GameObject("OnboardingOverlay", typeof(RectTransform));
            _onboardingOverlay.transform.SetParent(_rootCanvasRect, false);
            StretchFull(_onboardingOverlay.GetComponent<RectTransform>());
            var bg = _onboardingOverlay.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.05f, 0.14f, 0.16f, 0.50f);

            var card = CreateRoundedCard("OnboardingCard", _onboardingOverlay.transform, TriagePalette.UiSurface, TriagePalette.UiBorder, usePill: false, withShadow: true);
            var cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(640f, 348f);

            // Top row: Step badge + Dots + Skip button
            var topRow = CreateHorizontalRow("OnboardTopRow", card.transform, 38f, 10f);
            var trRt = topRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.offsetMin = new Vector2(28f, -56f);
            trRt.offsetMax = new Vector2(-28f, -18f);
            var trHlg = topRow.GetComponent<HorizontalLayoutGroup>();
            trHlg.childAlignment = TextAnchor.MiddleLeft;
            trHlg.childForceExpandHeight = false;

            var badgeGo = CreateRoundedCard("StepBadge", topRow.transform, TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, usePill: true, withShadow: false);
            SetLayoutElement(badgeGo, prefW: 120f, prefH: 30f);
            _onboardStepBadge = CreateText("BadgeTxt", badgeGo.transform, "引导 1 / 4", 13, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            _onboardStepBadge.alignment = TextAlignmentOptions.Center;
            StretchFull(_onboardStepBadge.GetComponent<RectTransform>());

            for (int i = 0; i < 4; i++)
            {
                var dotGo = new GameObject($"Dot_{i}", typeof(RectTransform));
                dotGo.transform.SetParent(topRow.transform, false);
                var dotImg = dotGo.AddComponent<UnityEngine.UI.Image>();
                dotImg.sprite = RuntimeUISprites.Circle;
                dotImg.raycastTarget = false;
                SetLayoutElement(dotGo, prefW: 10f, prefH: 10f);
                _onboardDots[i] = dotImg;
            }

            var sp = new GameObject("Spacer", typeof(RectTransform));
            sp.transform.SetParent(topRow.transform, false);
            SetLayoutElement(sp, flexW: 1f, prefH: 10f);

            var skipBtn = CreateStyledButton("SkipGuideBtn", topRow.transform, "跳过引导",
                Color.clear, Color.clear, TriagePalette.UiTextMuted, 86f, 34f,
                () => CloseOnboardingGuide(goToScience: false), fontSize: 13);
            BindLoc(skipBtn.Label, "跳过引导", "Skip");

            // Body section
            var body = new GameObject("OnboardBody", typeof(RectTransform));
            body.transform.SetParent(card.transform, false);
            var bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(36f, 88f);
            bRt.offsetMax = new Vector2(-36f, -74f);
            var bVlg = body.AddComponent<VerticalLayoutGroup>();
            bVlg.spacing = 14f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            _onboardTitle = CreateText("OnboardTitle", body.transform, "", 24, FontStyles.Bold, TriagePalette.UiAccentTealHover);
            _onboardBody = CreateText("OnboardDesc", body.transform, "", 16, FontStyles.Normal, TriagePalette.UiTextPrimary);
            _onboardBody.lineSpacing = 14f;

            // Divider above footer
            var div = CreateImage("OnboardDivider", card.transform, TriagePalette.UiDivider);
            var dRt = div.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.pivot = new Vector2(0.5f, 0f);
            dRt.offsetMin = new Vector2(28f, 76f);
            dRt.offsetMax = new Vector2(-28f, 77.5f);

            // Footer buttons
            var footRow = CreateHorizontalRow("OnboardFooter", card.transform, 46f, 10f);
            var fRt = footRow.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.offsetMin = new Vector2(28f, 18f);
            fRt.offsetMax = new Vector2(-28f, 64f);
            footRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;

            _onboardScienceShortcutBtn = CreateStyledButton("OnboardSciBtn", footRow.transform, "先逛医学科普",
                TriagePalette.UiAccentTealSoft, TriagePalette.UiAccentTealBorder, TriagePalette.UiAccentTealHover,
                148f, 44f, () => CloseOnboardingGuide(goToScience: true), usePill: true, fontSize: 14, bold: true);
            BindLoc(_onboardScienceShortcutBtn.Label, "先逛医学科普", "Explore Science");

            var fSp = new GameObject("FootSpacer", typeof(RectTransform));
            fSp.transform.SetParent(footRow.transform, false);
            SetLayoutElement(fSp, flexW: 1f, prefH: 10f);

            _onboardPrevBtn = CreateStyledButton("OnboardPrevBtn", footRow.transform, "上一步",
                TriagePalette.UiSurface, TriagePalette.UiBorder, TriagePalette.UiTextPrimary,
                104f, 44f, () => UpdateOnboardingStep(_onboardStepIndex - 1), usePill: true, fontSize: 14);
            BindLoc(_onboardPrevBtn.Label, "上一步", "Back");

            _onboardNextBtn = CreateStyledButton("OnboardNextBtn", footRow.transform, "下一步",
                TriagePalette.UiAccentTeal, Color.clear, Color.white,
                128f, 44f, () =>
                {
                    if (_onboardStepIndex >= 3)
                        CloseOnboardingGuide(goToScience: false);
                    else
                        UpdateOnboardingStep(_onboardStepIndex + 1);
                }, usePill: true, fontSize: 15, bold: true);

            _onboardingOverlay.SetActive(false);
        }

        public void OpenOnboardingGuide(int startStep = 0)
        {
            if (_onboardingOverlay == null) return;
            _onboardingOverlay.SetActive(true);
            _onboardingOverlay.transform.SetAsLastSibling();
            UpdateOnboardingStep(Mathf.Clamp(startStep, 0, 3));
        }

        private void UpdateOnboardingStep(int stepIdx)
        {
            _onboardStepIndex = Mathf.Clamp(stepIdx, 0, 3);
            bool en = AppLocalization.IsEnglish;

            _onboardStepBadge.text = en ? $"Guide {_onboardStepIndex + 1} / 4" : $"引导 {_onboardStepIndex + 1} / 4";
            for (int i = 0; i < 4; i++)
            {
                if (_onboardDots[i] != null)
                    _onboardDots[i].color = i == _onboardStepIndex ? TriagePalette.UiAccentTeal : TriagePalette.UiBorder;
            }

            switch (_onboardStepIndex)
            {
                case 0:
                    _onboardTitle.text = en
                        ? "Welcome to Interactive Anatomy & Smart Triage"
                        : "欢迎使用《交互式人体科普和智能导诊系统》";
                    _onboardBody.text = en
                        ? "•  Dual Mode: Explore 36 clickable 3D organs for Medical Science AND run Smart Triage.\n•  Male & Female Models: Anatomically distinct shells, pelvis, and symptom filters.\n•  Bilingual Support: Switch 中文 / EN live anytime from the top bar."
                        : "•  双核模式：支持 3D 交互式【医学科普】探索与【智能导诊】科室推荐。\n•  男女双模型：独立建模胸廓、骨盆、子宫/前列腺及对应专属症状。\n•  中英双语：点击右上角「中文 / EN」即可实时无重启切换。";
                    break;
                case 1:
                    _onboardTitle.text = en
                        ? "Step 2 · 3D Model Controls"
                        : "第 2 步 · 自由查看 3D 人体模型";
                    _onboardBody.text = en
                        ? "•  Rotate & Zoom: Drag to rotate (mouse-aligned), scroll or pinch to zoom.\n•  Layer Dock (Left): Quickly switch Overview / Front / Back or isolate Skin, Skeleton, and Organs.\n•  Top Bar: Toggle Male/Female models or tap Reset anytime."
                        : "•  旋转缩放：拖动旋转（上下拖动与鼠标同向），滚轮或双指平滑缩放。\n•  左侧控制栏：一键切换总览/正面/背面，或单独查看皮肤、骨骼、深层脏器。\n•  顶部栏：随时切换男女人体模型或重置视角。";
                    break;
                case 2:
                    _onboardTitle.text = en
                        ? "Step 3 · Exploded Layers & Medical Science"
                        : "第 3 步 · 分层展开与医学科普";
                    _onboardBody.text = en
                        ? "•  Click any body region to smoothly explode its skin, bone, and organ layers.\n•  Switch the right panel to [Medical Science] to read core functions, daily care, myth busters, and take a quick interactive quiz.\n•  Try tapping [Heart] or [Lungs] to preview!"
                        : "•  点击任意身体部位，皮肤、骨骼与脏器会向外侧清晰分层展开。\n•  切换右侧【医学科普】标签，查看生理功能、日常养护、误区辟谣与互动小测验。\n•  也可点击「热门器官科普专题」直接定位心、肺、脑、肝、胃、肾。";
                    break;
                default:
                    _onboardTitle.text = en
                        ? "Step 4 · Smart Triage, 3D Map & Reset"
                        : "第 4 步 · 智能导诊、3D 地图与结束重置";
                    _onboardBody.text = en
                        ? "•  Pick symptoms & severity, then tap [Get Department Recommendation] to view the 3D Hospital Map (orange clinic + gold dashed route).\n•  Drag the AI Assistant capsule anytime for science or triage advice.\n•  When done, tap [Finish] to reset the system cleanly for the next user."
                        : "•  勾选症状与程度后点击「智能分诊」，弹窗展示橘色高亮诊室与金色虚线导航路线。\n•  右下角可拖动 AI 助手支持自定义 DeepSeek 等接口。\n•  导诊完成后点击【结束导诊】，一键清空记录并恢复初始模式。";
                    break;
            }

            _onboardPrevBtn.Button.gameObject.SetActive(_onboardStepIndex > 0);
            _onboardScienceShortcutBtn.Button.gameObject.SetActive(_onboardStepIndex == 3);
            _onboardNextBtn.Label.text = _onboardStepIndex == 3
                ? AppLocalization.T("开始体验", "Get Started")
                : AppLocalization.T("下一步", "Next");

            ApplyActiveFontToAllUI();
        }

        private void CloseOnboardingGuide(bool goToScience)
        {
            if (_onboardingOverlay != null)
                _onboardingOverlay.SetActive(false);

            bodyController?.ResetToOverview();
            cameraController?.SetOverviewPreset(10f, 8f);
            UpdateViewPresetVisuals(0);
            UpdateLayerFilterVisuals(0);
            SwitchRightPanelMode(goToScience ? RightPanelMode.Science : RightPanelMode.Triage);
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
            rHlg.padding = isUser ? new RectOffset(48, 4, 2, 2) : new RectOffset(4, 48, 2, 2);
            rHlg.childControlWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childForceExpandHeight = false;

            var card = CreateRoundedCard(
                "Bubble",
                row.transform,
                isUser ? TriagePalette.ChatUserBubble : TriagePalette.ChatAiBubble,
                isUser ? Color.clear : TriagePalette.UiDivider,
                usePill: false,
                withShadow: false);
            var cVlg = card.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(14, 14, 10, 10);
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            Color txtColor = isUser ? TriagePalette.UiTextOnAccent : TriagePalette.UiTextPrimary;
            var msgTmp = CreateText("MsgText", card.transform, text, 15, FontStyles.Normal, txtColor);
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
                _aiProviderBadge.text = AppLocalization.T("本地预问诊", "Offline Mode");
                _aiProviderBadge.color = TriagePalette.UiTextSecondary;
            }
            else
            {
                _aiProviderBadge.text = string.IsNullOrWhiteSpace(aiClient.Config.modelName)
                    ? AppLocalization.T("自定义API", "Custom API")
                    : aiClient.Config.modelName;
                _aiProviderBadge.color = TriagePalette.UiAccentTeal;
            }
        }

        // =========================================================================
        // CLINICAL UI HELPER BUILDERS
        // =========================================================================
        private static void RefreshSegmentButtons(List<StyledButtonRef> buttons, int activeIdx)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                bool active = i == activeIdx;
                var b = buttons[i];
                if (b.Background != null)
                    b.Background.color = active ? TriagePalette.UiAccentTealSoft : TriagePalette.UiSurface;
                if (b.Border != null)
                    b.Border.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiBorder;
                if (b.Label != null)
                {
                    b.Label.color = active ? TriagePalette.UiAccentTeal : TriagePalette.UiTextPrimary;
                    b.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private GameObject CreateSectionContainer(string name, Transform parent, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return go;
        }

        private void CreateSectionHeader(Transform parent, string titleZh, string titleEn, out TextMeshProUGUI rightTag)
        {
            var row = CreateHorizontalRow($"Hdr_{titleZh}", parent, 26f, 8f);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childForceExpandHeight = false;

            var barGo = new GameObject("AccentBar", typeof(RectTransform));
            barGo.transform.SetParent(row.transform, false);
            var barImg = barGo.AddComponent<UnityEngine.UI.Image>();
            barImg.sprite = RuntimeUISprites.PillRect;
            barImg.type = UnityEngine.UI.Image.Type.Sliced;
            barImg.color = TriagePalette.UiAccentTeal;
            barImg.raycastTarget = false;
            SetLayoutElement(barGo, prefW: 4f, prefH: 18f);

            var title = CreateText("Title", row.transform, titleZh, 16, FontStyles.Bold, TriagePalette.UiAccentTeal);
            BindLoc(title, titleZh, titleEn);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            SetLayoutElement(title.gameObject, prefW: 170f, prefH: 24f);

            rightTag = CreateText("StatusTag", row.transform, "", 13, FontStyles.Normal, TriagePalette.UiTextMuted);
            rightTag.alignment = TextAlignmentOptions.MidlineRight;
            SetLayoutElement(rightTag.gameObject, flexW: 1f, prefH: 24f);
        }

        private void CreateHorizontalDivider(Transform parent)
        {
            var div = CreateImage("Divider", parent, TriagePalette.UiDivider);
            SetLayoutElement(div.gameObject, prefH: 1.5f);
        }

        private GameObject CreateElevatedCard(string name, Transform parent, Color fill, int padding, float spacing)
        {
            var card = CreateRoundedCard(name, parent, fill, TriagePalette.UiBorder, usePill: false, withShadow: true);
            var vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(padding, padding, padding, padding);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return card;
        }

        private GameObject CreateRoundedCard(string name, Transform parent, Color fillColor, Color borderColor, bool usePill, bool withShadow)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            if (withShadow)
            {
                // Layer 0 (behind card): soft diffused clinical drop shadow
                var shadowGo = new GameObject("SoftShadow", typeof(RectTransform));
                shadowGo.transform.SetParent(go.transform, false);
                var sImg = shadowGo.AddComponent<UnityEngine.UI.Image>();
                sImg.sprite = RuntimeUISprites.SoftShadow;
                sImg.type = UnityEngine.UI.Image.Type.Sliced;
                sImg.color = TriagePalette.UiShadow;
                sImg.raycastTarget = false;
                var sLe = shadowGo.AddComponent<LayoutElement>();
                sLe.ignoreLayout = true;
                var sRt = shadowGo.GetComponent<RectTransform>();
                sRt.anchorMin = Vector2.zero;
                sRt.anchorMax = Vector2.one;
                sRt.offsetMin = new Vector2(-14f, -18f);
                sRt.offsetMax = new Vector2(14f, 10f);

                // Layer 1 (card surface above shadow): crisp rounded fill receiving pointer events
                var fillGo = new GameObject("CardFill", typeof(RectTransform));
                fillGo.transform.SetParent(go.transform, false);
                var fImg = fillGo.AddComponent<UnityEngine.UI.Image>();
                fImg.sprite = usePill ? RuntimeUISprites.PillRect : RuntimeUISprites.RoundedRect;
                fImg.type = UnityEngine.UI.Image.Type.Sliced;
                fImg.color = fillColor;
                fImg.raycastTarget = true;
                var fLe = fillGo.AddComponent<LayoutElement>();
                fLe.ignoreLayout = true;
                StretchFull(fillGo.GetComponent<RectTransform>());
            }
            else
            {
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = usePill ? RuntimeUISprites.PillRect : RuntimeUISprites.RoundedRect;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = fillColor;
            }

            if (borderColor.a > 0.01f)
            {
                AttachCrispBorder(go.transform, borderColor, usePill);
            }

            return go;
        }

        private static UnityEngine.UI.Image AttachCrispBorder(Transform parent, Color borderColor, bool usePill)
        {
            var bGo = new GameObject("BorderOverlay", typeof(RectTransform));
            bGo.transform.SetParent(parent, false);
            var bImg = bGo.AddComponent<UnityEngine.UI.Image>();
            bImg.sprite = usePill ? RuntimeUISprites.PillBorder : RuntimeUISprites.RoundedBorder;
            bImg.type = UnityEngine.UI.Image.Type.Sliced;
            bImg.color = borderColor;
            bImg.raycastTarget = false;
            var bLe = bGo.AddComponent<LayoutElement>();
            bLe.ignoreLayout = true;
            StretchFull(bGo.GetComponent<RectTransform>());
            return bImg;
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
            var f = ActiveFont;
            if (f != null) tmp.font = f;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private StyledButtonRef CreateStyledButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color borderColor,
            Color textColor,
            float width,
            float height,
            Action onClick,
            float flexW = 0f,
            bool usePill = false,
            int fontSize = 15,
            bool bold = false,
            bool alignLeft = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = usePill ? RuntimeUISprites.PillRect : RuntimeUISprites.RoundedRect;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = bgColor;

            UnityEngine.UI.Image borderImg = null;
            if (borderColor.a > 0.01f)
            {
                borderImg = AttachCrispBorder(go.transform, borderColor, usePill);
            }

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cols = btn.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(0.96f, 0.99f, 0.98f, 1f);
            cols.pressedColor = new Color(0.88f, 0.94f, 0.93f, 1f);
            cols.selectedColor = Color.white;
            cols.fadeDuration = 0.08f;
            btn.colors = cols;
            btn.onClick.AddListener(() => onClick?.Invoke());

            SetLayoutElement(go, prefW: width > 0 ? width : -1f, prefH: height, flexW: flexW > 0 ? flexW : -1f);

            var txt = CreateText("Label", go.transform, label, fontSize, bold ? FontStyles.Bold : FontStyles.Normal, textColor);
            txt.alignment = alignLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            var tRt = txt.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(alignLeft ? 14f : 8f, 2f);
            tRt.offsetMax = new Vector2(alignLeft ? -12f : -8f, -2f);

            return new StyledButtonRef
            {
                Button = btn,
                Background = img,
                Border = borderImg,
                Label = txt
            };
        }

        private TMP_InputField CreateInputField(string name, Transform parent, string placeholder, float height, bool multiLine)
        {
            var go = CreateRoundedCard(name, parent, TriagePalette.UiInputBg, TriagePalette.UiBorder, usePill: false, withShadow: false);
            SetLayoutElement(go, prefH: height);

            var viewport = new GameObject("Text Area", typeof(RectTransform));
            viewport.transform.SetParent(go.transform, false);
            viewport.AddComponent<RectMask2D>();
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(14f, 10f);
            vpRt.offsetMax = new Vector2(-14f, -10f);

            var ph = CreateText("Placeholder", viewport.transform, placeholder, 15, FontStyles.Normal, TriagePalette.UiTextMuted);
            ph.alignment = multiLine ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            StretchFull(ph.GetComponent<RectTransform>());

            var txt = CreateText("Text", viewport.transform, "", 15, FontStyles.Normal, TriagePalette.UiTextPrimary);
            txt.alignment = multiLine ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            StretchFull(txt.GetComponent<RectTransform>());

            var input = go.AddComponent<TMP_InputField>();
            input.textViewport = vpRt;
            input.textComponent = txt;
            input.placeholder = ph;
            input.caretColor = TriagePalette.UiAccentTeal;
            input.selectionColor = new Color(TriagePalette.UiAccentTeal.r, TriagePalette.UiAccentTeal.g, TriagePalette.UiAccentTeal.b, 0.22f);
            input.lineType = multiLine ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            var f = ActiveFont;
            if (f != null) input.fontAsset = f;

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
            scroll.elasticity = 0.08f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 32f;

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svGo.transform, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            StretchFull(vpRt);
            var vpImg = vpGo.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.005f); // Receives touch drag & wheel scroll inside Viewport
            vpGo.AddComponent<RectMask2D>();

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpGo.transform, false);
            var cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = Vector2.zero;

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

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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
            var le = go.GetComponent<LayoutElement>();
            if (le == null)
                le = go.AddComponent<LayoutElement>();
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

        private static string GetLayerName(AnatomyLayerType layer) => layer switch
        {
            AnatomyLayerType.SurfaceSkin => AppLocalization.T("表层皮肤与浅表组织", "Surface Skin"),
            AnatomyLayerType.Skeletal => AppLocalization.T("骨骼与支架层", "Skeletal"),
            AnatomyLayerType.DeepOrgan => AppLocalization.T("深层脏器 / 精细结构", "Deep Organ / Joint"),
            _ => AppLocalization.T("解剖结构", "Anatomy")
        };

        private static string GetLayerShortTag(AnatomyLayerType layer) => layer switch
        {
            AnatomyLayerType.SurfaceSkin => AppLocalization.T("表层", "Skin"),
            AnatomyLayerType.Skeletal => AppLocalization.T("骨骼", "Bone"),
            AnatomyLayerType.DeepOrgan => AppLocalization.T("深层", "Organ"),
            _ => AppLocalization.T("部位", "Part")
        };
    }
}
