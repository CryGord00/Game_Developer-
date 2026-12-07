using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WarungUISystem : MonoBehaviour
{
    public static WarungUISystem Instance { get; private set; }

    // Palet Warung Malam Sinematik (R-01, R-25, R-29)
    // 3 Core Neutrals: Deep Midnight Obsidian (#0D1017), Slate Night (#141821), Warm Ivory (#F7F2E9)
    // 1 Deliberate Accent: Lantern Ember Gold (#F08A30)
    // Semantic state colors (Safe Emerald & Danger Crimson) hanya aktif saat kondisi nyata.
    private static readonly Color ColBgCharcoal = new Color(0.051f, 0.063f, 0.090f, 0.95f);
    private static readonly Color ColPanelTimber = new Color(0.078f, 0.094f, 0.129f, 0.96f);
    private static readonly Color ColRowHover = new Color(0.133f, 0.161f, 0.216f, 0.95f);
    private static readonly Color ColSlotIdle = new Color(0.063f, 0.075f, 0.106f, 0.90f);
    private static readonly Color ColTextParchment = new Color(0.969f, 0.949f, 0.914f, 1f);
    private static readonly Color ColTextMuted = new Color(0.659f, 0.698f, 0.761f, 1f);
    private static readonly Color ColAccentAmber = new Color(0.941f, 0.541f, 0.188f, 1f);
    private static readonly Color ColAccentAmberHover = new Color(0.980f, 0.635f, 0.302f, 1f);
    private static readonly Color ColSafeJade = new Color(0.204f, 0.722f, 0.478f, 1f);
    private static readonly Color ColDangerCrimson = new Color(0.878f, 0.235f, 0.220f, 1f);
    private static readonly Color ColHairline = new Color(0.235f, 0.278f, 0.365f, 0.72f);

    private enum MenuSubModal
    {
        None = 0,
        SaveSlots = 1,
        EndingsArchive = 2,
        Settings = 3
    }

    private Font _uiFont;
    private Font _displayFont;
    private Canvas _canvas;
    private Sprite _roundedRectSprite;
    private Texture2D _leftScrimTex;
    private Texture2D _bottomScrimTex;
    private Texture2D _topScrimTex;
    private Texture2D _heartFullTex;
    private Texture2D _heartEmptyTex;
    private Texture2D[] _invItemIcons;

    // Root containers
    private GameObject _mainMenuRoot;
    private GameObject _hudRoot;
    private GameObject _pauseRoot;
    private GameObject _cutsceneRoot;
    private GameObject _endingSummaryRoot;

    // Main Menu dynamic refs
    private Text _menuStatusText;
    private Button _newGameBtn;
    private Button _continueBtn;
    private Text _continueBtnLabel;
    private Button _pauseResumeBtn;
    private Button _saveCloseBtn;
    private Button _archCloseBtn;
    private Button _setCloseBtn;

    private GameObject _modalBackdrop;
    private GameObject _saveSlotsModal;
    private GameObject _archiveModal;
    private GameObject _settingsModal;
    private MenuSubModal _activeModal = MenuSubModal.None;
    private int _pendingDeleteSlot = -1;
    private bool _pendingResetArchive;
    private bool _saveModalFromPause;

    // Save slots UI refs
    private readonly Text[] _slotTitleTexts = new Text[3];
    private readonly Text[] _slotDetailTexts = new Text[3];
    private readonly Button[] _slotPrimaryBtns = new Button[3];
    private readonly Text[] _slotPrimaryBtnLabels = new Text[3];
    private readonly Button[] _slotDeleteBtns = new Button[3];
    private readonly Text[] _slotDeleteBtnLabels = new Text[3];
    private Text _saveModalFeedbackText;

    // Archive UI refs
    private readonly Text[] _archiveStatusTexts = new Text[3];
    private readonly Text[] _archiveDescTexts = new Text[3];
    private readonly Button[] _archiveReplayBtns = new Button[3];
    private Text _archiveHeaderStatsText;
    private Button _resetArchiveBtn;
    private Text _resetArchiveBtnLabel;

    // Settings UI refs
    private Slider _volumeSlider;
    private Text _volumeValueText;
    private Slider _sensSlider;
    private Text _sensValueText;
    private readonly Button[] _gfxTierBtns = new Button[3];
    private readonly Text[] _gfxTierBtnLabels = new Text[3];
    private readonly Button[] _fpsBtns = new Button[2];
    private readonly Text[] _fpsBtnLabels = new Text[2];
    private readonly Button[] _diffBtns = new Button[3];
    private readonly Text[] _diffBtnLabels = new Text[3];
    private readonly Button[] _langBtns = new Button[2];
    private readonly Text[] _langBtnLabels = new Text[2];

    // Localizable static UI refs
    private Text _menuTitleAccentText;
    private Text _menuLeadText;
    private Text _newGameBtnLabel;
    private Text _saveSlotsMenuLabel;
    private Text _archiveMenuLabel;
    private Text _settingsMenuLabel;
    private Text _quitMenuLabel;
    private Text _menuFooterText;
    private Text _hudBottomKeysText;
    private Text _saveModalTitleText;
    private Text _saveModalCloseLabel;
    private Text _archModalTitleText;
    private Text _archModalCloseLabel;
    private readonly Text[] _archNameTexts = new Text[3];
    private readonly Text[] _archReplayBtnLabels = new Text[3];
    private Text _setModalTitleText;
    private Text _setModalCloseLabel;
    private Text _volLabelText;
    private Text _sensLabelText;
    private Text _gfxLabelText;
    private Text _fpsLabelText;
    private Text _diffLabelText;
    private Text _langLabelText;
    private Text _savePathNoteText;
    private Text _pauseTitleText;
    private Text _pauseResumeLabel;
    private Text _pauseSaveLabel;
    private Text _pauseSettingsLabel;
    private Text _pauseRestartLabel;
    private Text _pauseMenuLabel;
    private Text _cutsceneSkipLabel;
    private readonly Text[] _endingStatLabels = new Text[3];

    // Gameplay HUD refs
    private readonly RawImage[] _heartImages = new RawImage[3];
    private Text _healthStateText;
    private Text _shiftTitleText;
    private Text _scoreAndMoneyText;

    // Danger Heartbeat Card
    private GameObject _dangerCard;
    private Image _dangerVignette;
    private Text _dangerBpmText;
    private Text _dangerActionText;
    private Image _dangerProgressFill;

    // Banner & F Prompt & Cooking
    private GameObject _bannerCard;
    private Image _bannerBg;
    private Image _bannerAccentStrip;
    private Text _bannerText;
    private GameObject _fPromptCard;
    private GameObject _fKeycapObj;
    private Text _fPromptText;
    private GameObject _cookCard;
    private Text _cookText;
    private Image _cookProgressFill;
    private Image _crosshairDot;

    // Inventory bar refs (4 slots)
    private readonly Image[] _invSlotFrames = new Image[4];
    private readonly Image[] _invSlotBgImgs = new Image[4];
    private readonly Image[] _invSlotActiveBars = new Image[4];
    private readonly RawImage[] _invSlotIconImgs = new RawImage[4];
    private readonly Text[] _invSlotCountTexts = new Text[4];
    private Text _invHintText;

    // Bio-Scanner HUD refs
    private Text _cameraHeaderText;
    private Button _cameraToggleBtn;
    private Text _cameraToggleBtnLabel;
    private Button _cameraScanBtn;
    private Text _cameraScanBtnLabel;
    private GameObject _scannerOverlayRoot;
    private RectTransform _scannerLineRect;
    private Text _scannerTopBarText;
    private GameObject _scannerTargetBox;
    private RectTransform _scannerTargetBoxRect;
    private Image _scannerTargetBoxBorder;
    private Text _scannerTargetHeaderText;
    private Text _scannerTargetStatusText;
    private Image _scannerTargetProgressFill;
    private Image _scannerFlashOverlay;

    // Overhead speech bubbles pool
    private class BubbleView
    {
        public GameObject root;
        public RectTransform rect;
        public Image frame;
        public Image topAccent;
        public Text title;
        public Text speech;
    }
    private readonly List<BubbleView> _bubblePool = new List<BubbleView>();

    // Pause UI refs
    private Text _pauseShiftInfoText;
    private Text _pauseFeedbackText;

    // Cutscene UI refs
    private Image _cutsceneTint;
    private Text _cutsceneSpeakerText;
    private Text _cutsceneSubtitleText;
    private Text _cutsceneBeatCounterText;
    private Image _cutsceneProgressFill;

    // Ending Summary UI refs
    private Text _endingTagText;
    private Text _endingTitleText;
    private Text _endingDescText;
    private Text _endingStatsScoreText;
    private Text _endingStatsSalesText;
    private Text _endingStatsDetectText;
    private Button _endingPrimaryBtn;
    private Text _endingPrimaryBtnLabel;
    private Button _endingSecondaryBtn;
    private Text _endingSecondaryBtnLabel;

    private WarungEndingType _lastRenderedSummaryEnding = WarungEndingType.None;
    private bool _wasMainMenuOpen = true;
    private bool _wasPaused;

    public bool IsModalOpen => _activeModal != MenuSubModal.None;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        LoadFontsAndTextures();
        EnsureEventSystemExists();
        BuildFullUiHierarchy();
        RefreshMainMenuData();
    }

    private const float UiTextSupersample = 3f;

    private void LoadFontsAndTextures()
    {
        _uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Semibold", "Segoe UI", "Arial", "Tahoma" }, 48)
               ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
               ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

        _displayFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Segoe UI" }, 72) ?? _uiFont;
        _roundedRectSprite = CreateRoundedSprite(48, 48, 6);
        _leftScrimTex = CreateHorizontalScrimTexture(128, 8, new Color(0.043f, 0.051f, 0.075f, 0.96f), new Color(0.043f, 0.051f, 0.075f, 0f));
        _bottomScrimTex = CreateVerticalScrimTexture(8, 128, new Color(0.039f, 0.047f, 0.067f, 0.96f), new Color(0.039f, 0.047f, 0.067f, 0f));
        _topScrimTex = CreateVerticalScrimTexture(8, 128, new Color(0.039f, 0.047f, 0.067f, 0f), new Color(0.039f, 0.047f, 0.067f, 0.88f));
        _heartFullTex = CreateHeartTexture(96, true);
        _heartEmptyTex = CreateHeartTexture(96, false);
        _invItemIcons = new[]
        {
            CreateSateSkewerIcon(128),
            CreateTorchFlameIcon(128),
            CreateBioCameraIcon(128),
            CreateSecretNoteIcon(128)
        };
    }

    private static void EnsureEventSystemExists()
    {
        EventSystem es = FindObjectOfType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("WarungEventSystem");
            es = esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();
        }
        else if (es.GetComponent<BaseInputModule>() == null)
        {
            es.gameObject.AddComponent<StandaloneInputModule>();
        }
    }

    private void BuildFullUiHierarchy()
    {
        GameObject canvasObj = new GameObject("WarungCanvasUI");
        canvasObj.transform.SetParent(transform, false);

        _canvas = canvasObj.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        BuildHudRoot(canvasObj.transform);
        BuildMainMenuRoot(canvasObj.transform);
        BuildPauseRoot(canvasObj.transform);
        BuildCutsceneRoot(canvasObj.transform);
        BuildEndingSummaryRoot(canvasObj.transform);
        BuildSharedModals(canvasObj.transform);
        ApplyLanguageStrings();
    }

    private void BuildMainMenuRoot(Transform parent)
    {
        _mainMenuRoot = CreateFullStretchPanel("MainMenuRoot", parent, new Color(0f, 0f, 0f, 0f));

        // Gradien asap halus di sisi kiri menyatu langsung ke scene 3D gerobak sate tanpa kotak kaku
        GameObject scrimObj = new GameObject("LeftAtmosphericScrim");
        scrimObj.transform.SetParent(_mainMenuRoot.transform, false);
        RawImage scrimImg = scrimObj.AddComponent<RawImage>();
        scrimImg.texture = _leftScrimTex;
        scrimImg.raycastTarget = false;
        SetRect(scrimImg.rectTransform, 0f, 0f, 660f, 0f, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f));

        // Garis aksen vertikal tipis di samping judul editorial Main Menu
        GameObject titleRule = CreateSolidBox("MenuTitleRule", _mainMenuRoot.transform, ColAccentAmber);
        titleRule.GetComponent<Image>().raycastTarget = false;
        SetRect(titleRule.GetComponent<RectTransform>(), 42f, -58f, 3f, 70f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // Tipografi editorial langsung tanpa eyebrow pill badge (R-09, R-20)
        Text titleMain = CreateText("MenuTitleMain", _mainMenuRoot.transform, "WARUNG SATE", 44, FontStyle.Bold, ColTextParchment, TextAnchor.UpperLeft, _displayFont);
        AddSoftShadow(titleMain.gameObject);
        SetRect(titleMain.rectTransform, 56f, -52f, 440f, 52f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _menuTitleAccentText = CreateText("MenuTitleAccent", _mainMenuRoot.transform, "MALAM ANOMALI", 20, FontStyle.Bold, ColAccentAmber, TextAnchor.UpperLeft);
        SetRect(_menuTitleAccentText.rectTransform, 58f, -104f, 400f, 28f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _menuLeadText = CreateText("MenuLead", _mainMenuRoot.transform, "Bakar pesanan dengan tepat, periksa penyamaran pelanggan lewat kamera, dan bertahan sampai fajar.", 14, FontStyle.Normal, ColTextMuted, TextAnchor.UpperLeft);
        _menuLeadText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _menuLeadText.verticalOverflow = VerticalWrapMode.Overflow;
        SetRect(_menuLeadText.rectTransform, 58f, -140f, 390f, 46f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _menuStatusText = CreateText("MenuRealStatus", _mainMenuRoot.transform, "Memuat status simpanan...", 12, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleLeft);
        SetRect(_menuStatusText.rectTransform, 58f, -196f, 420f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // Satu CTA utama berwarna amber, sisanya daftar tipografi bersih tanpa kotak identik (R-05, R-14)
        _newGameBtn = CreatePrimaryAmberButton("BtnNewGame", _mainMenuRoot.transform, "Mulai Shift Baru", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
            {
                AnomalyCameraAndSeatSystem.Instance.StartNewShiftFromMenu(GameSaveManager.ActiveSlotIndex);
            }
        }, out _newGameBtnLabel);
        SetRect(_newGameBtn.GetComponent<RectTransform>(), 58f, -238f, 240f, 44f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // Garis pemisah tipis antara CTA utama dan menu navigasi sekunder
        GameObject div = CreateSolidBox("MenuDivider", _mainMenuRoot.transform, ColHairline);
        SetRect(div.GetComponent<RectTransform>(), 58f, -300f, 280f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        float y = -316f;
        float rowH = 42f;

        _continueBtn = CreateTypographicMenuItem("BtnContinue", _mainMenuRoot.transform, "Lanjutkan Shift", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null && GameSaveManager.HasAnySaveData())
            {
                int recentSlot = GameSaveManager.GetMostRecentSlotIndex();
                AnomalyCameraAndSeatSystem.Instance.ContinueFromSaveSlot(recentSlot);
            }
        }, out _continueBtnLabel);
        SetRect(_continueBtn.GetComponent<RectTransform>(), 58f, y, 310f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        y -= rowH;

        Button slotsBtn = CreateTypographicMenuItem("BtnSaveSlots", _mainMenuRoot.transform, "Slot Simpanan", () => OpenModal(MenuSubModal.SaveSlots, fromPause: false), out _saveSlotsMenuLabel);
        SetRect(slotsBtn.GetComponent<RectTransform>(), 58f, y, 310f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        y -= rowH;

        Button archiveBtn = CreateTypographicMenuItem("BtnEndingsArchive", _mainMenuRoot.transform, "Arsip 3 Ending", () => OpenModal(MenuSubModal.EndingsArchive, fromPause: false), out _archiveMenuLabel);
        SetRect(archiveBtn.GetComponent<RectTransform>(), 58f, y, 310f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        y -= rowH;

        Button settingsBtn = CreateTypographicMenuItem("BtnSettings", _mainMenuRoot.transform, "Pengaturan", () => OpenModal(MenuSubModal.Settings, fromPause: false), out _settingsMenuLabel);
        SetRect(settingsBtn.GetComponent<RectTransform>(), 58f, y, 310f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        y -= rowH;

        Button quitBtn = CreateTypographicMenuItem("BtnQuit", _mainMenuRoot.transform, "Keluar", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.QuitGame();
        }, out _quitMenuLabel);
        SetRect(quitBtn.GetComponent<RectTransform>(), 58f, y, 310f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _menuFooterText = CreateText("MenuFooterControls", _mainMenuRoot.transform, "WASD Gerak   |   F Ambil Item & Layani   |   E Duduk Kursi   |   C Bio-Scanner", 12, FontStyle.Normal, ColTextMuted, TextAnchor.LowerLeft);
        SetRect(_menuFooterText.rectTransform, 58f, 26f, 620f, 24f, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(_newGameBtn.gameObject);
    }

    private void BuildSharedModals(Transform parent)
    {
        _modalBackdrop = CreateFullStretchPanel("ModalBackdrop", parent, new Color(0.031f, 0.039f, 0.059f, 0.82f));
        _modalBackdrop.SetActive(false);

        // 1. Save / Load Modal (Editorial hairline rows, bukan kotak bersarang)
        _saveSlotsModal = CreateElevatedModal("SaveSlotsModal", _modalBackdrop.transform, 640f, 456f);

        _saveModalTitleText = CreateText("SaveTitle", _saveSlotsModal.transform, "Slot Simpanan Shift", 24, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft, _displayFont);
        SetRect(_saveModalTitleText.rectTransform, 28f, -22f, 420f, 32f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _saveCloseBtn = CreateSecondaryButton("CloseSaveModal", _saveSlotsModal.transform, "Tutup [ESC]", CloseModal, out _saveModalCloseLabel);
        SetRect(_saveCloseBtn.GetComponent<RectTransform>(), -28f, -20f, 118f, 34f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        _saveModalFeedbackText = CreateText("SaveFeedback", _saveSlotsModal.transform, "", 13, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleLeft);
        SetRect(_saveModalFeedbackText.rectTransform, 28f, -60f, 584f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        for (int i = 0; i < 3; i++)
        {
            int slotIdx = i;
            float rowTop = -94f - i * 112f;

            GameObject hairline = CreateSolidBox($"SaveHairline_{i}", _saveSlotsModal.transform, ColHairline);
            SetRect(hairline.GetComponent<RectTransform>(), 28f, rowTop, 584f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _slotTitleTexts[i] = CreateText($"SlotTitle_{i}", _saveSlotsModal.transform, $"Slot {i + 1}", 16, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
            SetRect(_slotTitleTexts[i].rectTransform, 28f, rowTop - 14f, 360f, 24f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _slotDetailTexts[i] = CreateText($"SlotDetail_{i}", _saveSlotsModal.transform, "", 13, FontStyle.Normal, ColTextMuted, TextAnchor.UpperLeft);
            _slotDetailTexts[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(_slotDetailTexts[i].rectTransform, 28f, rowTop - 42f, 360f, 48f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _slotPrimaryBtns[i] = CreatePrimaryAmberButton($"SlotPrimaryBtn_{i}", _saveSlotsModal.transform, "Muat", () => OnSlotPrimaryClicked(slotIdx), out _slotPrimaryBtnLabels[i]);
            SetRect(_slotPrimaryBtns[i].GetComponent<RectTransform>(), -28f, rowTop - 14f, 134f, 36f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

            _slotDeleteBtns[i] = CreateSecondaryButton($"SlotDeleteBtn_{i}", _saveSlotsModal.transform, "Hapus", () => OnSlotDeleteClicked(slotIdx), out _slotDeleteBtnLabels[i]);
            SetRect(_slotDeleteBtns[i].GetComponent<RectTransform>(), -28f, rowTop - 56f, 134f, 32f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        }

        // 2. Endings Archive Modal
        _archiveModal = CreateElevatedModal("EndingsArchiveModal", _modalBackdrop.transform, 680f, 492f);

        _archModalTitleText = CreateText("ArchiveTitle", _archiveModal.transform, "Arsip 3 Ending", 24, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft, _displayFont);
        SetRect(_archModalTitleText.rectTransform, 28f, -22f, 380f, 32f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _archCloseBtn = CreateSecondaryButton("CloseArchModal", _archiveModal.transform, "Tutup [ESC]", CloseModal, out _archModalCloseLabel);
        SetRect(_archCloseBtn.GetComponent<RectTransform>(), -28f, -20f, 118f, 34f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        _archiveHeaderStatsText = CreateText("ArchHeaderStats", _archiveModal.transform, "", 13, FontStyle.Normal, ColAccentAmber, TextAnchor.MiddleLeft);
        SetRect(_archiveHeaderStatsText.rectTransform, 28f, -58f, 624f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        WarungEndingType[] order = { WarungEndingType.Happy, WarungEndingType.Bad, WarungEndingType.Secret };
        string[] names = { "Happy Ending: Fajar di Ujung Jalan", "Bad Ending: Malam Terakhir di Gerobak", "Secret Ending: Pelanggan Tanpa Bayangan" };

        for (int i = 0; i < 3; i++)
        {
            WarungEndingType eType = order[i];
            float rowTop = -92f - i * 112f;

            GameObject hairline = CreateSolidBox($"ArchHairline_{i}", _archiveModal.transform, ColHairline);
            SetRect(hairline.GetComponent<RectTransform>(), 28f, rowTop, 624f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _archNameTexts[i] = CreateText($"ArchName_{i}", _archiveModal.transform, names[i], 15, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
            SetRect(_archNameTexts[i].rectTransform, 28f, rowTop - 12f, 370f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _archiveStatusTexts[i] = CreateText($"ArchStatus_{i}", _archiveModal.transform, "", 12, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleRight);
            SetRect(_archiveStatusTexts[i].rectTransform, -190f, rowTop - 12f, 120f, 22f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

            _archiveDescTexts[i] = CreateText($"ArchDesc_{i}", _archiveModal.transform, "", 13, FontStyle.Normal, ColTextMuted, TextAnchor.UpperLeft);
            _archiveDescTexts[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(_archiveDescTexts[i].rectTransform, 28f, rowTop - 38f, 430f, 54f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            _archiveReplayBtns[i] = CreatePrimaryAmberButton($"ArchReplay_{i}", _archiveModal.transform, "Putar Cutscene", () =>
            {
                if (GameSaveManager.IsEndingUnlocked(eType) && AnomalyCameraAndSeatSystem.Instance != null)
                {
                    CloseModal();
                    AnomalyCameraAndSeatSystem.Instance.ReplayEndingCutsceneFromArchive(eType);
                }
            }, out _archReplayBtnLabels[i]);
            SetRect(_archiveReplayBtns[i].GetComponent<RectTransform>(), -28f, rowTop - 38f, 146f, 36f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        }

        _resetArchiveBtn = CreateSecondaryButton("BtnResetArchive", _archiveModal.transform, "Reset Arsip Ending", () =>
        {
            if (!_pendingResetArchive)
            {
                _pendingResetArchive = true;
                if (_resetArchiveBtnLabel != null)
                    _resetArchiveBtnLabel.text = GameLocalization.L("Klik Lagi untuk Konfirmasi Reset", "Click Again to Confirm Reset");
            }
            else
            {
                _pendingResetArchive = false;
                GameSaveManager.ResetEndingsArchive();
                RefreshEndingsArchiveModal();
            }
        }, out _resetArchiveBtnLabel);
        SetRect(_resetArchiveBtn.GetComponent<RectTransform>(), 28f, 18f, 250f, 34f, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));

        // 3. Settings Modal (Audio, Sensitivitas, Grafik, FPS, Kesulitan, & Bahasa)
        _settingsModal = CreateElevatedModal("SettingsModal", _modalBackdrop.transform, 560f, 574f);

        _setModalTitleText = CreateText("SettingsTitle", _settingsModal.transform, "Pengaturan", 24, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft, _displayFont);
        SetRect(_setModalTitleText.rectTransform, 28f, -22f, 300f, 32f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _setCloseBtn = CreateSecondaryButton("CloseSetModal", _settingsModal.transform, "Tutup [ESC]", CloseModal, out _setModalCloseLabel);
        SetRect(_setCloseBtn.GetComponent<RectTransform>(), -28f, -20f, 118f, 34f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        _volLabelText = CreateText("VolLabel", _settingsModal.transform, "Volume Audio Utama", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_volLabelText.rectTransform, 28f, -76f, 300f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        _volumeValueText = CreateText("VolValue", _settingsModal.transform, "85%", 14, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleRight);
        SetRect(_volumeValueText.rectTransform, -28f, -76f, 100f, 22f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        _volumeSlider = CreateSlider("VolSlider", _settingsModal.transform, 0f, 1f, GameSaveManager.Database.masterVolume, v =>
        {
            GameSaveManager.UpdateSettings(v, _sensSlider != null ? _sensSlider.value : GameSaveManager.Database.mouseSensitivity);
            if (_volumeValueText != null) _volumeValueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });
        SetRect(_volumeSlider.GetComponent<RectTransform>(), 28f, -104f, 504f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _sensLabelText = CreateText("SensLabel", _settingsModal.transform, "Sensitivitas Kamera Mouse", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_sensLabelText.rectTransform, 28f, -142f, 300f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        _sensValueText = CreateText("SensValue", _settingsModal.transform, "2.5", 14, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleRight);
        SetRect(_sensValueText.rectTransform, -28f, -142f, 100f, 22f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        _sensSlider = CreateSlider("SensSlider", _settingsModal.transform, 0.8f, 6.0f, GameSaveManager.Database.mouseSensitivity, s =>
        {
            GameSaveManager.UpdateSettings(_volumeSlider != null ? _volumeSlider.value : GameSaveManager.Database.masterVolume, s);
            if (_sensValueText != null) _sensValueText.text = $"{s:0.0}";
        });
        SetRect(_sensSlider.GetComponent<RectTransform>(), 28f, -170f, 504f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        GameObject setDiv1 = CreateSolidBox("SetHairline1", _settingsModal.transform, ColHairline);
        SetRect(setDiv1.GetComponent<RectTransform>(), 28f, -206f, 504f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // Kualitas Grafik: Rendah / Sedang / Tinggi
        _gfxLabelText = CreateText("GfxLabel", _settingsModal.transform, "Kualitas Grafik", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_gfxLabelText.rectTransform, 28f, -220f, 300f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        for (int i = 0; i < 3; i++)
        {
            int tier = i;
            _gfxTierBtns[i] = CreateSecondaryButton($"BtnGfx_{i}", _settingsModal.transform, "", () =>
            {
                GameSaveManager.UpdateGraphicsQuality(tier);
                RefreshSettingsModal();
            }, out _gfxTierBtnLabels[i]);
            SetRect(_gfxTierBtns[i].GetComponent<RectTransform>(), 28f + i * 171f, -248f, 162f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        // Batas FPS: 30 FPS / 60 FPS
        _fpsLabelText = CreateText("FpsLabel", _settingsModal.transform, "Batas Frame Rate (FPS)", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_fpsLabelText.rectTransform, 28f, -296f, 300f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        int[] fpsValues = { 30, 60 };
        for (int i = 0; i < 2; i++)
        {
            int fpsVal = fpsValues[i];
            _fpsBtns[i] = CreateSecondaryButton($"BtnFps_{fpsVal}", _settingsModal.transform, $"{fpsVal} FPS", () =>
            {
                GameSaveManager.UpdateTargetFps(fpsVal);
                RefreshSettingsModal();
            }, out _fpsBtnLabels[i]);
            SetRect(_fpsBtns[i].GetComponent<RectTransform>(), 28f + i * 257f, -324f, 247f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        // Tingkat Kesulitan: Mudah / Normal / Susah (hanya dapat diubah dari Main Menu)
        _diffLabelText = CreateText("DiffLabel", _settingsModal.transform, "Tingkat Kesulitan", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_diffLabelText.rectTransform, 28f, -372f, 504f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        for (int i = 0; i < 3; i++)
        {
            int diffTier = i;
            _diffBtns[i] = CreateSecondaryButton($"BtnDiff_{i}", _settingsModal.transform, "", () =>
            {
                if (IsDifficultyLockedInGameplay())
                    return;
                GameSaveManager.UpdateDifficulty(diffTier);
                if (AnomalyCameraAndSeatSystem.Instance != null)
                    AnomalyCameraAndSeatSystem.Instance.RefreshDifficultyForCurrentLevel();
                RefreshSettingsModal();
            }, out _diffBtnLabels[i]);
            SetRect(_diffBtns[i].GetComponent<RectTransform>(), 28f + i * 171f, -400f, 162f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        // Bahasa: Indonesia / English
        _langLabelText = CreateText("LangLabel", _settingsModal.transform, "Bahasa", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_langLabelText.rectTransform, 28f, -448f, 300f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        string[] langNames = { "Indonesia", "English" };
        for (int i = 0; i < 2; i++)
        {
            int langIdx = i;
            _langBtns[i] = CreateSecondaryButton($"BtnLang_{i}", _settingsModal.transform, langNames[i], () =>
            {
                GameSaveManager.UpdateLanguage(langIdx);
                ApplyLanguageStrings();
                RefreshSettingsModal();
                RefreshMainMenuData();
            }, out _langBtnLabels[i]);
            SetRect(_langBtns[i].GetComponent<RectTransform>(), 28f + i * 257f, -476f, 247f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        }

        _savePathNoteText = CreateText("SavePathInfo", _settingsModal.transform, $"File simpanan: {GameSaveManager.SaveFilePath}", 11, FontStyle.Normal, ColTextMuted, TextAnchor.LowerLeft);
        _savePathNoteText.horizontalOverflow = HorizontalWrapMode.Wrap;
        SetRect(_savePathNoteText.rectTransform, 28f, 14f, 504f, 32f, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));
    }

    private void BuildHudRoot(Transform parent)
    {
        _hudRoot = CreateFullStretchPanel("GameplayHudRoot", parent, new Color(0f, 0f, 0f, 0f));
        _hudRoot.SetActive(false);

        _dangerVignette = CreateSolidBox("DangerVignette", _hudRoot.transform, new Color(0.75f, 0.04f, 0.05f, 0f)).GetComponent<Image>();
        _dangerVignette.raycastTarget = false;
        StretchFull(_dangerVignette.rectTransform);

        // Top-Left HUD: Ringkas (3 baris inti: Nyawa, Target Malam, Uang & Skor)
        GameObject topLeftAnchor = CreateElevatedModal("TopLeftTelemetry", _hudRoot.transform, 258f, 102f, ColHairline, raycastBlock: false);
        RectTransform tlRt = topLeftAnchor.GetComponent<RectTransform>();
        SetRect(tlRt, 24f, -20f, 258f, 102f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        GameObject tlAccent = CreateSolidBox("TopLeftAccentStrip", topLeftAnchor.transform, ColAccentAmber);
        tlAccent.GetComponent<Image>().raycastTarget = false;
        SetRect(tlAccent.GetComponent<RectTransform>(), 1f, 0f, 3f, 76f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));

        for (int i = 0; i < 3; i++)
        {
            GameObject heartObj = new GameObject($"Heart_{i}");
            heartObj.transform.SetParent(topLeftAnchor.transform, false);
            RawImage ri = heartObj.AddComponent<RawImage>();
            ri.texture = _heartFullTex;
            ri.raycastTarget = false;
            SetRect(ri.rectTransform, 14f + i * 26f, -12f, 22f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            _heartImages[i] = ri;
        }

        _healthStateText = CreateText("HealthStateText", topLeftAnchor.transform, "Aman", 13, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_healthStateText.rectTransform, 100f, -12f, 144f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        GameObject tlHairline = CreateSolidBox("TopLeftHairline", topLeftAnchor.transform, ColHairline);
        tlHairline.GetComponent<Image>().raycastTarget = false;
        SetRect(tlHairline.GetComponent<RectTransform>(), 14f, -42f, 228f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _shiftTitleText = CreateText("ShiftTitle", topLeftAnchor.transform, "Malam 1  |  0/5 Porsi", 13, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleLeft);
        SetRect(_shiftTitleText.rectTransform, 14f, -50f, 228f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _scoreAndMoneyText = CreateText("ScoreMoneyText", topLeftAnchor.transform, "Rp 0  |  0 PTS", 13, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_scoreAndMoneyText.rectTransform, 14f, -74f, 228f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // Top-Center Danger Heartbeat Card
        _dangerCard = CreateElevatedModal("DangerMonitorCard", _hudRoot.transform, 460f, 74f, ColDangerCrimson, raycastBlock: false);
        SetRect(_dangerCard.GetComponent<RectTransform>(), 0f, -20f, 460f, 74f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        _dangerBpmText = CreateText("DangerBpm", _dangerCard.transform, "Detak Jantung: 120 BPM", 14, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter);
        SetRect(_dangerBpmText.rectTransform, 12f, -8f, 436f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        _dangerActionText = CreateText("DangerAction", _dangerCard.transform, "Segera duduk di kursi [E]!", 13, FontStyle.Bold, new Color(1f, 0.85f, 0.45f, 1f), TextAnchor.MiddleCenter);
        SetRect(_dangerActionText.rectTransform, 12f, -31f, 436f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        GameObject dBarBg = CreateSolidBox("DangerBarBg", _dangerCard.transform, new Color(0.28f, 0.07f, 0.07f, 1f));
        SetRect(dBarBg.GetComponent<RectTransform>(), 16f, -55f, 428f, 8f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        _dangerProgressFill = CreateSolidBox("DangerBarFill", dBarBg.transform, ColDangerCrimson).GetComponent<Image>();
        SetRect(_dangerProgressFill.rectTransform, 0f, 0f, 0f, 8f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        _dangerCard.SetActive(false);

        // Top-Center Notification Toast (dark obsidian dengan strip aksen semantik di kiri)
        _bannerCard = CreateElevatedModal("SystemBannerCard", _hudRoot.transform, 500f, 38f, ColAccentAmber, raycastBlock: false);
        _bannerBg = _bannerCard.GetComponent<Image>();
        SetRect(_bannerCard.GetComponent<RectTransform>(), 0f, -104f, 500f, 38f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        _bannerAccentStrip = CreateSolidBox("BannerAccentStrip", _bannerCard.transform, ColAccentAmber).GetComponent<Image>();
        _bannerAccentStrip.raycastTarget = false;
        SetRect(_bannerAccentStrip.rectTransform, 1f, 0f, 4f, 24f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        _bannerText = CreateText("SystemBannerText", _bannerCard.transform, "", 13, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter);
        StretchFull(_bannerText.rectTransform, 14f, 10f);
        _bannerCard.SetActive(false);

        // Center Crosshair
        GameObject ch = CreateSolidBox("CenterCrosshair", _hudRoot.transform, new Color(0.969f, 0.949f, 0.914f, 0.78f));
        _crosshairDot = ch.GetComponent<Image>();
        _crosshairDot.raycastTarget = false;
        SetRect(_crosshairDot.rectTransform, 0f, 0f, 5f, 5f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        // Bottom-Center Inventory Hotbar (4 Slot Ikon Asli + Keycap [F] Prompt di atasnya)
        BuildInventoryHotbar();

        // Bottom-Right Subtle Key Hint (singkat)
        _hudBottomKeysText = CreateText("HudBottomKeys", _hudRoot.transform, "[E] Kursi   [C] Scan   [ESC] Jeda", 12, FontStyle.Normal, ColTextMuted, TextAnchor.LowerRight);
        AddSoftShadow(_hudBottomKeysText.gameObject);
        SetRect(_hudBottomKeysText.rectTransform, -24f, 16f, 280f, 22f, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));

        // Right Side Bio-Scanner Panel + Viewfinder Overlay
        BuildBioScannerUi();
    }

    private void BuildInventoryHotbar()
    {
        float slotSize = 72f;
        float gap = 10f;
        float totalW = slotSize * 4f + gap * 3f; // 318px

        GameObject invContainer = new GameObject("InventoryHotbar");
        invContainer.transform.SetParent(_hudRoot.transform, false);
        RectTransform invRt = invContainer.AddComponent<RectTransform>();
        SetRect(invRt, 0f, 18f, totalW, slotSize + 24f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        _invHintText = CreateText("InvHintText", invContainer.transform, "", 12, FontStyle.Normal, ColTextParchment, TextAnchor.MiddleCenter);
        AddSoftShadow(_invHintText.gameObject);
        SetRect(_invHintText.rectTransform, 0f, slotSize + 4f, 440f, 20f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float x = i * (slotSize + gap);

            GameObject slotObj = new GameObject($"InvSlot_{i}");
            slotObj.transform.SetParent(invContainer.transform, false);
            Image frameImg = slotObj.AddComponent<Image>();
            frameImg.sprite = _roundedRectSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = ColHairline;
            _invSlotFrames[i] = frameImg;
            SetRect(frameImg.rectTransform, x, 0f, slotSize, slotSize, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));

            GameObject bgObj = new GameObject("SlotBg");
            bgObj.transform.SetParent(slotObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = _roundedRectSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = ColSlotIdle;
            bgImg.raycastTarget = false;
            _invSlotBgImgs[i] = bgImg;
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(1.5f, 1.5f);
            bgRt.offsetMax = new Vector2(-1.5f, -1.5f);

            Button slotBtn = slotObj.AddComponent<Button>();
            slotBtn.onClick.AddListener(() =>
            {
                if (PlayerInventorySystem.Instance != null)
                    PlayerInventorySystem.Instance.SelectSlot(idx);
            });

            // Ikon item prosedural (Sate, Bara, Kamera, Catatan)
            GameObject iconObj = new GameObject($"InvIcon_{i}");
            iconObj.transform.SetParent(slotObj.transform, false);
            RawImage iconImg = iconObj.AddComponent<RawImage>();
            iconImg.texture = _invItemIcons[i];
            iconImg.raycastTarget = false;
            _invSlotIconImgs[i] = iconImg;
            SetRect(iconImg.rectTransform, 0f, 4f, 40f, 40f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            // Indikator strip aktif di atas slot
            GameObject topBarObj = CreateSolidBox($"InvActiveBar_{i}", slotObj.transform, ColHairline);
            Image topBarImg = topBarObj.GetComponent<Image>();
            topBarImg.raycastTarget = false;
            _invSlotActiveBars[i] = topBarImg;
            SetRect(topBarImg.rectTransform, 0f, -3f, 28f, 3f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            // Angka shortcut kecil di pojok kiri atas
            Text keyNum = CreateText($"InvKey_{i}", slotObj.transform, $"{i + 1}", 10, FontStyle.Bold, ColTextMuted, TextAnchor.UpperLeft);
            SetRect(keyNum.rectTransform, 6f, -5f, 18f, 14f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            // Label jumlah / status di kanan bawah slot
            _invSlotCountTexts[i] = CreateText($"InvCount_{i}", slotObj.transform, "0", 11, FontStyle.Bold, ColTextParchment, TextAnchor.LowerRight);
            SetRect(_invSlotCountTexts[i].rectTransform, -6f, 5f, 60f, 16f, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));
        }

        // Contextual [F] Keycap Prompt tepat di atas Hotbar (rounded obsidian + hairline)
        _fPromptCard = CreateElevatedModal("FPromptBar", _hudRoot.transform, 248f, 34f, ColHairline, raycastBlock: false);
        SetRect(_fPromptCard.GetComponent<RectTransform>(), 0f, 124f, 248f, 34f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        _fKeycapObj = new GameObject("FKeycap");
        _fKeycapObj.transform.SetParent(_fPromptCard.transform, false);
        Image keyImg = _fKeycapObj.AddComponent<Image>();
        keyImg.sprite = _roundedRectSprite;
        keyImg.type = Image.Type.Sliced;
        keyImg.color = ColAccentAmber;
        keyImg.raycastTarget = false;
        SetRect(keyImg.rectTransform, 7f, 0f, 22f, 22f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        Text fKeyTxt = CreateText("FKeyLabel", _fKeycapObj.transform, "F", 12, FontStyle.Bold, new Color(0.05f, 0.06f, 0.09f, 1f), TextAnchor.MiddleCenter);
        StretchFull(fKeyTxt.rectTransform);

        _fPromptText = CreateText("FPromptText", _fPromptCard.transform, "", 13, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        SetRect(_fPromptText.rectTransform, 36f, 0f, 202f, 30f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        _fPromptCard.SetActive(false);

        // Cooking Progress Bar (rounded obsidian pill + glowing ember progress)
        _cookCard = CreateElevatedModal("CookProgressBar", _hudRoot.transform, 248f, 34f, ColHairline, raycastBlock: false);
        SetRect(_cookCard.GetComponent<RectTransform>(), 0f, 166f, 248f, 34f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        _cookText = CreateText("CookText", _cookCard.transform, "Membakar...", 12, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter);
        SetRect(_cookText.rectTransform, 8f, -3f, 232f, 16f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        GameObject cBg = new GameObject("CookBarBg");
        cBg.transform.SetParent(_cookCard.transform, false);
        Image cBgImg = cBg.AddComponent<Image>();
        cBgImg.sprite = _roundedRectSprite;
        cBgImg.type = Image.Type.Sliced;
        cBgImg.color = ColSlotIdle;
        cBgImg.raycastTarget = false;
        SetRect(cBgImg.rectTransform, 14f, -23f, 220f, 5f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        GameObject cFill = new GameObject("CookBarFill");
        cFill.transform.SetParent(cBg.transform, false);
        _cookProgressFill = cFill.AddComponent<Image>();
        _cookProgressFill.sprite = _roundedRectSprite;
        _cookProgressFill.type = Image.Type.Sliced;
        _cookProgressFill.color = ColAccentAmber;
        _cookProgressFill.raycastTarget = false;
        SetRect(_cookProgressFill.rectTransform, 0f, 0f, 0f, 5f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        _cookCard.SetActive(false);
    }

    private void BuildBioScannerUi()
    {
        _scannerOverlayRoot = CreateFullStretchPanel("ScannerViewfinderOverlay", _hudRoot.transform, new Color(0.03f, 0.10f, 0.09f, 0.20f));
        _scannerOverlayRoot.GetComponent<Image>().raycastTarget = false;
        _scannerOverlayRoot.SetActive(false);

        GameObject scanLineObj = CreateSolidBox("ScannerLine", _scannerOverlayRoot.transform, new Color(0.32f, 0.85f, 0.65f, 0.70f));
        scanLineObj.GetComponent<Image>().raycastTarget = false;
        _scannerLineRect = scanLineObj.GetComponent<RectTransform>();
        SetRect(_scannerLineRect, 0f, 0f, 1100f, 2f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        _scannerTopBarText = CreateText("ScannerRecLabel", _scannerOverlayRoot.transform, "BIO-SCANNER AKTIF  |  ARAHKAN KE PENGUNJUNG UNTUK MEMINDAI", 13, FontStyle.Bold, new Color(0.75f, 0.96f, 0.86f, 1f), TextAnchor.MiddleCenter);
        SetRect(_scannerTopBarText.rectTransform, 0f, -26f, 640f, 24f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        _scannerTargetBox = CreateElevatedModal("ScannerTargetCard", _scannerOverlayRoot.transform, 240f, 76f, ColAccentAmber, raycastBlock: false);
        _scannerTargetBoxRect = _scannerTargetBox.GetComponent<RectTransform>();
        _scannerTargetBoxBorder = _scannerTargetBox.GetComponent<Image>();
        SetRect(_scannerTargetBoxRect, 0f, 0f, 240f, 76f, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f));

        _scannerTargetHeaderText = CreateText("TargetHeader", _scannerTargetBox.transform, "MEMINDAI BIO-SIGN", 12, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleCenter);
        SetRect(_scannerTargetHeaderText.rectTransform, 8f, -8f, 224f, 18f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _scannerTargetStatusText = CreateText("TargetStatus", _scannerTargetBox.transform, "0%", 12, FontStyle.Normal, ColTextParchment, TextAnchor.MiddleCenter);
        SetRect(_scannerTargetStatusText.rectTransform, 8f, -28f, 224f, 18f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        GameObject tBg = CreateSolidBox("TargetProgressBg", _scannerTargetBox.transform, ColSlotIdle);
        SetRect(tBg.GetComponent<RectTransform>(), 14f, -52f, 212f, 8f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        _scannerTargetProgressFill = CreateSolidBox("TargetProgressFill", tBg.transform, ColAccentAmber).GetComponent<Image>();
        SetRect(_scannerTargetProgressFill.rectTransform, 0f, 0f, 0f, 8f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        _scannerTargetBox.SetActive(false);

        _scannerFlashOverlay = CreateSolidBox("ScannerFlash", _hudRoot.transform, new Color(0.85f, 1f, 0.92f, 0f)).GetComponent<Image>();
        _scannerFlashOverlay.raycastTarget = false;
        StretchFull(_scannerFlashOverlay.rectTransform);

        // Right-side clean Camera widget
        GameObject camWidget = new GameObject("RightCameraWidget");
        camWidget.transform.SetParent(_hudRoot.transform, false);
        RectTransform cwRt = camWidget.AddComponent<RectTransform>();
        SetRect(cwRt, -20f, 0f, 186f, 118f, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));

        _cameraHeaderText = CreateText("CamWidgetHeader", camWidget.transform, "BIO-SCANNER [C]", 12, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleRight);
        AddSoftShadow(_cameraHeaderText.gameObject);
        SetRect(_cameraHeaderText.rectTransform, 0f, -6f, 186f, 20f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        _cameraToggleBtn = CreateSecondaryButton("BtnCamToggle", camWidget.transform, "Buka Kamera [C]", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.ToggleAnomalyCamera();
        }, out _cameraToggleBtnLabel);
        SetRect(_cameraToggleBtn.GetComponent<RectTransform>(), 0f, -32f, 186f, 38f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        _cameraScanBtn = CreatePrimaryAmberButton("BtnCamPurge", camWidget.transform, "Tandai Target", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.TryManualPurgeOrScanButton();
        }, out _cameraScanBtnLabel);
        SetRect(_cameraScanBtn.GetComponent<RectTransform>(), 0f, -76f, 186f, 38f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        _cameraScanBtn.gameObject.SetActive(false);
    }

    private void BuildPauseRoot(Transform parent)
    {
        _pauseRoot = CreateFullStretchPanel("PauseMenuRoot", parent, new Color(0.031f, 0.039f, 0.059f, 0.82f));
        GameObject card = CreateElevatedModal("PauseCard", _pauseRoot.transform, 380f, 410f);

        _pauseTitleText = CreateText("PauseTitle", card.transform, "Jeda Shift", 26, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter, _displayFont);
        SetRect(_pauseTitleText.rectTransform, 24f, -24f, 332f, 34f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _pauseShiftInfoText = CreateText("PauseShiftInfo", card.transform, "", 13, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter);
        SetRect(_pauseShiftInfoText.rectTransform, 24f, -62f, 332f, 22f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _pauseFeedbackText = CreateText("PauseFeedback", card.transform, "", 12, FontStyle.Bold, ColSafeJade, TextAnchor.MiddleCenter);
        SetRect(_pauseFeedbackText.rectTransform, 24f, -86f, 332f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _pauseResumeBtn = CreatePrimaryAmberButton("BtnResume", card.transform, "Lanjutkan Shift [ESC]", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.ResumeFromPause();
        }, out _pauseResumeLabel);
        SetRect(_pauseResumeBtn.GetComponent<RectTransform>(), 34f, -118f, 312f, 42f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Button saveBtn = CreateSecondaryButton("BtnSaveInPause", card.transform, "Simpan Progress ke Slot", () => OpenModal(MenuSubModal.SaveSlots, fromPause: true), out _pauseSaveLabel);
        SetRect(saveBtn.GetComponent<RectTransform>(), 34f, -170f, 312f, 40f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Button pauseSettingsBtn = CreateSecondaryButton("BtnSettingsInPause", card.transform, "Pengaturan", () => OpenModal(MenuSubModal.Settings, fromPause: true), out _pauseSettingsLabel);
        SetRect(pauseSettingsBtn.GetComponent<RectTransform>(), 34f, -220f, 312f, 40f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Button restartBtn = CreateSecondaryButton("BtnRestartShift", card.transform, "Ulangi Malam Ini", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.ReplayCurrentLevel();
        }, out _pauseRestartLabel);
        SetRect(restartBtn.GetComponent<RectTransform>(), 34f, -270f, 312f, 40f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Button menuBtn = CreateSecondaryButton("BtnBackToMain", card.transform, "Kembali ke Menu Utama", () =>
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
                AnomalyCameraAndSeatSystem.Instance.BackToMainMenu();
        }, out _pauseMenuLabel);
        SetRect(menuBtn.GetComponent<RectTransform>(), 34f, -320f, 312f, 40f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _pauseRoot.SetActive(false);
    }

    private void BuildCutsceneRoot(Transform parent)
    {
        _cutsceneRoot = CreateFullStretchPanel("CutsceneRoot", parent, new Color(0f, 0f, 0f, 0f));

        _cutsceneTint = CreateSolidBox("CutsceneTint", _cutsceneRoot.transform, new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
        _cutsceneTint.raycastTarget = false;
        StretchFull(_cutsceneTint.rectTransform);

        // Smooth cinema gradient scrim atas & bawah agar terasa filmis (bukan blok hitam kaku)
        GameObject topBar = new GameObject("CutsceneTopScrim");
        topBar.transform.SetParent(_cutsceneRoot.transform, false);
        RawImage topImg = topBar.AddComponent<RawImage>();
        topImg.texture = _topScrimTex;
        topImg.raycastTarget = false;
        SetRect(topImg.rectTransform, 0f, 0f, 0f, 92f, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));

        GameObject botBar = new GameObject("CutsceneBotScrim");
        botBar.transform.SetParent(_cutsceneRoot.transform, false);
        RawImage botImg = botBar.AddComponent<RawImage>();
        botImg.texture = _bottomScrimTex;
        botImg.raycastTarget = false;
        SetRect(botImg.rectTransform, 0f, 0f, 0f, 195f, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));

        _cutsceneBeatCounterText = CreateText("BeatCounter", topBar.transform, "Adegan 1 / 3", 13, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleLeft);
        SetRect(_cutsceneBeatCounterText.rectTransform, 36f, -14f, 240f, 36f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Button skipBtn = CreateSecondaryButton("BtnSkipCutscene", _cutsceneRoot.transform, "Lewati [Space]", () =>
        {
            if (EndingCutsceneController.Instance != null)
                EndingCutsceneController.Instance.SkipEntireCutscene();
        }, out _cutsceneSkipLabel);
        SetRect(skipBtn.GetComponent<RectTransform>(), -36f, -16f, 152f, 34f, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        _cutsceneSpeakerText = CreateText("CutsceneSpeaker", botBar.transform, "", 15, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleCenter);
        AddSoftShadow(_cutsceneSpeakerText.gameObject);
        SetRect(_cutsceneSpeakerText.rectTransform, 0f, 108f, 860f, 24f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        _cutsceneSubtitleText = CreateText("CutsceneSubtitle", botBar.transform, "", 18, FontStyle.Normal, ColTextParchment, TextAnchor.UpperCenter);
        AddSoftShadow(_cutsceneSubtitleText.gameObject);
        _cutsceneSubtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _cutsceneSubtitleText.verticalOverflow = VerticalWrapMode.Overflow;
        SetRect(_cutsceneSubtitleText.rectTransform, 0f, 32f, 840f, 70f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        GameObject progBg = CreateSolidBox("CutsceneProgBg", botBar.transform, new Color(0.25f, 0.21f, 0.18f, 0.55f));
        SetRect(progBg.GetComponent<RectTransform>(), 0f, 16f, 420f, 3f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        _cutsceneProgressFill = CreateSolidBox("CutsceneProgFill", progBg.transform, ColAccentAmber).GetComponent<Image>();
        SetRect(_cutsceneProgressFill.rectTransform, 0f, 0f, 0f, 3f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));

        _cutsceneRoot.SetActive(false);
    }

    private void BuildEndingSummaryRoot(Transform parent)
    {
        _endingSummaryRoot = CreateFullStretchPanel("EndingSummaryRoot", parent, new Color(0.031f, 0.039f, 0.059f, 0.82f));
        GameObject card = CreateElevatedModal("EndingSummaryCard", _endingSummaryRoot.transform, 580f, 330f);

        _endingTagText = CreateText("EndingTag", card.transform, "SHIFT SELESAI", 12, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleCenter);
        SetRect(_endingTagText.rectTransform, 28f, -24f, 524f, 20f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _endingTitleText = CreateText("EndingTitle", card.transform, "", 28, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter, _displayFont);
        SetRect(_endingTitleText.rectTransform, 28f, -48f, 524f, 38f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        _endingDescText = CreateText("EndingDesc", card.transform, "", 14, FontStyle.Normal, ColTextMuted, TextAnchor.UpperCenter);
        _endingDescText.horizontalOverflow = HorizontalWrapMode.Wrap;
        SetRect(_endingDescText.rectTransform, 36f, -94f, 508f, 52f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        GameObject line = CreateSolidBox("EndHairline", card.transform, ColHairline);
        SetRect(line.GetComponent<RectTransform>(), 36f, -158f, 508f, 1f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        // 3 Stat kolom bersih tanpa 3 kotak identik bersarang
        float colW = 166f;
        for (int i = 0; i < 3; i++)
        {
            float cx = 36f + i * 171f;
            string lbl = i == 0 ? "SKOR TOTAL" : (i == 1 ? "PENJUALAN" : "DETEKSI ANOMALI");
            _endingStatLabels[i] = CreateText($"StatLbl_{i}", card.transform, lbl, 11, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleCenter);
            SetRect(_endingStatLabels[i].rectTransform, cx, -172f, colW, 18f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            Text vTxt = CreateText($"StatVal_{i}", card.transform, "-", 15, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter);
            SetRect(vTxt.rectTransform, cx, -194f, colW, 28f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            if (i == 0) _endingStatsScoreText = vTxt;
            else if (i == 1) _endingStatsSalesText = vTxt;
            else _endingStatsDetectText = vTxt;
        }

        _endingPrimaryBtn = CreatePrimaryAmberButton("EndingPrimaryBtn", card.transform, "Lanjut", OnEndingPrimaryClicked, out _endingPrimaryBtnLabel);
        SetRect(_endingPrimaryBtn.GetComponent<RectTransform>(), 36f, 26f, 246f, 44f, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));

        _endingSecondaryBtn = CreateSecondaryButton("EndingSecondaryBtn", card.transform, "Menu Utama", OnEndingSecondaryClicked, out _endingSecondaryBtnLabel);
        SetRect(_endingSecondaryBtn.GetComponent<RectTransform>(), -36f, 26f, 246f, 44f, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));

        _endingSummaryRoot.SetActive(false);
    }

    private void Update()
    {
        AnomalyCameraAndSeatSystem sys = AnomalyCameraAndSeatSystem.Instance;
        if (sys == null)
            return;

        if (_activeModal != MenuSubModal.None && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseModal();
            return;
        }

        bool isMainMenu = sys.IsMainMenuOpen;
        bool isPaused = sys.IsPaused;
        bool isCutscene = EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene;
        bool isEndingSummary = sys.IsEndingActive && !isCutscene;

        _mainMenuRoot.SetActive(isMainMenu);
        _pauseRoot.SetActive(!isMainMenu && isPaused && _activeModal == MenuSubModal.None);
        _cutsceneRoot.SetActive(isCutscene);
        _endingSummaryRoot.SetActive(isEndingSummary);
        _hudRoot.SetActive(!isMainMenu && !isCutscene && !isEndingSummary);

        if (isMainMenu && !_wasMainMenuOpen)
        {
            RefreshMainMenuData();
            if (EventSystem.current != null && _newGameBtn != null)
                EventSystem.current.SetSelectedGameObject(_newGameBtn.gameObject);
        }
        _wasMainMenuOpen = isMainMenu;

        if (isPaused && !_wasPaused && _pauseShiftInfoText != null)
        {
            string lvlTitle = GameSaveManager.GetLevelConfig(sys.CurrentLevel).shiftTitle;
            _pauseShiftInfoText.text = GameLocalization.L(
                $"{lvlTitle}  |  Porsi: {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin}",
                $"{lvlTitle}  |  Orders: {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin}");
            if (_pauseFeedbackText != null) _pauseFeedbackText.text = "";
            if (EventSystem.current != null && _pauseResumeBtn != null)
                EventSystem.current.SetSelectedGameObject(_pauseResumeBtn.gameObject);
        }
        _wasPaused = isPaused;

        if (isCutscene)
        {
            UpdateCutsceneUi();
        }
        else if (isEndingSummary)
        {
            UpdateEndingSummaryUi(sys);
        }
        else if (!isMainMenu)
        {
            UpdateGameplayHud(sys);
            UpdateOverheadBubbles(sys);
        }
    }

    private void UpdateGameplayHud(AnomalyCameraAndSeatSystem sys)
    {
        for (int i = 0; i < 3; i++)
        {
            bool full = i < sys.CurrentHealth;
            _heartImages[i].texture = full ? _heartFullTex : _heartEmptyTex;
            float scale = (full && sys.IsAnomalyThreatActive) ? (1f + sys.HeartbeatPulseValue * 0.16f) : 1f;
            _heartImages[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        if (sys.IsPlayerSeatedOnChair)
        {
            _healthStateText.text = GameLocalization.L("Duduk Aman", "Seated Safe");
            _healthStateText.color = ColSafeJade;
        }
        else if (sys.IsAnomalyThreatActive)
        {
            _healthStateText.text = GameLocalization.L("Bahaya! [E]", "Danger! [E]");
            _healthStateText.color = ColDangerCrimson;
        }
        else
        {
            _healthStateText.text = GameLocalization.L("Aman", "Safe");
            _healthStateText.color = ColTextParchment;
        }

        string nightTag = sys.CurrentLevel <= AnomalyCameraAndSeatSystem.NightsPerEndingRun
            ? $"{sys.CurrentLevel}/{AnomalyCameraAndSeatSystem.NightsPerEndingRun}"
            : $"{sys.CurrentLevel}";
        _shiftTitleText.text = GameLocalization.L(
            $"Malam {nightTag}  |  {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin} Porsi",
            $"Night {nightTag}  |  {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin} Orders");
        _scoreAndMoneyText.text = $"Rp {sys.TotalMoneyWithCarry:N0}  |  {sys.TotalScorePoints} PTS";

        bool showDanger = sys.SmoothedDangerLevel > 0.05f;
        _dangerCard.SetActive(showDanger);
        float vigAlpha = Mathf.Max(sys.DamageFlashAlpha * 0.42f, showDanger ? (sys.SmoothedDangerLevel * 0.22f + sys.HeartbeatPulseValue * 0.24f) : 0f);
        _dangerVignette.color = new Color(0.76f, 0.04f, 0.05f, Mathf.Clamp01(vigAlpha));

        if (showDanger)
        {
            _dangerBpmText.text = GameLocalization.L($"{Mathf.RoundToInt(sys.CurrentBpm)} BPM - Anomali Dekat", $"{Mathf.RoundToInt(sys.CurrentBpm)} BPM - Anomaly Near");
            if (sys.IsPlayerSeatedOnChair)
            {
                _dangerActionText.text = GameLocalization.L("Aman di kursi. Scan dengan [C]", "Safe on chair. Scan with [C]");
                _dangerActionText.color = ColSafeJade;
                _dangerProgressFill.rectTransform.sizeDelta = new Vector2(0f, 8f);
            }
            else
            {
                _dangerActionText.text = GameLocalization.L($"Duduk [E]! ({sys.AnomalyDamageRemainSeconds:0.0} dtk)", $"Sit [E]! ({sys.AnomalyDamageRemainSeconds:0.0}s)");
                _dangerActionText.color = new Color(1f, 0.85f, 0.45f, 1f);
                _dangerProgressFill.rectTransform.sizeDelta = new Vector2(428f * sys.AnomalyDamageProgress, 8f);
            }
        }

        string bannerTxt = sys.SystemBannerText;
        if (!string.IsNullOrEmpty(bannerTxt))
        {
            _bannerCard.SetActive(true);
            _bannerText.text = bannerTxt;
            Color semantic = sys.SystemBannerColor;
            semantic.a = 0.92f;
            _bannerBg.color = semantic;
            if (_bannerAccentStrip != null)
                _bannerAccentStrip.color = semantic;
        }
        else
        {
            _bannerCard.SetActive(false);
        }

        // Inventory Hotbar (Ikon prosedural + jumlah nyata + highlight slot aktif)
        SateTorchController sateCtrl = FindObjectOfType<SateTorchController>();
        bool torchOn = sateCtrl != null && sateCtrl.IsTorchOn;
        if (PlayerInventorySystem.Instance != null)
        {
            PlayerInventorySystem.InventorySlotView[] views = PlayerInventorySystem.Instance.GetSlotViews(torchOn, sys.IsCameraOpen);
            int selectedIdx = PlayerInventorySystem.Instance.SelectedSlotIndex;
            for (int i = 0; i < 4 && i < views.Length; i++)
            {
                bool isSel = i == selectedIdx;
                _invSlotFrames[i].color = isSel ? ColAccentAmber : ColHairline;
                _invSlotBgImgs[i].color = isSel ? ColRowHover : ColSlotIdle;
                if (_invSlotActiveBars[i] != null)
                    _invSlotActiveBars[i].color = isSel ? ColAccentAmber : new Color(ColHairline.r, ColHairline.g, ColHairline.b, 0.35f);
                _invSlotIconImgs[i].color = views[i].isOwned ? Color.white : new Color(1f, 1f, 1f, 0.34f);
                _invSlotCountTexts[i].text = views[i].countLabel;
                _invSlotCountTexts[i].color = views[i].isActive ? ColAccentAmber : ColTextMuted;
            }
            _invHintText.text = views[selectedIdx].title;
        }

        // Contextual [F] Keycap Prompt (tampilkan keycap [F] hanya jika aksi memakai tombol F)
        string fPrompt = sys.GetCurrentFContextPrompt();
        if (!string.IsNullOrEmpty(fPrompt))
        {
            _fPromptCard.SetActive(true);
            bool hasFKeyAction = fPrompt.StartsWith("[F] ");
            if (_fKeycapObj != null)
                _fKeycapObj.SetActive(hasFKeyAction);
            _fPromptText.text = hasFKeyAction ? fPrompt.Substring(4) : fPrompt;
            _fPromptText.alignment = hasFKeyAction ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            SetRect(_fPromptText.rectTransform, hasFKeyAction ? 36f : 10f, 0f, hasFKeyAction ? 202f : 228f, 30f, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        }
        else
        {
            _fPromptCard.SetActive(false);
        }

        bool showCook = sateCtrl != null && sateCtrl.IsTorchOn && sateCtrl.RemainingSateCount > 0;
        _cookCard.SetActive(showCook);
        if (showCook && sateCtrl != null)
        {
            _cookText.text = sateCtrl.IsSateCooked
                ? GameLocalization.L("Matang  [F]", "Cooked  [F]")
                : GameLocalization.L($"Membakar {sateCtrl.CookProgressNormalized * 100f:0}%", $"Grilling {sateCtrl.CookProgressNormalized * 100f:0}%");
            _cookProgressFill.color = sateCtrl.IsSateCooked ? ColSafeJade : ColAccentAmber;
            _cookProgressFill.rectTransform.sizeDelta = new Vector2(220f * sateCtrl.CookProgressNormalized, 5f);
        }

        bool camOpen = sys.IsCameraOpen;
        _cameraHeaderText.gameObject.SetActive(camOpen || sys.IsAnomalyThreatActive);
        _cameraHeaderText.text = camOpen
            ? GameLocalization.L("SCAN AKTIF", "SCAN ACTIVE")
            : GameLocalization.L("ANCAMAN!", "THREAT!");
        _cameraHeaderText.color = camOpen ? ColSafeJade : ColDangerCrimson;
        _cameraToggleBtnLabel.text = camOpen ? GameLocalization.L("Tutup [C]", "Close [C]") : GameLocalization.L("Kamera [C]", "Camera [C]");
        _cameraScanBtn.gameObject.SetActive(camOpen);
        _scannerOverlayRoot.SetActive(camOpen);
        _scannerFlashOverlay.color = new Color(0.85f, 1f, 0.92f, Mathf.Clamp01(sys.CameraFlashAlpha * 0.45f));

        if (camOpen)
        {
            float lineY = Mathf.Lerp(-320f, 320f, (Time.time * 0.55f) % 1f);
            _scannerLineRect.anchoredPosition = new Vector2(0f, lineY);

            PembeliController target = sys.CurrentScannerTarget;
            if (target != null && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(target.GetHeadOrChestWorldPosition());
                if (sp.z > 0.5f)
                {
                    Vector2 canvasPos = ScreenToCanvasPos(new Vector2(sp.x, sp.y));
                    canvasPos.x = Mathf.Clamp(canvasPos.x, 160f, 1060f);
                    canvasPos.y = Mathf.Clamp(canvasPos.y, 140f, 640f);
                    _scannerTargetBox.SetActive(true);
                    _scannerTargetBoxRect.anchoredPosition = canvasPos;

                    if (target.HasBeenScannedByCamera)
                    {
                        if (target.IsScanConfirmedHuman)
                        {
                            _scannerTargetBoxBorder.color = ColSafeJade;
                            _scannerTargetHeaderText.text = GameLocalization.L($"PEMBELI {target.DisplayBuyerNumber}", $"CUSTOMER {target.DisplayBuyerNumber}");
                            _scannerTargetHeaderText.color = ColSafeJade;
                            _scannerTargetStatusText.text = GameLocalization.L("TERVERIFIKASI: MANUSIA", "VERIFIED: HUMAN");
                            _scannerTargetProgressFill.color = ColSafeJade;
                            _scannerTargetProgressFill.rectTransform.sizeDelta = new Vector2(212f, 8f);
                        }
                        else
                        {
                            _scannerTargetBoxBorder.color = ColDangerCrimson;
                            _scannerTargetHeaderText.text = GameLocalization.L("ANOMALI TERUNGKAP", "ANOMALY REVEALED");
                            _scannerTargetHeaderText.color = ColDangerCrimson;
                            _scannerTargetStatusText.text = GameLocalization.L("BUKAN MANUSIA", "NON-HUMAN ENTITY");
                            _scannerTargetProgressFill.color = ColDangerCrimson;
                            _scannerTargetProgressFill.rectTransform.sizeDelta = new Vector2(212f, 8f);
                        }
                    }
                    else
                    {
                        float p = Mathf.Clamp01(sys.ScannerProgress);
                        _scannerTargetBoxBorder.color = ColAccentAmber;
                        _scannerTargetHeaderText.text = GameLocalization.L($"MEMINDAI PEMBELI {target.DisplayBuyerNumber}", $"SCANNING CUSTOMER {target.DisplayBuyerNumber}");
                        _scannerTargetHeaderText.color = ColAccentAmber;
                        _scannerTargetStatusText.text = GameLocalization.L($"Memeriksa bio-sign... {Mathf.RoundToInt(p * 100f)}%", $"Reading bio-sign... {Mathf.RoundToInt(p * 100f)}%");
                        _scannerTargetProgressFill.color = ColAccentAmber;
                        _scannerTargetProgressFill.rectTransform.sizeDelta = new Vector2(212f * p, 8f);
                    }
                }
                else
                {
                    _scannerTargetBox.SetActive(false);
                }
            }
            else
            {
                _scannerTargetBox.SetActive(false);
            }

            _cameraScanBtnLabel.text = target != null
                ? GameLocalization.L("Usir / Tandai", "Flag / Purge")
                : GameLocalization.L("Pindai Area", "Scan Area");
        }
    }

    private struct BubbleCandidate
    {
        public PembeliController visitor;
        public string title;
        public string speech;
        public Color accent;
        public bool isFront;
        public int priority;
        public Vector2 desiredCanvasPos;
        public float width;
        public float height;
    }

    private readonly List<BubbleCandidate> _bubbleCandidates = new List<BubbleCandidate>(8);
    private readonly List<Rect> _placedBubbleRects = new List<Rect>(8);

    private void UpdateOverheadBubbles(AnomalyCameraAndSeatSystem sys)
    {
        bool hideBubbles = sys.IsCameraOpen;
        Camera cam = Camera.main;
        _bubbleCandidates.Clear();
        _placedBubbleRects.Clear();

        if (!hideBubbles && cam != null)
        {
            IReadOnlyList<PembeliController> visitors = sys.AllVisitors;
            for (int i = 0; i < visitors.Count; i++)
            {
                PembeliController v = visitors[i];
                if (v == null || !v.TryGetSpeechBubbleInfo(out string bTitle, out string bSpeech, out Color accent, out bool isFront))
                    continue;

                Vector3 worldHead = v.GetHeadOrChestWorldPosition() + Vector3.up * 36f;
                Vector3 sp = cam.WorldToScreenPoint(worldHead);
                if (sp.z <= 0.5f || sp.z > 1350f)
                    continue;
                if (sp.x < 30f || sp.x > Screen.width - 30f || sp.y < 30f || sp.y > Screen.height - 30f)
                    continue;

                float w = isFront ? 276f : 196f;
                float h = isFront ? 56f : 44f;
                Vector2 cp = ScreenToCanvasPos(new Vector2(sp.x, sp.y));
                cp.x = Mathf.Clamp(cp.x, 360f + w * 0.5f, 1140f - w * 0.5f);
                cp.y = Mathf.Clamp(cp.y, 215f + h * 0.5f, 610f - h * 0.5f);

                int prio = isFront ? 0 : ((v.IsAnomaly && !v.IsDisguisedAsHuman) ? 1 : (v.CurrentState == PembeliController.BuyerState.QueuedNearGerobak ? 2 : 3));
                _bubbleCandidates.Add(new BubbleCandidate
                {
                    visitor = v,
                    title = bTitle,
                    speech = bSpeech,
                    accent = accent,
                    isFront = isFront,
                    priority = prio,
                    desiredCanvasPos = cp,
                    width = w,
                    height = h
                });
            }
        }

        _bubbleCandidates.Sort((a, b) => a.priority.CompareTo(b.priority));

        int usedCount = 0;
        for (int i = 0; i < _bubbleCandidates.Count; i++)
        {
            BubbleCandidate cand = _bubbleCandidates[i];
            if (!TryPlaceBubbleWithoutOverlap(cand.desiredCanvasPos, cand.width, cand.height, out Vector2 finalPos))
                continue;

            BubbleView bv = GetOrCreateBubble(usedCount++);
            bv.root.SetActive(true);
            bv.rect.sizeDelta = new Vector2(cand.width, cand.height);
            bv.rect.anchoredPosition = finalPos;
            if (bv.frame != null)
                bv.frame.color = new Color(cand.accent.r, cand.accent.g, cand.accent.b, 0.55f);
            if (bv.topAccent != null)
                bv.topAccent.color = cand.accent;
            float innerW = Mathf.Max(90f, cand.width - 16f);
            SetRect(bv.title.rectTransform, 0f, -4f, innerW, 18f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            SetRect(bv.speech.rectTransform, 0f, -22f, innerW, Mathf.Max(28f, cand.height - 26f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            bv.title.text = cand.title;
            bv.title.color = cand.accent;
            bv.speech.text = cand.speech;
        }

        for (int i = usedCount; i < _bubblePool.Count; i++)
        {
            _bubblePool[i].root.SetActive(false);
        }
    }

    private bool TryPlaceBubbleWithoutOverlap(Vector2 desiredCenter, float w, float h, out Vector2 resolvedCenter)
    {
        float minX = 360f + w * 0.5f;
        float maxX = 1140f - w * 0.5f;
        float minY = 215f + h * 0.5f;
        float maxY = 625f - h * 0.5f;

        Vector2 pos = new Vector2(Mathf.Clamp(desiredCenter.x, minX, maxX), Mathf.Clamp(desiredCenter.y, minY, maxY));
        const float pad = 10f;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            Rect r = new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
            bool hit = false;
            Rect blocking = default;

            for (int j = 0; j < _placedBubbleRects.Count; j++)
            {
                Rect other = _placedBubbleRects[j];
                Rect expanded = new Rect(other.x - pad, other.y - pad, other.width + pad * 2f, other.height + pad * 2f);
                if (r.Overlaps(expanded))
                {
                    hit = true;
                    blocking = other;
                    break;
                }
            }

            if (!hit)
            {
                _placedBubbleRects.Add(r);
                resolvedCenter = pos;
                return true;
            }

            // Coba geser ke atas dulu; kalau mentok atas, geser ke kanan/kiri; kalau masih bentrok, geser ke bawah
            float tryUpY = blocking.yMax + pad + h * 0.5f;
            float tryRightX = blocking.xMax + pad + w * 0.5f;
            float tryLeftX = blocking.xMin - pad - w * 0.5f;
            float tryDownY = blocking.yMin - pad - h * 0.5f;

            if (tryUpY <= maxY)
                pos.y = tryUpY;
            else if (tryRightX <= maxX)
                pos.x = tryRightX;
            else if (tryLeftX >= minX)
                pos.x = tryLeftX;
            else if (tryDownY >= minY)
                pos.y = tryDownY;
            else
                break;
        }

        // Untuk pelanggan paling depan (belum ada bubble ditempatkan), tetap tampilkan
        if (_placedBubbleRects.Count == 0)
        {
            _placedBubbleRects.Add(new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h));
            resolvedCenter = pos;
            return true;
        }

        resolvedCenter = pos;
        return false;
    }

    private BubbleView GetOrCreateBubble(int index)
    {
        while (_bubblePool.Count <= index)
        {
            GameObject bObj = new GameObject($"OverheadBubble_{_bubblePool.Count}");
            bObj.transform.SetParent(_hudRoot.transform, false);
            bObj.transform.SetSiblingIndex(1);

            Image bg = bObj.AddComponent<Image>();
            bg.sprite = _roundedRectSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ColHairline;
            bg.raycastTarget = false;

            GameObject innerObj = new GameObject("BubbleFill");
            innerObj.transform.SetParent(bObj.transform, false);
            Image innerImg = innerObj.AddComponent<Image>();
            innerImg.sprite = _roundedRectSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = ColPanelTimber;
            innerImg.raycastTarget = false;
            RectTransform innerRt = innerObj.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(1f, 1f);
            innerRt.offsetMax = new Vector2(-1f, -1f);

            GameObject topAccentObj = CreateSolidBox("BubbleTopAccent", bObj.transform, ColAccentAmber);
            Image topAccentImg = topAccentObj.GetComponent<Image>();
            topAccentImg.raycastTarget = false;
            RectTransform taRt = topAccentImg.rectTransform;
            taRt.anchorMin = new Vector2(0f, 1f);
            taRt.anchorMax = new Vector2(1f, 1f);
            taRt.pivot = new Vector2(0.5f, 1f);
            taRt.anchoredPosition = new Vector2(0f, -1f);
            taRt.sizeDelta = new Vector2(-12f, 2f);

            RectTransform rt = bObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);

            Text title = CreateText("BubbleTitle", bObj.transform, "", 11, FontStyle.Bold, ColAccentAmber, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, 0f, -4f, 184f, 18f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            Text speech = CreateText("BubbleSpeech", bObj.transform, "", 12, FontStyle.Normal, ColTextParchment, TextAnchor.UpperCenter);
            speech.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(speech.rectTransform, 0f, -22f, 184f, 34f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            _bubblePool.Add(new BubbleView
            {
                root = bObj,
                rect = rt,
                frame = bg,
                topAccent = topAccentImg,
                title = title,
                speech = speech
            });
        }
        return _bubblePool[index];
    }

    private void UpdateCutsceneUi()
    {
        EndingCutsceneController cc = EndingCutsceneController.Instance;
        if (cc == null)
            return;

        Color tint = cc.CurrentEnding == WarungEndingType.Bad
            ? new Color(0.28f, 0.02f, 0.03f, 0.28f)
            : (cc.CurrentEnding == WarungEndingType.Secret
                ? new Color(0.05f, 0.08f, 0.09f, 0.24f)
                : new Color(0.18f, 0.11f, 0.04f, 0.14f));
        _cutsceneTint.color = tint;
        _cutsceneBeatCounterText.text = GameLocalization.L($"Adegan {cc.CurrentBeatNumber} / {cc.TotalBeatCount}", $"Scene {cc.CurrentBeatNumber} / {cc.TotalBeatCount}");
        _cutsceneSpeakerText.text = cc.CurrentSpeaker;
        _cutsceneSubtitleText.text = cc.CurrentSubtitle;
        _cutsceneProgressFill.rectTransform.sizeDelta = new Vector2(420f * cc.BeatProgress, 3f);
    }

    private void UpdateEndingSummaryUi(AnomalyCameraAndSeatSystem sys)
    {
        WarungEndingType eType = sys.CurrentEndingType;
        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.CurrentEnding != WarungEndingType.None)
            eType = EndingCutsceneController.Instance.CurrentEnding;

        bool isArchiveReplay = EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsArchiveReplay;

        switch (eType)
        {
            case WarungEndingType.Happy:
                _endingTagText.text = GameLocalization.L("HAPPY ENDING TERBUKA", "HAPPY ENDING UNLOCKED");
                _endingTagText.color = ColSafeJade;
                _endingTitleText.text = GameLocalization.L("Fajar di Ujung Jalan", "Dawn at the End of the Road");
                _endingDescText.text = GameLocalization.L(
                    $"Target {sys.TargetPortionsToWin} porsi tercapai dengan selamat. Warung kembali tenang saat pagi menjelang.",
                    $"Target of {sys.TargetPortionsToWin} orders completed safely. The stall settles into dawn.");
                break;

            case WarungEndingType.Bad:
                _endingTagText.text = GameLocalization.L("BAD ENDING TERBUKA", "BAD ENDING UNLOCKED");
                _endingTagText.color = ColDangerCrimson;
                _endingTitleText.text = GameLocalization.L("Malam Terakhir di Gerobak", "Final Night at the Cart");
                _endingDescText.text = GameLocalization.L(
                    "Nyawa penjual habis karena serangan atau jebakan anomali penyamaran. Perhatikan gerak gerik pelanggan dan gunakan Bio-Scanner [C].",
                    "You ran out of health from anomaly attacks or disguised traps. Watch customer behavior and use Bio-Scanner [C].");
                break;

            case WarungEndingType.Secret:
                _endingTagText.text = GameLocalization.L("SECRET ENDING TERBUKA", "SECRET ENDING UNLOCKED");
                _endingTagText.color = ColAccentAmber;
                _endingTitleText.text = GameLocalization.L("Pelanggan Tanpa Bayangan", "Customer Without a Shadow");
                _endingDescText.text = GameLocalization.L(
                    "Nyawa penuh, nol salah tuduh, semua anomali terdeteksi, dan Catatan Pengunjung Ke-0 berhasil diamankan.",
                    "Full health, zero false calls, all threats detected, and Visitor Zero Note secured.");
                break;

            default:
                _endingTagText.text = GameLocalization.L(
                    $"MALAM {sys.CurrentLevel} / {AnomalyCameraAndSeatSystem.NightsPerEndingRun} SELESAI",
                    $"NIGHT {sys.CurrentLevel} / {AnomalyCameraAndSeatSystem.NightsPerEndingRun} COMPLETE");
                _endingTagText.color = ColSafeJade;
                _endingTitleText.text = GameLocalization.L("Fajar Menjelang, Shift Berlanjut", "Dawn Approaches, Shift Continues");
                _endingDescText.text = GameLocalization.L(
                    $"Target {sys.TargetPortionsToWin} porsi tercapai. Bertahan hingga Malam {AnomalyCameraAndSeatSystem.NightsPerEndingRun} untuk membuka ending!",
                    $"Target of {sys.TargetPortionsToWin} orders reached. Survive through Night {AnomalyCameraAndSeatSystem.NightsPerEndingRun} to unlock the ending!");
                break;
        }
        _lastRenderedSummaryEnding = eType;

        _endingStatsScoreText.text = $"{sys.TotalScorePoints} PTS";
        _endingStatsSalesText.text = GameLocalization.L($"{PembeliController.TotalPortionsSold} Porsi (Rp {sys.TotalMoneyWithCarry:N0})", $"{PembeliController.TotalPortionsSold} Orders (Rp {sys.TotalMoneyWithCarry:N0})");
        _endingStatsDetectText.text = GameLocalization.L($"{sys.AnomaliesDetectedCount} Diusir / {sys.FalseAccusationsCount} Salah", $"{sys.AnomaliesDetectedCount} Purged / {sys.FalseAccusationsCount} False");

        if (isArchiveReplay)
        {
            _endingPrimaryBtnLabel.text = GameLocalization.L("Kembali ke Arsip Ending", "Back to Endings Archive");
            _endingSecondaryBtnLabel.text = GameLocalization.L("Menu Utama", "Main Menu");
        }
        else if (eType == WarungEndingType.Bad)
        {
            _endingPrimaryBtnLabel.text = GameLocalization.L("Coba Lagi Malam Ini", "Retry This Night");
            _endingSecondaryBtnLabel.text = GameLocalization.L("Menu Utama", "Main Menu");
        }
        else if (eType == WarungEndingType.None)
        {
            _endingPrimaryBtnLabel.text = GameLocalization.L($"Lanjut ke Malam {sys.CurrentLevel + 1}", $"Continue to Night {sys.CurrentLevel + 1}");
            _endingSecondaryBtnLabel.text = GameLocalization.L("Menu Utama", "Main Menu");
        }
        else
        {
            _endingPrimaryBtnLabel.text = GameLocalization.L($"Mode Bebas: Malam {sys.CurrentLevel + 1}", $"Endless Mode: Night {sys.CurrentLevel + 1}");
            _endingSecondaryBtnLabel.text = GameLocalization.L("Menu Utama", "Main Menu");
        }
    }

    private void OnEndingPrimaryClicked()
    {
        AnomalyCameraAndSeatSystem sys = AnomalyCameraAndSeatSystem.Instance;
        if (sys == null) return;

        bool isArchiveReplay = EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsArchiveReplay;
        if (isArchiveReplay)
        {
            sys.BackToMainMenu();
            OpenModal(MenuSubModal.EndingsArchive, fromPause: false);
            return;
        }

        if (sys.CurrentEndingType == WarungEndingType.Bad)
            sys.ReplayCurrentLevel();
        else
            sys.AdvanceToNextLevel();
    }

    private void OnEndingSecondaryClicked()
    {
        if (AnomalyCameraAndSeatSystem.Instance != null)
            AnomalyCameraAndSeatSystem.Instance.BackToMainMenu();
    }

    private void OpenModal(MenuSubModal modal, bool fromPause)
    {
        _activeModal = modal;
        _saveModalFromPause = fromPause;
        _pendingDeleteSlot = -1;
        _pendingResetArchive = false;

        _modalBackdrop.SetActive(true);
        _saveSlotsModal.SetActive(modal == MenuSubModal.SaveSlots);
        _archiveModal.SetActive(modal == MenuSubModal.EndingsArchive);
        _settingsModal.SetActive(modal == MenuSubModal.Settings);

        if (modal == MenuSubModal.SaveSlots)
        {
            RefreshSaveSlotsModal();
            if (EventSystem.current != null && _saveCloseBtn != null)
                EventSystem.current.SetSelectedGameObject(_saveCloseBtn.gameObject);
        }
        else if (modal == MenuSubModal.EndingsArchive)
        {
            RefreshEndingsArchiveModal();
            if (EventSystem.current != null && _archCloseBtn != null)
                EventSystem.current.SetSelectedGameObject(_archCloseBtn.gameObject);
        }
        else if (modal == MenuSubModal.Settings)
        {
            RefreshSettingsModal();
            if (EventSystem.current != null && _setCloseBtn != null)
                EventSystem.current.SetSelectedGameObject(_setCloseBtn.gameObject);
        }
    }

    private void CloseModal()
    {
        _activeModal = MenuSubModal.None;
        _pendingDeleteSlot = -1;
        _pendingResetArchive = false;
        _modalBackdrop.SetActive(false);
        RefreshMainMenuData();

        if (EventSystem.current != null)
        {
            if (AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen && _newGameBtn != null)
                EventSystem.current.SetSelectedGameObject(_newGameBtn.gameObject);
            else if (AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsPaused && _pauseResumeBtn != null)
                EventSystem.current.SetSelectedGameObject(_pauseResumeBtn.gameObject);
        }
    }

    private void RefreshMainMenuData()
    {
        GameSaveManager.LoadDatabase();
        bool hasAnySave = GameSaveManager.HasAnySaveData();

        if (!string.IsNullOrEmpty(GameSaveManager.LastLoadError))
        {
            _menuStatusText.text = GameSaveManager.LastLoadError;
            _menuStatusText.color = ColDangerCrimson;
        }
        else if (hasAnySave)
        {
            int recent = GameSaveManager.GetMostRecentSlotIndex();
            WarungSaveSlotData s = GameSaveManager.GetSlot(recent);
            _menuStatusText.text = GameLocalization.L(
                $"Simpanan terakhir: Slot {recent + 1} (Malam {s.currentLevel}, {s.totalScore} PTS)",
                $"Last save: Slot {recent + 1} (Night {s.currentLevel}, {s.totalScore} PTS)");
            _menuStatusText.color = ColTextMuted;
        }
        else
        {
            _menuStatusText.text = GameLocalization.L("Belum ada shift tersimpan.", "No saved shift yet.");
            _menuStatusText.color = ColTextMuted;
        }

        if (_continueBtn != null)
        {
            _continueBtn.interactable = hasAnySave;
            if (_continueBtnLabel != null)
                _continueBtnLabel.text = hasAnySave
                    ? GameLocalization.L("Lanjutkan Shift Terakhir", "Continue Last Shift")
                    : GameLocalization.L("Lanjutkan Shift (Belum ada save)", "Continue Shift (No save)");
        }
    }

    private void RefreshSaveSlotsModal()
    {
        _saveModalFeedbackText.text = string.IsNullOrEmpty(GameSaveManager.LastLoadError)
            ? (_saveModalFromPause
                ? GameLocalization.L("Pilih slot untuk menyimpan progress shift saat ini.", "Select a slot to save current shift progress.")
                : GameLocalization.L("Pilih slot untuk memulai atau melanjutkan shift.", "Select a slot to start or continue a shift."))
            : GameSaveManager.LastLoadError;
        _saveModalFeedbackText.color = string.IsNullOrEmpty(GameSaveManager.LastLoadError) ? ColTextMuted : ColDangerCrimson;

        for (int i = 0; i < 3; i++)
        {
            WarungSaveSlotData slot = GameSaveManager.GetSlot(i);
            if (slot.hasData)
            {
                string localizedStatus = GameLocalization.LocalizeSavedLabel(slot.lastEndingLabel);
                _slotTitleTexts[i].text = GameLocalization.L($"Slot {i + 1}: Malam {slot.currentLevel} ({localizedStatus})", $"Slot {i + 1}: Night {slot.currentLevel} ({localizedStatus})");
                _slotDetailTexts[i].text = GameLocalization.L($"Skor: {slot.totalScore} PTS  |  Uang: Rp {slot.totalMoney:N0}  |  Disimpan: {slot.savedAtIso}", $"Score: {slot.totalScore} PTS  |  Cash: Rp {slot.totalMoney:N0}  |  Saved: {slot.savedAtIso}");
                _slotPrimaryBtnLabels[i].text = _saveModalFromPause ? GameLocalization.L("Timpa Simpanan", "Overwrite Save") : GameLocalization.L("Muat & Main", "Load & Play");
                _slotDeleteBtns[i].interactable = true;
                _slotDeleteBtnLabels[i].text = _pendingDeleteSlot == i ? GameLocalization.L("Yakin Hapus?", "Confirm Delete?") : GameLocalization.L("Hapus", "Delete");
            }
            else
            {
                _slotTitleTexts[i].text = GameLocalization.L($"Slot {i + 1}: Kosong", $"Slot {i + 1}: Empty");
                _slotDetailTexts[i].text = GameLocalization.L("Belum ada catatan shift pada slot ini.", "No shift record in this slot yet.");
                _slotPrimaryBtnLabels[i].text = _saveModalFromPause ? GameLocalization.L("Simpan ke Slot", "Save to Slot") : GameLocalization.L("Mulai di Slot Ini", "Start in This Slot");
                _slotDeleteBtns[i].interactable = false;
                _slotDeleteBtnLabels[i].text = GameLocalization.L("Kosong", "Empty");
            }
        }
    }

    private void OnSlotPrimaryClicked(int slotIdx)
    {
        AnomalyCameraAndSeatSystem sys = AnomalyCameraAndSeatSystem.Instance;
        if (sys == null) return;

        if (_saveModalFromPause)
        {
            if (sys.SaveCurrentShiftToSlot(slotIdx, out string err))
            {
                _saveModalFeedbackText.text = GameLocalization.L($"Berhasil disimpan ke Slot {slotIdx + 1}.", $"Successfully saved to Slot {slotIdx + 1}.");
                _saveModalFeedbackText.color = ColSafeJade;
                RefreshSaveSlotsModal();
            }
            else
            {
                _saveModalFeedbackText.text = err;
                _saveModalFeedbackText.color = ColDangerCrimson;
            }
        }
        else
        {
            WarungSaveSlotData slot = GameSaveManager.GetSlot(slotIdx);
            CloseModal();
            if (slot.hasData)
                sys.ContinueFromSaveSlot(slotIdx);
            else
                sys.StartNewShiftFromMenu(slotIdx);
        }
    }

    private void OnSlotDeleteClicked(int slotIdx)
    {
        if (!GameSaveManager.GetSlot(slotIdx).hasData)
            return;

        if (_pendingDeleteSlot != slotIdx)
        {
            _pendingDeleteSlot = slotIdx;
            RefreshSaveSlotsModal();
            return;
        }

        _pendingDeleteSlot = -1;
        if (GameSaveManager.DeleteSlot(slotIdx, out string err))
        {
            _saveModalFeedbackText.text = GameLocalization.L($"Slot {slotIdx + 1} telah dihapus.", $"Slot {slotIdx + 1} has been deleted.");
            _saveModalFeedbackText.color = ColAccentAmber;
        }
        else
        {
            _saveModalFeedbackText.text = err;
            _saveModalFeedbackText.color = ColDangerCrimson;
        }
        RefreshSaveSlotsModal();
    }

    private void RefreshEndingsArchiveModal()
    {
        WarungSaveDatabase db = GameSaveManager.Database;
        int unlockedCount = (db.happyEndingUnlocked ? 1 : 0) + (db.badEndingUnlocked ? 1 : 0) + (db.secretEndingUnlocked ? 1 : 0);
        _archiveHeaderStatsText.text = GameLocalization.L(
            $"Ending Terbuka: {unlockedCount}/3  |  Level Tertinggi: Malam {db.highestLevelReached}  |  Skor Terbaik: {db.bestScore} PTS",
            $"Endings Unlocked: {unlockedCount}/3  |  Highest Night: Night {db.highestLevelReached}  |  Best Score: {db.bestScore} PTS");

        WarungEndingType[] order = { WarungEndingType.Happy, WarungEndingType.Bad, WarungEndingType.Secret };
        string[] unlockedDescs =
        {
            GameLocalization.L("Bertahan selama 3 shift malam berturut-turut dengan aman sambil menjaga nyawa penjual.", "Survive 3 consecutive night shifts safely while keeping the seller alive."),
            GameLocalization.L("Penjual tumbang setelah kehilangan seluruh 3 hati akibat serangan atau jebakan anomali.", "Seller collapses after losing all 3 hearts to anomaly attacks or traps."),
            GameLocalization.L("Menang 3 malam beruntun dengan nyawa penuh, 0 salah tuduh, minimal 1 anomali diusir, dan Catatan Pengunjung Ke-0 [F].", "Finish 3 nights with full health, 0 false calls, at least 1 anomaly purged, and Visitor Zero Note [F].")
        };
        string[] lockedHints =
        {
            GameLocalization.L("Terkunci. Bertahan dan selesaikan 3 shift malam berturut-turut tanpa kehabisan nyawa.", "Locked. Survive and complete 3 consecutive night shifts without losing all hearts."),
            GameLocalization.L("Terkunci. Terjadi jika nyawa penjual habis saat menghadapi anomali.", "Locked. Triggered when all seller hearts run out against anomalies."),
            GameLocalization.L("Terkunci. Ambil Catatan Misterius [F] lalu selesaikan 3 malam tanpa kehilangan nyawa & tanpa salah tuduh.", "Locked. Collect the Mysterious Note [F] and complete 3 nights with full hearts and 0 false calls.")
        };

        for (int i = 0; i < 3; i++)
        {
            bool unlocked = GameSaveManager.IsEndingUnlocked(order[i]);
            _archiveStatusTexts[i].text = unlocked ? GameLocalization.L("TERBUKA", "UNLOCKED") : GameLocalization.L("TERKUNCI", "LOCKED");
            _archiveStatusTexts[i].color = unlocked ? ColSafeJade : ColTextMuted;
            _archiveDescTexts[i].text = unlocked ? unlockedDescs[i] : lockedHints[i];
            _archiveReplayBtns[i].interactable = unlocked;
        }

        if (_resetArchiveBtnLabel != null)
            _resetArchiveBtnLabel.text = _pendingResetArchive
                ? GameLocalization.L("Klik Lagi untuk Konfirmasi Reset", "Click Again to Confirm Reset")
                : GameLocalization.L("Reset Arsip Ending", "Reset Endings Archive");
    }

    private void RefreshSettingsModal()
    {
        WarungSaveDatabase db = GameSaveManager.Database;
        if (_volumeSlider != null)
        {
            _volumeSlider.SetValueWithoutNotify(db.masterVolume);
            _volumeValueText.text = $"{Mathf.RoundToInt(db.masterVolume * 100f)}%";
        }
        if (_sensSlider != null)
        {
            _sensSlider.SetValueWithoutNotify(db.mouseSensitivity);
            _sensValueText.text = $"{db.mouseSensitivity:0.0}";
        }

        int gfxTier = Mathf.Clamp(db.graphicsQualityTier, 0, 2);
        string[] gfxLabels =
        {
            GameLocalization.L("Rendah", "Low"),
            GameLocalization.L("Sedang", "Medium"),
            GameLocalization.L("Tinggi", "High")
        };
        for (int i = 0; i < 3; i++)
        {
            StyleSegmentedOption(_gfxTierBtns[i], _gfxTierBtnLabels[i], gfxLabels[i], i == gfxTier);
        }

        int targetFps = db.targetFps <= 30 ? 30 : 60;
        StyleSegmentedOption(_fpsBtns[0], _fpsBtnLabels[0], "30 FPS", targetFps == 30);
        StyleSegmentedOption(_fpsBtns[1], _fpsBtnLabels[1], "60 FPS", targetFps == 60);

        bool diffLocked = IsDifficultyLockedInGameplay();
        if (_diffLabelText != null)
        {
            _diffLabelText.text = diffLocked
                ? GameLocalization.L("Tingkat Kesulitan (Terkunci saat bermain)", "Difficulty (Locked while playing)")
                : GameLocalization.L("Tingkat Kesulitan", "Difficulty");
            _diffLabelText.color = diffLocked ? ColTextMuted : ColTextParchment;
        }

        int diffTier = Mathf.Clamp(db.difficultyTier, 0, 2);
        string[] diffLabels =
        {
            GameLocalization.L("Mudah", "Easy"),
            GameLocalization.L("Normal", "Normal"),
            GameLocalization.L("Susah", "Hard")
        };
        for (int i = 0; i < 3; i++)
        {
            if (_diffBtns[i] != null)
                _diffBtns[i].interactable = !diffLocked;
            StyleSegmentedOption(_diffBtns[i], _diffBtnLabels[i], diffLabels[i], i == diffTier, diffLocked);
        }

        int langIdx = Mathf.Clamp(db.languageIndex, 0, 1);
        StyleSegmentedOption(_langBtns[0], _langBtnLabels[0], "Indonesia", langIdx == 0);
        StyleSegmentedOption(_langBtns[1], _langBtnLabels[1], "English", langIdx == 1);
    }

    private bool IsDifficultyLockedInGameplay()
    {
        if (_saveModalFromPause)
            return true;
        return AnomalyCameraAndSeatSystem.Instance != null && !AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen;
    }

    private void StyleSegmentedOption(Button btn, Text label, string text, bool isSelected, bool isLocked = false)
    {
        if (btn == null || label == null)
            return;

        label.text = text;
        if (isLocked)
            label.color = isSelected ? new Color(0.95f, 0.72f, 0.45f, 0.90f) : new Color(ColTextMuted.r, ColTextMuted.g, ColTextMuted.b, 0.50f);
        else
            label.color = isSelected ? new Color(0.05f, 0.06f, 0.09f, 1f) : ColTextParchment;

        ColorBlock cb = btn.colors;
        cb.normalColor = isSelected ? ColAccentAmber : new Color(0.122f, 0.149f, 0.204f, 0.94f);
        cb.highlightedColor = isSelected ? ColAccentAmberHover : new Color(0.184f, 0.220f, 0.298f, 0.98f);
        cb.selectedColor = cb.highlightedColor;
        cb.pressedColor = isSelected ? new Color(0.76f, 0.40f, 0.12f, 1f) : new Color(0.086f, 0.102f, 0.141f, 1f);
        cb.disabledColor = isSelected
            ? new Color(0.42f, 0.24f, 0.10f, 0.72f)
            : new Color(0.075f, 0.090f, 0.125f, 0.55f);
        btn.colors = cb;
    }

    private void ApplyLanguageStrings()
    {
        if (_menuTitleAccentText != null)
            _menuTitleAccentText.text = GameLocalization.L("MALAM ANOMALI", "NIGHT ANOMALIES");
        if (_menuLeadText != null)
            _menuLeadText.text = GameLocalization.L(
                "Layani pembeli malam, kenali penyamaran anomali, bertahan hingga fajar.",
                "Serve midnight guests, expose disguised anomalies, survive till dawn.");
        if (_newGameBtnLabel != null)
            _newGameBtnLabel.text = GameLocalization.L("Mulai Shift Baru", "Start New Shift");
        if (_saveSlotsMenuLabel != null)
            _saveSlotsMenuLabel.text = GameLocalization.L("Slot Simpanan", "Save Slots");
        if (_archiveMenuLabel != null)
            _archiveMenuLabel.text = GameLocalization.L("Arsip 3 Ending", "Endings Archive");
        if (_settingsMenuLabel != null)
            _settingsMenuLabel.text = GameLocalization.L("Pengaturan", "Settings");
        if (_quitMenuLabel != null)
            _quitMenuLabel.text = GameLocalization.L("Keluar", "Quit");
        if (_menuFooterText != null)
            _menuFooterText.text = GameLocalization.L(
                "WASD Gerak   |   F Ambil Item & Layani   |   E Duduk Kursi   |   C Bio-Scanner",
                "WASD Move   |   F Pick Up & Serve   |   E Sit on Chair   |   C Bio-Scanner");
        if (_hudBottomKeysText != null)
            _hudBottomKeysText.text = GameLocalization.L(
                "[E] Kursi   [C] Scan   [ESC] Jeda",
                "[E] Chair   [C] Scan   [ESC] Pause");

        if (_saveModalTitleText != null)
            _saveModalTitleText.text = GameLocalization.L("Slot Simpanan Shift", "Shift Save Slots");
        if (_saveModalCloseLabel != null)
            _saveModalCloseLabel.text = GameLocalization.L("Tutup [ESC]", "Close [ESC]");

        if (_archModalTitleText != null)
            _archModalTitleText.text = GameLocalization.L("Arsip 3 Ending", "Endings Archive");
        if (_archModalCloseLabel != null)
            _archModalCloseLabel.text = GameLocalization.L("Tutup [ESC]", "Close [ESC]");
        if (_archNameTexts[0] != null) _archNameTexts[0].text = GameLocalization.L("Happy Ending: Fajar di Ujung Jalan", "Happy Ending: Dawn at the End of the Road");
        if (_archNameTexts[1] != null) _archNameTexts[1].text = GameLocalization.L("Bad Ending: Malam Terakhir di Gerobak", "Bad Ending: Final Night at the Cart");
        if (_archNameTexts[2] != null) _archNameTexts[2].text = GameLocalization.L("Secret Ending: Pelanggan Tanpa Bayangan", "Secret Ending: Customer Without a Shadow");
        for (int i = 0; i < 3; i++)
        {
            if (_archReplayBtnLabels[i] != null)
                _archReplayBtnLabels[i].text = GameLocalization.L("Putar Cutscene", "Replay Cutscene");
        }

        if (_setModalTitleText != null)
            _setModalTitleText.text = GameLocalization.L("Pengaturan", "Settings");
        if (_setModalCloseLabel != null)
            _setModalCloseLabel.text = GameLocalization.L("Tutup [ESC]", "Close [ESC]");
        if (_volLabelText != null)
            _volLabelText.text = GameLocalization.L("Volume Audio Utama", "Master Audio Volume");
        if (_sensLabelText != null)
            _sensLabelText.text = GameLocalization.L("Sensitivitas Kamera Mouse", "Mouse Camera Sensitivity");
        if (_gfxLabelText != null)
            _gfxLabelText.text = GameLocalization.L("Kualitas Grafik", "Graphics Quality");
        if (_fpsLabelText != null)
            _fpsLabelText.text = GameLocalization.L("Batas Frame Rate (FPS)", "Target Frame Rate (FPS)");
        if (_diffLabelText != null)
        {
            bool diffLocked = IsDifficultyLockedInGameplay();
            _diffLabelText.text = diffLocked
                ? GameLocalization.L("Tingkat Kesulitan (Terkunci saat bermain)", "Difficulty (Locked while playing)")
                : GameLocalization.L("Tingkat Kesulitan", "Difficulty");
        }
        if (_langLabelText != null)
            _langLabelText.text = GameLocalization.L("Bahasa", "Language");
        if (_savePathNoteText != null)
            _savePathNoteText.text = GameLocalization.L($"File simpanan: {GameSaveManager.SaveFilePath}", $"Save file: {GameSaveManager.SaveFilePath}");

        if (_pauseTitleText != null)
            _pauseTitleText.text = GameLocalization.L("Jeda Shift", "Shift Paused");
        if (_pauseResumeLabel != null)
            _pauseResumeLabel.text = GameLocalization.L("Lanjutkan Shift [ESC]", "Resume Shift [ESC]");
        if (_pauseSaveLabel != null)
            _pauseSaveLabel.text = GameLocalization.L("Simpan Progress ke Slot", "Save Progress to Slot");
        if (_pauseSettingsLabel != null)
            _pauseSettingsLabel.text = GameLocalization.L("Pengaturan", "Settings");
        if (_pauseRestartLabel != null)
            _pauseRestartLabel.text = GameLocalization.L("Ulangi Malam Ini", "Restart Night");
        if (_pauseMenuLabel != null)
            _pauseMenuLabel.text = GameLocalization.L("Kembali ke Menu Utama", "Back to Main Menu");

        if (_cutsceneSkipLabel != null)
            _cutsceneSkipLabel.text = GameLocalization.L("Lewati [Space]", "Skip [Space]");
        if (_scannerTopBarText != null)
            _scannerTopBarText.text = GameLocalization.L(
                "BIO-SCANNER AKTIF  |  ARAHKAN KE PENGUNJUNG UNTUK MEMINDAI",
                "BIO-SCANNER ACTIVE  |  AIM AT VISITORS TO SCAN");
        if (_cameraScanBtnLabel != null)
            _cameraScanBtnLabel.text = GameLocalization.L("Tandai Target", "Scan Target");

        if (_pauseShiftInfoText != null && AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem sys = AnomalyCameraAndSeatSystem.Instance;
            string lvlTitle = GameSaveManager.GetLevelConfig(sys.CurrentLevel).shiftTitle;
            _pauseShiftInfoText.text = GameLocalization.L(
                $"{lvlTitle}  |  Porsi: {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin}",
                $"{lvlTitle}  |  Orders: {PembeliController.TotalPortionsSold}/{sys.TargetPortionsToWin}");
        }

        if (_endingStatLabels[0] != null) _endingStatLabels[0].text = GameLocalization.L("SKOR TOTAL", "TOTAL SCORE");
        if (_endingStatLabels[1] != null) _endingStatLabels[1].text = GameLocalization.L("PENJUALAN", "SALES");
        if (_endingStatLabels[2] != null) _endingStatLabels[2].text = GameLocalization.L("DETEKSI ANOMALI", "ANOMALY DETECTION");
    }

    private Vector2 ScreenToCanvasPos(Vector2 screenPos)
    {
        float sx = 1280f / Mathf.Max(1, Screen.width);
        float sy = 720f / Mathf.Max(1, Screen.height);
        return new Vector2(screenPos.x * sx, screenPos.y * sy);
    }

    // --- UI Factory Helpers ---

    private GameObject CreateFullStretchPanel(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = color.a > 0.01f;
        StretchFull(obj.GetComponent<RectTransform>());
        return obj;
    }

    private GameObject CreateElevatedModal(string name, Transform parent, float w, float h, Color? borderOverride = null, bool raycastBlock = true)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image borderImg = obj.AddComponent<Image>();
        borderImg.sprite = _roundedRectSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderOverride ?? ColHairline;
        borderImg.raycastTarget = raycastBlock;

        GameObject inner = new GameObject("Fill");
        inner.transform.SetParent(obj.transform, false);
        Image fillImg = inner.AddComponent<Image>();
        fillImg.sprite = _roundedRectSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = ColPanelTimber;
        fillImg.raycastTarget = false;
        RectTransform innerRt = inner.GetComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(1f, 1f);
        innerRt.offsetMax = new Vector2(-1f, -1f);

        SetRect(obj.GetComponent<RectTransform>(), 0f, 0f, w, h, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        return obj;
    }

    private GameObject CreateSolidBox(string name, Transform parent, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align, Font customFont = null)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Text t = obj.AddComponent<Text>();
        t.font = customFont != null ? customFont : _uiFont;
        t.text = content;
        // Supersampling 3x agar glyph rasterized di resolusi tinggi tetap tajam meski Game View kecil
        t.fontSize = Mathf.Clamp(Mathf.RoundToInt(fontSize * UiTextSupersample), 24, 150);
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        float invScale = 1f / UiTextSupersample;
        t.rectTransform.localScale = new Vector3(invScale, invScale, 1f);
        return t;
    }

    private static void AddSoftShadow(GameObject obj)
    {
        Shadow s = obj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.72f);
        RectTransform rt = obj.GetComponent<RectTransform>();
        float comp = (rt != null && Mathf.Abs(rt.localScale.x) > 0.001f) ? (1f / rt.localScale.x) : 1f;
        s.effectDistance = new Vector2(0.8f * comp, -1.0f * comp);
        s.useGraphicAlpha = true;
    }

    private Button CreatePrimaryAmberButton(string name, Transform parent, string label, Action onClick)
    {
        return CreatePrimaryAmberButton(name, parent, label, onClick, out _);
    }

    private Button CreatePrimaryAmberButton(string name, Transform parent, string label, Action onClick, out Text labelRef)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.sprite = _roundedRectSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = obj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = ColAccentAmber;
        cb.highlightedColor = ColAccentAmberHover;
        cb.selectedColor = ColAccentAmberHover;
        cb.pressedColor = new Color(0.76f, 0.40f, 0.12f, 1f);
        cb.disabledColor = new Color(0.18f, 0.20f, 0.25f, 0.55f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.Automatic;
        btn.navigation = nav;

        if (onClick != null)
            btn.onClick.AddListener(() => onClick());

        labelRef = CreateText("Label", obj.transform, label, 14, FontStyle.Bold, new Color(0.05f, 0.06f, 0.09f, 1f), TextAnchor.MiddleCenter);
        StretchFull(labelRef.rectTransform);
        return btn;
    }

    private Button CreateSecondaryButton(string name, Transform parent, string label, Action onClick)
    {
        return CreateSecondaryButton(name, parent, label, onClick, out _);
    }

    private Button CreateSecondaryButton(string name, Transform parent, string label, Action onClick, out Text labelRef)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.sprite = _roundedRectSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = obj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.122f, 0.149f, 0.204f, 0.94f);
        cb.highlightedColor = new Color(0.184f, 0.220f, 0.298f, 0.98f);
        cb.selectedColor = new Color(0.184f, 0.220f, 0.298f, 0.98f);
        cb.pressedColor = new Color(0.086f, 0.102f, 0.141f, 1f);
        cb.disabledColor = new Color(0.086f, 0.102f, 0.141f, 0.45f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.Automatic;
        btn.navigation = nav;

        if (onClick != null)
            btn.onClick.AddListener(() => onClick());

        labelRef = CreateText("Label", obj.transform, label, 13, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleCenter);
        StretchFull(labelRef.rectTransform);
        return btn;
    }

    private Button CreateTypographicMenuItem(string name, Transform parent, string label, Action onClick)
    {
        return CreateTypographicMenuItem(name, parent, label, onClick, out _);
    }

    private Button CreateTypographicMenuItem(string name, Transform parent, string label, Action onClick, out Text labelRef)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.sprite = _roundedRectSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = obj.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0f, 0f, 0f, 0f);
        cb.highlightedColor = ColRowHover;
        cb.selectedColor = ColRowHover;
        cb.pressedColor = new Color(0.176f, 0.212f, 0.286f, 0.96f);
        cb.disabledColor = new Color(0f, 0f, 0f, 0f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.Automatic;
        btn.navigation = nav;

        if (onClick != null)
            btn.onClick.AddListener(() => onClick());

        labelRef = CreateText("Label", obj.transform, label, 16, FontStyle.Bold, ColTextParchment, TextAnchor.MiddleLeft);
        AddSoftShadow(labelRef.gameObject);
        StretchFull(labelRef.rectTransform, 12f, 8f);
        return btn;
    }

    private Slider CreateSlider(string name, Transform parent, float min, float max, float initial, Action<float> onChanged)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        Slider slider = root.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;

        GameObject bg = CreateSolidBox("Background", root.transform, ColSlotIdle);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.35f);
        bgRt.anchorMax = new Vector2(1f, 0.65f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(root.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.35f);
        faRt.anchorMax = new Vector2(1f, 0.65f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        GameObject fill = CreateSolidBox("Fill", fillArea.transform, ColAccentAmber);
        RectTransform fRt = fill.GetComponent<RectTransform>();
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(root.transform, false);
        RectTransform haRt = handleArea.AddComponent<RectTransform>();
        StretchFull(haRt);

        GameObject handle = CreateSolidBox("Handle", handleArea.transform, ColTextParchment);
        RectTransform hRt = handle.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(14f, 22f);

        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.value = initial;
        slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
        return slider;
    }

    private static void SetRect(RectTransform rt, float x, float y, float w, float h, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = new Vector2(x, y);
        float sx = Mathf.Abs(rt.localScale.x) > 0.001f ? rt.localScale.x : 1f;
        float sy = Mathf.Abs(rt.localScale.y) > 0.001f ? rt.localScale.y : 1f;
        rt.sizeDelta = new Vector2(w / sx, h / sy);
    }

    private static void StretchFull(RectTransform rt, float leftPad = 0f, float rightPad = 0f)
    {
        float sx = Mathf.Abs(rt.localScale.x) > 0.001f ? rt.localScale.x : 1f;
        float sy = Mathf.Abs(rt.localScale.y) > 0.001f ? rt.localScale.y : 1f;
        float extraX = (1f / sx - 1f) * 0.5f;
        float extraY = (1f / sy - 1f) * 0.5f;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchorMin = new Vector2(-extraX, -extraY);
        rt.anchorMax = new Vector2(1f + extraX, 1f + extraY);
        rt.anchoredPosition = new Vector2(0.5f * (leftPad - rightPad), 0f);
        rt.sizeDelta = new Vector2(-(leftPad + rightPad) / sx, 0f);
    }

    // --- Procedural Sprites & Crisp Item Icons ---

    private static Sprite CreateRoundedSprite(int w, int h, int radius)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = x < radius ? radius - x : (x >= w - radius ? x - (w - radius - 1) : 0f);
                float dy = y < radius ? radius - y : (y >= h - radius ? y - (h - radius - 1) : 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static Texture2D CreateHorizontalScrimTexture(int w, int h, Color leftCol, Color rightCol)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float t = Mathf.SmoothStep(0f, 1f, x / (float)(w - 1));
            Color c = Color.Lerp(leftCol, rightCol, t);
            for (int y = 0; y < h; y++)
                tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateVerticalScrimTexture(int w, int h, Color bottomCol, Color topCol)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            float t = Mathf.SmoothStep(0f, 1f, y / (float)(h - 1));
            Color c = Color.Lerp(bottomCol, topCol, t);
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateHeartTexture(int size, bool filled)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = ((px + 0.5f) / size - 0.5f) * 2.75f;
                float y = ((py + 0.5f) / size - 0.45f) * 2.75f;
                float a = x * x + y * y - 1f;
                float f = a * a * a - x * x * y * y * y;
                if (f <= 0.06f)
                {
                    float alpha = Mathf.Clamp01((0.06f - f) / 0.14f);
                    Color col = filled
                        ? new Color(0.84f, 0.21f, 0.19f, alpha)
                        : new Color(0.22f, 0.18f, 0.16f, alpha * 0.85f);
                    tex.SetPixel(px, py, col);
                }
                else
                {
                    tex.SetPixel(px, py, new Color(0f, 0f, 0f, 0f));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSateSkewerIcon(int size)
    {
        Texture2D tex = NewClearTex(size);
        // Tusuk bambu miring dari kiri bawah ke kanan atas + 4 potong daging sate panggang
        Color wood = new Color(0.84f, 0.72f, 0.52f, 1f);
        Color meat = new Color(0.66f, 0.28f, 0.14f, 1f);
        Color sear = new Color(0.92f, 0.52f, 0.20f, 1f);

        DrawLineThick(tex, size, 0.16f, 0.16f, 0.84f, 0.84f, 0.032f, wood);
        float[] centers = { 0.36f, 0.50f, 0.64f, 0.76f };
        for (int i = 0; i < centers.Length; i++)
        {
            float c = centers[i];
            DrawDisc(tex, size, c, c, 0.088f, meat);
            DrawDisc(tex, size, c - 0.015f, c + 0.02f, 0.042f, sear);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateTorchFlameIcon(int size)
    {
        Texture2D tex = NewClearTex(size);
        Color outerFlame = new Color(0.92f, 0.44f, 0.14f, 1f);
        Color innerFlame = new Color(1.0f, 0.80f, 0.32f, 1f);
        Color handleCol = new Color(0.55f, 0.48f, 0.44f, 1f);

        DrawLineThick(tex, size, 0.50f, 0.14f, 0.50f, 0.40f, 0.065f, handleCol);
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) / size;
                float v = (py + 0.5f) / size;
                if (v < 0.36f || v > 0.88f) continue;
                float t = (v - 0.36f) / 0.52f;
                float width = Mathf.Sin(t * Mathf.PI) * 0.22f * (1f - t * 0.35f);
                float dx = Mathf.Abs(u - 0.50f);
                if (dx <= width)
                {
                    float edge = Mathf.Clamp01((width - dx) / 0.035f);
                    Color c = dx <= width * 0.48f && t < 0.72f ? innerFlame : outerFlame;
                    c.a *= edge;
                    BlendPixel(tex, px, py, c);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateBioCameraIcon(int size)
    {
        Texture2D tex = NewClearTex(size);
        Color body = new Color(0.76f, 0.74f, 0.70f, 1f);
        Color lensOuter = new Color(0.18f, 0.16f, 0.15f, 1f);
        Color lensCore = new Color(0.28f, 0.74f, 0.56f, 1f);

        DrawRoundedBox(tex, size, 0.16f, 0.24f, 0.84f, 0.68f, 0.06f, body);
        DrawRoundedBox(tex, size, 0.36f, 0.66f, 0.64f, 0.78f, 0.03f, body);
        DrawDisc(tex, size, 0.50f, 0.46f, 0.16f, lensOuter);
        DrawDisc(tex, size, 0.50f, 0.46f, 0.095f, lensCore);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSecretNoteIcon(int size)
    {
        Texture2D tex = NewClearTex(size);
        Color paper = new Color(0.93f, 0.86f, 0.72f, 1f);
        Color ink = new Color(0.45f, 0.36f, 0.28f, 0.9f);
        Color seal = new Color(0.80f, 0.20f, 0.18f, 1f);

        DrawRoundedBox(tex, size, 0.22f, 0.16f, 0.78f, 0.84f, 0.04f, paper);
        DrawLineThick(tex, size, 0.32f, 0.68f, 0.68f, 0.68f, 0.022f, ink);
        DrawLineThick(tex, size, 0.32f, 0.56f, 0.64f, 0.56f, 0.022f, ink);
        DrawLineThick(tex, size, 0.32f, 0.44f, 0.58f, 0.44f, 0.022f, ink);
        DrawDisc(tex, size, 0.62f, 0.30f, 0.09f, seal);
        tex.Apply();
        return tex;
    }

    private static Texture2D NewClearTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[size * size];
        tex.SetPixels(clear);
        return tex;
    }

    private static void DrawDisc(Texture2D tex, int size, float cx, float cy, float radius, Color col)
    {
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) / size;
                float v = (py + 0.5f) / size;
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy));
                if (d <= radius)
                {
                    float a = Mathf.Clamp01((radius - d) / 0.03f);
                    Color c = col;
                    c.a *= a;
                    BlendPixel(tex, px, py, c);
                }
            }
        }
    }

    private static void DrawLineThick(Texture2D tex, int size, float x0, float y0, float x1, float y1, float halfWidth, Color col)
    {
        Vector2 a = new Vector2(x0, y0);
        Vector2 b = new Vector2(x1, y1);
        Vector2 ab = b - a;
        float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                Vector2 p = new Vector2((px + 0.5f) / size, (py + 0.5f) / size);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                float d = Vector2.Distance(p, a + ab * t);
                if (d <= halfWidth)
                {
                    float alpha = Mathf.Clamp01((halfWidth - d) / 0.02f);
                    Color c = col;
                    c.a *= alpha;
                    BlendPixel(tex, px, py, c);
                }
            }
        }
    }

    private static void DrawRoundedBox(Texture2D tex, int size, float xMin, float yMin, float xMax, float yMax, float r, Color col)
    {
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) / size;
                float v = (py + 0.5f) / size;
                float dx = u < xMin + r ? (xMin + r - u) : (u > xMax - r ? u - (xMax - r) : 0f);
                float dy = v < yMin + r ? (yMin + r - v) : (v > yMax - r ? v - (yMax - r) : 0f);
                if (u >= xMin && u <= xMax && v >= yMin && v <= yMax)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= r)
                    {
                        float a = Mathf.Clamp01((r - d) / 0.025f);
                        Color c = col;
                        c.a *= a;
                        BlendPixel(tex, px, py, c);
                    }
                }
            }
        }
    }

    private static void BlendPixel(Texture2D tex, int x, int y, Color src)
    {
        Color dst = tex.GetPixel(x, y);
        float outA = src.a + dst.a * (1f - src.a);
        if (outA <= 0.0001f) return;
        Color outC = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
        outC.a = outA;
        tex.SetPixel(x, y, outC);
    }
}
