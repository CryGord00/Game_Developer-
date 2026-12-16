using System.Collections.Generic;
using UnityEngine;

public class AnomalyCameraAndSeatSystem : MonoBehaviour
{
    public static AnomalyCameraAndSeatSystem Instance { get; private set; }

    [Header("Pengaturan Kedatangan Random Pembeli 1, 2, 3 & 2 Anomali")]
    [SerializeField] private float minArrivalInterval = 3.5f;
    [SerializeField] private float maxArrivalInterval = 7.2f;
    [SerializeField] private float minAnomalyInterval = 26f;
    [SerializeField] private float maxAnomalyInterval = 38f;
    [SerializeField] private float anomalyTriggerDistance = 980f;

    [Header("Pengaturan Nyawa Penjual (3 Hati) & Bahaya Anomali")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float anomalyDamageDelaySeconds = 6.0f;

    [Header("Pengaturan Skor & Kondisi Menang (Win / Game Over)")]
    [SerializeField] private int targetPortionsToWin = 5;
    [SerializeField] private int pointsPerPortionSold = 100;
    [SerializeField] private int pointsPerAnomalyPurged = 150;

    [Header("Kontrol Duduk dan Berdiri")]
    [SerializeField] private KeyCode sitHoldKey = KeyCode.E;
    [SerializeField] private float chairInteractionDistance = 260f;

    [Header("Pengaturan Kamera Detektor Anomali (Kanan Layar)")]
    [SerializeField] private KeyCode cameraToggleKey = KeyCode.C;
    [SerializeField] private float anomalyScanDuration = 2.1f;

    [Header("Audio Malam Backsound & Detak Jantung Anomali")]
    [Tooltip("Backsound malam dari awal hingga game over (Assets/sound/malambacksoundv1.mp3).")]
    [SerializeField] private AudioClip malamBacksoundClip;
    [SerializeField] private float malamBacksoundVolume = 0.72f;
    [Tooltip("Musik santai untuk homescreen.")]
    [SerializeField] private AudioClip homeMenuBgmClip;
    [SerializeField, Range(0f, 1f)] private float homeMenuBgmVolume = 1f;
    [Tooltip("Sound detak jantung saat anomali mulai datang (Assets/sound/detakjatung.mp3).")]
    [SerializeField] private AudioClip detakJantungClip;
    [SerializeField] private float detakJantungMaxVolume = 0.95f;

    private readonly List<PembeliController> _allVisitors = new List<PembeliController>();
    private readonly List<PembeliController> _disguisedAnomalies = new List<PembeliController>();
    private readonly List<PembeliController> _overtAnomalies = new List<PembeliController>();
    private readonly List<PembeliController> _activeQueueAtGerobak = new List<PembeliController>();
    private readonly List<Transform> _plasticChairs = new List<Transform>();
    private readonly List<Transform> _plasticTables = new List<Transform>();
    private readonly Dictionary<Transform, PembeliController> _reservedChairs = new Dictionary<Transform, PembeliController>();

    private Transform _gerobakTransform;
    private Transform _penjualTransform;
    private SateTorchController _sateController;
    private Vector3 _cartWindowCenterXZ;
    private Vector3 _cartFrontDir;

    private float _nextDispatchTimer = 3.8f;
    private float _nextAnomalyDispatchTime;
    private int _buyersDispatchedSinceLastAnomaly;
    private int _lastDispatchedBuyerIndex = -1;
    private int _lastDispatchedAnomalyIndex = -1;
    private readonly List<PembeliController> _shuffledHumanDeck = new List<PembeliController>();
    private readonly List<PembeliController> _shuffledDisguisedDeck = new List<PembeliController>();
    private readonly List<PembeliController> _shuffledOvertDeck = new List<PembeliController>();

    public const int NightsPerEndingRun = 3;

    // Level & Save State
    private int _currentLevel = 1;
    private WarungLevelConfig _currentLevelConfig;
    private int _carriedScoreBeforeShift;
    private int _carriedMoneyBeforeShift;
    private int _anomaliesServedCount;
    private int _falseAccusationsCount;
    private int _runCarriedAnomaliesDetected;
    private int _runTotalFalseAccusations;
    private int _runTotalAnomaliesServed;
    private bool _runLostAnyHeart;
    private WarungEndingType _currentEndingType = WarungEndingType.None;
    private bool _isPaused;
    private bool _isTransitioning;
    private PembeliController _currentScannerTarget;

    // Nyawa Penjual (3 Hati di Kiri Atas) & Status Ending (Win / Game Over)
    private int _currentHealth = 3;
    private float _shiftElapsedSeconds;
    private float _shiftDurationSeconds = 135f;
    private bool _isClosingTimeReached;
    private float _anomalyUnseatedDangerTimer;
    private float _damageFlashAlpha;
    private float _heartShakeTimer;
    private bool _isGameOver;
    private bool _isGameWon;
    private bool _isMainMenuOpen = true;
    private float _gameOverElapsedTime;
    private float _gameOverAnimBlend;
    private bool _hasTriggeredEndingPanelTween;
    private GameObject _scoreTextTweenTarget;
    private GameObject _endingPanelTweenTarget;
    private AudioSource _sfxAudioSource;
    private AudioClip _suaraNangisClip;
    private AudioClip _damageStingClip;
    private Camera _cachedMainCamera;
    private ThirdPersonCamera _cachedTpc;

    // Status Anomali & Detak Jantung (Efek Merah di Layar)
    private PembeliController _activeThreatAnomaly;
    private float _anomalyDangerLevel;
    private float _smoothedDangerLevel;
    private float _currentBpm = 72f;
    private float _heartbeatPhase;
    private float _prevHeartbeatPhase;
    private float _heartbeatPulseValue;
    private AudioSource _heartbeatAudioSource;
    private AudioSource _malamBacksoundAudioSource;
    private AudioSource _homeMenuBgmAudioSource;
    private AudioClip _lubClip;
    private AudioClip _dubClip;
    private bool _playedDubThisBeat;
    private bool _wasAnomalyThreatActive;

    // Status Tahan Tombol E Selama 2 Detik agar Penjual Duduk di ATAS Kursi
    private bool _isPlayerSeated;
    private float _playerSeatedBlend;
    private Vector3 _penjualSavedStandingPos;
    private Vector3 _penjualSeatedTargetPos;
    private float _seatedChairSeatTopY;
    private float _seatedChairBoundsMaxY;
    private float _penjualCharacterHeight = 164f;
    private bool _hasSavedPenjualStandingPos;

    // Status Kamera Detektor Anomali (Tombol di Kanan Layar)
    private bool _isCameraOpen;
    private float _cameraOpenAnim;
    private float _scannerLineNormalized;
    private float _anomalyScanProgress;
    private float _cameraFlashAlpha;
    private float _purgeWaveProgress = 1f;
    private int _anomaliesDetectedCount;
    private Rect _rightCameraPanelRect;
    private Rect _rightCameraToggleBtnRect;
    private Rect _rightCameraSnapBtnRect;

    private string _systemBannerText = "";
    private float _systemBannerTimer;
    private Color _systemBannerColor = new Color(0.90f, 0.22f, 0.18f, 0.94f);

    // Tekstur UI Prosedural (Rounded Glass Card & Anti-Aliased Vector Hearts)
    private static Texture2D _whiteTex;
    private static Texture2D _roundedCardTex;
    private static Texture2D _heartFullTex;
    private static Texture2D _heartEmptyTex;

    public bool IsAnomalyThreatActive => !_isGameOver && !_isGameWon && !_isMainMenuOpen && !_isPaused && _smoothedDangerLevel > 0.05f && _activeThreatAnomaly != null;
    public bool IsCameraOpen => _isCameraOpen;
    public bool IsPlayerSeatedOnChair => _isPlayerSeated;
    public float PlayerSeatedBlend => _playerSeatedBlend;
    public int AnomaliesDetectedCount => _anomaliesDetectedCount;
    public int AnomaliesServedCount => _anomaliesServedCount;
    public int FalseAccusationsCount => _falseAccusationsCount;
    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentLevel => _currentLevel;
    public WarungLevelConfig CurrentLevelConfig => GameSaveManager.GetLevelConfig(_currentLevel);
    public bool IsGameOver => _isGameOver;
    public bool IsGameWon => _isGameWon;
    public bool IsMainMenuOpen => _isMainMenuOpen;
    public bool IsPaused => _isPaused;
    public bool IsTransitioning => _isTransitioning;
    public bool IsEndingActive => _isGameOver || _isGameWon;
    public WarungEndingType CurrentEndingType => _currentEndingType;
    public float GameOverElapsedTime => _gameOverElapsedTime;
    public float GameOverAnimBlend => _gameOverAnimBlend;
    public PembeliController ActiveThreatAnomaly => _activeThreatAnomaly;
    public PembeliController CurrentScannerTarget => _currentScannerTarget;
    public float ScannerProgress => _anomalyScanProgress;
    public float CurrentBpm => _currentBpm;
    public float HeartbeatPulseValue => _heartbeatPulseValue;
    public float SmoothedDangerLevel => _smoothedDangerLevel;
    public float DamageFlashAlpha => _damageFlashAlpha;
    public float CameraOpenAnim => _cameraOpenAnim;
    public float CameraFlashAlpha => _cameraFlashAlpha;
    public float PurgeWaveProgress => _purgeWaveProgress;
    public float AnomalyDamageRemainSeconds => Mathf.Max(0f, anomalyDamageDelaySeconds - _anomalyUnseatedDangerTimer);
    public float AnomalyDamageProgress => Mathf.Clamp01(_anomalyUnseatedDangerTimer / Mathf.Max(0.1f, anomalyDamageDelaySeconds));
    public string SystemBannerText => _systemBannerTimer > 0f ? _systemBannerText : "";
    public Color SystemBannerColor => _systemBannerColor;
    public Vector3 CartWindowCenterWorld => _cartWindowCenterXZ;
    public Vector3 CartFrontDirection => _cartFrontDir;
    public int TargetPortionsToWin => Mathf.Max(1, targetPortionsToWin);
    public float ShiftElapsedSeconds => _shiftElapsedSeconds;
    public float ShiftDurationSeconds => Mathf.Max(30f, _shiftDurationSeconds);
    public float ShiftProgressNormalized => Mathf.Clamp01(_shiftElapsedSeconds / ShiftDurationSeconds);
    public bool IsTargetPortionsComplete => PembeliController.TotalPortionsSold >= TargetPortionsToWin;
    public bool IsClosingTimeReached => _isClosingTimeReached;
    public string FormattedShiftClock
    {
        get
        {
            int totalMinutes = Mathf.Clamp(Mathf.FloorToInt(ShiftProgressNormalized * 180f), 0, 180);
            int hour = totalMinutes / 60;
            int minute = totalMinutes % 60;
            return $"{hour:00}:{minute:00}";
        }
    }
    public int ShiftScorePoints => Mathf.Max(0, (PembeliController.TotalPortionsSold * pointsPerPortionSold) + (_anomaliesDetectedCount * pointsPerAnomalyPurged) - (_falseAccusationsCount * 75));
    public int TotalScorePoints => _carriedScoreBeforeShift + ShiftScorePoints;
    public int TotalMoneyWithCarry => _carriedMoneyBeforeShift + PembeliController.TotalMoneyEarned;
    public IReadOnlyList<PembeliController> AllVisitors => _allVisitors;

    public bool IsSellerInServiceArea()
    {
        if (_penjualTransform == null || _sateController == null)
            return false;

        Vector2 sellerXZ = new Vector2(_penjualTransform.position.x, _penjualTransform.position.z);
        Vector2 counterXZ = new Vector2(_cartWindowCenterXZ.x, _cartWindowCenterXZ.z);
        bool nearCart = Vector2.Distance(sellerXZ, counterXZ) <= 680f;
        Vector3 sellerOffset = _penjualTransform.position - _cartWindowCenterXZ;
        sellerOffset.y = 0f;
        bool behindCounter = Vector3.Dot(sellerOffset, _cartFrontDir) <= 80f;
        return nearCart && behindCounter && _sateController.IsSellerNearGrill(680f);
    }

    public static bool IsMouseOverRightCameraPanel()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return true;

        if (Instance == null)
            return false;

        Vector3 mp = Input.mousePosition;
        Vector2 guiMouse = new Vector2(mp.x, Screen.height - mp.y);
        Rect expanded = Instance._rightCameraPanelRect;
        expanded.x -= 12f;
        expanded.y -= 12f;
        expanded.width += 24f;
        expanded.height += 24f;
        return expanded.Contains(guiMouse);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        _currentHealth = Mathf.Max(1, maxHealth);
        _isMainMenuOpen = true;
        _currentLevelConfig = GameSaveManager.GetLevelConfig(_currentLevel);

        EnsureProceduralUiTextures();
        EnsureTweenTargetsCreated();
        EnsureAudioListenerExists();
        SetupMalamBacksoundAndHeartbeatAudio();
        GameSaveManager.LoadDatabase();
        EnsureAuxiliarySystems();
    }

    private void EnsureAuxiliarySystems()
    {
        if (GetComponent<PlayerInventorySystem>() == null)
            gameObject.AddComponent<PlayerInventorySystem>();
        if (GetComponent<EndingCutsceneController>() == null)
            gameObject.AddComponent<EndingCutsceneController>();
        if (GetComponent<WarungUISystem>() == null)
            gameObject.AddComponent<WarungUISystem>();

        _sfxAudioSource = gameObject.AddComponent<AudioSource>();
        _sfxAudioSource.playOnAwake = false;
        _sfxAudioSource.loop = false;
        _sfxAudioSource.spatialBlend = 0f;
        _suaraNangisClip = FindAudioClipAnywhere(
            "suaranangis",
            "Assets/sound/suaranangis.mp3",
            "Assets/Resources/Sounds/suaranangis.mp3"
        );
        _damageStingClip = CreateSyntheticHeartbeatThump("AnomalyDamageSting", 0.34f, 130f, 38f, 0.98f);
    }

    private void EnsureTweenTargetsCreated()
    {
        if (_scoreTextTweenTarget == null)
        {
            Transform existingScore = transform.Find("ScoreText_iTweenTarget");
            if (existingScore != null)
                _scoreTextTweenTarget = existingScore.gameObject;
            else
            {
                _scoreTextTweenTarget = new GameObject("ScoreText_iTweenTarget");
                _scoreTextTweenTarget.transform.SetParent(transform, false);
                _scoreTextTweenTarget.transform.localScale = Vector3.one;
            }
        }

        if (_endingPanelTweenTarget == null)
        {
            Transform existingPanel = transform.Find("EndingPanel_iTweenTarget");
            if (existingPanel != null)
                _endingPanelTweenTarget = existingPanel.gameObject;
            else
            {
                _endingPanelTweenTarget = new GameObject("EndingPanel_iTweenTarget");
                _endingPanelTweenTarget.transform.SetParent(transform, false);
                _endingPanelTweenTarget.transform.localScale = Vector3.one;
            }
        }
    }

    public void TriggerScorePunchScaleTween()
    {
        EnsureTweenTargetsCreated();
        if (_scoreTextTweenTarget != null)
        {
            _scoreTextTweenTarget.transform.localScale = Vector3.one;
            iTween.PunchScale(
                _scoreTextTweenTarget,
                iTween.Hash(
                    "amount", new Vector3(0.32f, 0.32f, 0.32f),
                    "time", 0.55f,
                    "ignoretimescale", true
                )
            );
        }
    }

    private void TriggerEndingPanelScaleFromTween()
    {
        EnsureTweenTargetsCreated();
        if (_endingPanelTweenTarget != null)
        {
            _endingPanelTweenTarget.transform.localScale = Vector3.one;
            iTween.ScaleFrom(
                _endingPanelTweenTarget,
                iTween.Hash(
                    "scale", Vector3.zero,
                    "time", 0.65f,
                    "easetype", iTween.EaseType.easeOutBack,
                    "ignoretimescale", true
                )
            );
        }
    }

    public void OnOrderServedAndScoreIncreased(int moneyAdded)
    {
        TriggerScorePunchScaleTween();

        if (_isGameOver || _isGameWon)
            return;

        if (IsTargetPortionsComplete)
        {
            // Setiap malam berjalan penuh sampai jam 03:00 (3 menit nyata).
            // Setelah itu, shift selesai begitu target tercapai dan antrean manusia kosong.
            if (_isClosingTimeReached && CountUnservedHumansAtGerobak() == 0)
            {
                TriggerGameWin();
            }
        }
    }

    public void TriggerGameWin()
    {
        if (_isGameWon || _isGameOver)
            return;

        _isGameWon = true;
        _isCameraOpen = false;
        _gameOverElapsedTime = 0f;
        _hasTriggeredEndingPanelTween = true;
        TriggerEndingPanelScaleFromTween();

        bool hasSecretClue = PlayerInventorySystem.Instance != null && PlayerInventorySystem.Instance.HasSecretClue;

        // Ending hanya terbuka setelah menyelesaikan minimal 3 malam dalam 1 shift run (bukan tiap malam)
        if (_currentLevel < NightsPerEndingRun)
        {
            _currentEndingType = WarungEndingType.None;
            GameSaveManager.SaveShiftProgress(
                GameSaveManager.ActiveSlotIndex,
                _currentLevel,
                TotalScorePoints,
                TotalMoneyWithCarry,
                PembeliController.TotalPortionsSold,
                _anomaliesDetectedCount,
                $"Malam {_currentLevel} Selesai",
                hasSecretClue,
                out _
            );
            return;
        }

        int totalAnomaliesInRun = _runCarriedAnomaliesDetected + _anomaliesDetectedCount;
        int totalFalseInRun = _runTotalFalseAccusations + _falseAccusationsCount;
        int totalServedInRun = _runTotalAnomaliesServed + _anomaliesServedCount;

        bool qualifiesSecret = !_runLostAnyHeart &&
                               _currentHealth >= maxHealth &&
                               totalServedInRun == 0 &&
                               totalFalseInRun == 0 &&
                               totalAnomaliesInRun >= 1 &&
                               hasSecretClue;

        _currentEndingType = qualifiesSecret ? WarungEndingType.Secret : WarungEndingType.Happy;
        GameSaveManager.UnlockEnding(_currentEndingType);

        string endingLabel = _currentEndingType == WarungEndingType.Secret ? "Secret Ending" : "Happy Ending";
        GameSaveManager.SaveShiftProgress(
            GameSaveManager.ActiveSlotIndex,
            _currentLevel,
            TotalScorePoints,
            TotalMoneyWithCarry,
            PembeliController.TotalPortionsSold,
            _anomaliesDetectedCount,
            endingLabel,
            hasSecretClue,
            out _
        );

        Vector3 sellerPos = _penjualTransform != null ? _penjualTransform.position : _cartWindowCenterXZ;
        if (EndingCutsceneController.Instance != null)
        {
            EndingCutsceneController.Instance.StartEndingCutscene(
                _currentEndingType,
                _cartWindowCenterXZ,
                _cartFrontDir,
                sellerPos,
                isArchiveReplay: false
            );
        }
    }

    private void EnsureAudioListenerExists()
    {
        AudioListener.pause = false;
        AudioListener existing = FindObjectOfType<AudioListener>();
        if (existing == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
                mainCam.gameObject.AddComponent<AudioListener>();
            else
                gameObject.AddComponent<AudioListener>();
        }
        else if (!existing.enabled)
        {
            existing.enabled = true;
        }
    }

    private void Start()
    {
        RefreshSceneReferences();
        DiscoverPlasticChairsAndTables();
        EnsureAllBuyersAndAnomaliesPresent();
        ApplyLevelConfig(_currentLevel);
        SecretClueItem clue = SecretClueItem.EnsureInScene(_cartWindowCenterXZ, _cartFrontDir, _penjualTransform);
        if (clue != null)
            WarungSceneOrganizer.MoveRuntimeObjectToGroup(clue.gameObject);
        InitializeRandomArrivalSchedule();
        GameSaveManager.ApplyAudioAndCameraSettings();
        WarungSceneOrganizer.OrganizeSceneHierarchy(gameObject.scene, includeCameraParenting: false);
    }

    public void RegisterVisitor(PembeliController visitor)
    {
        if (visitor != null && !_allVisitors.Contains(visitor))
        {
            _allVisitors.Add(visitor);
        }
    }

    private void RefreshSceneReferences()
    {
        PenjualController pc = FindObjectOfType<PenjualController>();
        if (pc != null)
            _penjualTransform = pc.transform;
        else
        {
            GameObject pObj = GameObject.Find("Penjual");
            if (pObj != null)
                _penjualTransform = pObj.transform;
        }

        if (_penjualTransform != null)
        {
            MeasureSellerHeight();
        }

        _sateController = FindObjectOfType<SateTorchController>();

        if (_gerobakTransform == null)
        {
            GameObject gObj = GameObject.Find("gerobak");
            if (gObj != null)
            {
                _gerobakTransform = gObj.transform;
            }
            else
            {
                foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                {
                    if (root == null) continue;
                    Transform found = FindChildRecursive(root.transform, "gerobak") ?? FindChildRecursive(root.transform, "gerobak_mergetex");
                    if (found != null)
                    {
                        _gerobakTransform = (found.name == "gerobak_mergetex" && found.parent != null) ? found.parent : found;
                        break;
                    }
                }
            }
        }

        Vector3 cartBasePos = new Vector3(-2132.94f, 217.0f, -1022.92f);
        Vector3 bulbPos = new Vector3(-2138.58f, 387.0f, -990.92f);

        if (_gerobakTransform != null)
        {
            Transform cartBody = FindChildRecursive(_gerobakTransform, "gerobak_mergetex");
            Transform bulb = FindChildRecursive(_gerobakTransform, "Cylinder.008");
            if (cartBody != null)
                cartBasePos = cartBody.position;
            if (bulb != null)
                bulbPos = bulb.position;
        }

        _cartWindowCenterXZ = Vector3.Lerp(cartBasePos, bulbPos, 0.35f);
        _cartWindowCenterXZ.y = cartBasePos.y;

        if (_penjualTransform != null)
        {
            _cartFrontDir = _cartWindowCenterXZ - _penjualTransform.position;
            _cartFrontDir.y = 0f;
            if (_cartFrontDir.sqrMagnitude < 0.01f)
                _cartFrontDir = new Vector3(-0.9848f, 0f, -0.1736f);
            else
                _cartFrontDir.Normalize();
        }
        else
        {
            _cartFrontDir = new Vector3(-0.9848f, 0f, -0.1736f);
        }
    }

    private void MeasureSellerHeight()
    {
        if (_penjualTransform == null)
            return;

        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;
        foreach (Renderer r in _penjualTransform.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer)
                continue;
            minY = Mathf.Min(minY, r.bounds.min.y);
            maxY = Mathf.Max(maxY, r.bounds.max.y);
        }

        if (!float.IsInfinity(minY) && !float.IsNegativeInfinity(maxY) && maxY > minY + 10f)
        {
            _penjualCharacterHeight = maxY - minY;
        }
    }

    private void DiscoverPlasticChairsAndTables()
    {
        _plasticChairs.Clear();
        _plasticTables.Clear();

        MeshRenderer[] allRenderers = FindObjectsOfType<MeshRenderer>(true);
        foreach (MeshRenderer mr in allRenderers)
        {
            if (mr == null || !mr.enabled)
                continue;

            string n = mr.gameObject.name.ToLowerInvariant();
            if (n.Contains("kursi"))
            {
                _plasticChairs.Add(mr.transform);
            }
            else if (n.Contains("meja"))
            {
                _plasticTables.Add(mr.transform);
            }
        }

        Vector3 refPos = _cartWindowCenterXZ + _cartFrontDir * 220f;
        _plasticChairs.Sort((a, b) =>
        {
            float da = Vector3.Distance(GetRendererCenter(a), refPos);
            float db = Vector3.Distance(GetRendererCenter(b), refPos);
            return da.CompareTo(db);
        });
    }

    public static float GetChairSeatTopY(Transform chair, out float chairBoundsMaxY)
    {
        chairBoundsMaxY = chair != null ? chair.position.y + 55f : 280f;
        if (chair == null)
            return 280f;

        Renderer r = chair.GetComponentInChildren<Renderer>();
        if (r == null)
            return chair.position.y + 50f;

        Bounds b = r.bounds;
        chairBoundsMaxY = b.max.y;

        string lower = chair.name.ToLowerInvariant();
        // Kursi Plastik 1 adalah bangku tanpa sandaran -> permukaan duduknya adalah bagian paling atas (b.max.y)
        if (lower.Contains("kursi plastik 1") || b.size.y < 75f)
        {
            return b.max.y;
        }

        // Kursi Plastik 2 & 3 memiliki sandaran -> permukaan duduknya sekitar 48% dari tinggi total kursi
        return b.min.y + b.size.y * 0.48f;
    }

    public float GetSeatedCameraEyeY(float standingEyeY, float characterHeight)
    {
        // Pastikan kamera Penjual saat duduk SELALU berada di ATAS permukaan kursi & sandaran (tidak pernah masuk ke bawah kursi!)
        float eyeAboveSeat = _seatedChairSeatTopY + characterHeight * 0.44f;
        float eyeClearAboveTop = _seatedChairBoundsMaxY + characterHeight * 0.24f;
        return Mathf.Max(eyeAboveSeat, eyeClearAboveTop);
    }

    private void EnsureAllBuyersAndAnomaliesPresent()
    {
        PembeliController[] existing = FindObjectsOfType<PembeliController>(true);
        foreach (PembeliController p in existing)
        {
            RegisterVisitor(p);
        }

        PembeliController buyerTemplate = null;
        PembeliController anomalyTemplate = null;

        bool hasP1 = false, hasP2 = false, hasP3 = false;
        int anomalyCount = 0;

        foreach (PembeliController v in _allVisitors)
        {
            if (v == null) continue;
            if (v.IsAnomaly)
            {
                anomalyCount++;
                if (anomalyTemplate == null) anomalyTemplate = v;
            }
            else
            {
                if (buyerTemplate == null) buyerTemplate = v;
                if (v.BuyerNumber == 1) hasP1 = true;
                else if (v.BuyerNumber == 2) hasP2 = true;
                else if (v.BuyerNumber == 3) hasP3 = true;
            }
        }

        if (buyerTemplate == null && _allVisitors.Count > 0)
            buyerTemplate = _allVisitors[0];
        if (buyerTemplate == null)
            return;

        if (!hasP1)
            buyerTemplate.ConfigureVisitorIdentity(1, isAnomalyVisitor: false);

        if (!hasP2)
            SpawnRuntimeCloneVisitor(buyerTemplate, "Pembeli2", 2, isAnomaly: false, new Vector3(-2595f, 221f, -1020f));

        if (!hasP3)
            SpawnRuntimeCloneVisitor(buyerTemplate, "Pembeli3", 3, isAnomaly: false, new Vector3(-2725f, 221f, -1070f));

        // Pastikan ada 2 Anomali asli (Anomali1 & Anomali2) dan 2 Anomali Menyamar (berpenampilan manusia)
        _overtAnomalies.Clear();
        _disguisedAnomalies.Clear();

        foreach (PembeliController v in _allVisitors)
        {
            if (v != null && v.IsAnomaly)
                _overtAnomalies.Add(v);
        }

        PembeliController anomSource = anomalyTemplate != null ? anomalyTemplate : buyerTemplate;
        if (anomalyCount < 1)
        {
            PembeliController a1 = SpawnRuntimeCloneVisitor(anomSource, "Anomali1", 91, isAnomaly: true, new Vector3(-2840f, 221f, -1045f));
            if (a1 != null) _overtAnomalies.Add(a1);
            anomalyCount++;
        }
        if (anomalyCount < 2)
        {
            PembeliController a2 = SpawnRuntimeCloneVisitor(anomSource, "Anomali2", 92, isAnomaly: true, new Vector3(-2960f, 221f, -1095f));
            if (a2 != null) _overtAnomalies.Add(a2);
        }

        // Buat clone Anomali Menyamar dari SETIAP model manusia berbeda (Pembeli 1, 2, 3)
        // agar penyamaran anomali memakai wujud karakter yang acak dan tidak monoton 1 orang saja.
        List<PembeliController> humanTemplates = new List<PembeliController>();
        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v != null && !v.IsAnomaly)
                humanTemplates.Add(v);
        }

        if (humanTemplates.Count == 0)
            humanTemplates.Add(buyerTemplate);

        for (int i = 0; i < humanTemplates.Count; i++)
        {
            PembeliController src = humanTemplates[i];
            if (src == null) continue;
            Vector3 disguisedSpawn = new Vector3(-2860f - i * 45f, 221f, -1025f - (i % 2) * 45f);
            PembeliController disguisedClone = SpawnRuntimeCloneVisitor(src, $"DisguisedAnomali{i + 1}", 93 + i, isAnomaly: true, disguisedSpawn);
            if (disguisedClone != null)
            {
                disguisedClone.ConfigureDisguisedAnomalyCapability(Mathf.Clamp(src.BuyerNumber, 1, 5));
                _disguisedAnomalies.Add(disguisedClone);
            }
        }
    }

    private static void ShuffleVisitorList(List<PembeliController> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            PembeliController tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    private static PembeliController PickFromShuffledDeck(
        List<PembeliController> deck,
        List<PembeliController> readyPool,
        int lastNumber)
    {
        if (readyPool == null || readyPool.Count == 0)
            return null;

        // Bersihkan entri deck yang sudah tidak siap di waiting pool
        for (int i = deck.Count - 1; i >= 0; i--)
        {
            if (deck[i] == null || !readyPool.Contains(deck[i]))
                deck.RemoveAt(i);
        }

        // Jika deck habis, isi ulang dengan urutan Fisher-Yates acak yang baru
        if (deck.Count == 0)
        {
            deck.AddRange(readyPool);
            ShuffleVisitorList(deck);
            if (deck.Count > 1 && deck[0] != null && deck[0].BuyerNumber == lastNumber)
            {
                int swapIdx = Random.Range(1, deck.Count);
                PembeliController tmp = deck[0];
                deck[0] = deck[swapIdx];
                deck[swapIdx] = tmp;
            }
        }

        PembeliController picked = deck[0];
        deck.RemoveAt(0);
        return picked;
    }

    private PembeliController SpawnRuntimeCloneVisitor(PembeliController template, string objName, int number, bool isAnomaly, Vector3 spawnPos)
    {
        GameObject clone = Instantiate(template.gameObject, spawnPos, template.transform.rotation);
        clone.name = objName;
        WarungSceneOrganizer.MoveRuntimeObjectToGroup(clone, WarungSceneOrganizer.RuntimeGroupName);
        PembeliController ctrl = clone.GetComponent<PembeliController>();
        if (ctrl != null)
        {
            ctrl.ConfigureVisitorIdentity(number, isAnomaly);
            ctrl.SetCustomSpawnPosition(spawnPos);
            RegisterVisitor(ctrl);
        }
        return ctrl;
    }

    private void InitializeRandomArrivalSchedule()
    {
        List<PembeliController> humanPool = new List<PembeliController>();
        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v != null && !v.IsAnomaly)
                humanPool.Add(v);
        }

        List<PembeliController> openingCandidates = new List<PembeliController>(humanPool);
        // Mulai Malam 2+, anomali menyamar juga berpeluang menjadi tamu pembuka agar pola kedatangan tidak selalu sama
        if (_currentLevel >= 2 && _disguisedAnomalies.Count > 0 && Random.value < 0.32f)
        {
            openingCandidates.AddRange(_disguisedAnomalies);
        }

        ShuffleVisitorList(openingCandidates);
        PembeliController firstBuyer = openingCandidates.Count > 0
            ? openingCandidates[0]
            : (_allVisitors.Count > 0 ? _allVisitors[0] : null);

        _shuffledHumanDeck.Clear();
        _shuffledDisguisedDeck.Clear();
        _shuffledOvertDeck.Clear();

        foreach (PembeliController v in _allVisitors)
        {
            if (v == null) continue;
            if (v == firstBuyer)
                v.DispatchToGerobakNow();
            else
                v.PutInWaitingPool();
        }

        _nextDispatchTimer = Random.Range(minArrivalInterval * 0.65f, maxArrivalInterval * 1.05f);
        _nextAnomalyDispatchTime = Time.time + Random.Range(minAnomalyInterval * 0.55f, maxAnomalyInterval * 1.1f);
        _buyersDispatchedSinceLastAnomaly = Random.Range(0, 2);
        _lastDispatchedBuyerIndex = (firstBuyer != null && !firstBuyer.IsAnomaly) ? firstBuyer.BuyerNumber : -1;
        _lastDispatchedAnomalyIndex = (firstBuyer != null && firstBuyer.IsAnomaly) ? firstBuyer.BuyerNumber : -1;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (_systemBannerTimer > 0f)
            _systemBannerTimer -= dt;

        if (_damageFlashAlpha > 0f)
            _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - dt * 1.4f);

        if (_heartShakeTimer > 0f)
            _heartShakeTimer = Mathf.Max(0f, _heartShakeTimer - dt);

        if (_cameraFlashAlpha > 0f)
            _cameraFlashAlpha = Mathf.Max(0f, _cameraFlashAlpha - dt * 1.8f);

        if (_purgeWaveProgress < 1f)
            _purgeWaveProgress = Mathf.Min(1f, _purgeWaveProgress + dt * 1.35f);

        if (_isMainMenuOpen)
        {
            UpdateHomeMenuBgm(dt, true);
            StopAllAnomalyAudioImmediate();
            _wasAnomalyThreatActive = false;
            return;
        }

        UpdateHomeMenuBgm(dt, false);
        // Pastikan backsound malam hanya terdengar selama permainan.
        if (_malamBacksoundAudioSource != null)
        {
            if (_malamBacksoundAudioSource.clip == null && malamBacksoundClip != null)
                _malamBacksoundAudioSource.clip = malamBacksoundClip;
            if (_malamBacksoundAudioSource.clip != null && !_malamBacksoundAudioSource.isPlaying)
            {
                _malamBacksoundAudioSource.loop = true;
                _malamBacksoundAudioSource.Play();
            }
            _malamBacksoundAudioSource.volume = Mathf.MoveTowards(
                _malamBacksoundAudioSource.volume, malamBacksoundVolume, dt * 0.45f);
        }

        if (_isGameOver || _isGameWon)
        {
            _gameOverElapsedTime += dt;
            if (_isGameOver)
            {
                _gameOverAnimBlend = Mathf.MoveTowards(_gameOverAnimBlend, 1f, dt * 1.15f);
            }

            StopAllAnomalyAudioImmediate();
            _wasAnomalyThreatActive = false;
            return;
        }
        else if (_gameOverAnimBlend > 0f)
        {
            _gameOverAnimBlend = Mathf.MoveTowards(_gameOverAnimBlend, 0f, dt * 2.5f);
            _gameOverElapsedTime = 0f;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (WarungUISystem.Instance != null && WarungUISystem.Instance.IsModalOpen)
                return;
            TogglePauseMenu();
            return;
        }

        if (_isPaused || _isTransitioning)
        {
            StopAllAnomalyAudioImmediate();
            _wasAnomalyThreatActive = false;
            return;
        }

        UpdateShiftClock(dt);
        UpdateRandomVisitorDispatcher(dt);
        CleanupQueueAtGerobak();
        UpdateAnomalyProximityAndHeartbeat(dt);
        UpdateAnomalyHealthDamage(dt);
        UpdateSeatToggleInput();
        UpdateUnifiedInteractInput();
        UpdateCameraDetectorSystem(dt);
    }

    private void UpdateRandomVisitorDispatcher(float dt)
    {
        int activeApproachingCount = 0;
        int unservedHumansCount = 0;
        bool anomalyCurrentlyActive = false;

        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v == null) continue;

            if (v.IsActiveInGerobakFlow)
            {
                activeApproachingCount++;
                if (v.IsAnomaly)
                    anomalyCurrentlyActive = true;
                else
                    unservedHumansCount++;
            }
        }

        // Setelah jam 03:00, hentikan kedatangan baru jika antrean + terjual sudah mencukupi target porsi;
        // jika masih kurang dari target, hanya kirim pelanggan manusia secukupnya untuk melunasi target.
        bool closingNeedsMoreHumans = PembeliController.TotalPortionsSold + unservedHumansCount < TargetPortionsToWin;
        if (_isClosingTimeReached && !closingNeedsMoreHumans)
            return;

        _nextDispatchTimer -= dt;
        if (_nextDispatchTimer > 0f)
            return;

        if (activeApproachingCount >= 3)
        {
            _nextDispatchTimer = Random.Range(1.5f, 3.0f);
            return;
        }

        List<PembeliController> readyBuyers = new List<PembeliController>();
        List<PembeliController> readyOvertAnomalies = new List<PembeliController>();
        List<PembeliController> readyDisguisedAnomalies = new List<PembeliController>();

        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v == null || !v.IsReadyInWaitingPool)
                continue;

            if (!v.IsAnomaly)
                readyBuyers.Add(v);
            else if (_disguisedAnomalies.Contains(v))
                readyDisguisedAnomalies.Add(v);
            else
                readyOvertAnomalies.Add(v);
        }

        bool anomalyCooldownFinished = Time.time >= _nextAnomalyDispatchTime;
        bool hasAnyAnomalyReady = readyOvertAnomalies.Count > 0 || readyDisguisedAnomalies.Count > 0;
        bool shouldSpawnAnomaly = !_isClosingTimeReached &&
                                  anomalyCooldownFinished &&
                                  !anomalyCurrentlyActive &&
                                  hasAnyAnomalyReady &&
                                  (_buyersDispatchedSinceLastAnomaly >= 2
                                      ? Random.value < 0.72f
                                      : Random.value < 0.40f);

        if (shouldSpawnAnomaly)
        {
            WarungLevelConfig cfg = CurrentLevelConfig;
            bool pickDisguised = readyDisguisedAnomalies.Count > 0 &&
                                 (readyOvertAnomalies.Count == 0 || Random.value < cfg.disguisedAnomalyChance);
            List<PembeliController> pool = pickDisguised ? readyDisguisedAnomalies : readyOvertAnomalies;
            List<PembeliController> deck = pickDisguised ? _shuffledDisguisedDeck : _shuffledOvertDeck;

            PembeliController pickedAnomaly = PickFromShuffledDeck(deck, pool, _lastDispatchedAnomalyIndex);
            if (pickedAnomaly != null)
            {
                _lastDispatchedAnomalyIndex = pickedAnomaly.BuyerNumber;
                pickedAnomaly.DispatchToGerobakNow();
                _buyersDispatchedSinceLastAnomaly = 0;
                _nextAnomalyDispatchTime = Time.time + Random.Range(minAnomalyInterval * 0.85f, maxAnomalyInterval * 1.15f);
                _nextDispatchTimer = Random.Range(minArrivalInterval + 0.8f, maxArrivalInterval + 1.4f);
            }
            return;
        }

        if (readyBuyers.Count > 0)
        {
            PembeliController pickedBuyer = PickFromShuffledDeck(_shuffledHumanDeck, readyBuyers, _lastDispatchedBuyerIndex);
            if (pickedBuyer != null)
            {
                pickedBuyer.DispatchToGerobakNow();
                _lastDispatchedBuyerIndex = pickedBuyer.BuyerNumber;
                _buyersDispatchedSinceLastAnomaly++;
            }
            _nextDispatchTimer = Random.Range(minArrivalInterval * 0.85f, maxArrivalInterval * 1.1f);
        }
        else if (anomalyCooldownFinished && !anomalyCurrentlyActive && hasAnyAnomalyReady)
        {
            bool pickDisguised = readyDisguisedAnomalies.Count > 0;
            List<PembeliController> pool = pickDisguised ? readyDisguisedAnomalies : readyOvertAnomalies;
            List<PembeliController> deck = pickDisguised ? _shuffledDisguisedDeck : _shuffledOvertDeck;
            PembeliController pickedAnomaly = PickFromShuffledDeck(deck, pool, _lastDispatchedAnomalyIndex);
            if (pickedAnomaly != null)
            {
                _lastDispatchedAnomalyIndex = pickedAnomaly.BuyerNumber;
                pickedAnomaly.DispatchToGerobakNow();
                _buyersDispatchedSinceLastAnomaly = 0;
                _nextAnomalyDispatchTime = Time.time + Random.Range(minAnomalyInterval * 0.85f, maxAnomalyInterval * 1.15f);
                _nextDispatchTimer = Random.Range(minArrivalInterval + 0.8f, maxArrivalInterval * 1.4f);
            }
        }
        else
        {
            _nextDispatchTimer = Random.Range(2.0f, 3.8f);
        }
    }

    public int GetOrAssignGerobakQueueSlot(PembeliController visitor, out Vector3 slotWorldPos, out Vector3 lookTargetPos)
    {
        CleanupQueueAtGerobak();

        if (visitor != null && !_activeQueueAtGerobak.Contains(visitor))
        {
            _activeQueueAtGerobak.Add(visitor);
        }

        int slotIndex = visitor != null ? Mathf.Max(0, _activeQueueAtGerobak.IndexOf(visitor)) : 0;

        float baseStopDist = 122f;
        Vector3 rightSide = new Vector3(-_cartFrontDir.z, 0f, _cartFrontDir.x).normalized;

        if (slotIndex == 0)
        {
            slotWorldPos = _cartWindowCenterXZ + _cartFrontDir * baseStopDist;
        }
        else if (slotIndex == 1)
        {
            // Arahkan antrean ke sisi jalan terbuka (-rightSide) agar tidak menabrak/masuk ke area tenda biru
            slotWorldPos = _cartWindowCenterXZ + _cartFrontDir * (baseStopDist + 105f) - rightSide * 48f;
        }
        else
        {
            slotWorldPos = _cartWindowCenterXZ + _cartFrontDir * (baseStopDist + 205f) - rightSide * 92f;
        }

        lookTargetPos = _penjualTransform != null
            ? Vector3.Lerp(_cartWindowCenterXZ, _penjualTransform.position, 0.5f)
            : _cartWindowCenterXZ;

        return slotIndex;
    }

    public void LeaveGerobakQueue(PembeliController visitor)
    {
        if (visitor != null)
        {
            _activeQueueAtGerobak.Remove(visitor);
        }
    }

    private void CleanupQueueAtGerobak()
    {
        for (int i = _activeQueueAtGerobak.Count - 1; i >= 0; i--)
        {
            PembeliController v = _activeQueueAtGerobak[i];
            if (v == null || !v.IsUsingGerobakQueueSlot)
            {
                _activeQueueAtGerobak.RemoveAt(i);
            }
        }
    }

    public bool TryReserveChair(PembeliController buyer, out Transform chairTransform, out Vector3 seatWorldPos, out Vector3 tableLookTarget, out float seatTopY)
    {
        chairTransform = null;
        seatWorldPos = buyer != null ? buyer.transform.position : _cartWindowCenterXZ;
        tableLookTarget = _cartWindowCenterXZ;
        seatTopY = 278f;

        if (_plasticChairs.Count == 0)
            DiscoverPlasticChairsAndTables();

        ReleaseChair(buyer);

        foreach (Transform chair in _plasticChairs)
        {
            if (chair == null) continue;

            if (_reservedChairs.TryGetValue(chair, out PembeliController occupant) &&
                occupant != null && occupant != buyer && occupant.IsSittingOrWalkingToChair)
                continue;

            Vector3 chairCenter = GetRendererCenter(chair);
            float distFromCart = Vector3.Distance(chairCenter, _cartWindowCenterXZ);
            if (distFromCart > 1100f)
                continue;

            chairTransform = chair;
            _reservedChairs[chair] = buyer;
            seatTopY = GetChairSeatTopY(chair, out _);
            seatWorldPos = new Vector3(chairCenter.x, seatTopY, chairCenter.z);
            tableLookTarget = FindNearestTableLookTarget(chairCenter);
            return true;
        }

        return false;
    }

    public void ReleaseChair(PembeliController buyer)
    {
        if (buyer == null) return;

        List<Transform> toRemove = new List<Transform>();
        foreach (KeyValuePair<Transform, PembeliController> kvp in _reservedChairs)
        {
            if (kvp.Value == buyer || kvp.Value == null)
                toRemove.Add(kvp.Key);
        }

        for (int i = 0; i < toRemove.Count; i++)
            _reservedChairs.Remove(toRemove[i]);
    }

    private Vector3 FindNearestTableLookTarget(Vector3 chairPos)
    {
        float bestDist = float.MaxValue;
        Vector3 bestTarget = _cartWindowCenterXZ;

        for (int i = 0; i < _plasticTables.Count; i++)
        {
            Transform table = _plasticTables[i];
            if (table == null) continue;

            Vector3 tc = GetRendererCenter(table);
            float d = Vector2.Distance(new Vector2(chairPos.x, chairPos.z), new Vector2(tc.x, tc.z));
            if (d < bestDist && d > 15f)
            {
                bestDist = d;
                bestTarget = tc;
            }
        }

        return bestTarget;
    }

    private static Vector3 GetRendererCenter(Transform t)
    {
        if (t == null) return Vector3.zero;
        Renderer r = t.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : t.position;
    }

    private void UpdateAnomalyProximityAndHeartbeat(float dt)
    {
        _activeThreatAnomaly = null;
        float closestAnomalyDist = float.MaxValue;

        Vector3 referencePos = _penjualTransform != null ? _penjualTransform.position : _cartWindowCenterXZ;

        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v == null || !v.IsOvertThreatAnomaly)
                continue;

            float distToCart = Vector3.Distance(v.transform.position, _cartWindowCenterXZ);
            float distToSeller = Vector3.Distance(v.transform.position, referencePos);
            float minDist = Mathf.Min(distToCart, distToSeller);

            if (minDist < closestAnomalyDist)
            {
                closestAnomalyDist = minDist;
                _activeThreatAnomaly = v;
            }
        }

        bool isThreatNow = _activeThreatAnomaly != null;

        if (isThreatNow && !_wasAnomalyThreatActive)
        {
            // Mainkan efek suara anomali hanya saat event anomali benar-benar dimulai
            if (_sfxAudioSource != null && _suaraNangisClip != null)
            {
                _sfxAudioSource.clip = _suaraNangisClip;
                _sfxAudioSource.loop = false;
                _sfxAudioSource.volume = 0.72f;
                _sfxAudioSource.Stop();
                _sfxAudioSource.Play();
            }
        }
        _wasAnomalyThreatActive = isThreatNow;

        if (isThreatNow)
        {
            float effectiveMaxDist = Mathf.Max(anomalyTriggerDistance, 1400f);
            float normalizedProximity = 1f - Mathf.Clamp01((closestAnomalyDist - 125f) / Mathf.Max(1f, effectiveMaxDist - 125f));
            _anomalyDangerLevel = Mathf.Clamp(0.32f + normalizedProximity * 0.68f, 0.32f, 1f);
            _smoothedDangerLevel = Mathf.MoveTowards(_smoothedDangerLevel, _anomalyDangerLevel, dt * 1.45f);
        }
        else
        {
            _anomalyDangerLevel = 0f;
            _smoothedDangerLevel = Mathf.MoveTowards(_smoothedDangerLevel, 0f, dt * 4.5f);
        }

        if (_cachedMainCamera == null)
        {
            _cachedMainCamera = Camera.main;
            if (_cachedMainCamera != null)
                _cachedTpc = _cachedMainCamera.GetComponent<ThirdPersonCamera>();
        }

        if (isThreatNow && _smoothedDangerLevel > 0.02f)
        {
            _currentBpm = Mathf.Lerp(82f, 152f, _smoothedDangerLevel);
            float beatsPerSecond = _currentBpm / 60f;
            _prevHeartbeatPhase = _heartbeatPhase;
            _heartbeatPhase = (_heartbeatPhase + beatsPerSecond * dt) % 1f;

            if (_heartbeatAudioSource != null && detakJantungClip != null)
            {
                if (_heartbeatAudioSource.clip != detakJantungClip)
                    _heartbeatAudioSource.clip = detakJantungClip;
                _heartbeatAudioSource.loop = true;
                _heartbeatAudioSource.volume = Mathf.Clamp(0.35f + _smoothedDangerLevel * 0.65f, 0.25f, detakJantungMaxVolume);
                _heartbeatAudioSource.pitch = Mathf.Lerp(0.95f, 1.32f, _smoothedDangerLevel);
                if (!_heartbeatAudioSource.isPlaying)
                    _heartbeatAudioSource.Play();
            }
            else
            {
                if (_heartbeatPhase < _prevHeartbeatPhase)
                {
                    _playedDubThisBeat = false;
                    PlayHeartbeatLub();
                }
                else if (!_playedDubThisBeat && _heartbeatPhase >= 0.24f)
                {
                    _playedDubThisBeat = true;
                    PlayHeartbeatDub();
                }
            }

            _heartbeatPulseValue = EvaluateLubDubWaveform(_heartbeatPhase);
            if (_cachedTpc != null)
                _cachedTpc.SetHeartbeatVisualPulse(_heartbeatPulseValue * _smoothedDangerLevel);
        }
        else
        {
            _currentBpm = 72f;
            _heartbeatPulseValue = 0f;
            // Begitu event anomali selesai, hentikan seluruh sound effect anomali segera
            StopAllAnomalyAudioImmediate();
            if (_cachedTpc != null)
                _cachedTpc.SetHeartbeatVisualPulse(0f);
        }
    }

    private void StopAllAnomalyAudioImmediate()
    {
        if (_heartbeatAudioSource != null && _heartbeatAudioSource.isPlaying)
            _heartbeatAudioSource.Stop();
        if (_sfxAudioSource != null && _sfxAudioSource.isPlaying)
            _sfxAudioSource.Stop();
    }

    private void UpdateAnomalyHealthDamage(float dt)
    {
        // Jika ada Anomali dekat gerobak/penjual DAN Penjual belum duduk di kursi -> countdown berjalan, darah berkurang!
        if (IsAnomalyThreatActive && _smoothedDangerLevel >= 0.38f && !_isPlayerSeated)
        {
            _anomalyUnseatedDangerTimer += dt;

            if (_anomalyUnseatedDangerTimer >= anomalyDamageDelaySeconds)
            {
                _anomalyUnseatedDangerTimer = 0f;
                ApplyAnomalyDamageToSeller();
            }
        }
        else
        {
            _anomalyUnseatedDangerTimer = Mathf.MoveTowards(_anomalyUnseatedDangerTimer, 0f, dt * 2.2f);
        }
    }

    private void ApplyAnomalyDamageToSeller()
    {
        _currentHealth = Mathf.Max(0, _currentHealth - 1);
        _runLostAnyHeart = true;
        _damageFlashAlpha = 0.95f;
        _heartShakeTimer = 0.85f;
        if (_heartbeatAudioSource != null && _damageStingClip != null)
            _heartbeatAudioSource.PlayOneShot(_damageStingClip, 0.95f);

        if (_currentHealth <= 0)
        {
            _isGameOver = true;
            _isGameWon = false;
            _currentEndingType = WarungEndingType.Bad;
            _gameOverElapsedTime = 0f;
            _gameOverAnimBlend = 0.05f;
            _hasTriggeredEndingPanelTween = false;
            _isCameraOpen = false;
            GameSaveManager.UnlockEnding(WarungEndingType.Bad);

            Vector3 sellerPos = _penjualTransform != null ? _penjualTransform.position : _cartWindowCenterXZ;
            if (EndingCutsceneController.Instance != null)
            {
                EndingCutsceneController.Instance.StartEndingCutscene(
                    WarungEndingType.Bad,
                    _cartWindowCenterXZ,
                    _cartFrontDir,
                    sellerPos,
                    isArchiveReplay: false
                );
            }
        }
        else
        {
            ShowSystemBanner(
                GameLocalization.L(
                    $"Darah berkurang (-1 Hati). Duduk di kursi [E] saat ancaman muncul! (Sisa: {_currentHealth}/{maxHealth})",
                    $"Health lost (-1 Heart). Sit on a chair [E] when danger nears! (Left: {_currentHealth}/{maxHealth})"),
                new Color(0.79f, 0.19f, 0.17f, 0.96f),
                3.4f
            );
        }
    }

    public void ApplyLevelConfig(int levelNumber)
    {
        _currentLevel = Mathf.Max(1, levelNumber);
        _currentLevelConfig = GameSaveManager.GetLevelConfig(_currentLevel);
        targetPortionsToWin = _currentLevelConfig.targetPortions;
        minArrivalInterval = _currentLevelConfig.minBuyerInterval;
        maxArrivalInterval = _currentLevelConfig.maxBuyerInterval;
        minAnomalyInterval = _currentLevelConfig.minAnomalyInterval;
        maxAnomalyInterval = _currentLevelConfig.maxAnomalyInterval;
        anomalyDamageDelaySeconds = _currentLevelConfig.anomalyDamageDelay;
        anomalyScanDuration = _currentLevelConfig.scannerDuration;
        _shiftDurationSeconds = 180f;
    }

    private int CountUnservedHumansAtGerobak()
    {
        int count = 0;
        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v != null && !v.IsAnomaly && v.IsActiveInGerobakFlow)
                count++;
        }
        return count;
    }

    private void UpdateShiftClock(float dt)
    {
        if (_isGameOver || _isGameWon)
            return;

        if (!_isClosingTimeReached)
        {
            _shiftElapsedSeconds += dt;
            if (_shiftElapsedSeconds >= ShiftDurationSeconds)
            {
                _shiftElapsedSeconds = ShiftDurationSeconds;
                _isClosingTimeReached = true;
                ShowSystemBanner(
                    GameLocalization.L(
                        "JAM 03:00! Layani seluruh pelanggan tersisa hingga target porsi tercapai.",
                        "03:00 CLOSING! Serve all remaining customers until the target is met."),
                    new Color(0.84f, 0.46f, 0.14f, 0.95f),
                    3.2f
                );
            }
        }
        else if (IsTargetPortionsComplete && CountUnservedHumansAtGerobak() == 0)
        {
            TriggerGameWin();
        }
    }

    public void RefreshDifficultyForCurrentLevel()
    {
        ApplyLevelConfig(_currentLevel);
    }

    public void StartNewShiftFromMenu(int slotIndex)
    {
        GameSaveManager.StartNewGameInSlot(slotIndex, out _);
        _carriedScoreBeforeShift = 0;
        _carriedMoneyBeforeShift = 0;
        _runCarriedAnomaliesDetected = 0;
        _runTotalFalseAccusations = 0;
        _runTotalAnomaliesServed = 0;
        _runLostAnyHeart = false;
        ApplyLevelConfig(1);
        _isMainMenuOpen = false;
        _isPaused = false;
        RestartShiftInternal(restoreSecretClue: false);
    }

    public void ContinueFromSaveSlot(int slotIndex)
    {
        GameSaveManager.SetActiveSlot(slotIndex);
        WarungSaveSlotData slot = GameSaveManager.GetSlot(slotIndex);
        if (!slot.hasData)
        {
            StartNewShiftFromMenu(slotIndex);
            return;
        }

        _carriedScoreBeforeShift = slot.totalScore;
        _carriedMoneyBeforeShift = slot.totalMoney;
        _runCarriedAnomaliesDetected = slot.totalAnomaliesPurgedLifetime;
        _runTotalFalseAccusations = 0;
        _runTotalAnomaliesServed = 0;
        _runLostAnyHeart = false;
        ApplyLevelConfig(slot.currentLevel);
        _isMainMenuOpen = false;
        _isPaused = false;
        RestartShiftInternal(restoreSecretClue: slot.secretClueCollectedInShift);
    }

    public void AdvanceToNextLevel()
    {
        _carriedScoreBeforeShift = TotalScorePoints;
        _carriedMoneyBeforeShift = TotalMoneyWithCarry;
        _runCarriedAnomaliesDetected += _anomaliesDetectedCount;
        _runTotalFalseAccusations += _falseAccusationsCount;
        _runTotalAnomaliesServed += _anomaliesServedCount;

        ApplyLevelConfig(_currentLevel + 1);
        bool keepClue = PlayerInventorySystem.Instance != null && PlayerInventorySystem.Instance.HasSecretClue;
        GameSaveManager.SaveShiftProgress(
            GameSaveManager.ActiveSlotIndex,
            _currentLevel,
            _carriedScoreBeforeShift,
            _carriedMoneyBeforeShift,
            0,
            0,
            $"Malam {_currentLevel}",
            keepClue,
            out _
        );
        RestartShiftInternal(restoreSecretClue: keepClue);
    }

    public void ReplayEndingCutsceneFromArchive(WarungEndingType endingType)
    {
        if (EndingCutsceneController.Instance == null)
            return;

        _isMainMenuOpen = false;
        _isPaused = false;
        _isGameOver = endingType == WarungEndingType.Bad;
        _isGameWon = endingType != WarungEndingType.Bad;
        _currentEndingType = endingType;

        Vector3 sellerPos = _penjualTransform != null ? _penjualTransform.position : _cartWindowCenterXZ;
        EndingCutsceneController.Instance.StartEndingCutscene(
            endingType,
            _cartWindowCenterXZ,
            _cartFrontDir,
            sellerPos,
            isArchiveReplay: true
        );
    }

    public void TogglePauseMenu()
    {
        if (_isMainMenuOpen || IsEndingActive)
            return;
        _isPaused = !_isPaused;
    }

    public void ResumeFromPause()
    {
        _isPaused = false;
    }

    public void SetTransitioning(bool transitioning)
    {
        _isTransitioning = transitioning;
        if (transitioning)
        {
            StopAllAnomalyAudioImmediate();
            _wasAnomalyThreatActive = false;
        }
    }

    public bool SaveCurrentShiftToSlot(int slotIndex, out string errorMessage)
    {
        bool hasClue = PlayerInventorySystem.Instance != null && PlayerInventorySystem.Instance.HasSecretClue;
        return GameSaveManager.SaveShiftProgress(
            slotIndex,
            _currentLevel,
            TotalScorePoints,
            TotalMoneyWithCarry,
            PembeliController.TotalPortionsSold,
            _anomaliesDetectedCount,
            $"Malam {_currentLevel} (Berjalan)",
            hasClue,
            out errorMessage
        );
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void RestartAfterGameOver()
    {
        RestartShiftInternal(restoreSecretClue: false);
    }

    public void ReplayCurrentLevel()
    {
        RestartShiftInternal(restoreSecretClue: false);
    }

    private void RestartShiftInternal(bool restoreSecretClue)
    {
        if (EndingCutsceneController.Instance != null)
            EndingCutsceneController.Instance.StopCutscene();

        _currentHealth = maxHealth;
        _isGameOver = false;
        _isGameWon = false;
        _isMainMenuOpen = false;
        _isPaused = false;
        _currentEndingType = WarungEndingType.None;
        _hasTriggeredEndingPanelTween = false;
        _gameOverElapsedTime = 0f;
        _gameOverAnimBlend = 0f;
        _anomaliesDetectedCount = 0;
        _anomaliesServedCount = 0;
        _falseAccusationsCount = 0;
        _currentScannerTarget = null;
        _anomalyScanProgress = 0f;
        _isCameraOpen = false;
        _shiftElapsedSeconds = 0f;
        _isClosingTimeReached = false;
        PembeliController.ResetAllSalesAndScoreStats();
        _nextAnomalyDispatchTime = Time.time + Random.Range(minAnomalyInterval, maxAnomalyInterval);
        _anomalyUnseatedDangerTimer = 0f;
        _damageFlashAlpha = 0f;
        _isPlayerSeated = false;

        if (PlayerInventorySystem.Instance != null)
            PlayerInventorySystem.Instance.ResetForNewShift(restoreSecretClue);

        if (_sateController != null)
            _sateController.ResetGrillForNewShift();

        SecretClueItem clue = SecretClueItem.EnsureInScene(_cartWindowCenterXZ, _cartFrontDir, _penjualTransform);
        if (clue != null)
            clue.ResetForShift(restoreSecretClue);

        if (_activeThreatAnomaly != null)
        {
            _activeThreatAnomaly.RepelAnomalyByCamera();
            _activeThreatAnomaly = null;
        }

        _anomalyDangerLevel = 0f;
        _smoothedDangerLevel = 0f;
        _wasAnomalyThreatActive = false;
        StopAllAnomalyAudioImmediate();

        if (_penjualTransform != null && _hasSavedPenjualStandingPos)
        {
            _penjualTransform.position = _penjualSavedStandingPos;
            CharacterController cc = _penjualTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
        }

        InitializeRandomArrivalSchedule();
        TriggerScorePunchScaleTween();

        ShowSystemBanner(
            GameLocalization.L(
                $"{GameSaveManager.GetLevelConfig(_currentLevel).shiftTitle} dimulai. Target: {targetPortionsToWin} pelanggan (Tutup 03:00).",
                $"{GameSaveManager.GetLevelConfig(_currentLevel).shiftTitle} started. Target: {targetPortionsToWin} customers (Close 03:00)."),
            new Color(0.16f, 0.56f, 0.36f, 0.95f),
            2.8f
        );
    }

    public void BackToMainMenu()
    {
        if (EndingCutsceneController.Instance != null)
            EndingCutsceneController.Instance.StopCutscene();

        _isMainMenuOpen = true;
        _isPaused = false;
        _isGameOver = false;
        _isGameWon = false;
        _isCameraOpen = false;
        _currentEndingType = WarungEndingType.None;
        _gameOverElapsedTime = 0f;
        _gameOverAnimBlend = 0f;
        _hasTriggeredEndingPanelTween = false;
        StopAllAnomalyAudioImmediate();
        _wasAnomalyThreatActive = false;
        TriggerEndingPanelScaleFromTween();
    }

    public void StartGameplayFromMainMenu()
    {
        StartNewShiftFromMenu(GameSaveManager.ActiveSlotIndex);
    }

    private void UpdateSeatToggleInput()
    {
        float targetSeatBlend = _isPlayerSeated ? 1f : 0f;
        _playerSeatedBlend = Mathf.MoveTowards(_playerSeatedBlend, targetSeatBlend, Time.deltaTime * 2.1f);

        // Gerakkan posisi Penjual secara smooth di sumbu X, Y, Z tepat ke ATAS kursi (atau kembali berdiri)
        if (_penjualTransform != null && _hasSavedPenjualStandingPos)
        {
            CharacterController cc = _penjualTransform.GetComponent<CharacterController>();
            if (_isPlayerSeated || _playerSeatedBlend > 0.005f)
            {
                if (cc != null && cc.enabled)
                    cc.enabled = false;

                float smoothT = Mathf.SmoothStep(0f, 1f, _playerSeatedBlend);
                Vector3 desiredPos = Vector3.Lerp(_penjualSavedStandingPos, _penjualSeatedTargetPos, smoothT);
                _penjualTransform.position = desiredPos;
            }
            else
            {
                if (cc != null && !cc.enabled)
                    cc.enabled = true;
            }
        }

        // Tekan E untuk duduk / berdiri saat kamera Bio-Scanner tidak sedang dibuka
        // (saat kamera [C] terbuka, tombol E dipakai khusus untuk Usir / Pindai Target).
        if (!_isCameraOpen && Input.GetKeyDown(sitHoldKey))
        {
            if (_isPlayerSeated)
                StandUpPenjualFromChair();
            else
            {
                if (TryFindNearbyChair(_penjualTransform != null ? _penjualTransform.position : transform.position,
                        out _, out _))
                    ExecuteSitOnChairAction();
                else
                    ShowSystemBanner(
                        GameLocalization.L("DEKATI KURSI UNTUK DUDUK", "MOVE CLOSER TO A CHAIR TO SIT"),
                        new Color(0.82f, 0.48f, 0.12f, 0.95f), 2f);
            }
        }
    }

    private void ExecuteSitOnChairAction()
    {
        Vector3 sellerPosition = _penjualTransform != null ? _penjualTransform.position : transform.position;
        if (!TryFindNearbyChair(sellerPosition, out Transform nearbyChair, out _))
            return;

        if (_penjualTransform != null)
        {
            MeasureSellerHeight();
            _penjualSavedStandingPos = _penjualTransform.position;
            _hasSavedPenjualStandingPos = true;

            Vector3 chairCenter = GetRendererCenter(nearbyChair);
            _seatedChairSeatTopY = GetChairSeatTopY(nearbyChair, out _seatedChairBoundsMaxY);
            float seatedRootY = _seatedChairSeatTopY - (_penjualCharacterHeight * 0.46f);
            _penjualSeatedTargetPos = new Vector3(chairCenter.x, seatedRootY, chairCenter.z);
        }

        _isPlayerSeated = true;
        _anomalyUnseatedDangerTimer = 0f;

        ShowSystemBanner(
            GameLocalization.L(
                "PENJUAL DUDUK - Tekan [E] lagi untuk berdiri",
                "SEATED SAFE - Press [E] again to stand up"),
            new Color(0.14f, 0.68f, 0.38f, 0.95f),
            3.2f
        );
    }

    public void StandUpPenjualFromChair()
    {
        _isPlayerSeated = false;
        ShowSystemBanner(
            GameLocalization.L("PENJUAL BERDIRI", "STANDING UP"),
            new Color(0.14f, 0.42f, 0.68f, 0.95f), 1.8f);
    }

    private bool TryFindNearbyChair(Vector3 sellerOrigin, out Transform nearestChair, out float nearestDistance)
    {
        if (_plasticChairs.Count == 0)
            DiscoverPlasticChairsAndTables();

        nearestChair = null;
        nearestDistance = float.MaxValue;

        for (int i = 0; i < _plasticChairs.Count; i++)
        {
            Transform chair = _plasticChairs[i];
            if (chair == null) continue;

            Vector3 cPos = GetRendererCenter(chair);
            float distance = Vector2.Distance(new Vector2(sellerOrigin.x, sellerOrigin.z), new Vector2(cPos.x, cPos.z));
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestChair = chair;
            }
        }

        return nearestChair != null && nearestDistance <= chairInteractionDistance;
    }

    private void UpdateUnifiedInteractInput()
    {
        if (!Input.GetKeyDown(KeyCode.F))
            return;

        PlayerInventorySystem.SlotKind activeSlot = PlayerInventorySystem.Instance != null
            ? PlayerInventorySystem.Instance.ActiveSlot
            : PlayerInventorySystem.SlotKind.SateMatang;

        // 1. Jika sedang memegang Kamera Bio-Scanner atau viewfinder aktif -> aksi [F] khusus Kamera (tidak bisa ambil/kasih sate)
        if (_isCameraOpen || activeSlot == PlayerInventorySystem.SlotKind.KameraDetektor)
        {
            if (!_isCameraOpen)
                ToggleAnomalyCamera();
            else
                TryManualPurgeOrScanButton();
            return;
        }

        if (SecretClueItem.Instance != null && SecretClueItem.Instance.IsSellerNearOrLooking())
        {
            if (SecretClueItem.Instance.TryCollect())
            {
                string clueTitle = GameLocalization.L("Catatan Pengunjung Ke-0", "Visitor Zero Note");
                ShowSystemBanner(
                    GameLocalization.L(
                        $"Item Rahasia Masuk Inventory: {clueTitle}",
                        $"Secret Item Added to Inventory: {clueTitle}"),
                    new Color(0.88f, 0.48f, 0.16f, 0.95f),
                    3.0f
                );
                return;
            }
        }

        PembeliController front = PembeliController.GetFrontActiveBuyer();
        bool frontAtCounter = front != null && front.IsPlayerAtCounterForOrder;
        bool hoveringGrill = _sateController != null && _sateController.IsHoveringSateOrGrill;
        bool nearGrill = _sateController != null && _sateController.IsNearSateGrill;

        // 2. Jika memegang Bara Torch [2] -> hanya menyalakan/mematikan bara panggangan (atau terima pesanan lisan)
        if (activeSlot == PlayerInventorySystem.SlotKind.PemantikBara)
        {
            if ((hoveringGrill || nearGrill) && _sateController != null && _sateController.TryToggleTorchFromHeldItem())
                return;
            if (frontAtCounter)
            {
                if (front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
                {
                    front.AcceptOrder();
                    return;
                }
                if (front.CurrentState == PembeliController.BuyerState.WaitingForSate)
                {
                    ShowSystemBanner(
                        GameLocalization.L("Sedang memegang Bara Torch. Pilih [1] Sate untuk menyerahkan!", "Holding Grill Torch. Press [1] Satay to serve!"),
                        new Color(0.88f, 0.48f, 0.16f, 0.95f), 2.2f);
                    return;
                }
            }
            return;
        }

        // 3. Jika memegang Catatan Rahasia [4] -> tidak bisa memasak atau menyerahkan sate
        if (activeSlot == PlayerInventorySystem.SlotKind.CatatanRahasia)
        {
            if (frontAtCounter && front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
            {
                front.AcceptOrder();
                return;
            }
            if (hoveringGrill || nearGrill || frontAtCounter)
            {
                ShowSystemBanner(
                    GameLocalization.L("Sedang memegang Catatan. Pilih [1] Sate atau [2] Bara Torch!", "Holding Note. Select [1] Satay or [2] Grill Torch!"),
                    new Color(0.88f, 0.48f, 0.16f, 0.95f), 2.2f);
            }
            return;
        }

        // 4. Hanya saat memegang Slot [1] Sate Matang -> ambil/isi ulang sate di panggangan & serahkan ke pembeli
        if (hoveringGrill && _sateController != null)
        {
            if (_sateController.TryHandleFInteraction())
                return;
        }

        if (frontAtCounter)
        {
            if (front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
            {
                front.AcceptOrder();
                return;
            }

            if (front.CurrentState == PembeliController.BuyerState.WaitingForSate)
            {
                int taken = _sateController != null ? _sateController.TakenSateCount : 0;
                if (taken >= front.OrderedSkewerCount)
                {
                    front.ServeSateToBuyer();
                    return;
                }
                if (nearGrill && _sateController != null && _sateController.TryHandleFInteraction())
                {
                    return;
                }
                front.ServeSateToBuyer();
                return;
            }
        }

        if (nearGrill && _sateController != null)
        {
            _sateController.TryHandleFInteraction();
        }
    }

    public string GetCurrentFContextPrompt()
    {
        PlayerInventorySystem.SlotKind activeSlot = PlayerInventorySystem.Instance != null
            ? PlayerInventorySystem.Instance.ActiveSlot
            : PlayerInventorySystem.SlotKind.SateMatang;

        if (_isCameraOpen || activeSlot == PlayerInventorySystem.SlotKind.KameraDetektor)
        {
            if (!_isCameraOpen)
                return GameLocalization.L("[F] Buka Bio-Scanner", "[F] Open Bio-Scanner");
            return _currentScannerTarget != null
                ? GameLocalization.L("Tekan [E] Usir / Pindai Target", "Press [E] Purge / Scan Target")
                : GameLocalization.L("Arahkan ke Pengunjung  [E]", "Aim at Visitor  [E]");
        }

        if (SecretClueItem.Instance != null && SecretClueItem.Instance.IsSellerNearOrLooking())
            return GameLocalization.L("[F] Ambil Catatan", "[F] Take Note");

        PembeliController front = PembeliController.GetFrontActiveBuyer();
        bool frontAtCounter = front != null && front.IsPlayerAtCounterForOrder;
        bool hoveringGrill = _sateController != null && _sateController.IsHoveringSateOrGrill;
        bool nearGrill = _sateController != null && _sateController.IsNearSateGrill;

        if (activeSlot == PlayerInventorySystem.SlotKind.PemantikBara)
        {
            if ((hoveringGrill || nearGrill) && _sateController != null)
                return _sateController.GetContextualFPrompt();
            if (frontAtCounter)
            {
                if (front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
                    return GameLocalization.L("[F] Terima Pesanan", "[F] Accept Order");
                if (front.CurrentState == PembeliController.BuyerState.WaitingForSate)
                    return GameLocalization.L("Pilih [1] Sate", "Select [1] Satay");
            }
            return "";
        }

        if (activeSlot == PlayerInventorySystem.SlotKind.CatatanRahasia)
        {
            if (frontAtCounter && front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
                return GameLocalization.L("[F] Terima Pesanan", "[F] Accept Order");
            if (frontAtCounter && front.CurrentState == PembeliController.BuyerState.WaitingForSate)
                return GameLocalization.L("Pilih [1] Sate", "Select [1] Satay");
            if (hoveringGrill || nearGrill)
                return GameLocalization.L("Pilih [1] Sate / [2] Bara", "Use [1] Satay / [2] Torch");
            return "";
        }

        if (hoveringGrill && _sateController != null)
            return _sateController.GetContextualFPrompt();

        if (frontAtCounter)
        {
            if (front.CurrentState == PembeliController.BuyerState.GreetingAndOrdering)
                return GameLocalization.L("[F] Terima Pesanan", "[F] Accept Order");

            if (front.CurrentState == PembeliController.BuyerState.WaitingForSate)
            {
                int taken = _sateController != null ? _sateController.TakenSateCount : 0;
                if (taken >= front.OrderedSkewerCount)
                    return GameLocalization.L($"[F] Serahkan {front.OrderedSkewerCount} Sate", $"[F] Serve {front.OrderedSkewerCount} Satay");
                if (nearGrill && _sateController != null)
                    return _sateController.GetContextualFPrompt();
                return GameLocalization.L($"Perlu {front.OrderedSkewerCount} Sate ({taken}/{front.OrderedSkewerCount})", $"Need {front.OrderedSkewerCount} Satay ({taken}/{front.OrderedSkewerCount})");
            }
        }

        if (nearGrill && _sateController != null)
            return _sateController.GetContextualFPrompt();

        return "";
    }

    public void OnPlayerServedDisguisedAnomaly(PembeliController disguised)
    {
        _anomaliesServedCount++;
        _damageFlashAlpha = 0.95f;

        if (_sfxAudioSource != null && _suaraNangisClip != null)
        {
            _sfxAudioSource.clip = _suaraNangisClip;
            _sfxAudioSource.loop = false;
            _sfxAudioSource.volume = 0.85f;
            _sfxAudioSource.Stop();
            _sfxAudioSource.Play();
        }

        if (disguised != null)
        {
            Vector3 pos = disguised.transform.position;
            Quaternion rot = disguised.transform.rotation;
            disguised.PutInWaitingPool(8f);
            SummonOvertAnomalyAt(pos, rot, fleeImmediately: false);
        }

        ShowSystemBanner(
            GameLocalization.L(
                "JEBAKAN ANOMALI! Pelanggan itu ternyata anomali menyamar (-1 Hati)!",
                "ANOMALY TRAP! That customer was a disguised anomaly (-1 Heart)!"),
            new Color(0.79f, 0.16f, 0.16f, 0.96f),
            3.6f
        );
        ApplyAnomalyDamageToSeller();
    }

    public void OnDisguisedAnomalyDroppedDisguise(PembeliController disguised)
    {
        if (disguised == null)
            return;

        Vector3 pos = disguised.transform.position;
        Quaternion rot = disguised.transform.rotation;

        if (SummonOvertAnomalyAt(pos, rot, fleeImmediately: false))
        {
            disguised.PutInWaitingPool(8f);
        }
        else
        {
            LeaveGerobakQueue(disguised);
            disguised.ForceConvertToOvertThreatInPlace();
        }

        ShowSystemBanner(
            GameLocalization.L(
                "KESABARAN HABIS! Pelanggan ini menampakkan wujud anomali! Duduk [E] atau Scan [C]!",
                "PATIENCE LOST! This customer dropped its disguise! Sit [E] or Scan [C]!"),
            new Color(0.84f, 0.24f, 0.18f, 0.96f),
            3.4f
        );
    }

    public void OnOvertAnomalyLeftWithoutPurge(PembeliController anomaly)
    {
        PembeliController scaredCustomer = null;
        for (int i = 0; i < _activeQueueAtGerobak.Count; i++)
        {
            PembeliController cand = _activeQueueAtGerobak[i];
            if (cand != null && cand != anomaly && !cand.IsAnomaly && cand.IsVisibleInScene)
            {
                scaredCustomer = cand;
                break;
            }
        }

        if (scaredCustomer != null)
        {
            scaredCustomer.FleeScaredByAnomaly();
            ShowSystemBanner(
                GameLocalization.L(
                    "Anomali pergi, tetapi seorang pelanggan di antrean ikut kabur ketakutan!",
                    "The anomaly left, but a customer in the queue fled in fear!"),
                new Color(0.86f, 0.46f, 0.16f, 0.96f),
                3.2f
            );
        }
        else
        {
            ShowSystemBanner(
                GameLocalization.L(
                    "Anomali pergi setelah kamu aman menunggu di kursi.",
                    "The anomaly left while you waited safely on the chair."),
                new Color(0.18f, 0.56f, 0.38f, 0.94f),
                2.4f
            );
        }
    }

    private bool SummonOvertAnomalyAt(Vector3 worldPos, Quaternion rot, bool fleeImmediately)
    {
        PembeliController overt = null;
        for (int i = 0; i < _overtAnomalies.Count; i++)
        {
            if (_overtAnomalies[i] != null && _overtAnomalies[i].IsReadyInWaitingPool)
            {
                overt = _overtAnomalies[i];
                break;
            }
        }

        if (overt != null)
        {
            overt.DispatchToGerobakNow();
            overt.transform.position = worldPos;
            overt.transform.rotation = rot;
            if (fleeImmediately)
                overt.RepelAnomalyByCamera();
            return true;
        }
        return false;
    }

    private void UpdateCameraDetectorSystem(float dt)
    {
        if (Input.GetKeyDown(cameraToggleKey))
            ToggleAnomalyCamera();

        float targetOpen = _isCameraOpen ? 1f : 0f;
        _cameraOpenAnim = Mathf.MoveTowards(_cameraOpenAnim, targetOpen, dt * 5.5f);

        if (!_isCameraOpen)
        {
            _anomalyScanProgress = Mathf.MoveTowards(_anomalyScanProgress, 0f, dt * 1.5f);
            _currentScannerTarget = null;
            return;
        }

        _scannerLineNormalized = (_scannerLineNormalized + dt * 0.55f) % 1f;

        PembeliController targetVisitor = FindVisitorInScannerReticle();
        if (targetVisitor != _currentScannerTarget)
        {
            _currentScannerTarget = targetVisitor;
            _anomalyScanProgress = 0f;
        }

        if (_currentScannerTarget != null && !_currentScannerTarget.HasBeenScannedByCamera)
        {
            _anomalyScanProgress += dt / Mathf.Max(0.5f, anomalyScanDuration);
            if (_anomalyScanProgress >= 1f)
            {
                _anomalyScanProgress = 1f;
                if (_currentScannerTarget.IsAnomaly)
                {
                    RevealAndPurgeScannedAnomaly(_currentScannerTarget);
                }
                else
                {
                    _currentScannerTarget.MarkScannedByCamera(confirmedHuman: true);
                    _cameraFlashAlpha = 0.35f;
                    ShowSystemBanner(
                        GameLocalization.L(
                            "Bio-Scan Selesai: Pelanggan Terverifikasi Manusia.",
                            "Bio-Scan Complete: Customer Verified Human."),
                        new Color(0.18f, 0.56f, 0.38f, 0.94f),
                        2.4f
                    );
                }
            }
        }
        else if (_currentScannerTarget == null)
        {
            _anomalyScanProgress = Mathf.MoveTowards(_anomalyScanProgress, 0f, dt * 0.8f);
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryManualPurgeOrScanButton();
        }
    }

    public void CloseAnomalyCamera()
    {
        _isCameraOpen = false;
        _currentScannerTarget = null;
        _anomalyScanProgress = 0f;
    }

    public void ToggleAnomalyCamera()
    {
        if (_isGameOver || _isGameWon || _isPaused || _isMainMenuOpen) return;
        _isCameraOpen = !_isCameraOpen;
        if (_isCameraOpen)
        {
            if (PlayerInventorySystem.Instance != null)
                PlayerInventorySystem.Instance.SelectSlot(2);
            PenjualController.TriggerHandActionOnPlayer();
            _scannerLineNormalized = 0f;
            ShowSystemBanner(
                GameLocalization.L(
                    "Bio-Scanner Aktif: Arahkan kamera ke pengunjung untuk memindai penyamaran.",
                    "Bio-Scanner Active: Aim the camera at a visitor to scan for disguises."),
                new Color(0.14f, 0.45f, 0.62f, 0.94f),
                2.5f
            );
        }
    }

    public void TryManualPurgeOrScanButton()
    {
        if (!_isCameraOpen)
            return;

        PenjualController.TriggerHandActionOnPlayer();

        PembeliController target = _currentScannerTarget ?? FindVisitorInScannerReticle();
        if (target == null)
        {
            _cameraFlashAlpha = 0.45f;
            ShowSystemBanner(
                GameLocalization.L(
                    "Hasil Pindai: Tidak ada pengunjung di dalam bidikan kamera.",
                    "Scan Result: No visitor inside the camera reticle."),
                new Color(0.22f, 0.48f, 0.42f, 0.94f),
                2.2f
            );
            return;
        }

        if (target.IsAnomaly)
        {
            RevealAndPurgeScannedAnomaly(target);
        }
        else
        {
            // Salah tuduh manusia!
            _falseAccusationsCount++;
            _cameraFlashAlpha = 0.55f;
            target.FleeFromFalseAccusation();
            if (CurrentLevelConfig.falseAccusationCostsHeart)
            {
                ShowSystemBanner(
                    GameLocalization.L(
                        "SALAH TUDUH! Pelanggan ini adalah manusia asli (-1 Hati)!",
                        "FALSE CALL! This customer is a real human (-1 Heart)!"),
                    new Color(0.79f, 0.19f, 0.17f, 0.96f),
                    3.2f
                );
                ApplyAnomalyDamageToSeller();
            }
            else
            {
                ShowSystemBanner(
                    GameLocalization.L(
                        "Salah Tuduh: Pelanggan ini adalah manusia asli (-75 PTS)!",
                        "False Call: This customer is a real human (-75 PTS)!"),
                    new Color(0.84f, 0.46f, 0.14f, 0.96f),
                    3.0f
                );
            }
        }
    }

    private void RevealAndPurgeScannedAnomaly(PembeliController anomaly)
    {
        if (anomaly == null)
            return;

        bool wasDisguised = anomaly.IsDisguisedAsHuman;
        anomaly.MarkScannedByCamera(confirmedHuman: false);

        if (wasDisguised)
        {
            Vector3 pos = anomaly.transform.position;
            Quaternion rot = anomaly.transform.rotation;
            anomaly.PutInWaitingPool(4f);
            SummonOvertAnomalyAt(pos, rot, fleeImmediately: true);
        }

        TriggerAnomalyDetectedAndPurged(anomaly);
    }

    private PembeliController FindVisitorInScannerReticle()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return null;

        PembeliController best = null;
        float bestScreenDist = 0.24f;
        Vector2 center = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < _allVisitors.Count; i++)
        {
            PembeliController v = _allVisitors[i];
            if (v == null || !v.IsVisibleInScene)
                continue;
            if (!v.IsActiveInGerobakFlow && !v.IsAnomalyApproachingOrAtGerobak)
                continue;

            Vector3 vp = cam.WorldToViewportPoint(v.GetHeadOrChestWorldPosition());
            if (vp.z <= 0.5f || vp.z > 2400f)
                continue;

            float d = Vector2.Distance(new Vector2(vp.x, vp.y), center);
            if (d < bestScreenDist)
            {
                bestScreenDist = d;
                best = v;
            }
        }

        return best;
    }

    private void TriggerAnomalyDetectedAndPurged(PembeliController anomaly)
    {
        _anomalyScanProgress = 0f;
        _cameraFlashAlpha = 0.92f;
        _purgeWaveProgress = 0f;
        _anomaliesDetectedCount++;
        TriggerScorePunchScaleTween();

        if (anomaly != null && anomaly.IsVisibleInScene)
            anomaly.RepelAnomalyByCamera();

        _activeThreatAnomaly = null;
        _anomalyDangerLevel = 0f;
        _smoothedDangerLevel = 0f;
        _wasAnomalyThreatActive = false;
        StopAllAnomalyAudioImmediate();
        _anomalyUnseatedDangerTimer = 0f;
        _currentScannerTarget = null;
        _wasAnomalyThreatActive = false;
        StopAllAnomalyAudioImmediate();

        ShowSystemBanner(
            GameLocalization.L(
                $"ANOMALI TERUNGKAP & DIUSIR (+{pointsPerAnomalyPurged} PTS). Total: {_anomaliesDetectedCount}",
                $"ANOMALY EXPOSED & BANISHED (+{pointsPerAnomalyPurged} PTS). Total: {_anomaliesDetectedCount}"),
            new Color(0.14f, 0.65f, 0.42f, 0.96f),
            3.2f
        );
    }

    public void ShowSystemBanner(string text, Color color, float duration)
    {
        _systemBannerText = text;
        _systemBannerColor = color;
        _systemBannerTimer = duration;
    }

    private static float EvaluateLubDubWaveform(float phase)
    {
        if (phase >= 0f && phase <= 0.18f)
            return Mathf.Sin((phase / 0.18f) * Mathf.PI);
        if (phase >= 0.24f && phase <= 0.42f)
            return Mathf.Sin(((phase - 0.24f) / 0.18f) * Mathf.PI) * 0.78f;
        return 0f;
    }

    private static float EvaluateEcgTrace(float phase)
    {
        float p = phase % 1f;
        if (p < 0f) p += 1f;

        if (p > 0.08f && p < 0.16f)
            return Mathf.Sin(((p - 0.08f) / 0.08f) * Mathf.PI) * 0.25f;
        if (p >= 0.18f && p < 0.21f)
            return -0.30f * Mathf.Sin(((p - 0.18f) / 0.03f) * Mathf.PI);
        if (p >= 0.21f && p < 0.27f)
            return 1.0f * Mathf.Sin(((p - 0.21f) / 0.06f) * Mathf.PI);
        if (p >= 0.27f && p < 0.31f)
            return -0.45f * Mathf.Sin(((p - 0.27f) / 0.04f) * Mathf.PI);
        if (p >= 0.36f && p < 0.48f)
            return 0.35f * Mathf.Sin(((p - 0.36f) / 0.12f) * Mathf.PI);
        return 0f;
    }

    private static AudioClip FindAudioClipAnywhere(string fileNameWithoutExt, params string[] editorPaths)
    {
#if UNITY_EDITOR
        if (editorPaths != null)
        {
            for (int i = 0; i < editorPaths.Length; i++)
            {
                AudioClip clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(editorPaths[i]);
                if (clip != null)
                    return clip;
            }
        }

        string[] guids = UnityEditor.AssetDatabase.FindAssets($"{fileNameWithoutExt} t:AudioClip");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            AudioClip clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                return clip;
        }
#endif
        AudioClip resClip = Resources.Load<AudioClip>($"Sounds/{fileNameWithoutExt}")
                         ?? Resources.Load<AudioClip>(fileNameWithoutExt);
        if (resClip != null)
            return resClip;

        string lowerKey = fileNameWithoutExt.ToLowerInvariant();
        AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
        for (int i = 0; i < loadedClips.Length; i++)
        {
            AudioClip c = loadedClips[i];
            if (c != null && c.name.ToLowerInvariant().Contains(lowerKey))
                return c;
        }

        return null;
    }

    private void SetupMalamBacksoundAndHeartbeatAudio()
    {
        if (homeMenuBgmClip == null)
            homeMenuBgmClip = Resources.Load<AudioClip>("Sounds/MenuHomeBGM");

        if (malamBacksoundClip == null)
        {
            malamBacksoundClip = FindAudioClipAnywhere(
                "malambacksoundv1",
                "Assets/sound/malambacksoundv1.mp3",
                "Assets/Resources/Sounds/malambacksoundv1.mp3",
                "Assets/karakter/hantu/sound/malambacksoundv1.mp3"
            );
        }

        if (detakJantungClip == null)
        {
            detakJantungClip = FindAudioClipAnywhere(
                "detakjatung",
                "Assets/sound/detakjatung.mp3",
                "Assets/Resources/Sounds/detakjatung.mp3",
                "Assets/karakter/hantu/sound/detakjatung.mp3"
            );
        }

        if (malamBacksoundClip != null && malamBacksoundClip.loadState == AudioDataLoadState.Unloaded)
        {
            malamBacksoundClip.LoadAudioData();
        }
        if (detakJantungClip != null && detakJantungClip.loadState == AudioDataLoadState.Unloaded)
        {
            detakJantungClip.LoadAudioData();
        }

        AudioSource[] sources = gameObject.GetComponents<AudioSource>();
        if (sources.Length > 0)
            _heartbeatAudioSource = sources[0];
        else
            _heartbeatAudioSource = gameObject.AddComponent<AudioSource>();

        if (sources.Length > 1)
            _malamBacksoundAudioSource = sources[1];
        else
            _malamBacksoundAudioSource = gameObject.AddComponent<AudioSource>();

        _homeMenuBgmAudioSource = gameObject.AddComponent<AudioSource>();

        // 1. Setup Audio Detak Jantung (menyala saat anomali mulai datang)
        _heartbeatAudioSource.playOnAwake = false;
        _heartbeatAudioSource.spatialBlend = 0f;
        if (detakJantungClip != null)
        {
            _heartbeatAudioSource.clip = detakJantungClip;
            _heartbeatAudioSource.loop = true;
            _heartbeatAudioSource.volume = detakJantungMaxVolume;
        }
        else
        {
            _heartbeatAudioSource.loop = false;
            _lubClip = CreateSyntheticHeartbeatThump("Heartbeat_Lub", 0.16f, 64f, 42f, 0.95f);
            _dubClip = CreateSyntheticHeartbeatThump("Heartbeat_Dub", 0.14f, 78f, 50f, 0.72f);
        }

        // 2. Setup Audio Malam Backsound (menyala terus dari awal game hingga game over)
        _malamBacksoundAudioSource.playOnAwake = true;
        _malamBacksoundAudioSource.loop = true;
        _malamBacksoundAudioSource.spatialBlend = 0f;
        _malamBacksoundAudioSource.priority = 16;
        _malamBacksoundAudioSource.volume = malamBacksoundVolume;
        if (malamBacksoundClip != null)
        {
            _malamBacksoundAudioSource.clip = malamBacksoundClip;
        }

        _malamBacksoundAudioSource.volume = 0f;
        _malamBacksoundAudioSource.playOnAwake = false;

        _homeMenuBgmAudioSource.playOnAwake = false;
        _homeMenuBgmAudioSource.loop = true;
        _homeMenuBgmAudioSource.spatialBlend = 0f;
        _homeMenuBgmAudioSource.priority = 16;
        _homeMenuBgmAudioSource.volume = 0f;
        _homeMenuBgmAudioSource.clip = homeMenuBgmClip;
        if (_isMainMenuOpen && homeMenuBgmClip != null)
            _homeMenuBgmAudioSource.Play();
    }

    private void UpdateHomeMenuBgm(float dt, bool menuIsOpen)
    {
        if (_homeMenuBgmAudioSource == null)
            return;

        if (menuIsOpen && homeMenuBgmClip != null)
        {
            if (_homeMenuBgmAudioSource.clip != homeMenuBgmClip)
                _homeMenuBgmAudioSource.clip = homeMenuBgmClip;
            if (!_homeMenuBgmAudioSource.isPlaying)
                _homeMenuBgmAudioSource.Play();
            _homeMenuBgmAudioSource.volume = Mathf.MoveTowards(
                _homeMenuBgmAudioSource.volume, homeMenuBgmVolume, dt * 0.45f);
        }
        else
        {
            _homeMenuBgmAudioSource.volume = Mathf.MoveTowards(
                _homeMenuBgmAudioSource.volume, 0f, dt * 0.65f);
            if (_homeMenuBgmAudioSource.volume <= 0.001f && _homeMenuBgmAudioSource.isPlaying)
                _homeMenuBgmAudioSource.Stop();
        }
    }

    private static AudioClip CreateSyntheticHeartbeatThump(string clipName, float duration, float startFreq, float endFreq, float amplitude)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += (freq * Mathf.PI * 2f) / sampleRate;

            float attack = Mathf.Clamp01(t / 0.12f);
            float decay = Mathf.Pow(1f - t, 2.2f);
            float env = attack * decay;

            float fundamental = Mathf.Sin(phase);
            float subHarmonic = Mathf.Sin(phase * 0.5f) * 0.45f;
            samples[i] = Mathf.Clamp((fundamental + subHarmonic) * env * amplitude, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayHeartbeatLub()
    {
        if (_heartbeatAudioSource != null && _lubClip != null && _smoothedDangerLevel > 0.05f)
            _heartbeatAudioSource.PlayOneShot(_lubClip, Mathf.Clamp(0.35f + _smoothedDangerLevel * 0.65f, 0.2f, 1f));
    }

    private void PlayHeartbeatDub()
    {
        if (_heartbeatAudioSource != null && _dubClip != null && _smoothedDangerLevel > 0.05f)
            _heartbeatAudioSource.PlayOneShot(_dubClip, Mathf.Clamp(0.28f + _smoothedDangerLevel * 0.55f, 0.2f, 0.9f));
    }

    private static Transform FindChildRecursive(Transform parent, string exactName)
    {
        if (parent.name == exactName)
            return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), exactName);
            if (found != null)
                return found;
        }
        return null;
    }

    private static void EnsureProceduralUiTextures()
    {
        if (_whiteTex == null)
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        if (_roundedCardTex == null)
            _roundedCardTex = CreateRoundedCardTexture(64, 64, 14);

        if (_heartFullTex == null)
            _heartFullTex = CreateHeartTexture(64, filled: true);

        if (_heartEmptyTex == null)
            _heartEmptyTex = CreateHeartTexture(64, filled: false);
    }

    private static Texture2D CreateRoundedCardTexture(int width, int height, int radius)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = 0f;
                float dy = 0f;

                if (x < radius) dx = radius - x;
                else if (x >= width - radius) dx = x - (width - radius - 1);

                if (y < radius) dy = radius - y;
                else if (y >= height - radius) dy = y - (height - radius - 1);

                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                // Gradasi lembut dari atas ke bawah agar kartu terlihat modern (glassmorphism)
                float grad = Mathf.Lerp(0.88f, 1.0f, y / (float)height);
                tex.SetPixel(x, y, new Color(grad, grad, grad, alpha));
            }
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
                // Koordinat ternormalisasi untuk persamaan kurva hati: (x^2 + y^2 - 1)^3 - x^2 * y^3 <= 0
                float x = ((px + 0.5f) / size - 0.5f) * 2.75f;
                float y = ((py + 0.5f) / size - 0.45f) * 2.75f;

                float a = x * x + y * y - 1f;
                float f = a * a * a - x * x * y * y * y;

                if (f <= 0.08f)
                {
                    float edgeAlpha = Mathf.Clamp01((0.08f - f) / 0.14f);
                    bool isBorder = f > -0.14f;

                    if (filled)
                    {
                        // Hati Merah Menyala dengan Highlight Glossy & Outline Halus
                        float gradY = Mathf.Clamp01((y + 1.1f) / 2.2f);
                        Color baseRed = Color.Lerp(new Color(0.68f, 0.04f, 0.10f, 1f), new Color(1.0f, 0.22f, 0.28f, 1f), gradY);

                        // Kilau glossy di lobus kiri atas
                        float specDist = Vector2.Distance(new Vector2(x, y), new Vector2(-0.48f, 0.52f));
                        float specular = Mathf.Clamp01(1f - specDist / 0.36f) * 0.55f;

                        Color finalCol = isBorder
                            ? new Color(1.0f, 0.60f, 0.62f, edgeAlpha)
                            : new Color(
                                Mathf.Clamp01(baseRed.r + specular),
                                Mathf.Clamp01(baseRed.g + specular),
                                Mathf.Clamp01(baseRed.b + specular),
                                edgeAlpha
                              );
                        tex.SetPixel(px, py, finalCol);
                    }
                    else
                    {
                        // Hati Kosong (Darah Berkurang)
                        Color emptyCol = isBorder
                            ? new Color(0.55f, 0.25f, 0.28f, edgeAlpha * 0.90f)
                            : new Color(0.14f, 0.08f, 0.10f, edgeAlpha * 0.72f);
                        tex.SetPixel(px, py, emptyCol);
                    }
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

    public static void DrawRoundedCard(Rect rect, Color fillColor, Color accentBorderColor)
    {
        EnsureProceduralUiTextures();
        Color old = GUI.color;

        // Bayangan lembut di belakang kartu
        GUI.color = new Color(0f, 0f, 0f, fillColor.a * 0.45f);
        GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 3f, rect.width, rect.height), _roundedCardTex);

        // Badan kartu membulat
        GUI.color = fillColor;
        GUI.DrawTexture(rect, _roundedCardTex);

        // Garis aksen neon tipis di sisi atas & bawah
        GUI.color = accentBorderColor;
        GUI.DrawTexture(new Rect(rect.x + 12f, rect.y, rect.width - 24f, 2.5f), _whiteTex);
        GUI.color = new Color(accentBorderColor.r, accentBorderColor.g, accentBorderColor.b, accentBorderColor.a * 0.45f);
        GUI.DrawTexture(new Rect(rect.x + 12f, rect.yMax - 2f, rect.width - 24f, 1.5f), _whiteTex);

        GUI.color = old;
    }

    private static void DrawRect(Rect rect, Color color)
    {
        EnsureProceduralUiTextures();
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, _whiteTex);
        GUI.color = old;
    }

    private static void DrawBorder(Rect rect, float thickness, Color color)
    {
        DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    private static void DrawCornerBrackets(Rect rect, float cornerLen, float thickness, Color color)
    {
        DrawRect(new Rect(rect.x, rect.y, cornerLen, thickness), color);
        DrawRect(new Rect(rect.x, rect.y, thickness, cornerLen), color);
        DrawRect(new Rect(rect.xMax - cornerLen, rect.y, cornerLen, thickness), color);
        DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, cornerLen), color);
        DrawRect(new Rect(rect.x, rect.yMax - thickness, cornerLen, thickness), color);
        DrawRect(new Rect(rect.x, rect.yMax - cornerLen, thickness, cornerLen), color);
        DrawRect(new Rect(rect.xMax - cornerLen, rect.yMax - thickness, cornerLen, thickness), color);
        DrawRect(new Rect(rect.xMax - thickness, rect.yMax - cornerLen, thickness, cornerLen), color);
    }

    private void OnGUI()
    {
        if (WarungUISystem.Instance != null)
            return;

        EnsureProceduralUiTextures();
        EnsureTweenTargetsCreated();

        if (_isMainMenuOpen)
        {
            DrawMainMenuOverlay();
            return;
        }

        // 1. Efek Merah di Layar & Jantung Berdetak Saat Anomali Mendekat ke Gerobak/Penjual
        if (_smoothedDangerLevel > 0.02f && !IsEndingActive)
            DrawRedHeartbeatScreenEffect();

        // 2. Kilatan Merah Saat Darah Penjual Berkurang
        if (_damageFlashAlpha > 0.01f)
            DrawRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.90f, 0.02f, 0.05f, _damageFlashAlpha * 0.45f));

        // 3. Viewfinder Kamera Detektor Anomali
        if (_cameraOpenAnim > 0.01f && !IsEndingActive)
            DrawAnomalyCameraViewfinderOverlay();

        // 4. Efek Flash Kamera & Gelombang Purge
        if (_cameraFlashAlpha > 0.01f || _purgeWaveProgress < 1f)
            DrawCameraPurgeFlashAndWave();

        // 5. Tampilan Darah Bentuk Hati (3 Hati di Pojok Kiri Atas) + Dashboard Warung Sate yang Rapi
        DrawTopLeftHealthAndDashboardHud();

        // 6. Tombol Kamera di Sebelah Kanan Layar
        if (!IsEndingActive)
            DrawRightSideCameraWidget();

        // 8. Strip Panduan Kontrol di Bawah Kiri (Rapi & Tidak Bertumpuk)
        if (!IsEndingActive)
            DrawBottomControlsBar();

        // 9. Banner Notifikasi Sistem
        if (_systemBannerTimer > 0f && !string.IsNullOrEmpty(_systemBannerText))
        {
            float bw = Mathf.Clamp(Screen.width - 32f, 260f, 590f);
            float bh = 42f;
            Rect bRect = new Rect((Screen.width - bw) * 0.5f, 16f, bw, bh);
            DrawRoundedCard(bRect, _systemBannerColor, new Color(1f, 0.94f, 0.72f, 0.95f));

            GUIStyle bStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            bStyle.normal.textColor = Color.white;
            GUI.Label(bRect, _systemBannerText, bStyle);
        }

        // 10. Layar Ending (Win / Game Over)
        if (IsEndingActive)
            DrawEndingOverlay();
    }

    private void DrawTopLeftHealthAndDashboardHud()
    {
        float shakeX = _heartShakeTimer > 0f ? Mathf.Sin(Time.time * 55f) * 6f * (_heartShakeTimer / 0.85f) : 0f;

        // KARTU 1: TAMPILAN DARAH BENTUK HATI (3 HATI) DI ATAS KIRI
        float hudWidth = Mathf.Min(305f, Mathf.Max(272f, Screen.width - 32f));
        Rect healthCard = new Rect(16f + shakeX, 14f, hudWidth, 58f);
        Color healthAccent = _isPlayerSeated
            ? new Color(0.22f, 0.95f, 0.55f, 1f)
            : (IsAnomalyThreatActive ? new Color(1f, 0.22f, 0.25f, 1f) : new Color(1f, 0.35f, 0.40f, 0.95f));

        DrawRoundedCard(healthCard, new Color(0.06f, 0.07f, 0.11f, 0.90f), healthAccent);

        // Gambar 3 Hati Merah Mengkilap
        float heartStartX = healthCard.x + 14f;
        float heartY = healthCard.y + 11f;
        for (int i = 0; i < maxHealth; i++)
        {
            bool isFull = i < _currentHealth;
            float beatScale = (isFull && IsAnomalyThreatActive) ? (1f + _heartbeatPulseValue * 0.16f) : 1f;
            float size = 34f * beatScale;
            float cx = heartStartX + i * 38f + 17f;
            float cy = heartY + 17f;

            GUI.DrawTexture(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), isFull ? _heartFullTex : _heartEmptyTex);
        }

        GUIStyle hpTitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };
        hpTitleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(healthCard.x + 136f, healthCard.y + 8f, 160f, 20f), $"NYAWA PENJUAL ({_currentHealth}/{maxHealth})", hpTitleStyle);

        GUIStyle hpBadgeStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        if (_isPlayerSeated)
        {
            hpBadgeStyle.normal.textColor = new Color(0.32f, 1f, 0.62f, 1f);
            GUI.Label(new Rect(healthCard.x + 136f, healthCard.y + 29f, 162f, 18f), "● DUDUK DI KURSI (AMAN)", hpBadgeStyle);
        }
        else if (IsAnomalyThreatActive)
        {
            hpBadgeStyle.normal.textColor = new Color(1f, 0.38f, 0.38f, 1f);
            GUI.Label(new Rect(healthCard.x + 136f, healthCard.y + 29f, 162f, 18f), "⚠ BAHAYA! TAHAN [E] 2 DTK", hpBadgeStyle);
        }
        else
        {
            hpBadgeStyle.normal.textColor = new Color(0.75f, 0.88f, 1f, 0.92f);
            GUI.Label(new Rect(healthCard.x + 136f, healthCard.y + 29f, 162f, 18f), "● WARUNG AMAN", hpBadgeStyle);
        }

        // KARTU 2: DASHBOARD WARUNG SATE TERPADU (DI BAWAH 3 HATI)
        Rect dashCard = new Rect(16f, 80f, hudWidth, 130f);
        DrawRoundedCard(dashCard, new Color(0.06f, 0.08f, 0.12f, 0.88f), new Color(1f, 0.72f, 0.22f, 0.95f));

        int takenSate = _sateController != null ? _sateController.TakenSateCount : 0;
        int totalSate = _sateController != null ? _sateController.TotalSateCount : 9;
        PembeliController front = PembeliController.GetFrontActiveBuyer();

        GUIStyle dashHeader = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };
        dashHeader.normal.textColor = new Color(1f, 0.88f, 0.55f, 1f);

        GUIStyle dashValue = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        dashValue.normal.textColor = new Color(0.92f, 0.96f, 1f, 0.96f);

        GUIStyle dashSub = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 11,
            fontStyle = FontStyle.Normal
        };
        dashSub.normal.textColor = new Color(0.72f, 0.86f, 1f, 0.92f);

        string activeQueueText = front != null && !front.IsAnomaly
            ? $"Dilayani: Pelanggan ({front.GetShortStateLabel()})"
            : "Menunggu Kedatangan Pelanggan...";

        GUI.Label(new Rect(dashCard.x + 14f, dashCard.y + 8f, dashCard.width - 24f, 20f), activeQueueText, dashHeader);
        DrawRect(new Rect(dashCard.x + 14f, dashCard.y + 30f, dashCard.width - 28f, 1f), new Color(1f, 1f, 1f, 0.14f));

        GUI.Label(new Rect(dashCard.x + 14f, dashCard.y + 35f, 138f, 20f), $"Sate Siap: {takenSate} / {totalSate}", dashValue);
        GUI.Label(new Rect(dashCard.x + 154f, dashCard.y + 35f, 145f, 20f), $"Terjual: {PembeliController.TotalPortionsSold}/{targetPortionsToWin} Porsi", dashValue);

        // Terapkan skala iTween.PunchScale pada Teks Skor & Uang setiap kali poin bertambah
        Vector3 scoreScale = _scoreTextTweenTarget != null ? _scoreTextTweenTarget.transform.localScale : Vector3.one;
        float scaleMultiplier = Mathf.Clamp(scoreScale.x, 0.85f, 1.45f);
        bool isPunching = Mathf.Abs(scaleMultiplier - 1f) > 0.015f;

        Rect scoreRowRect = new Rect(dashCard.x + 14f, dashCard.y + 58f, dashCard.width - 28f, 44f);
        Matrix4x4 oldMatrix = GUI.matrix;
        if (isPunching)
        {
            Vector2 pivot = scoreRowRect.center;
            GUIUtility.ScaleAroundPivot(new Vector2(scaleMultiplier, scaleMultiplier), pivot);
        }

        GUIStyle scoreHighlightStyle = new GUIStyle(dashValue)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };
        scoreHighlightStyle.normal.textColor = isPunching
            ? new Color(0.35f, 1f, 0.58f, 1f)
            : new Color(1f, 0.90f, 0.38f, 1f);

        GUI.Label(new Rect(dashCard.x + 14f, dashCard.y + 57f, 168f, 20f), $"SKOR: {TotalScorePoints} PTS", scoreHighlightStyle);
        GUI.Label(new Rect(dashCard.x + 178f, dashCard.y + 57f, 120f, 20f), $"Anomali: {_anomaliesDetectedCount}", dashValue);
        GUI.Label(new Rect(dashCard.x + 14f, dashCard.y + 78f, 260f, 20f), $"Uang: Rp {PembeliController.TotalMoneyEarned:N0}", dashValue);

        GUI.matrix = oldMatrix;

        string sitHint = _isPlayerSeated
            ? "Status: Duduk — tekan [E] untuk berdiri"
            : "Tekan [E] untuk duduk di kursi terdekat";
        GUI.Label(new Rect(dashCard.x + 14f, dashCard.y + 102f, dashCard.width - 24f, 18f), sitHint, dashSub);
    }

    private void DrawBottomControlsBar()
    {
        bool compact = Screen.width < 700;
        float barW = Mathf.Min(620f, Screen.width - 32f);
        float barH = compact ? 46f : 34f;
        Rect barRect = new Rect(16f, Screen.height - barH - 14f, barW, barH);
        DrawRoundedCard(barRect, new Color(0.035f, 0.055f, 0.085f, 0.94f), new Color(0.34f, 0.72f, 1f, 0.88f));

        GUIStyle ctrlStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = compact ? 10 : 12,
            fontStyle = FontStyle.Bold
        };
        ctrlStyle.normal.textColor = new Color(0.86f, 0.92f, 1f, 0.95f);
        string controls = compact
            ? "[F] Layani dari belakang gerobak   •   [E] Duduk / Berdiri\n[G] Ambil Sate   •   [R] Isi Ulang dekat panggangan   •   [C] Kamera"
            : "[F] Layani dari belakang gerobak   •   [E] Duduk / Berdiri   •   [G] Ambil Sate   •   [R] Isi Ulang dekat panggangan   •   [C] Kamera";
        GUI.Label(barRect, controls, ctrlStyle);
    }

    private void DrawRedHeartbeatScreenEffect()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        float pulse = _heartbeatPulseValue;
        float baseAlpha = _smoothedDangerLevel * 0.30f;
        float pulseAlpha = _smoothedDangerLevel * pulse * 0.48f;
        float totalEdgeAlpha = Mathf.Clamp01(baseAlpha + pulseAlpha);

        if (pulse > 0.08f)
            DrawRect(new Rect(0f, 0f, sw, sh), new Color(0.78f, 0.02f, 0.04f, pulse * _smoothedDangerLevel * 0.18f));

        int layers = 8;
        float maxBorderThickness = Mathf.Lerp(65f, 175f, _smoothedDangerLevel) + pulse * 62f;

        for (int i = 0; i < layers; i++)
        {
            float frac = (i + 1) / (float)layers;
            float thickness = maxBorderThickness * frac;
            float layerAlpha = (totalEdgeAlpha / layers) * (1.35f - frac * 0.5f);
            Color vigCol = new Color(0.82f, 0.03f, 0.05f, layerAlpha);

            DrawRect(new Rect(0f, 0f, sw, thickness), vigCol);
            DrawRect(new Rect(0f, sh - thickness, sw, thickness), vigCol);
            DrawRect(new Rect(0f, 0f, thickness, sh), vigCol);
            DrawRect(new Rect(sw - thickness, 0f, thickness, sh), vigCol);
        }

        // Efek ring detak deg-degan yang membesar di layar sesuai detak jantung
        if (pulse > 0.15f)
        {
            float ringInset = Mathf.Lerp(18f, 90f, 1f - pulse);
            Rect pulseFrame = new Rect(ringInset, ringInset, sw - ringInset * 2f, sh - ringInset * 2f);
            DrawBorder(pulseFrame, 2.5f + pulse * 2.5f, new Color(1f, 0.15f, 0.20f, pulse * _smoothedDangerLevel * 0.32f));
        }

        // Panel Monitor Detak Jantung (EKG + Countdown Darah Berkurang)
        float cardW = Mathf.Min(540f, Screen.width - 32f);
        float cardH = _isPlayerSeated ? 86f : 104f;
        float beatShakeX = pulse > 0.5f ? Mathf.Sin(Time.time * 55f) * 3.5f * _smoothedDangerLevel : 0f;
        Rect cardRect = new Rect((sw - cardW) * 0.5f + beatShakeX, 66f, cardW, cardH);

        Color alertRed = new Color(1f, 0.18f + pulse * 0.25f, 0.22f, 0.98f);
        DrawRoundedCard(cardRect, new Color(0.14f, 0.02f, 0.04f, 0.92f), alertRed);

        // Ikon Hati Berdetak
        float heartSize = 36f + pulse * 8f;
        GUI.DrawTexture(new Rect(cardRect.x + 32f - heartSize * 0.5f, cardRect.y + 28f - heartSize * 0.5f, heartSize, heartSize), _heartFullTex);

        GUIStyle bpmStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
        bpmStyle.normal.textColor = new Color(1f, 0.88f, 0.88f, 1f);
        GUI.Label(
            new Rect(cardRect.x + 58f, cardRect.y + 8f, 272f, 22f),
            $"DETAK JANTUNG: {Mathf.RoundToInt(_currentBpm)} BPM — ANOMALI DEKAT!",
            bpmStyle
        );

        // Grafik Gelombang EKG Jantung Real-Time
        Rect ecgBox = new Rect(cardRect.x + 334f, cardRect.y + 8f, 192f, 36f);
        DrawRect(ecgBox, new Color(0.05f, 0.01f, 0.02f, 0.92f));
        DrawBorder(ecgBox, 1f, new Color(0.80f, 0.14f, 0.18f, 0.75f));

        int samples = 44;
        float stepX = (ecgBox.width - 8f) / samples;
        float midY = ecgBox.y + ecgBox.height * 0.58f;
        for (int i = 0; i < samples; i++)
        {
            float samplePhase = (_heartbeatPhase - (samples - i) * 0.018f) % 1f;
            if (samplePhase < 0f) samplePhase += 1f;
            float amp = EvaluateEcgTrace(samplePhase);
            float px = ecgBox.x + 4f + i * stepX;
            float py = midY - amp * 14f;
            float dotH = Mathf.Max(3f, Mathf.Abs(amp) * 13f);
            Color dotCol = i > samples - 6
                ? new Color(1f, 0.35f, 0.35f, 1f)
                : new Color(0.95f, 0.15f, 0.20f, Mathf.Lerp(0.25f, 0.95f, i / (float)samples));
            DrawRect(new Rect(px, py - dotH * 0.5f, 3.2f, dotH), dotCol);
        }

        GUIStyle warnStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };

        if (_isPlayerSeated)
        {
            warnStyle.normal.textColor = new Color(0.38f, 1f, 0.65f, 1f);
            GUI.Label(
                new Rect(cardRect.x + 12f, cardRect.y + 52f, cardRect.width - 24f, 24f),
                "✓ PENJUAL AMAN DI ATAS KURSI! Buka [KAMERA] di Kanan Layar untuk Deteksi Anomali",
                warnStyle
            );
        }
        else
        {
            float remain = Mathf.Max(0f, anomalyDamageDelaySeconds - _anomalyUnseatedDangerTimer);
            float dangerFrac = Mathf.Clamp01(_anomalyUnseatedDangerTimer / Mathf.Max(0.1f, anomalyDamageDelaySeconds));

            warnStyle.normal.textColor = new Color(1f, 0.92f, 0.35f, 1f);
            GUI.Label(
                new Rect(cardRect.x + 12f, cardRect.y + 48f, cardRect.width - 24f, 22f),
                $"⚠ SEGERA DUDUK DI KURSI (TAHAN [E] 2 DTK)! DARAH BERKURANG DALAM {remain:0.0} DTK",
                warnStyle
            );

            // Progress bar bahaya jika penjual belum duduk
            Rect dBg = new Rect(cardRect.x + 20f, cardRect.y + 74f, cardRect.width - 40f, 16f);
            DrawRect(dBg, new Color(0.22f, 0.05f, 0.06f, 0.95f));
            DrawRect(new Rect(dBg.x + 2f, dBg.y + 2f, (dBg.width - 4f) * dangerFrac, dBg.height - 4f), new Color(1f, 0.18f, 0.18f, 1f));
        }
    }

    private void DrawRightSideCameraWidget()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        float panelW = Mathf.Min(174f, Mathf.Max(138f, sw - 32f));
        float panelH = _isCameraOpen ? 190f : 146f;
        float panelX = sw - panelW - 18f;
        float panelY = sh * 0.38f;

        _rightCameraPanelRect = new Rect(panelX, panelY, panelW, panelH);

        bool alertActive = IsAnomalyThreatActive;
        float pulse = alertActive ? (0.5f + 0.5f * Mathf.Sin(Time.time * 10f)) : 0f;

        Color frameColor = _isCameraOpen
            ? new Color(0.20f, 0.96f, 0.68f, 0.98f)
            : (alertActive
                ? Color.Lerp(new Color(1f, 0.25f, 0.20f, 0.95f), new Color(1f, 0.85f, 0.20f, 1f), pulse)
                : new Color(0.32f, 0.80f, 1f, 0.92f));

        DrawRoundedCard(_rightCameraPanelRect, new Color(0.05f, 0.07f, 0.12f, 0.92f), frameColor);
        DrawCornerBrackets(_rightCameraPanelRect, 14f, 2.5f, frameColor);

        GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        headerStyle.normal.textColor = frameColor;
        string headerLabel = _isCameraOpen
            ? "● KAMERA AKTIF"
            : (alertActive ? "⚠ DETEKSI ANOMALI!" : "KAMERA DETEKTOR");
        GUI.Label(new Rect(panelX + 6f, panelY + 8f, panelW - 12f, 18f), headerLabel, headerStyle);

        Rect iconArea = new Rect(panelX + 37f, panelY + 30f, 100f, 52f);
        DrawStylizedCameraIcon(iconArea, frameColor, _isCameraOpen, alertActive);

        _rightCameraToggleBtnRect = new Rect(panelX + 12f, panelY + 90f, panelW - 24f, 38f);
        Color btnBg = _isCameraOpen
            ? new Color(0.14f, 0.58f, 0.44f, 0.96f)
            : (alertActive ? new Color(0.80f, 0.16f, 0.18f, 0.96f) : new Color(0.14f, 0.42f, 0.68f, 0.96f));

        DrawRoundedCard(_rightCameraToggleBtnRect, btnBg, Color.white);

        GUIStyle btnStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        btnStyle.normal.textColor = Color.white;

        string btnLabel = _isCameraOpen ? "TUTUP KAMERA [C]" : "BUKA KAMERA [C]";
        GUI.Label(_rightCameraToggleBtnRect, btnLabel, btnStyle);

        if (GUI.Button(_rightCameraToggleBtnRect, GUIContent.none, GUIStyle.none))
            ToggleAnomalyCamera();

        if (_isCameraOpen)
        {
            _rightCameraSnapBtnRect = new Rect(panelX + 12f, panelY + 136f, panelW - 24f, 38f);
            PembeliController targetAnomaly = FindVisitorInScannerReticle();
            Color snapBg = targetAnomaly != null
                ? new Color(0.88f, 0.22f, 0.16f, 0.96f)
                : new Color(0.20f, 0.28f, 0.36f, 0.94f);

            DrawRoundedCard(_rightCameraSnapBtnRect, snapBg, new Color(1f, 0.88f, 0.35f, 0.95f));

            string snapText = targetAnomaly != null ? "USIR ANOMALI!" : "PINDAI AREA";
            GUI.Label(_rightCameraSnapBtnRect, snapText, btnStyle);

            if (GUI.Button(_rightCameraSnapBtnRect, GUIContent.none, GUIStyle.none))
            {
                TryManualPurgeOrScanButton();
            }
        }
    }

    private static void DrawStylizedCameraIcon(Rect area, Color accent, bool isOpen, bool isAlert)
    {
        Rect body = new Rect(area.x + 14f, area.y + 12f, area.width - 28f, area.height - 16f);
        DrawRect(body, new Color(0.12f, 0.16f, 0.22f, 0.95f));
        DrawBorder(body, 2f, accent);

        Rect topBump = new Rect(body.x + body.width * 0.30f, body.y - 7f, body.width * 0.40f, 7f);
        DrawRect(topBump, accent);

        Rect shutter = new Rect(body.xMax - 14f, body.y - 5f, 9f, 5f);
        DrawRect(shutter, new Color(1f, 0.78f, 0.25f, 1f));

        float lensSize = 20f + (isOpen ? Mathf.Sin(Time.time * 8f) * 2f : 0f);
        Rect lensOuter = new Rect(body.center.x - lensSize * 0.5f, body.center.y - lensSize * 0.5f, lensSize, lensSize);
        DrawBorder(lensOuter, 2f, accent);

        float innerSize = lensSize * 0.52f;
        Rect lensInner = new Rect(body.center.x - innerSize * 0.5f, body.center.y - innerSize * 0.5f, innerSize, innerSize);
        Color lensCoreCol = isOpen
            ? new Color(0.25f, 1f, 0.72f, 0.95f)
            : (isAlert ? new Color(1f, 0.22f, 0.22f, 0.95f) : new Color(0.35f, 0.82f, 1f, 0.85f));
        DrawRect(lensInner, lensCoreCol);

        bool blink = Mathf.Sin(Time.time * 9f) > 0f;
        Color ledCol = (isOpen || isAlert) && blink
            ? new Color(1f, 0.18f, 0.18f, 1f)
            : new Color(0.35f, 0.95f, 0.55f, 0.9f);
        DrawRect(new Rect(body.x + 5f, body.y + 5f, 6f, 6f), ledCol);
    }

    private void DrawAnomalyCameraViewfinderOverlay()
    {
        float sw = Screen.width;
        float sh = Screen.height;
        float alpha = _cameraOpenAnim;

        DrawRect(new Rect(0f, 0f, sw, sh), new Color(0.02f, 0.16f, 0.14f, 0.18f * alpha));

        float scanY = Mathf.Lerp(55f, sh - 55f, _scannerLineNormalized);
        float scanWidth = Mathf.Max(0f, sw - 90f);
        DrawRect(new Rect(45f, scanY - 12f, scanWidth, 24f), new Color(0.20f, 0.98f, 0.75f, 0.10f * alpha));
        DrawRect(new Rect(45f, scanY, scanWidth, 2.5f), new Color(0.30f, 1f, 0.82f, 0.85f * alpha));

        float vfX = Mathf.Min(335f, sw * 0.12f);
        Rect vfRect = new Rect(vfX, 28f, Mathf.Max(0f, sw - vfX - 210f), Mathf.Max(0f, sh - 76f));
        Color vfColor = IsAnomalyThreatActive
            ? new Color(1f, 0.25f, 0.25f, 0.92f * alpha)
            : new Color(0.25f, 0.95f, 0.78f, 0.88f * alpha);

        DrawCornerBrackets(vfRect, 36f, 3f, vfColor);

        bool recBlink = Mathf.Sin(Time.time * 6.5f) > -0.2f;
        if (recBlink)
            DrawRect(new Rect(vfRect.x + 16f, vfRect.y + 16f, 10f, 10f), new Color(1f, 0.15f, 0.15f, alpha));

        GUIStyle hudTextStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        hudTextStyle.normal.textColor = vfColor;
        GUI.Label(
            new Rect(vfRect.x + 32f, vfRect.y + 11f, 340f, 20f),
            $"REC  |  BIO-SCANNER IR  |  TERDETEKSI: {_anomaliesDetectedCount}",
            hudTextStyle
        );

        Camera cam = Camera.main;
        if (cam != null)
        {
            for (int i = 0; i < _allVisitors.Count; i++)
            {
                PembeliController v = _allVisitors[i];
                if (v == null || !v.IsVisibleInScene) continue;

                Vector3 worldTarget = v.GetHeadOrChestWorldPosition();
                Vector3 sp = cam.WorldToScreenPoint(worldTarget);
                if (sp.z <= 0.5f || sp.z > 3500f) continue;

                float guiX = sp.x;
                float guiY = sh - sp.y;
                float dist = Vector3.Distance(cam.transform.position, v.transform.position);

                if (v.IsAnomaly && v.IsAnomalyApproachingOrAtGerobak)
                {
                    DrawAnomalyLockOnTargetBox(new Vector2(guiX, guiY), dist, alpha);
                }
                else if (!v.IsAnomaly)
                {
                    float boxSize = Mathf.Clamp(115000f / Mathf.Max(120f, dist), 68f, 145f);
                    Rect humanBox = new Rect(
                        Mathf.Clamp(guiX - boxSize * 0.45f, 20f, sw - 220f - boxSize),
                        Mathf.Clamp(guiY - boxSize * 0.45f, 50f, sh - 80f - boxSize),
                        boxSize * 0.9f,
                        boxSize * 1.15f
                    );
                    Color safeGreen = new Color(0.22f, 0.96f, 0.52f, 0.88f * alpha);
                    DrawCornerBrackets(humanBox, 16f, 2.5f, safeGreen);

                    GUIStyle tagStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 11,
                        fontStyle = FontStyle.Bold
                    };
                    tagStyle.normal.textColor = safeGreen;
                    Rect tagBg = new Rect(humanBox.center.x - 102f, humanBox.y - 24f, 204f, 20f);
                    DrawRect(tagBg, new Color(0.03f, 0.12f, 0.08f, 0.85f * alpha));
                    GUI.Label(tagBg, "[✓ PELANGGAN: MANUSIA AMAN]", tagStyle);
                }
            }
        }
    }

    private void DrawAnomalyLockOnTargetBox(Vector2 screenCenter, float worldDist, float alpha)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
        float boxW = Mathf.Clamp(145000f / Mathf.Max(140f, worldDist), 110f, 210f) + pulse * 10f;
        float boxH = boxW * 1.3f;

        Rect lockBox = new Rect(
            Mathf.Clamp(screenCenter.x - boxW * 0.5f, 45f, Screen.width - 235f - boxW),
            Mathf.Clamp(screenCenter.y - boxH * 0.45f, 65f, Screen.height - 95f - boxH),
            boxW,
            boxH
        );

        Color lockRed = new Color(1f, 0.15f + pulse * 0.25f, 0.22f, 0.98f * alpha);

        DrawRect(lockBox, new Color(0.45f, 0.02f, 0.06f, 0.22f * alpha));
        DrawCornerBrackets(lockBox, 24f, 3.5f, lockRed);

        for (int g = 0; g < 4; g++)
        {
            float gy = lockBox.y + ((Time.time * (120f + g * 45f) + g * 37f) % lockBox.height);
            DrawRect(new Rect(lockBox.x + 4f, gy, lockBox.width - 8f, 2.5f), new Color(1f, 0.35f, 0.40f, 0.65f * alpha));
        }

        float crossGap = Mathf.Lerp(26f, 6f, _anomalyScanProgress);
        DrawRect(new Rect(lockBox.center.x - crossGap - 14f, lockBox.center.y - 1.5f, 14f, 3f), lockRed);
        DrawRect(new Rect(lockBox.center.x + crossGap, lockBox.center.y - 1.5f, 14f, 3f), lockRed);
        DrawRect(new Rect(lockBox.center.x - 1.5f, lockBox.center.y - crossGap - 14f, 3f, 14f), lockRed);
        DrawRect(new Rect(lockBox.center.x - 1.5f, lockBox.center.y + crossGap, 3f, 14f), lockRed);

        Rect headerRect = new Rect(lockBox.center.x - 135f, lockBox.y - 30f, 270f, 26f);
        DrawRoundedCard(headerRect, new Color(0.65f, 0.04f, 0.08f, 0.94f * alpha), lockRed);

        GUIStyle alertStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        alertStyle.normal.textColor = new Color(1f, 0.95f, 0.35f, 1f);
        GUI.Label(headerRect, "⚠ ANOMALI TERDETEKSI KAMERA!", alertStyle);

        Rect scanBox = new Rect(lockBox.center.x - 145f, lockBox.yMax + 6f, 290f, 44f);
        DrawRoundedCard(scanBox, new Color(0.06f, 0.02f, 0.04f, 0.94f * alpha), lockRed);

        GUIStyle scanLabelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        scanLabelStyle.normal.textColor = Color.white;
        GUI.Label(
            new Rect(scanBox.x, scanBox.y + 3f, scanBox.width, 18f),
            $"MEMINDAI & MENGUSIR ANOMALI... {Mathf.RoundToInt(_anomalyScanProgress * 100f)}%",
            scanLabelStyle
        );

        Rect pBg = new Rect(scanBox.x + 12f, scanBox.y + 24f, scanBox.width - 24f, 13f);
        DrawRect(pBg, new Color(0.22f, 0.08f, 0.10f, 0.95f));
        DrawRect(new Rect(pBg.x + 1f, pBg.y + 1f, (pBg.width - 2f) * Mathf.Clamp01(_anomalyScanProgress), pBg.height - 2f), new Color(0.25f, 1f, 0.72f, 1f));
    }

    private void DrawCameraPurgeFlashAndWave()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        if (_cameraFlashAlpha > 0.01f)
            DrawRect(new Rect(0f, 0f, sw, sh), new Color(0.75f, 1f, 0.95f, _cameraFlashAlpha * 0.55f));

        if (_purgeWaveProgress < 1f)
        {
            float rad = Mathf.Lerp(30f, Mathf.Max(sw, sh) * 0.65f, _purgeWaveProgress);
            float waveAlpha = (1f - _purgeWaveProgress) * 0.85f;
            Vector2 c = new Vector2(sw * 0.5f, sh * 0.5f);
            DrawBorder(new Rect(c.x - rad, c.y - rad, rad * 2f, rad * 2f), 4f, new Color(0.25f, 1f, 0.80f, waveAlpha));
        }
    }

    private void DrawEndingOverlay()
    {
        float sw = Screen.width;
        float sh = Screen.height;
        bool isWin = _isGameWon;

        // Untuk Game Over, biarkan karakter Penjual yang sedang tumbang di tanah tetap terlihat jelas di tengah layar!
        float dimAlpha = isWin
            ? Mathf.Clamp01(_gameOverElapsedTime * 1.4f) * 0.65f
            : Mathf.Clamp01(_gameOverElapsedTime * 0.45f) * 0.42f;
        Color dimCol = isWin
            ? new Color(0.02f, 0.08f, 0.06f, dimAlpha)
            : new Color(0.08f, 0.01f, 0.02f, dimAlpha);
        DrawRect(new Rect(0f, 0f, sw, sh), dimCol);

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        float borderThick = 45f + pulse * 15f;
        Color vigCol = isWin
            ? new Color(0.10f, 0.65f, 0.35f, 0.28f)
            : new Color(0.75f, 0.02f, 0.05f, 0.35f);
        DrawRect(new Rect(0f, 0f, sw, borderThick), vigCol);
        DrawRect(new Rect(0f, sh - borderThick, sw, borderThick), vigCol);
        DrawRect(new Rect(0f, 0f, borderThick, sh), vigCol);
        DrawRect(new Rect(sw - borderThick, 0f, borderThick, sh), vigCol);

        // Untuk Game Over, tunggu 0.35 detik agar animasi penjual jatuh terlihat lebih dulu
        if (!isWin && _gameOverElapsedTime < 0.35f)
            return;

        if (!_hasTriggeredEndingPanelTween)
        {
            _hasTriggeredEndingPanelTween = true;
            TriggerEndingPanelScaleFromTween();
        }

        float w = Mathf.Min(560f, sw - 32f);
        float h = Mathf.Min(266f, sh - 32f);
        float cardY = isWin ? (sh - h) * 0.5f : (sh - h - 22f);
        Rect card = new Rect((sw - w) * 0.5f, cardY, w, h);

        // Terapkan skala iTween.ScaleFrom dengan easeType easeOutBack agar panel hasil akhir muncul memantul mulus
        Vector3 tweenScale = _endingPanelTweenTarget != null ? _endingPanelTweenTarget.transform.localScale : Vector3.one;
        float sx = Mathf.Max(0.001f, tweenScale.x);
        float sy = Mathf.Max(0.001f, tweenScale.y);

        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(sx, sy), card.center);

        Color accentCol = isWin
            ? new Color(0.24f, 0.96f, 0.56f, 0.98f)
            : new Color(1f, 0.24f, 0.32f, 0.98f);
        DrawRoundedCard(card, new Color(0.055f, 0.065f, 0.09f, 0.96f), accentCol);
        DrawRect(new Rect(card.x + 24f, card.y + 6f, card.width - 48f, 3f), accentCol);

        GUIStyle eyebrowStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        eyebrowStyle.normal.textColor = isWin
            ? new Color(0.38f, 1f, 0.66f, 1f)
            : new Color(1f, 0.42f, 0.45f, 1f);
        string eyebrowText = isWin
            ? "TARGET PENJUALAN SATE TERCAPAI!"
            : "PENJUAL TUMBANG DISERANG ANOMALI";
        GUI.Label(new Rect(card.x + 20f, card.y + 14f, card.width - 40f, 18f), eyebrowText, eyebrowStyle);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = w < 420f ? 22 : 28,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;
        string mainTitle = isWin ? "YOU WIN! (MENANG)" : "GAME OVER (KALAH)";
        GUI.Label(new Rect(card.x + 18f, card.y + 32f, card.width - 36f, 36f), mainTitle, titleStyle);

        GUIStyle descStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Normal,
            wordWrap = true
        };
        descStyle.normal.textColor = new Color(0.76f, 0.81f, 0.89f, 1f);
        string descText = isWin
            ? "Selamat! Warung satemu laris manis dan kamu berhasil bertahan dari serangan anomali!"
            : "Anomali menguasai warung karena kamu tidak duduk di kursi. Atur strategi dan coba lagi!";
        GUI.Label(new Rect(card.x + 28f, card.y + 66f, card.width - 56f, 24f), descText, descStyle);

        // Ringkasan Skor Akhir (Skor Total, Porsi Terjual, Uang & Anomali Diusir)
        float statsY = card.y + 96f;
        float colGap = 12f;
        float statsW = (card.width - 40f - colGap * 2f) / 3f;
        Rect scoreCard = new Rect(card.x + 20f, statsY, statsW, 54f);
        Rect salesCard = new Rect(scoreCard.xMax + colGap, statsY, statsW, 54f);
        Rect anomalyCard = new Rect(salesCard.xMax + colGap, statsY, statsW, 54f);

        DrawRoundedCard(scoreCard, new Color(0.10f, 0.13f, 0.18f, 0.95f), new Color(1f, 0.82f, 0.25f, 0.75f));
        DrawRoundedCard(salesCard, new Color(0.10f, 0.13f, 0.18f, 0.95f), new Color(0.32f, 0.72f, 1f, 0.55f));
        DrawRoundedCard(anomalyCard, new Color(0.10f, 0.13f, 0.18f, 0.95f), new Color(1f, 0.35f, 0.38f, 0.55f));

        GUIStyle statLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 10, fontStyle = FontStyle.Bold };
        statLabel.normal.textColor = new Color(0.66f, 0.74f, 0.85f, 1f);
        GUIStyle statValue = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
        statValue.normal.textColor = Color.white;

        GUI.Label(new Rect(scoreCard.x, scoreCard.y + 4f, scoreCard.width, 16f), "SKOR AKHIR", statLabel);
        GUI.Label(new Rect(scoreCard.x, scoreCard.y + 22f, scoreCard.width, 24f), $"{TotalScorePoints} PTS", statValue);

        GUI.Label(new Rect(salesCard.x, salesCard.y + 4f, salesCard.width, 16f), "SATE & UANG", statLabel);
        GUI.Label(new Rect(salesCard.x, salesCard.y + 22f, salesCard.width, 24f), $"{PembeliController.TotalPortionsSold} Porsi (Rp {PembeliController.TotalMoneyEarned:N0})", statValue);

        GUI.Label(new Rect(anomalyCard.x, anomalyCard.y + 4f, anomalyCard.width, 16f), "ANOMALI DIUSIR", statLabel);
        GUI.Label(new Rect(anomalyCard.x, anomalyCard.y + 22f, anomalyCard.width, 24f), _anomaliesDetectedCount.ToString(), statValue);

        // Dua Tombol: Play Again (Kembali ke Gameplay) & Back to Main Menu
        float btnY = card.y + h - 56f;
        float btnW = (card.width - 56f) * 0.5f;
        Rect playAgainBtn = new Rect(card.x + 20f, btnY, btnW, 42f);
        Rect mainMenuBtn = new Rect(playAgainBtn.xMax + 16f, btnY, btnW, 42f);

        Vector2 mouseGui = new Vector2(Input.mousePosition.x, sh - Input.mousePosition.y);
        bool hoverPlayAgain = playAgainBtn.Contains(mouseGui);
        bool hoverMainMenu = mainMenuBtn.Contains(mouseGui);

        DrawRoundedCard(
            playAgainBtn,
            hoverPlayAgain ? new Color(0.20f, 0.76f, 0.47f, 1f) : new Color(0.14f, 0.61f, 0.37f, 1f),
            new Color(0.53f, 1f, 0.73f, 0.95f)
        );
        DrawRoundedCard(
            mainMenuBtn,
            hoverMainMenu ? new Color(0.26f, 0.38f, 0.58f, 1f) : new Color(0.16f, 0.25f, 0.40f, 1f),
            new Color(0.55f, 0.78f, 1f, 0.92f)
        );

        GUIStyle btnStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 13,
            fontStyle = FontStyle.Bold
        };
        btnStyle.normal.textColor = Color.white;

        GUI.Label(playAgainBtn, "PLAY AGAIN  [R]", btnStyle);
        GUI.Label(mainMenuBtn, "BACK TO MAIN MENU  [M]", btnStyle);

        if (GUI.Button(playAgainBtn, GUIContent.none, GUIStyle.none))
            RestartAfterGameOver();

        if (GUI.Button(mainMenuBtn, GUIContent.none, GUIStyle.none))
            BackToMainMenu();

        GUI.matrix = oldMatrix;
    }

    private void DrawMainMenuOverlay()
    {
        float sw = Screen.width;
        float sh = Screen.height;

        DrawRect(new Rect(0f, 0f, sw, sh), new Color(0.02f, 0.03f, 0.06f, 0.88f));

        float w = Mathf.Min(520f, sw - 32f);
        float h = Mathf.Min(280f, sh - 32f);
        Rect card = new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h);

        Vector3 tweenScale = _endingPanelTweenTarget != null ? _endingPanelTweenTarget.transform.localScale : Vector3.one;
        float sx = Mathf.Max(0.001f, tweenScale.x);
        float sy = Mathf.Max(0.001f, tweenScale.y);

        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(sx, sy), card.center);

        DrawRoundedCard(card, new Color(0.06f, 0.08f, 0.13f, 0.96f), new Color(1f, 0.72f, 0.22f, 0.98f));

        GUIStyle badgeStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        badgeStyle.normal.textColor = new Color(1f, 0.78f, 0.28f, 1f);
        GUI.Label(new Rect(card.x + 20f, card.y + 18f, card.width - 40f, 18f), "MAIN MENU • HORROR NIGHT STALL", badgeStyle);

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 26,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(card.x + 20f, card.y + 42f, card.width - 40f, 36f), "WARUNG SATE ANOMALI", titleStyle);

        GUIStyle descStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Normal,
            wordWrap = true
        };
        descStyle.normal.textColor = new Color(0.78f, 0.86f, 0.96f, 1f);
        GUI.Label(
            new Rect(card.x + 30f, card.y + 86f, card.width - 60f, 44f),
            $"Layani {targetPortionsToWin} porsi sate kepada pembeli untuk Menang!\nSaat terdengar detak jantung anomali, segera duduk di kursi [E] & buka Kamera [C].",
            descStyle
        );

        float btnY = card.y + h - 72f;
        Rect startBtn = new Rect(card.x + 48f, btnY, card.width - 96f, 46f);
        Vector2 mouseGui = new Vector2(Input.mousePosition.x, sh - Input.mousePosition.y);
        bool hovered = startBtn.Contains(mouseGui);

        DrawRoundedCard(
            startBtn,
            hovered ? new Color(0.20f, 0.76f, 0.47f, 1f) : new Color(0.14f, 0.61f, 0.37f, 1f),
            new Color(0.55f, 1f, 0.75f, 0.95f)
        );

        GUIStyle btnStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };
        btnStyle.normal.textColor = Color.white;
        GUI.Label(startBtn, "MULAI BERMAIN (START GAME)  [ENTER]", btnStyle);

        if (GUI.Button(startBtn, GUIContent.none, GUIStyle.none))
            StartGameplayFromMainMenu();

        GUI.matrix = oldMatrix;
    }
}
