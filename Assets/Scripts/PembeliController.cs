using System.Collections.Generic;
using UnityEngine;

public class PembeliController : MonoBehaviour
{
    public enum BuyerState
    {
        WaitingToArrive,
        WalkingToGerobak,
        QueuedNearGerobak,
        GreetingAndOrdering,
        WaitingForSate,
        OrderCompleted,
        WalkingToChairToEat,
        SittingAndEating,
        WalkingAway
    }

    [Header("Identitas Pengunjung (Pembeli 1, 2, 3 atau Anomali)")]
    [SerializeField] private int buyerNumber = 1;
    [SerializeField] private bool isAnomaly = false;

    [Header("Gerakan Otomatis ke Depan Gerobak")]
    [SerializeField] private float walkSpeedMultiplier = 1.34f;
    [SerializeField] private float turnSmoothSpeed = 6.5f;
    [SerializeField] private float stoppingDistanceFromGerobak = 122f;

    [Header("Interaksi Beli Sate")]
    [SerializeField] private KeyCode interactKey = KeyCode.F;
    [SerializeField] private KeyCode replayWalkKey = KeyCode.G;
    [SerializeField] private int orderedSkewerCount = 3;
    [SerializeField] private int pricePerPortion = 25000;
    [SerializeField] private float interactionDistance = 680f;

    [Header("Audio Pesanan Selesai & Uang Bertambah")]
    [Tooltip("Sound coin saat pesanan berhasil dibuat dan uang bertambah (Assets/sound/coin.mp3).")]
    [SerializeField] private AudioClip coinSoundClip;
    [SerializeField] private float coinSoundVolume = 0.90f;

    [Header("Pengaturan Animasi Jalan Natural (Anti Kaku)")]
    [SerializeField] private float thighForwardAngle = 32f;
    [SerializeField] private float thighBackwardAngle = 25f;
    [SerializeField] private float kneeMaxBendAngle = 50f;
    [SerializeField] private float ankleSwingAngle = 15f;
    [SerializeField] private float armSwingAngle = 24f;
    [SerializeField] private float forearmBaseBend = 14f;
    [SerializeField] private float forearmSwingBend = 20f;
    [SerializeField] private float hipVerticalBobRatio = 0.034f;
    [SerializeField] private float hipLateralSwayRatio = 0.026f;
    [SerializeField] private float hipTwistAngle = 6.5f;
    [SerializeField] private float spineCounterTwistAngle = 4.5f;
    [SerializeField] private float animationSmoothness = 14f;

    private class BoneState
    {
        public Transform bone;
        public Quaternion baseLocalRotation;
        public Quaternion currentLocalRotation;
        public Vector3 baseLocalPosition;
        public Vector3 localCharRight;
        public Vector3 localCharUp;
        public Vector3 localCharForward;
        public float phaseOffset;
    }

    private BoneState _hips;
    private Quaternion _charToHipsParent = Quaternion.identity;
    private float _hipsLocalHeight = 1f;

    private BoneState _spine;
    private BoneState _spine1;
    private BoneState _spine2;
    private BoneState _neck;
    private BoneState _head;

    private BoneState _leftShoulder;
    private BoneState _leftArm;
    private BoneState _leftForeArm;
    private BoneState _leftHand;

    private BoneState _rightShoulder;
    private BoneState _rightArm;
    private BoneState _rightForeArm;
    private BoneState _rightHand;

    private BoneState _leftUpLeg;
    private BoneState _leftLeg;
    private BoneState _leftFoot;
    private BoneState _leftToe;

    private BoneState _rightUpLeg;
    private BoneState _rightLeg;
    private BoneState _rightFoot;
    private BoneState _rightToe;

    private readonly List<BoneState> _leftFingers = new List<BoneState>();
    private readonly List<BoneState> _rightFingers = new List<BoneState>();

    private BuyerState _state = BuyerState.WaitingToArrive;
    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    private bool _hasSavedInitialTransform;

    private Vector3 _targetFrontOfGerobakPos;
    private Vector3 _gerobakLookTarget;
    private int _assignedQueueSlotIndex;

    private Vector3 _reservedChairSeatPos;
    private Vector3 _reservedTableLookTarget;
    private float _reservedChairSeatTopY;
    private Vector3 _preSitGroundPos;
    private float _targetEatDuration = 8.5f;
    private bool _willSitToEatAfterOrder;

    private Vector3 _exitTargetPos;
    private readonly List<Vector3> _exitWaypoints = new List<Vector3>();
    private int _exitWaypointIndex;
    private Vector3 _walkAwayLastProgressPos;
    private float _walkAwayStuckTimer;
    private float _walkAwayBypassAvoidanceTimer;
    private Vector3 _gerobakLastProgressPos;
    private float _gerobakStuckTimer;
    private float _gerobakBypassAvoidanceTimer;
    private float _actualWorldSpeedXZ;
    private bool _isFleeingAnomaly;
    private bool _isDisguisedAsHuman;
    private bool _canDisguiseAsHuman;
    private int _disguisedAliasNumber = 1;
    private bool _hasBeenScannedByCamera;
    private bool _scanConfirmedHuman;
    private float _glitchTwitchTimer;
    private float _glitchNextCooldown = 3.5f;
    private string _disguisedGreetingLine = "";
    private string _disguisedGreetingEn = "";
    private string _disguisedWaitingLine = "";
    private string _disguisedWaitingEn = "";

    private readonly List<Vector3> _waypoints = new List<Vector3>();
    private int _currentWaypointIndex;
    private readonly List<Bounds> _obstacleBounds = new List<Bounds>();

    private Transform _penjualTransform;
    private Transform _gerobakTransform;
    private SateTorchController _sateController;
    private Transform _environmentRoot;

    private float _characterHeight = 164f;
    private float _feetOffsetFromRoot = 0f;
    private float _currentWalkSpeed;
    private float _walkSpeedVelocity;
    private float _walkPhase;
    private float _walkWeight;
    private float _walkWeightVelocity;
    private float _sitWeight;
    private float _sitWeightVelocity;
    private float _stateTimer;
    private float _seatedWaitTimer;
    private float _waitingPoolCooldown;
    private float _receivePulseTimer;
    private float _orderEffectPulseTimer;
    private string _orderEffectTitle = "";
    private string _orderEffectSubtitle = "";
    private Color _orderEffectColor = new Color(1f, 0.75f, 0.18f, 1f);

    private GameObject _heldSateProp;
    private AudioSource _footstepAudio;
    private Camera _cachedMainCamera;
    private static AudioSource _sharedCoinAudioSource;

    private Camera GetCachedMainCamera()
    {
        if (_cachedMainCamera == null || !_cachedMainCamera.isActiveAndEnabled)
            _cachedMainCamera = Camera.main;
        return _cachedMainCamera;
    }
    private static AudioClip _sharedCoinClip;
    private bool _bonesInitialized;

    private static int _totalPortionsSoldAllBuyers;
    private static int _totalMoneyEarnedAllBuyers;
    private static string _sharedBannerText = "";
    private static float _sharedBannerTimer;
    private static Color _sharedBannerColor = new Color(0.15f, 0.65f, 0.30f, 0.94f);

    private static readonly Dictionary<PembeliController, Rect> ActiveBubbleRectsThisFrame = new Dictionary<PembeliController, Rect>();
    private static int _lastBubbleClearFrame = -1;

    private static Texture2D _whiteTex;
    private static PembeliController _primaryHudOwner;
    private static readonly List<PembeliController> AllActiveControllers = new List<PembeliController>();

    public static PembeliController Instance => GetFrontActiveBuyer() ?? _primaryHudOwner;
    public static int TotalPortionsSold => _totalPortionsSoldAllBuyers;
    public static int TotalMoneyEarned => _totalMoneyEarnedAllBuyers;

    public static void ResetAllSalesAndScoreStats()
    {
        _totalPortionsSoldAllBuyers = 0;
        _totalMoneyEarnedAllBuyers = 0;
    }

    public BuyerState CurrentState => _state;
    public int BuyerNumber => buyerNumber;
    public int DisplayBuyerNumber => _isDisguisedAsHuman ? _disguisedAliasNumber : buyerNumber;
    public int OrderedSkewerCount => orderedSkewerCount;
    public bool IsAnomaly => isAnomaly;
    public bool IsDisguisedAsHuman => isAnomaly && _isDisguisedAsHuman;
    public bool IsOvertThreatAnomaly => isAnomaly && !_isDisguisedAsHuman && IsAnomalyApproachingOrAtGerobak;
    public bool HasBeenScannedByCamera => _hasBeenScannedByCamera;
    public bool IsScanConfirmedHuman => _scanConfirmedHuman;

    public bool IsReadyInWaitingPool => _state == BuyerState.WaitingToArrive && _waitingPoolCooldown <= 0f;
    public bool IsVisibleInScene => _state != BuyerState.WaitingToArrive;

    public bool IsActiveInGerobakFlow =>
        _state == BuyerState.WalkingToGerobak ||
        _state == BuyerState.QueuedNearGerobak ||
        _state == BuyerState.GreetingAndOrdering ||
        _state == BuyerState.WaitingForSate;

    public bool IsUsingGerobakQueueSlot =>
        _state == BuyerState.WalkingToGerobak ||
        _state == BuyerState.QueuedNearGerobak ||
        _state == BuyerState.GreetingAndOrdering ||
        _state == BuyerState.WaitingForSate ||
        _state == BuyerState.OrderCompleted;

    public bool IsSittingOrWalkingToChair =>
        _state == BuyerState.WalkingToChairToEat ||
        _state == BuyerState.SittingAndEating;

    public bool IsAnomalyApproachingOrAtGerobak =>
        isAnomaly &&
        (_state == BuyerState.WalkingToGerobak ||
         _state == BuyerState.QueuedNearGerobak ||
         _state == BuyerState.GreetingAndOrdering ||
         _state == BuyerState.WaitingForSate);

    public void ConfigureVisitorIdentity(int number, bool isAnomalyVisitor)
    {
        buyerNumber = number;
        isAnomaly = isAnomalyVisitor;
    }

    public void ConfigureDisguisedAnomalyCapability(int visualAliasNumber)
    {
        isAnomaly = true;
        _canDisguiseAsHuman = true;
        _disguisedAliasNumber = Mathf.Clamp(visualAliasNumber, 1, 5);
    }

    public void SetCustomSpawnPosition(Vector3 worldSpawnPos)
    {
        _initialPosition = worldSpawnPos;
        _initialRotation = transform.rotation;
        _hasSavedInitialTransform = true;
        transform.position = worldSpawnPos;
        SnapToGroundImmediate();
        _initialPosition = transform.position;
    }

    private void Awake()
    {
        if (!AllActiveControllers.Contains(this))
            AllActiveControllers.Add(this);

        if (_primaryHudOwner == null)
            _primaryHudOwner = this;

        AutoInferIdentityFromName();

        PenjualController wrongPc = GetComponent<PenjualController>();
        if (wrongPc != null)
            wrongPc.enabled = false;

        CharacterHandAnimator handAnim = GetComponent<CharacterHandAnimator>();
        if (handAnim != null)
            handAnim.enabled = false;

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null)
            cc.enabled = false;

        MeasureCharacterDimensions();
        CacheBones();
        SetupFootstepAudio();
    }

    private void OnDestroy()
    {
        AllActiveControllers.Remove(this);
        if (_primaryHudOwner == this)
        {
            _primaryHudOwner = AllActiveControllers.Count > 0 ? AllActiveControllers[0] : null;
        }
    }

    private void AutoInferIdentityFromName()
    {
        string lower = gameObject.name.ToLowerInvariant();
        if (lower.Contains("anomali") || lower.Contains("hantu") || lower.Contains("monster") ||
            lower.Contains("killer") || lower.Contains("pocong") || lower.Contains("kuntilanak"))
        {
            isAnomaly = true;
            buyerNumber = 99;
        }
        else if (lower.Contains("2"))
        {
            buyerNumber = 2;
            isAnomaly = false;
        }
        else if (lower.Contains("3"))
        {
            buyerNumber = 3;
            isAnomaly = false;
        }
        else if (lower.Contains("1"))
        {
            buyerNumber = 1;
            isAnomaly = false;
        }
    }

    private void Start()
    {
        FindSceneReferences();
        SnapToGroundImmediate();

        if (!_hasSavedInitialTransform)
        {
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _hasSavedInitialTransform = true;
        }

        // Pastikan sistem kedatangan random, efek detak jantung, kontrol duduk, dan kamera selalu aktif.
        if (AnomalyCameraAndSeatSystem.Instance == null)
        {
            GameObject sysHost = _gerobakTransform != null ? _gerobakTransform.gameObject : gameObject;
            if (sysHost.GetComponent<AnomalyCameraAndSeatSystem>() == null)
            {
                sysHost.AddComponent<AnomalyCameraAndSeatSystem>();
            }
        }

        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem.Instance.RegisterVisitor(this);
        }
    }

    public static PembeliController GetFrontActiveBuyer()
    {
        for (int i = 0; i < AllActiveControllers.Count; i++)
        {
            PembeliController c = AllActiveControllers[i];
            if (c != null && (!c.isAnomaly || c.IsDisguisedAsHuman) &&
                (c._state == BuyerState.GreetingAndOrdering || c._state == BuyerState.WaitingForSate))
            {
                return c;
            }
        }

        for (int i = 0; i < AllActiveControllers.Count; i++)
        {
            PembeliController c = AllActiveControllers[i];
            if (c != null && c.IsVisibleInScene)
                return c;
        }

        return null;
    }

    public Vector3 GetHeadOrChestWorldPosition()
    {
        if (_head != null && _head.bone != null)
            return _head.bone.position;
        if (_spine2 != null && _spine2.bone != null)
            return _spine2.bone.position;
        return transform.position + Vector3.up * (_characterHeight * 0.72f);
    }

    public void PutInWaitingPool(float cooldownSeconds = 0.2f)
    {
        if (_heldSateProp != null)
            Destroy(_heldSateProp);

        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem.Instance.LeaveGerobakQueue(this);
            AnomalyCameraAndSeatSystem.Instance.ReleaseChair(this);
        }

        _state = BuyerState.WaitingToArrive;
        _waitingPoolCooldown = cooldownSeconds;
        _currentWalkSpeed = 0f;
        _seatedWaitTimer = 0f;
        _isFleeingAnomaly = false;
        if (_footstepAudio != null && _footstepAudio.isPlaying)
            _footstepAudio.Stop();
        _isDisguisedAsHuman = false;
        _hasBeenScannedByCamera = false;
        _scanConfirmedHuman = false;
        _glitchTwitchTimer = 0f;

        Vector3 spawnPos = GetRandomizedRoadSpawnPosition();
        transform.position = spawnPos;
        SetRenderersVisible(false);
    }

    public void DispatchToGerobakNow()
    {
        if (_heldSateProp != null)
            Destroy(_heldSateProp);

        SetRenderersVisible(true);

        Vector3 spawnPos = GetRandomizedRoadSpawnPosition();
        transform.position = spawnPos;
        SnapToGroundImmediate();

        orderedSkewerCount = Random.Range(2, 4); // Random pesan 2 atau 3 tusuk sate
        _willSitToEatAfterOrder = Random.value < 0.52f; // Random mau duduk makan di kursi atau langsung pulang
        _isFleeingAnomaly = false;
        _hasBeenScannedByCamera = false;
        _scanConfirmedHuman = false;
        _isDisguisedAsHuman = isAnomaly && _canDisguiseAsHuman;
        SetupDisguiseCluesForCurrentLevel();
        _currentWalkSpeed = 0f;
        _walkSpeedVelocity = 0f;
        _stateTimer = 0f;
        _seatedWaitTimer = 0f;

        _walkAwayLastProgressPos = spawnPos;
        _walkAwayStuckTimer = 0f;
        _walkAwayBypassAvoidanceTimer = 0f;
        _gerobakLastProgressPos = spawnPos;
        _gerobakStuckTimer = 0f;
        _gerobakBypassAvoidanceTimer = 0f;
        _actualWorldSpeedXZ = 0f;

        CalculatePathToGerobak();
        _state = BuyerState.WalkingToGerobak;

        if (!isAnomaly || _isDisguisedAsHuman)
        {
            ShowSharedBanner(
                GameLocalization.L(
                    "Pelanggan datang menuju gerobak sate.",
                    "A customer is approaching the satay stall."),
                new Color(0.18f, 0.55f, 0.85f, 0.92f),
                2.0f
            );
        }
    }

    private void SetupDisguiseCluesForCurrentLevel()
    {
        if (!isAnomaly || !_isDisguisedAsHuman)
        {
            _disguisedGreetingLine = "";
            _disguisedGreetingEn = "";
            _disguisedWaitingLine = "";
            _disguisedWaitingEn = "";
            return;
        }

        WarungLevelConfig cfg = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.CurrentLevelConfig
            : GameSaveManager.GetLevelConfig(1);

        _glitchTwitchTimer = 0f;
        float freq = Mathf.Max(0.2f, cfg.anomalyClueFrequency);
        _glitchNextCooldown = Random.Range(2.4f, 4.6f) / freq;

        bool useSpeechTell = Random.value < cfg.speechTellChance;
        if (useSpeechTell)
        {
            if (cfg.levelNumber <= 1)
            {
                string[] level1Id =
                {
                    $"\"B-bang... sate {orderedSkewerCount} tusuk... jangan dinyalakan lampunya.\"",
                    $"\"Saya pesan {orderedSkewerCount} tusuk... dagingnya masih berdetak?\"",
                    $"\"Bang, {orderedSkewerCount} tusuk ya... kursi di belakang terasa dingin.\""
                };
                string[] level1En =
                {
                    $"\"S-sir... {orderedSkewerCount} skewers... please turn off that light.\"",
                    $"\"I'll take {orderedSkewerCount} skewers... is the meat still beating?\"",
                    $"\"Make it {orderedSkewerCount} skewers... that chair behind feels cold.\""
                };
                int pick = Random.Range(0, level1Id.Length);
                _disguisedGreetingLine = level1Id[pick];
                _disguisedGreetingEn = level1En[pick];
                _disguisedWaitingLine = "\"Saya tidak suka dilihat kamera itu, Bang...\"";
                _disguisedWaitingEn = "\"I don't like that camera pointing at me...\"";
            }
            else if (cfg.levelNumber == 2)
            {
                int wrongNum = orderedSkewerCount == 3 ? 2 : 3;
                string[] level2Id =
                {
                    $"\"Pesan {wrongNum} tusuk... eh maaf, {orderedSkewerCount} tusuk maksudnya.\"",
                    $"\"Bang, {orderedSkewerCount} tusuk ya... jam segini biasanya sepi.\"",
                    $"\"Beli {orderedSkewerCount} tusuk, Bang. Jangan lama-lama menoleh ke saya.\""
                };
                string[] level2En =
                {
                    $"\"Give me {wrongNum} skewers... sorry, I meant {orderedSkewerCount} skewers.\"",
                    $"\"I'll take {orderedSkewerCount} skewers... it's usually quiet this late.\"",
                    $"\"{orderedSkewerCount} skewers, please. Stop staring at my face.\""
                };
                int pick = Random.Range(0, level2Id.Length);
                _disguisedGreetingLine = level2Id[pick];
                _disguisedGreetingEn = level2En[pick];
                _disguisedWaitingLine = "\"Aroma asapnya agak berbeda malam ini...\"";
                _disguisedWaitingEn = "\"The smoke smells strangely sweet tonight...\"";
            }
            else
            {
                string[] level3Id =
                {
                    $"\"Bang, beli satenya {orderedSkewerCount} tusuk ya.\"",
                    $"\"Pesan {orderedSkewerCount} tusuk sate, Bang. Saya tunggu di depan.\"",
                    $"\"Satenya {orderedSkewerCount} tusuk ya, Bang. Tolong cepat sedikit.\""
                };
                string[] level3En =
                {
                    $"\"Hi, {orderedSkewerCount} skewers please.\"",
                    $"\"I'd like {orderedSkewerCount} skewers. Waiting right here.\"",
                    $"\"{orderedSkewerCount} skewers, please. Hurry up a bit.\""
                };
                int pick = Random.Range(0, level3Id.Length);
                _disguisedGreetingLine = level3Id[pick];
                _disguisedGreetingEn = level3En[pick];
                _disguisedWaitingLine = $"\"Saya tunggu {orderedSkewerCount} tusuk satenya ya Bang.\"";
                _disguisedWaitingEn = $"\"Waiting on those {orderedSkewerCount} skewers.\"";
            }
        }
        else
        {
            _disguisedGreetingLine = $"\"Bang, beli satenya {orderedSkewerCount} tusuk ya!\"";
            _disguisedGreetingEn = $"\"{orderedSkewerCount} satay skewers, please!\"";
            _disguisedWaitingLine = $"\"Saya tunggu {orderedSkewerCount} tusuk satenya ya Bang!\"";
            _disguisedWaitingEn = $"\"Waiting for my {orderedSkewerCount} skewers!\"";
        }
    }

    public void MarkScannedByCamera(bool confirmedHuman)
    {
        _hasBeenScannedByCamera = true;
        _scanConfirmedHuman = confirmedHuman;
        if (!confirmedHuman && _isDisguisedAsHuman)
        {
            _isDisguisedAsHuman = false;
        }
    }

    public void FleeFromFalseAccusation()
    {
        _isFleeingAnomaly = true;
        BeginWalkingAwayFromGerobak();
    }

    public void FleeScaredByAnomaly()
    {
        if (isAnomaly)
            return;

        BeginWalkingAwayFromGerobak();
    }

    public void ForceConvertToOvertThreatInPlace()
    {
        _isDisguisedAsHuman = false;
        _state = BuyerState.GreetingAndOrdering;
        _stateTimer = 0f;
        _seatedWaitTimer = 0f;
    }

    private void RevealDisguiseFromPatienceTimeout()
    {
        if (!_isDisguisedAsHuman)
            return;

        _isDisguisedAsHuman = false;
        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem.Instance.OnDisguisedAnomalyDroppedDisguise(this);
        }
        else
        {
            _state = BuyerState.GreetingAndOrdering;
            _stateTimer = 0f;
            _seatedWaitTimer = 0f;
        }
    }

    private Vector3 GetRandomizedRoadSpawnPosition()
    {
        // Posisi awal di area jalan sesuai gambar, diberi variasi random kecil agar tiap kedatangan terasa alami
        Vector3 basePos = _hasSavedInitialTransform ? _initialPosition : new Vector3(-2520f, 220.4f, -1050f);
        if (basePos.x > -2420f)
        {
            basePos.x = -2520f;
        }

        float offsetX = Random.Range(-180f, 60f) - (buyerNumber == 2 ? 95f : (buyerNumber == 3 ? 175f : 0f));
        float offsetZ = Random.Range(-45f, 45f);
        Vector3 candidate = new Vector3(basePos.x + offsetX, basePos.y, basePos.z + offsetZ);
        candidate.y = SampleGroundY(candidate, basePos.y + _feetOffsetFromRoot) - _feetOffsetFromRoot;
        return candidate;
    }

    private void SetRenderersVisible(bool visible)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = visible;
        }
    }

    public void MeasureCharacterDimensions()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;

        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer)
                continue;
            minY = Mathf.Min(minY, r.bounds.min.y);
            maxY = Mathf.Max(maxY, r.bounds.max.y);
        }

        if (!float.IsInfinity(minY) && !float.IsNegativeInfinity(maxY) && maxY > minY + 0.1f)
        {
            _characterHeight = Mathf.Max(1.5f, maxY - minY);
            _feetOffsetFromRoot = Mathf.Clamp(minY - transform.position.y, -_characterHeight * 0.2f, _characterHeight * 0.2f);
        }
        else
        {
            _characterHeight = Mathf.Max(1.8f, Mathf.Abs(transform.lossyScale.y) * 1.9f);
            _feetOffsetFromRoot = 0f;
        }
    }

    private void FindSceneReferences()
    {
        GameObject envObj = GameObject.Find("Stadium") ?? GameObject.Find("scene");
        if (envObj != null)
            _environmentRoot = envObj.transform;

        PenjualController penjual = FindObjectOfType<PenjualController>();
        if (penjual != null && penjual.gameObject != gameObject)
        {
            _penjualTransform = penjual.transform;
        }
        else
        {
            GameObject penjualObj = GameObject.Find("Penjual");
            if (penjualObj != null && penjualObj != gameObject)
                _penjualTransform = penjualObj.transform;
        }

        _sateController = FindObjectOfType<SateTorchController>();

        if (_gerobakTransform == null)
        {
            GameObject gerobakObj = GameObject.Find("gerobak");
            if (gerobakObj != null)
            {
                _gerobakTransform = gerobakObj.transform;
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
    }

    public void CalculatePathToGerobak()
    {
        FindSceneReferences();
        RebuildObstacleBounds();

        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            _assignedQueueSlotIndex = AnomalyCameraAndSeatSystem.Instance.GetOrAssignGerobakQueueSlot(
                this,
                out _targetFrontOfGerobakPos,
                out _gerobakLookTarget
            );
            _targetFrontOfGerobakPos.y = SampleGroundY(_targetFrontOfGerobakPos, transform.position.y + _feetOffsetFromRoot);
        }
        else
        {
            Vector3 cartBasePos = new Vector3(-2132.94f, 217.0f, -1022.92f);
            Vector3 bulbPos = new Vector3(-2138.58f, 387.0f, -990.92f);

            if (_gerobakTransform != null)
            {
                Transform cartBody = FindChildRecursive(_gerobakTransform, "gerobak_mergetex");
                Transform bulb = FindChildRecursive(_gerobakTransform, "Cylinder.008");
                if (cartBody != null) cartBasePos = cartBody.position;
                if (bulb != null) bulbPos = bulb.position;
            }

            Vector3 windowCenterXZ = Vector3.Lerp(cartBasePos, bulbPos, 0.35f);
            Vector3 frontDir = _penjualTransform != null
                ? (windowCenterXZ - _penjualTransform.position)
                : new Vector3(-0.9848f, 0f, -0.1736f);
            frontDir.y = 0f;
            frontDir = frontDir.sqrMagnitude > 0.01f ? frontDir.normalized : new Vector3(-0.9848f, 0f, -0.1736f);

            _targetFrontOfGerobakPos = windowCenterXZ + frontDir * Mathf.Max(stoppingDistanceFromGerobak, _characterHeight * 0.72f);
            _targetFrontOfGerobakPos.y = SampleGroundY(_targetFrontOfGerobakPos, cartBasePos.y);
            _gerobakLookTarget = _penjualTransform != null ? _penjualTransform.position : windowCenterXZ;
            _assignedQueueSlotIndex = 0;
        }

        _waypoints.Clear();
        Vector3 startPos = transform.position;
        float distToTarget = Vector2.Distance(
            new Vector2(startPos.x, startPos.z),
            new Vector2(_targetFrontOfGerobakPos.x, _targetFrontOfGerobakPos.z)
        );

        if (distToTarget > 240f && startPos.x < _targetFrontOfGerobakPos.x - 140f)
        {
            float safeRoadZ = -992f;
            if (startPos.z < -1040f)
            {
                Vector3 wp1 = new Vector3(
                    Mathf.Lerp(startPos.x, _targetFrontOfGerobakPos.x, 0.38f),
                    startPos.y,
                    Mathf.Lerp(startPos.z, safeRoadZ, 0.75f)
                );
                wp1.y = SampleGroundY(wp1, startPos.y);
                _waypoints.Add(wp1);
            }
        }

        _waypoints.Add(_targetFrontOfGerobakPos);
        _currentWaypointIndex = 0;
    }

    private void RebuildObstacleBounds()
    {
        _obstacleBounds.Clear();
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (root == null || root == gameObject)
                continue;
            CollectObstacleBoundsRecursive(root.transform);
        }
    }

    private void CollectObstacleBoundsRecursive(Transform t)
    {
        if (t == null || t == transform)
            return;

        string lower = t.name.ToLowerInvariant();
        // Hanya daftarkan meja/kursi satuan sebagai obstacle, JANGAN masukkan rangka/atap tenda besar ("scene (1/2/4)")
        // agar pengunjung & anomali yang pergi lewat jalan tidak tertahan di depan tenda.
        bool isIndividualFurniture = lower.Contains("meja") || lower.Contains("kursi");
        if (isIndividualFurniture)
        {
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            if (mr != null && mr.enabled &&
                mr.bounds.size.sqrMagnitude > 1f &&
                mr.bounds.size.x < 210f &&
                mr.bounds.size.z < 210f)
            {
                _obstacleBounds.Add(mr.bounds);
            }
        }

        for (int i = 0; i < t.childCount; i++)
            CollectObstacleBoundsRecursive(t.GetChild(i));
    }

    private void CacheBones()
    {
        _leftFingers.Clear();
        _rightFingers.Clear();

        Transform hipsT = null, spineT = null, spine1T = null, spine2T = null, neckT = null, headT = null;
        Transform lShoulderT = null, lArmT = null, lForeArmT = null, lHandT = null;
        Transform rShoulderT = null, rArmT = null, rForeArmT = null, rHandT = null;
        Transform lUpLegT = null, lLegT = null, lFootT = null, lToeT = null;
        Transform rUpLegT = null, rLegT = null, rFootT = null, rToeT = null;

        Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allTransforms)
        {
            if (t == null || t == transform)
                continue;

            string n = t.name.ToLowerInvariant();
            if (n.Contains("_skin") || n.EndsWith("_end"))
                continue;

            if (n.EndsWith("hips") || n.EndsWith("pelvis"))
                hipsT = t;
            else if (n.EndsWith(":spine") || n == "spine")
                spineT = t;
            else if (n.EndsWith("spine1") || n.EndsWith("chest"))
                spine1T = t;
            else if (n.EndsWith("spine2") || n.EndsWith("upperchest"))
                spine2T = t;
            else if (n.EndsWith(":neck") || n == "neck")
                neckT = t;
            else if (n.EndsWith(":head") || n == "head")
                headT = t;
            else if (n.EndsWith("leftshoulder") || n.EndsWith("l_clavicle") || n.EndsWith("shoulder.l"))
                lShoulderT = t;
            else if (n.EndsWith("leftarm") || n.EndsWith("l_upperarm") || n.EndsWith("upper_arm.l"))
                lArmT = t;
            else if (n.EndsWith("leftforearm") || n.EndsWith("l_forearm") || n.EndsWith("forearm.l"))
                lForeArmT = t;
            else if (n.EndsWith("lefthand") || n.EndsWith("l_hand") || n.EndsWith("hand.l"))
                lHandT = t;
            else if (n.EndsWith("rightshoulder") || n.EndsWith("r_clavicle") || n.EndsWith("shoulder.r"))
                rShoulderT = t;
            else if (n.EndsWith("rightarm") || n.EndsWith("r_upperarm") || n.EndsWith("upper_arm.r"))
                rArmT = t;
            else if (n.EndsWith("rightforearm") || n.EndsWith("r_forearm") || n.EndsWith("forearm.r"))
                rForeArmT = t;
            else if (n.EndsWith("righthand") || n.EndsWith("r_hand") || n.EndsWith("hand.r"))
                rHandT = t;
            else if (n.EndsWith("leftupleg") || n.EndsWith("l_thigh") || n.EndsWith("thigh.l"))
                lUpLegT = t;
            else if (n.EndsWith("leftleg") || n.EndsWith("l_calf") || n.EndsWith("shin.l"))
                lLegT = t;
            else if (n.EndsWith("leftfoot") || n.EndsWith("l_foot") || n.EndsWith("foot.l"))
                lFootT = t;
            else if (n.EndsWith("lefttoebase") || n.EndsWith("l_toe") || n.EndsWith("toe.l"))
                lToeT = t;
            else if (n.EndsWith("rightupleg") || n.EndsWith("r_thigh") || n.EndsWith("thigh.r"))
                rUpLegT = t;
            else if (n.EndsWith("rightleg") || n.EndsWith("r_calf") || n.EndsWith("shin.r"))
                rLegT = t;
            else if (n.EndsWith("rightfoot") || n.EndsWith("r_foot") || n.EndsWith("foot.r"))
                rFootT = t;
            else if (n.EndsWith("righttoebase") || n.EndsWith("r_toe") || n.EndsWith("toe.r"))
                rToeT = t;
        }

        RelaxArmFromTPoseIfNeeded(lArmT, lForeArmT, isLeft: true);
        RelaxArmFromTPoseIfNeeded(rArmT, rForeArmT, isLeft: false);

        _hips = CreateBoneState(hipsT);
        if (_hips != null && _hips.bone != null)
        {
            Transform hipsParent = _hips.bone.parent != null ? _hips.bone.parent : transform;
            _charToHipsParent = Quaternion.Inverse(hipsParent.rotation) * transform.rotation;
            _hipsLocalHeight = Mathf.Max(0.01f, _hips.bone.localPosition.magnitude);
        }

        _spine = CreateBoneState(spineT);
        _spine1 = CreateBoneState(spine1T);
        _spine2 = CreateBoneState(spine2T);
        _neck = CreateBoneState(neckT);
        _head = CreateBoneState(headT);

        _leftShoulder = CreateBoneState(lShoulderT);
        _leftArm = CreateBoneState(lArmT);
        _leftForeArm = CreateBoneState(lForeArmT);
        _leftHand = CreateBoneState(lHandT);

        _rightShoulder = CreateBoneState(rShoulderT);
        _rightArm = CreateBoneState(rArmT);
        _rightForeArm = CreateBoneState(rForeArmT);
        _rightHand = CreateBoneState(rHandT);

        _leftUpLeg = CreateBoneState(lUpLegT);
        _leftLeg = CreateBoneState(lLegT);
        _leftFoot = CreateBoneState(lFootT);
        _leftToe = CreateBoneState(lToeT);

        _rightUpLeg = CreateBoneState(rUpLegT);
        _rightLeg = CreateBoneState(rLegT);
        _rightFoot = CreateBoneState(rFootT);
        _rightToe = CreateBoneState(rToeT);

        foreach (Transform t in allTransforms)
        {
            if (t == null)
                continue;
            string n = t.name.ToLowerInvariant();
            if (n.EndsWith("4") || n.EndsWith("_end"))
                continue;

            bool isFinger = n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky");
            if (!isFinger)
                continue;

            if (n.Contains("lefthand"))
                _leftFingers.Add(CreateBoneState(t, GetFingerPhase(n)));
            else if (n.Contains("righthand"))
                _rightFingers.Add(CreateBoneState(t, GetFingerPhase(n)));
        }

        _bonesInitialized = _leftUpLeg != null || _rightUpLeg != null || _leftArm != null || _rightArm != null;
    }

    private void RelaxArmFromTPoseIfNeeded(Transform upperArm, Transform foreArm, bool isLeft)
    {
        if (upperArm == null || foreArm == null)
            return;

        Vector3 currentDir = foreArm.position - upperArm.position;
        if (currentDir.sqrMagnitude < 0.0001f)
            return;
        currentDir.Normalize();

        Vector3 downDir = -transform.up;
        float angleFromDown = Vector3.Angle(currentDir, downDir);

        if (angleFromDown > 20f)
        {
            float sideSign = isLeft ? -1f : 1f;
            Vector3 desiredDir = (-transform.up * 0.968f + transform.right * (sideSign * 0.245f) - transform.forward * 0.02f).normalized;
            Quaternion adjust = Quaternion.FromToRotation(currentDir, desiredDir);
            upperArm.rotation = adjust * upperArm.rotation;
        }
    }

    private BoneState CreateBoneState(Transform bone, float phaseOffset = 0f)
    {
        if (bone == null)
            return null;

        Quaternion charToBone = Quaternion.Inverse(bone.rotation) * transform.rotation;
        return new BoneState
        {
            bone = bone,
            baseLocalRotation = bone.localRotation,
            currentLocalRotation = bone.localRotation,
            baseLocalPosition = bone.localPosition,
            localCharRight = (charToBone * Vector3.right).normalized,
            localCharUp = (charToBone * Vector3.up).normalized,
            localCharForward = (charToBone * Vector3.forward).normalized,
            phaseOffset = phaseOffset
        };
    }

    private static float GetFingerPhase(string lowerName)
    {
        float jointOffset = 0f;
        if (lowerName.EndsWith("2")) jointOffset = 0.25f;
        else if (lowerName.EndsWith("3")) jointOffset = 0.50f;

        if (lowerName.Contains("thumb")) return 0.0f + jointOffset;
        if (lowerName.Contains("index")) return 0.4f + jointOffset;
        if (lowerName.Contains("middle")) return 0.8f + jointOffset;
        if (lowerName.Contains("ring")) return 1.2f + jointOffset;
        return 1.6f + jointOffset;
    }

    private void SetupFootstepAudio()
    {
        _footstepAudio = GetComponent<AudioSource>();
        if (_footstepAudio == null)
        {
            _footstepAudio = gameObject.AddComponent<AudioSource>();
        }

        _footstepAudio.loop = true;
        _footstepAudio.playOnAwake = false;
        _footstepAudio.spatialBlend = 0.75f;
        _footstepAudio.minDistance = 80f;
        _footstepAudio.maxDistance = 1200f;
        _footstepAudio.volume = 0.52f;

        if (_footstepAudio.clip == null)
        {
            AudioSource[] allAudio = FindObjectsOfType<AudioSource>(true);
            foreach (AudioSource src in allAudio)
            {
                if (src != null && src.clip != null && src.clip.name.ToLowerInvariant().Contains("footstep"))
                {
                    _footstepAudio.clip = src.clip;
                    break;
                }
            }
        }

        EnsureCoinSoundLoaded();
    }

    private void EnsureCoinSoundLoaded()
    {
        if (coinSoundClip != null && _sharedCoinClip == null)
        {
            _sharedCoinClip = coinSoundClip;
        }

#if UNITY_EDITOR
        if (_sharedCoinClip == null)
        {
            _sharedCoinClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sound/coin.mp3")
                           ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/coin.mp3")
                           ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/karakter/hantu/sound/coin.mp3");
            if (_sharedCoinClip == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("coin t:AudioClip");
                if (guids.Length > 0)
                    _sharedCoinClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }
#endif

        if (_sharedCoinClip == null)
        {
            _sharedCoinClip = Resources.Load<AudioClip>("Sounds/coin") ?? Resources.Load<AudioClip>("coin");
        }

        if (_sharedCoinClip == null)
        {
            AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
            foreach (AudioClip c in loadedClips)
            {
                if (c != null && c.name.ToLowerInvariant().Contains("coin"))
                {
                    _sharedCoinClip = c;
                    break;
                }
            }
        }

        if (_sharedCoinClip != null && _sharedCoinClip.loadState == AudioDataLoadState.Unloaded)
        {
            _sharedCoinClip.LoadAudioData();
        }

        if (coinSoundClip == null && _sharedCoinClip != null)
        {
            coinSoundClip = _sharedCoinClip;
        }
    }

    private void PlayCoinEarnedSound()
    {
        EnsureCoinSoundLoaded();
        AudioClip clipToPlay = coinSoundClip != null ? coinSoundClip : _sharedCoinClip;
        if (clipToPlay == null)
            return;

        if (_sharedCoinAudioSource == null)
        {
            GameObject host = AnomalyCameraAndSeatSystem.Instance != null
                ? AnomalyCameraAndSeatSystem.Instance.gameObject
                : gameObject;
            _sharedCoinAudioSource = host.AddComponent<AudioSource>();
            _sharedCoinAudioSource.playOnAwake = false;
            _sharedCoinAudioSource.loop = false;
            _sharedCoinAudioSource.spatialBlend = 0f;
        }

        _sharedCoinAudioSource.PlayOneShot(clipToPlay, coinSoundVolume);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (AnomalyCameraAndSeatSystem.Instance != null &&
            (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
             AnomalyCameraAndSeatSystem.Instance.IsPaused ||
             AnomalyCameraAndSeatSystem.Instance.IsEndingActive))
        {
            return;
        }

        _stateTimer += dt;

        if (_primaryHudOwner == this && _sharedBannerTimer > 0f)
            _sharedBannerTimer -= dt;

        if (_receivePulseTimer > 0f)
            _receivePulseTimer -= dt;

        if (_orderEffectPulseTimer > 0f)
            _orderEffectPulseTimer -= dt;

        if (_isDisguisedAsHuman && IsVisibleInScene)
        {
            if (_glitchTwitchTimer > 0f)
            {
                _glitchTwitchTimer -= dt;
            }
            else
            {
                _glitchNextCooldown -= dt;
                if (_glitchNextCooldown <= 0f)
                {
                    WarungLevelConfig cfg = AnomalyCameraAndSeatSystem.Instance != null
                        ? AnomalyCameraAndSeatSystem.Instance.CurrentLevelConfig
                        : GameSaveManager.GetLevelConfig(1);
                    float freq = Mathf.Max(0.2f, cfg.anomalyClueFrequency);
                    _glitchTwitchTimer = Mathf.Lerp(0.10f, 0.22f, Mathf.Clamp01(freq));
                    _glitchNextCooldown = Random.Range(2.4f, 4.8f) / freq;
                }
            }
        }

        Vector3 posBeforeUpdate = transform.position;
        switch (_state)
        {
            case BuyerState.WaitingToArrive:
                if (_waitingPoolCooldown > 0f)
                    _waitingPoolCooldown -= dt;
                break;

            case BuyerState.WalkingToGerobak:
                UpdateWalkingToGerobak(dt);
                break;

            case BuyerState.QueuedNearGerobak:
                UpdateQueuedNearGerobak(dt);
                break;

            case BuyerState.GreetingAndOrdering:
                UpdateGreetingAndOrdering(dt);
                break;

            case BuyerState.WaitingForSate:
                UpdateWaitingForSate(dt);
                break;

            case BuyerState.OrderCompleted:
                UpdateOrderCompleted(dt);
                break;

            case BuyerState.WalkingToChairToEat:
                UpdateWalkingToChairToEat(dt);
                break;

            case BuyerState.SittingAndEating:
                UpdateSittingAndEating(dt);
                break;

            case BuyerState.WalkingAway:
                UpdateWalkingAway(dt);
                break;
        }

        float movedThisFrameXZ = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(posBeforeUpdate.x, posBeforeUpdate.z)
        );
        float instantSpeed = dt > 0.0001f ? (movedThisFrameXZ / dt) : 0f;
        _actualWorldSpeedXZ = Mathf.Lerp(_actualWorldSpeedXZ, instantSpeed, 1f - Mathf.Exp(-14f * Mathf.Max(0.0001f, dt)));

        UpdateFootstepSound();
    }

    private void UpdateWalkingToGerobak(float dt)
    {
        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            _assignedQueueSlotIndex = AnomalyCameraAndSeatSystem.Instance.GetOrAssignGerobakQueueSlot(
                this,
                out Vector3 dynamicSlotPos,
                out _gerobakLookTarget
            );
            dynamicSlotPos.y = SampleGroundY(dynamicSlotPos, transform.position.y + _feetOffsetFromRoot);
            _targetFrontOfGerobakPos = dynamicSlotPos;
            if (_waypoints.Count > 0)
            {
                _waypoints[_waypoints.Count - 1] = _targetFrontOfGerobakPos;
            }
        }

        if (_waypoints.Count == 0)
        {
            _gerobakLastProgressPos = transform.position;
            _gerobakStuckTimer = 0f;
            _gerobakBypassAvoidanceTimer = 0f;
            CalculatePathToGerobak();
            if (_waypoints.Count == 0)
                return;
        }

        Vector3 currentPos = transform.position;
        Vector3 targetWp = _waypoints[Mathf.Clamp(_currentWaypointIndex, 0, _waypoints.Count - 1)];

        Vector3 toWp = targetWp - currentPos;
        toWp.y = 0f;
        float distToWp = toWp.magnitude;

        bool isFinalWaypoint = _currentWaypointIndex >= _waypoints.Count - 1;
        float arrivalThreshold = isFinalWaypoint ? 18f : 44f;

        if (distToWp <= arrivalThreshold || (isFinalWaypoint && _stateTimer > 14f))
        {
            if (!isFinalWaypoint)
            {
                _currentWaypointIndex++;
                return;
            }

            _currentWalkSpeed = 0f;
            _stateTimer = 0f;

            if ((!isAnomaly || _isDisguisedAsHuman) && _assignedQueueSlotIndex > 0)
            {
                _state = BuyerState.QueuedNearGerobak;
            }
            else
            {
                _state = BuyerState.GreetingAndOrdering;
                if (!isAnomaly || _isDisguisedAsHuman)
                {
                    TriggerOrderScreenEffect(
                        GameLocalization.L("Pesanan Baru: Pelanggan", "New Order: Customer"),
                        GameLocalization.L($"Pesan Sate {orderedSkewerCount} Tusuk [Tekan F]", $"Order {orderedSkewerCount} Satay Skewers [Press F]"),
                        new Color(0.88f, 0.48f, 0.16f, 1f)
                    );
                }
            }
            return;
        }

        if (_gerobakBypassAvoidanceTimer > 0f)
            _gerobakBypassAvoidanceTimer -= dt;

        // Anti-stuck: jika gerakan nyata tertahan rintangan > 0.45 dtk, lewati repulsion sementara agar tidak jalan di tempat
        _gerobakStuckTimer += dt;
        if (_gerobakStuckTimer >= 0.45f)
        {
            float movedXZ = Vector2.Distance(
                new Vector2(currentPos.x, currentPos.z),
                new Vector2(_gerobakLastProgressPos.x, _gerobakLastProgressPos.z)
            );
            _gerobakLastProgressPos = currentPos;
            _gerobakStuckTimer = 0f;
            if (movedXZ < 10f)
            {
                _gerobakBypassAvoidanceTimer = 1.5f;
            }
        }

        bool useAvoidance = _gerobakBypassAvoidanceTimer <= 0f;
        MoveCharacterAlongDirection(toWp, distToWp, isFinalWaypoint, speedBoost: isAnomaly ? 0.92f : 1.0f, dt, avoidChairs: useAvoidance);
    }

    private void UpdateQueuedNearGerobak(float dt)
    {
        _currentWalkSpeed = Mathf.SmoothDamp(_currentWalkSpeed, 0f, ref _walkSpeedVelocity, 0.1f);
        FaceTowardsTarget(_gerobakLookTarget, dt);

        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            int newSlot = AnomalyCameraAndSeatSystem.Instance.GetOrAssignGerobakQueueSlot(
                this,
                out Vector3 slotPos,
                out _gerobakLookTarget
            );

            if (newSlot != _assignedQueueSlotIndex || Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(slotPos.x, slotPos.z)) > 24f)
            {
                _assignedQueueSlotIndex = newSlot;
                _targetFrontOfGerobakPos = slotPos;
                _waypoints.Clear();
                _waypoints.Add(_targetFrontOfGerobakPos);
                _currentWaypointIndex = 0;
                _state = BuyerState.WalkingToGerobak;
                _stateTimer = 0f;
            }
            else if (newSlot == 0)
            {
                _state = BuyerState.GreetingAndOrdering;
                _stateTimer = 0f;
                TriggerOrderScreenEffect(
                    GameLocalization.L("PESANAN BARU - PELANGGAN", "NEW ORDER - CUSTOMER"),
                    $"\"Bang, beli satenya {orderedSkewerCount} tusuk ya!\"  [Tekan F]",
                    new Color(1f, 0.72f, 0.16f, 1f)
                );
            }
        }
    }

    private void UpdateGreetingAndOrdering(float dt)
    {
        _currentWalkSpeed = Mathf.SmoothDamp(_currentWalkSpeed, 0f, ref _walkSpeedVelocity, 0.1f);
        FaceTowardsTarget(_penjualTransform != null ? _penjualTransform.position : _gerobakLookTarget, dt);

        if (isAnomaly && !_isDisguisedAsHuman)
        {
            // Opsi A + D: Anomali tidak pergi jika pemain tetap berdiri membiarkannya (terus menyerang sampai Game Over).
            // Hanya jika pemain duduk aman di kursi [E] selama 5.5 detik barulah anomali pergi (dan menakuti antrean jika tidak di-scan [C]).
            bool sellerSeated = AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsPlayerSeatedOnChair;
            if (sellerSeated)
            {
                _seatedWaitTimer += dt;
                if (_seatedWaitTimer >= 5.5f)
                {
                    if (AnomalyCameraAndSeatSystem.Instance != null)
                        AnomalyCameraAndSeatSystem.Instance.OnOvertAnomalyLeftWithoutPurge(this);
                    BeginWalkingAwayFromGerobak();
                }
            }
            else
            {
                _seatedWaitTimer = Mathf.Max(0f, _seatedWaitTimer - dt * 0.5f);
            }
            return;
        }

        if (_isDisguisedAsHuman && _stateTimer >= 22f)
        {
            RevealDisguiseFromPatienceTimeout();
            return;
        }

        if (_isDisguisedAsHuman && _stateTimer >= 26f)
        {
            RevealDisguiseFromPatienceTimeout();
            return;
        }

        if (_sateController == null)
            _sateController = FindObjectOfType<SateTorchController>();

        if (AnomalyCameraAndSeatSystem.Instance == null)
        {
            bool sellerAlreadyTookSate = _sateController != null && _sateController.TakenSateCount > 0;
            bool sellerAtCounter = IsPlayerWithinInteractionRange();
            if (sellerAtCounter && (Input.GetKeyDown(interactKey) || sellerAlreadyTookSate))
            {
                AcceptOrder();
            }
        }
    }

    private void UpdateWaitingForSate(float dt)
    {
        _currentWalkSpeed = Mathf.SmoothDamp(_currentWalkSpeed, 0f, ref _walkSpeedVelocity, 0.1f);
        FaceTowardsTarget(_penjualTransform != null ? _penjualTransform.position : _gerobakLookTarget, dt);

        if (_isDisguisedAsHuman && _stateTimer >= 26f)
        {
            RevealDisguiseFromPatienceTimeout();
            return;
        }

        if (_sateController == null)
            _sateController = FindObjectOfType<SateTorchController>();

        if (AnomalyCameraAndSeatSystem.Instance == null && Input.GetKeyDown(interactKey) && IsPlayerWithinInteractionRange())
        {
            ServeSateToBuyer();
        }
    }

    public bool IsPlayerAtCounterForOrder =>
        IsPlayerWithinInteractionRange() &&
        (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.WaitingForSate) &&
        (!isAnomaly || _isDisguisedAsHuman);

    private void UpdateOrderCompleted(float dt)
    {
        _currentWalkSpeed = Mathf.SmoothDamp(_currentWalkSpeed, 0f, ref _walkSpeedVelocity, 0.1f);
        FaceTowardsTarget(_penjualTransform != null ? _penjualTransform.position : _gerobakLookTarget, dt);

        // Setelah 1.4 detik menerima orderan sate, pembeli otomatis bergerak:
        // Random ~50% menuju ke kursi plastik untuk duduk makan, atau ~50% langsung berjalan pulang meninggalkan area gerobak
        if (_stateTimer >= 1.4f)
        {
            if (_willSitToEatAfterOrder &&
                AnomalyCameraAndSeatSystem.Instance != null &&
                AnomalyCameraAndSeatSystem.Instance.TryReserveChair(this, out _, out _reservedChairSeatPos, out _reservedTableLookTarget, out _reservedChairSeatTopY))
            {
                AnomalyCameraAndSeatSystem.Instance.LeaveGerobakQueue(this);
                _reservedChairSeatPos.y = SampleGroundY(_reservedChairSeatPos, transform.position.y + _feetOffsetFromRoot);
                _targetEatDuration = Random.Range(7.5f, 11.0f);
                _state = BuyerState.WalkingToChairToEat;
                _stateTimer = 0f;
            }
            else
            {
                BeginWalkingAwayFromGerobak();
            }
        }
    }

    private void UpdateWalkingToChairToEat(float dt)
    {
        Vector3 currentPos = transform.position;
        Vector3 toChair = _reservedChairSeatPos - currentPos;
        toChair.y = 0f;
        float dist = toChair.magnitude;

        if (dist <= 18f || _stateTimer > 6.5f)
        {
            _currentWalkSpeed = 0f;
            _preSitGroundPos = currentPos;
            _state = BuyerState.SittingAndEating;
            _stateTimer = 0f;
            return;
        }

        MoveCharacterAlongDirection(toChair, dist, isFinalDestination: true, speedBoost: 0.95f, dt, avoidChairs: false);
    }

    private void UpdateSittingAndEating(float dt)
    {
        _currentWalkSpeed = 0f;
        FaceTowardsTarget(_reservedTableLookTarget, dt);

        // Transisi posisi tubuh Pembeli secara smooth agar pinggul duduk tepat DI ATAS dudukan kursi plastik
        float seatedRootY = _reservedChairSeatTopY - (_characterHeight * 0.46f);
        Vector3 targetSeatRoot = new Vector3(_reservedChairSeatPos.x, seatedRootY, _reservedChairSeatPos.z);
        float smoothSitT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_sitWeight));
        transform.position = Vector3.Lerp(_preSitGroundPos, targetSeatRoot, smoothSitT);

        // Selesai makan di kursi -> berdiri perlahan dan berjalan pergi meninggalkan area gerobak
        if (_stateTimer >= _targetEatDuration)
        {
            if (AnomalyCameraAndSeatSystem.Instance != null)
            {
                AnomalyCameraAndSeatSystem.Instance.ReleaseChair(this);
            }
            BeginWalkingAwayFromGerobak();
        }
    }

    private void UpdateWalkingAway(float dt)
    {
        Vector3 currentPos = transform.position;
        Vector3 areaOrigin = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.CartWindowCenterWorld
            : new Vector3(-2132.94f, currentPos.y, -1022.92f);

        float distFromAreaXZ = Vector2.Distance(
            new Vector2(currentPos.x, currentPos.z),
            new Vector2(areaOrigin.x, areaOrigin.z)
        );

        // Begitu sudah melewati batas luar area warung & tenda, langsung hilangkan agar tidak berlama-lama di tepi jalan
        bool outsideWarungArea = distFromAreaXZ >= 560f || currentPos.x <= areaOrigin.x - 540f;
        if (outsideWarungArea || _stateTimer > 12f)
        {
            PutInWaitingPool(cooldownSeconds: Random.Range(2.5f, 5.5f));
            return;
        }

        Vector3 activeTarget = _exitWaypoints.Count > 0
            ? _exitWaypoints[Mathf.Clamp(_exitWaypointIndex, 0, _exitWaypoints.Count - 1)]
            : _exitTargetPos;

        Vector3 toTarget = activeTarget - currentPos;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        bool isFinalExit = _exitWaypoints.Count == 0 || _exitWaypointIndex >= _exitWaypoints.Count - 1;
        float reachRadius = isFinalExit ? 26f : 42f;
        if (dist <= reachRadius)
        {
            if (!isFinalExit)
            {
                _exitWaypointIndex++;
                return;
            }

            PutInWaitingPool(cooldownSeconds: Random.Range(2.5f, 5.5f));
            return;
        }

        if (_walkAwayBypassAvoidanceTimer > 0f)
            _walkAwayBypassAvoidanceTimer -= dt;

        // Anti-stuck: jika terhambat sudut rintangan > 0.45 detik, lewati repulsion sementara agar tidak pernah diam di depan tenda
        _walkAwayStuckTimer += dt;
        if (_walkAwayStuckTimer >= 0.45f)
        {
            float movedXZ = Vector2.Distance(
                new Vector2(currentPos.x, currentPos.z),
                new Vector2(_walkAwayLastProgressPos.x, _walkAwayLastProgressPos.z)
            );
            _walkAwayLastProgressPos = currentPos;
            _walkAwayStuckTimer = 0f;
            if (movedXZ < 10f)
            {
                _walkAwayBypassAvoidanceTimer = 1.6f;
            }
        }

        float speedBoost = _isFleeingAnomaly ? 1.55f : 1.05f;
        bool useAvoidance = _walkAwayBypassAvoidanceTimer <= 0f;
        MoveCharacterAlongDirection(toTarget, dist, isFinalDestination: false, speedBoost: speedBoost, dt, avoidChairs: useAvoidance);
    }

    private void MoveCharacterAlongDirection(
        Vector3 toTargetXZ,
        float distToTarget,
        bool isFinalDestination,
        float speedBoost,
        float dt,
        bool avoidChairs = true)
    {
        Vector3 currentPos = transform.position;
        Vector3 desiredDir = distToTarget > 0.001f ? (toTargetXZ / distToTarget) : transform.forward;

        Vector3 steerDir = desiredDir;
        if (avoidChairs && distToTarget > 32f)
        {
            Vector3 avoidance = ComputeObstacleAvoidance(currentPos, desiredDir);
            steerDir = desiredDir + avoidance * 0.95f;
            steerDir.y = 0f;
            if (steerDir.sqrMagnitude < 0.001f || Vector3.Dot(steerDir.normalized, desiredDir) < 0.2f)
            {
                // Jangan pernah membalik arah mundur (penyebab osilasi jalan di tempat); geser menyamping searah tujuan
                Vector3 tangent = Vector3.Cross(Vector3.up, desiredDir);
                if (Vector3.Dot(tangent, avoidance) < 0f)
                    tangent = -tangent;
                steerDir = (desiredDir * 0.45f + tangent * 0.89f).normalized;
            }
            else
            {
                steerDir.Normalize();
            }
        }

        float baseWalkSpeed = Mathf.Max(4.5f, _characterHeight * walkSpeedMultiplier * speedBoost);
        float slowDownRadius = Mathf.Max(20f, _characterHeight * 0.9f);
        float speedFactor = isFinalDestination
            ? Mathf.Clamp(distToTarget / slowDownRadius, 0.25f, 1f)
            : 1f;

        float targetSpeed = baseWalkSpeed * speedFactor;
        _currentWalkSpeed = Mathf.SmoothDamp(_currentWalkSpeed, targetSpeed, ref _walkSpeedVelocity, 0.14f);

        Vector3 stepXZ = steerDir * (_currentWalkSpeed * dt);
        if (isFinalDestination && stepXZ.magnitude > distToTarget)
        {
            stepXZ = toTargetXZ;
        }

        Vector3 nextPos = currentPos + stepXZ;
        float targetGroundY = SampleGroundY(nextPos, currentPos.y + _feetOffsetFromRoot) - _feetOffsetFromRoot;
        nextPos.y = Mathf.Lerp(currentPos.y, targetGroundY, 1f - Mathf.Exp(-14f * dt));

        transform.position = nextPos;

        if (steerDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(steerDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSmoothSpeed * dt));
        }
    }

    private Vector3 ComputeObstacleAvoidance(Vector3 currentPos, Vector3 desiredDir)
    {
        Vector3 totalRepulsion = Vector3.zero;
        float personalRadius = Mathf.Max(26f, _characterHeight * 0.26f);

        for (int i = 0; i < _obstacleBounds.Count; i++)
        {
            Bounds b = _obstacleBounds[i];
            Vector3 closest = b.ClosestPoint(new Vector3(currentPos.x, b.center.y, currentPos.z));
            Vector3 away = currentPos - closest;
            away.y = 0f;
            float dist = away.magnitude;

            if (dist < personalRadius && dist > 0.001f)
            {
                float strength = 1f - (dist / personalRadius);
                Vector3 pushDir = away.normalized;
                Vector3 side = Vector3.Cross(Vector3.up, desiredDir);
                if (Vector3.Dot(side, pushDir) < 0f)
                    side = -side;
                totalRepulsion += (pushDir * 0.65f + side * 0.65f).normalized * strength;
            }
        }

        return Vector3.ClampMagnitude(totalRepulsion, 0.85f);
    }

    public void AcceptOrder()
    {
        if (_state != BuyerState.GreetingAndOrdering || (isAnomaly && !_isDisguisedAsHuman))
            return;

        _state = BuyerState.WaitingForSate;
        _stateTimer = 0f;

        TriggerOrderScreenEffect(
            GameLocalization.L("Order Diterima: Pelanggan", "Order Accepted: Customer"),
            GameLocalization.L($"Siapkan {orderedSkewerCount} Tusuk Sate [F] lalu serahkan [F]", $"Prepare {orderedSkewerCount} Satay Skewers [F] and serve [F]"),
            new Color(0.88f, 0.48f, 0.16f, 1f)
        );
    }

    public void OnSellerPickedUpSate(int currentTakenCount)
    {
        if (isAnomaly && !_isDisguisedAsHuman)
            return;

        if (_state == BuyerState.GreetingAndOrdering)
        {
            _state = BuyerState.WaitingForSate;
            _stateTimer = 0f;
        }

        if (_state == BuyerState.WaitingForSate)
        {
            int readyCount = Mathf.Min(currentTakenCount, orderedSkewerCount);
            string prepText = readyCount >= orderedSkewerCount
                ? GameLocalization.L($"Sate lengkap ({readyCount}/{orderedSkewerCount}), tekan [F] untuk menyerahkan", $"Order ready ({readyCount}/{orderedSkewerCount}), press [F] to serve")
                : GameLocalization.L($"Sate terambil ({readyCount}/{orderedSkewerCount}), ambil sisanya dengan [F]", $"Picked up ({readyCount}/{orderedSkewerCount}), take more with [F]");
            ShowSharedBanner(
                GameLocalization.L($"{prepText} (Pelanggan)", $"{prepText} (Customer)"),
                new Color(0.16f, 0.68f, 0.30f, 0.94f),
                2.5f
            );
        }
    }

    public void ServeSateToBuyer()
    {
        if (isAnomaly && !_isDisguisedAsHuman)
            return;

        if (PlayerInventorySystem.Instance != null &&
            !PlayerInventorySystem.Instance.IsHoldingSlot(PlayerInventorySystem.SlotKind.SateMatang))
        {
            ShowSharedBanner(
                GameLocalization.L("Pegang Sate [1] terlebih dahulu untuk melayani!", "Hold Satay [1] first to serve!"),
                new Color(0.92f, 0.42f, 0.12f, 0.95f), 2.2f);
            return;
        }

        if (_isDisguisedAsHuman && _stateTimer >= 26f)
        {
            RevealDisguiseFromPatienceTimeout();
            return;
        }

        if (_sateController == null)
            _sateController = FindObjectOfType<SateTorchController>();

        GameObject sampleSkewer = null;
        if (_sateController != null)
        {
            if (!_sateController.TryConsumeTakenSateForBuyer(orderedSkewerCount, out sampleSkewer))
            {
                string prepHint = !_sateController.IsTorchOn
                    ? GameLocalization.L("Tekan [F] di panggangan untuk menyalakan bara!", "Press [F] at the grill to light the fire!")
                    : (!_sateController.IsSateCooked
                        ? GameLocalization.L("Tunggu sate matang selama 3 detik!", "Wait 3 seconds for satay to grill!")
                        : GameLocalization.L("Ambil sate matang di panggangan dengan [F] terlebih dahulu!", "Take cooked satay from the grill with [F] first!"));
                ShowSharedBanner(prepHint, new Color(0.92f, 0.42f, 0.12f, 0.95f), 2.4f);
                return;
            }
        }
        else
        {
            CharacterHandAnimator.TriggerGrabOnAll();
            PenjualController.TriggerHandActionOnPlayer();
        }

        // Jika ternyata pelanggan yang dilayani adalah ANOMALI MENYAMAR -> Jebakan terbongkar!
        if (isAnomaly && _isDisguisedAsHuman)
        {
            _isDisguisedAsHuman = false;
            if (AnomalyCameraAndSeatSystem.Instance != null)
            {
                AnomalyCameraAndSeatSystem.Instance.OnPlayerServedDisguisedAnomaly(this);
            }
            else
            {
                RepelAnomalyByCamera();
            }
            return;
        }

        AttachSatePropToBuyerHand(sampleSkewer);

        _totalPortionsSoldAllBuyers++;
        _totalMoneyEarnedAllBuyers += pricePerPortion;
        PlayCoinEarnedSound();
        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem.Instance.OnOrderServedAndScoreIncreased(pricePerPortion);
        }
        _receivePulseTimer = 1.8f;
        _state = BuyerState.OrderCompleted;
        _stateTimer = 0f;

        string nextActionLabel = _willSitToEatAfterOrder
            ? GameLocalization.L("Duduk Makan di Kursi", "Seated to Eat")
            : GameLocalization.L("Langsung Pulang", "Heading Home");

        TriggerOrderScreenEffect(
            GameLocalization.L($"Order Selesai (+Rp {pricePerPortion:N0})", $"Order Complete (+Rp {pricePerPortion:N0})"),
            GameLocalization.L($"Pelanggan menerima sate ({nextActionLabel})", $"Customer received satay ({nextActionLabel})"),
            new Color(0.24f, 0.62f, 0.39f, 1f)
        );
    }

    public void RepelAnomalyByCamera()
    {
        if (!isAnomaly)
            return;

        _isFleeingAnomaly = true;
        BeginWalkingAwayFromGerobak();
    }

    private void BeginWalkingAwayFromGerobak()
    {
        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            AnomalyCameraAndSeatSystem.Instance.LeaveGerobakQueue(this);
            AnomalyCameraAndSeatSystem.Instance.ReleaseChair(this);
        }

        Vector3 cartCenter = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.CartWindowCenterWorld
            : new Vector3(-2132.94f, transform.position.y, -1022.92f);

        _exitWaypoints.Clear();
        _exitWaypointIndex = 0;

        float safeRoadZ = -975f;
        // Jika berada dekat area tenda/gerobak (z < -1005), belok dulu ke jalur jalan terbuka agar tidak menembus tenda (-2496, -1129)
        if (transform.position.z < -1005f && transform.position.x > cartCenter.x - 420f)
        {
            float wpX = Mathf.Min(transform.position.x - 110f, cartCenter.x - 210f);
            Vector3 roadWp = new Vector3(wpX, transform.position.y, safeRoadZ);
            roadWp.y = SampleGroundY(roadWp, transform.position.y + _feetOffsetFromRoot) - _feetOffsetFromRoot;
            _exitWaypoints.Add(roadWp);
        }

        _exitTargetPos = new Vector3(
            cartCenter.x - Random.Range(560f, 650f),
            transform.position.y,
            safeRoadZ + Random.Range(-28f, 28f)
        );
        _exitTargetPos.y = SampleGroundY(_exitTargetPos, transform.position.y + _feetOffsetFromRoot) - _feetOffsetFromRoot;
        _exitWaypoints.Add(_exitTargetPos);

        _walkAwayLastProgressPos = transform.position;
        _walkAwayStuckTimer = 0f;
        _walkAwayBypassAvoidanceTimer = 0f;

        _state = BuyerState.WalkingAway;
        _stateTimer = 0f;
    }

    private void TriggerOrderScreenEffect(string title, string subtitle, Color accentColor)
    {
        _orderEffectTitle = title;
        _orderEffectSubtitle = subtitle;
        _orderEffectColor = accentColor;
        _orderEffectPulseTimer = 2.4f;
    }

    private void AttachSatePropToBuyerHand(GameObject sampleSkewer)
    {
        if (_heldSateProp != null)
            Destroy(_heldSateProp);

        Transform handBone = _rightHand != null && _rightHand.bone != null
            ? _rightHand.bone
            : (_leftHand != null && _leftHand.bone != null ? _leftHand.bone : null);

        if (handBone == null)
            return;

        _heldSateProp = new GameObject($"Sate_Pembeli{buyerNumber}_Prop");
        _heldSateProp.transform.SetParent(handBone, false);
        _heldSateProp.transform.localPosition = Vector3.zero;
        _heldSateProp.transform.localRotation = Quaternion.identity;

        if (sampleSkewer != null)
        {
            MeshFilter srcMf = sampleSkewer.GetComponentInChildren<MeshFilter>();
            MeshRenderer srcMr = sampleSkewer.GetComponentInChildren<MeshRenderer>();
            if (srcMf != null && srcMf.sharedMesh != null && srcMr != null)
            {
                MeshFilter mf = _heldSateProp.AddComponent<MeshFilter>();
                mf.sharedMesh = srcMf.sharedMesh;
                MeshRenderer mr = _heldSateProp.AddComponent<MeshRenderer>();
                mr.sharedMaterials = srcMr.sharedMaterials;
                mr.enabled = true;

                Bounds meshBounds = srcMf.sharedMesh.bounds;
                float targetWorldSize = _characterHeight * 0.20f;
                float meshMaxDim = Mathf.Max(0.01f, Mathf.Max(meshBounds.size.x, Mathf.Max(meshBounds.size.y, meshBounds.size.z)));
                float handLossy = Mathf.Max(0.001f, handBone.lossyScale.magnitude / Mathf.Sqrt(3f));
                float localScale = (targetWorldSize / meshMaxDim) / handLossy;

                _heldSateProp.transform.localScale = Vector3.one * localScale;
                _heldSateProp.transform.localPosition = -meshBounds.center * localScale;
            }
        }
    }

    private void FaceTowardsTarget(Vector3 lookTarget, float dt)
    {
        Vector3 lookDir = lookTarget - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSmoothSpeed * dt));
        }
    }

    private bool IsPlayerWithinInteractionRange()
    {
        if (AnomalyCameraAndSeatSystem.Instance != null &&
            !AnomalyCameraAndSeatSystem.Instance.IsSellerInServiceArea())
            return false;

        Camera cam = GetCachedMainCamera();
        Vector3 playerPos = _penjualTransform != null
            ? _penjualTransform.position
            : (cam != null ? cam.transform.position : transform.position);

        float dist = Vector3.Distance(playerPos, transform.position);
        return dist <= Mathf.Max(interactionDistance, _characterHeight * 4.5f);
    }

    private void UpdateFootstepSound()
    {
        if (_footstepAudio == null || _footstepAudio.clip == null)
            return;

        bool isWalkingState = _state == BuyerState.WalkingToGerobak ||
                              _state == BuyerState.WalkingToChairToEat ||
                              _state == BuyerState.WalkingAway;

        bool shouldPlay = isWalkingState &&
                          _currentWalkSpeed > _characterHeight * 0.15f &&
                          _actualWorldSpeedXZ > _characterHeight * 0.12f;
        if (shouldPlay && !_footstepAudio.isPlaying)
        {
            _footstepAudio.Play();
        }
        else if (!shouldPlay && _footstepAudio.isPlaying)
        {
            _footstepAudio.Stop();
        }
    }

    private void LateUpdate()
    {
        if (!_bonesInitialized || _state == BuyerState.WaitingToArrive)
            return;

        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        float lerpFactor = 1f - Mathf.Exp(-animationSmoothness * dt);

        bool isWalkingState = (_state == BuyerState.WalkingToGerobak ||
                               _state == BuyerState.WalkingToChairToEat ||
                               _state == BuyerState.WalkingAway) &&
                              _currentWalkSpeed > _characterHeight * 0.05f &&
                              _actualWorldSpeedXZ > _characterHeight * 0.08f;

        float effectiveAnimSpeed = Mathf.Min(_currentWalkSpeed, _actualWorldSpeedXZ * 1.2f);
        float targetWalkWeight = isWalkingState
            ? Mathf.Clamp01(effectiveAnimSpeed / Mathf.Max(1f, _characterHeight * walkSpeedMultiplier * 0.75f))
            : 0f;
        _walkWeight = Mathf.SmoothDamp(_walkWeight, targetWalkWeight, ref _walkWeightVelocity, 0.12f);

        float targetSitWeight = _state == BuyerState.SittingAndEating ? 1f : 0f;
        _sitWeight = Mathf.SmoothDamp(_sitWeight, targetSitWeight, ref _sitWeightVelocity, 0.24f);
        float smoothSitW = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_sitWeight));

        float legLengthWorld = Mathf.Max(0.8f, _characterHeight * 0.52f);
        float strideLengthWorld = legLengthWorld * 1.48f;
        float cycleFrequency = (effectiveAnimSpeed / strideLengthWorld) * Mathf.PI * 2f;
        _walkPhase += cycleFrequency * dt;
        if (_walkPhase > Mathf.PI * 200f)
            _walkPhase -= Mathf.PI * 200f;

        float t = Time.time + buyerNumber * 1.3f;

        AnimateLeg(_leftUpLeg, _leftLeg, _leftFoot, _leftToe, _walkPhase, isLeft: true, _walkWeight, smoothSitW, t, lerpFactor);
        AnimateLeg(_rightUpLeg, _rightLeg, _rightFoot, _rightToe, _walkPhase + Mathf.PI, isLeft: false, _walkWeight, smoothSitW, t, lerpFactor);
        AnimateHips(_walkPhase, _walkWeight, smoothSitW, t, lerpFactor);
        AnimateSpine(_walkPhase, _walkWeight, smoothSitW, t, lerpFactor);
        AnimateNeckAndHead(_walkPhase, _walkWeight, smoothSitW, t, lerpFactor);
        AnimateArmsAndHands(_walkPhase, _walkWeight, smoothSitW, t, lerpFactor);
    }

    private void AnimateLeg(
        BoneState upLeg,
        BoneState leg,
        BoneState foot,
        BoneState toe,
        float phase,
        bool isLeft,
        float walkW,
        float sitW,
        float time,
        float lerpFactor)
    {
        float s = Mathf.Sin(phase);
        float c = Mathf.Cos(phase);

        float forwardSwing = Mathf.Max(0f, s);
        float backwardSwing = Mathf.Max(0f, -s);
        float midSwingLift = Mathf.Max(0f, c);

        float walkThighPitch = -forwardSwing * thighForwardAngle
                               + backwardSwing * thighBackwardAngle
                               - midSwingLift * 6.5f;
        float walkThighRoll = (isLeft ? -1f : 1f) * (1.5f + midSwingLift * 2.0f);
        float walkThighYaw = s * 2.5f;

        float idleShift = Mathf.Sin(time * 1.35f) * (isLeft ? 1f : -1f);
        float idleThighPitch = idleShift * 1.5f;
        float idleThighRoll = Mathf.Sin(time * 1.35f) * 1.2f;

        // Pose Duduk di Kursi Plastik (Paha menekuk 82 derajat ke depan)
        float sitThighPitch = -82f;
        float sitThighRoll = isLeft ? -3f : 3f;

        float finalThighPitch = Mathf.Lerp(Mathf.Lerp(idleThighPitch, walkThighPitch, walkW), sitThighPitch, sitW);
        float finalThighYaw = Mathf.Lerp(0f, walkThighYaw, walkW) * (1f - sitW);
        float finalThighRoll = Mathf.Lerp(Mathf.Lerp(idleThighRoll, walkThighRoll, walkW), sitThighRoll, sitW);

        ApplyCharacterSpaceRotation(upLeg, finalThighPitch, finalThighYaw, finalThighRoll, lerpFactor);

        // Lutut (Leg): menekuk 2 fase saat jalan, dan menekuk 82 derajat ke belakang saat duduk di kursi
        float swingFlexRaw = Mathf.Max(0f, Mathf.Cos(phase + 0.35f));
        float swingKneeBend = Mathf.Pow(swingFlexRaw, 1.35f) * kneeMaxBendAngle;
        float stanceFlexRaw = Mathf.Max(0f, -Mathf.Cos(phase - 0.20f));
        float stanceKneeBend = Mathf.Pow(stanceFlexRaw, 1.5f) * 10.5f;

        float walkKneePitch = 3.5f + swingKneeBend + stanceKneeBend;
        float idleKneePitch = 2.5f + Mathf.Max(0f, idleShift) * 2.5f;
        float sitKneePitch = 82f;

        float finalKneePitch = Mathf.Lerp(Mathf.Lerp(idleKneePitch, walkKneePitch, walkW), sitKneePitch, sitW);
        ApplyCharacterSpaceRotation(leg, finalKneePitch, 0f, 0f, lerpFactor);

        // Engkel / Telapak Kaki
        float walkFootPitch = -forwardSwing * ankleSwingAngle
                              - midSwingLift * 9.0f
                              + backwardSwing * (ankleSwingAngle * 1.25f);
        float idleFootPitch = -idleThighPitch * 0.5f;
        float finalFootPitch = Mathf.Lerp(Mathf.Lerp(idleFootPitch, walkFootPitch, walkW), 0f, sitW);

        ApplyCharacterSpaceRotation(foot, finalFootPitch, 0f, 0f, lerpFactor);

        if (toe != null)
        {
            float walkToePitch = (-backwardSwing * 14f + midSwingLift * 6f) * walkW * (1f - sitW);
            ApplyCharacterSpaceRotation(toe, walkToePitch, 0f, 0f, lerpFactor);
        }
    }

    private void AnimateHips(float phase, float walkW, float sitW, float time, float lerpFactor)
    {
        if (_hips == null || _hips.bone == null)
            return;

        float walkBobY = Mathf.Cos(phase * 2f) * hipVerticalBobRatio;
        float walkSwayX = -Mathf.Cos(phase) * hipLateralSwayRatio;
        float walkSurgeZ = Mathf.Sin(phase * 2f) * (hipVerticalBobRatio * 0.35f);

        float idleBobY = Mathf.Sin(time * 2.1f) * 0.006f;
        float idleSwayX = Mathf.Sin(time * 1.35f) * 0.012f;

        // Karena posisi root Y sudah disejajarkan pas di atas dudukan kursi, pinggul cukup tetap natural tanpa turun ke bawah kursi
        float sitDropY = 0.0f;

        Vector3 charOffset = new Vector3(
            Mathf.Lerp(idleSwayX, walkSwayX, walkW) * (1f - sitW),
            Mathf.Lerp(Mathf.Lerp(idleBobY, walkBobY, walkW), sitDropY, sitW),
            Mathf.Lerp(0f, walkSurgeZ, walkW) * (1f - sitW)
        ) * _hipsLocalHeight;

        Vector3 targetLocalPos = _hips.baseLocalPosition + (_charToHipsParent * charOffset);
        _hips.bone.localPosition = Vector3.Lerp(_hips.bone.localPosition, targetLocalPos, lerpFactor);

        float walkHipYaw = -Mathf.Sin(phase) * hipTwistAngle;
        float walkHipRoll = Mathf.Cos(phase) * 3.5f;
        float walkHipPitch = 2.0f + Mathf.Cos(phase * 2f) * 1.5f;

        float idleHipYaw = Mathf.Sin(time * 1.1f) * 2.0f;
        float idleHipRoll = Mathf.Sin(time * 1.35f) * 1.6f;

        ApplyCharacterSpaceRotation(
            _hips,
            Mathf.Lerp(0f, walkHipPitch, walkW) * (1f - sitW),
            Mathf.Lerp(idleHipYaw, walkHipYaw, walkW) * (1f - sitW),
            Mathf.Lerp(idleHipRoll, walkHipRoll, walkW) * (1f - sitW),
            lerpFactor
        );
    }

    private void AnimateSpine(float phase, float walkW, float sitW, float time, float lerpFactor)
    {
        float walkSpineYaw = Mathf.Sin(phase) * spineCounterTwistAngle;
        float walkSpineRoll = -Mathf.Cos(phase) * 1.8f;
        float walkSpinePitch = 2.2f + Mathf.Sin(phase * 2f) * 1.0f;

        float breathPitch = Mathf.Sin(time * 2.2f) * 1.4f;
        float talkPitch = 0f;
        float talkYaw = Mathf.Sin(time * 1.25f) * 2.2f;

        if (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.OrderCompleted)
        {
            talkPitch = Mathf.Sin(time * 3.8f) * 1.8f + 1.5f;
        }
        else if (_state == BuyerState.SittingAndEating)
        {
            talkPitch = 3.5f + Mathf.Sin(time * 3.2f) * 1.6f;
        }

        float pitch = Mathf.Lerp(breathPitch + talkPitch, walkSpinePitch, walkW);
        float yaw = Mathf.Lerp(talkYaw, walkSpineYaw, walkW) * (1f - sitW * 0.5f);
        float roll = Mathf.Lerp(Mathf.Sin(time * 1.35f) * -1.0f, walkSpineRoll, walkW) * (1f - sitW);

        ApplyCharacterSpaceRotation(_spine, pitch * 0.85f, yaw * 0.85f, roll * 0.8f, lerpFactor);
        ApplyCharacterSpaceRotation(_spine1, pitch, yaw, roll, lerpFactor);
        ApplyCharacterSpaceRotation(_spine2, pitch * 1.1f, yaw * 1.15f, roll, lerpFactor);
    }

    private void AnimateNeckAndHead(float phase, float walkW, float sitW, float time, float lerpFactor)
    {
        float walkHeadYaw = -Mathf.Sin(phase) * 2.2f;
        float walkHeadPitch = -1.5f - Mathf.Cos(phase * 2f) * 1.5f;
        float walkHeadRoll = Mathf.Cos(phase) * 1.2f;

        float idleHeadPitch = Mathf.Sin(time * 1.8f) * 2.0f;
        float idleHeadYaw = Mathf.Sin(time * 0.95f) * 5.0f;
        float idleHeadRoll = Mathf.Sin(time * 1.3f) * 1.8f;

        if (isAnomaly && !_isDisguisedAsHuman)
        {
            // Gerakan kepala anomali asli: miring & menyeramkan
            idleHeadRoll = Mathf.Sin(time * 2.7f) * 14f + 8f;
            idleHeadPitch = 5f + Mathf.Sin(time * 4.5f) * 6f;
            walkHeadRoll = Mathf.Sin(time * 3.1f) * 12f + 6f;
        }
        else if (_isDisguisedAsHuman && _glitchTwitchTimer > 0f)
        {
            // Petunjuk halus anomali yang menyamar: kedutan leher sesaat
            idleHeadRoll = 26f * Mathf.Sin(time * 42f);
            idleHeadPitch = -14f;
            walkHeadRoll = 22f * Mathf.Sin(time * 38f);
        }
        else if (_isDisguisedAsHuman)
        {
            // Tatapan agak miring tidak wajar saat diam menunggu di gerobak
            float eerieTilt = Mathf.Sin(time * 0.85f + DisplayBuyerNumber * 1.1f) * 9.5f + 5.5f;
            idleHeadRoll = eerieTilt;
            idleHeadPitch = -4.5f;
        }
        else if (_state == BuyerState.GreetingAndOrdering)
        {
            idleHeadPitch = Mathf.Sin(time * 5.2f) * 5.5f - 2.0f;
            idleHeadYaw = Mathf.Sin(time * 1.6f) * 4.0f;
        }
        else if (_state == BuyerState.WaitingForSate)
        {
            idleHeadYaw = Mathf.Sin(time * 1.15f) * 10.0f;
            idleHeadPitch = 2.5f + Mathf.Sin(time * 2.2f) * 2.5f;
        }
        else if (_state == BuyerState.OrderCompleted)
        {
            float nodBoost = _receivePulseTimer > 0f ? 1.8f : 0.8f;
            idleHeadPitch = Mathf.Sin(time * 6.5f) * (5.0f * nodBoost);
            idleHeadYaw = Mathf.Sin(time * 1.5f) * 3.5f;
        }
        else if (_state == BuyerState.SittingAndEating)
        {
            // Mengunyah & menikmati sate saat duduk di kursi
            idleHeadPitch = 4.0f + Mathf.Sin(time * 5.8f) * 4.5f;
            idleHeadYaw = Mathf.Sin(time * 1.2f) * 4.0f;
        }

        float finalPitch = Mathf.Lerp(idleHeadPitch, walkHeadPitch, walkW);
        float finalYaw = Mathf.Lerp(idleHeadYaw, walkHeadYaw, walkW);
        float finalRoll = Mathf.Lerp(idleHeadRoll, walkHeadRoll, walkW);

        ApplyCharacterSpaceRotation(_neck, finalPitch * 0.45f, finalYaw * 0.45f, finalRoll * 0.4f, lerpFactor);
        ApplyCharacterSpaceRotation(_head, finalPitch * 0.75f, finalYaw * 0.75f, finalRoll * 0.6f, lerpFactor);
    }

    private void AnimateArmsAndHands(float phase, float walkW, float sitW, float time, float lerpFactor)
    {
        float lShoulderRoll = Mathf.Lerp(Mathf.Sin(time * 2.1f) * 1.5f, Mathf.Sin(phase) * 2.5f, walkW);
        float rShoulderRoll = Mathf.Lerp(-Mathf.Sin(time * 2.1f) * 1.5f, Mathf.Sin(phase) * 2.5f, walkW);
        ApplyCharacterSpaceRotation(_leftShoulder, 0f, 0f, lShoulderRoll, lerpFactor);
        ApplyCharacterSpaceRotation(_rightShoulder, 0f, 0f, rShoulderRoll, lerpFactor);

        float s = Mathf.Sin(phase);
        float sLagged = Mathf.Sin(phase - 0.24f);

        float walkLeftArmPitch = s * armSwingAngle;
        float walkRightArmPitch = -s * armSwingAngle;

        float walkLeftArmRoll = -2.5f - Mathf.Max(0f, -s) * 2.0f;
        float walkRightArmRoll = 2.5f + Mathf.Max(0f, s) * 2.0f;

        float walkLeftForeArmPitch = -forearmBaseBend - Mathf.Max(0f, -sLagged) * forearmSwingBend;
        float walkRightForeArmPitch = -forearmBaseBend - Mathf.Max(0f, sLagged) * forearmSwingBend;

        // Jika pembeli sedang berjalan pergi sambil memegang tusuk sate di tangan kanan
        if (_state == BuyerState.WalkingAway && _heldSateProp != null)
        {
            walkRightArmPitch = -24f + Mathf.Sin(phase) * 8f;
            walkRightForeArmPitch = -48f + Mathf.Sin(phase) * 6f;
        }

        float idleLeftArmPitch = Mathf.Sin(time * 1.6f) * 3.0f;
        float idleLeftArmYaw = 0f;
        float idleLeftArmRoll = -2.0f;
        float idleLeftForeArmPitch = -16f + Mathf.Sin(time * 1.9f + 0.5f) * 4.0f;
        float idleLeftForeArmYaw = 10f;

        float idleRightArmPitch = Mathf.Sin(time * 1.6f + 1.4f) * 3.0f;
        float idleRightArmYaw = 0f;
        float idleRightArmRoll = 2.0f;
        float idleRightForeArmPitch = -16f + Mathf.Sin(time * 1.9f + 1.7f) * 4.0f;
        float idleRightForeArmYaw = -10f;

        float rightWristWaveRoll = 0f;
        float rightWristWavePitch = 0f;

        if (_state == BuyerState.GreetingAndOrdering && (!isAnomaly || _isDisguisedAsHuman))
        {
            float waveCycle = Mathf.Sin(time * 6.2f);
            bool isWaving = (_stateTimer % 4.5f) < 2.8f;

            if (isWaving)
            {
                idleRightArmPitch = -52f + Mathf.Sin(time * 3.1f) * 5f;
                idleRightArmYaw = -12f;
                idleRightArmRoll = 18f + waveCycle * 8f;
                idleRightForeArmPitch = -62f + waveCycle * 10f;
                idleRightForeArmYaw = -15f;
                rightWristWaveRoll = waveCycle * 18f;
            }
            else
            {
                idleRightArmPitch = -26f + Mathf.Sin(time * 4.2f) * 7f;
                idleRightForeArmPitch = -48f + Mathf.Sin(time * 4.2f + 0.6f) * 10f;
                idleLeftArmPitch = -18f + Mathf.Sin(time * 3.6f + 1.2f) * 5f;
                idleLeftForeArmPitch = -36f + Mathf.Sin(time * 3.6f) * 8f;
            }
        }
        else if (_state == BuyerState.WaitingForSate)
        {
            idleLeftArmPitch = -16f + Mathf.Sin(time * 2.2f) * 5f;
            idleLeftForeArmPitch = -38f + Mathf.Sin(time * 2.5f) * 7f;
            idleLeftForeArmYaw = 18f;

            idleRightArmPitch = -20f + Mathf.Sin(time * 2.2f + 1.1f) * 6f;
            idleRightForeArmPitch = -42f + Mathf.Sin(time * 2.8f + 0.8f) * 8f;
            idleRightForeArmYaw = -18f;
        }
        else if (_state == BuyerState.OrderCompleted)
        {
            float receiveBoost = Mathf.Clamp01(_receivePulseTimer / 1.5f);
            idleRightArmPitch = Mathf.Lerp(-28f, -42f, receiveBoost) + Mathf.Sin(time * 3.0f) * 4f;
            idleRightForeArmPitch = Mathf.Lerp(-52f, -64f, receiveBoost) + Mathf.Sin(time * 3.5f) * 5f;
            idleRightForeArmYaw = -16f;

            idleLeftArmPitch = Mathf.Lerp(-14f, -36f, receiveBoost) + Mathf.Sin(time * 2.4f) * 3f;
            idleLeftForeArmPitch = Mathf.Lerp(-28f, -54f, receiveBoost) + Mathf.Sin(time * 2.8f) * 4f;
            idleLeftForeArmYaw = 14f;
            rightWristWavePitch = Mathf.Sin(time * 4.0f) * 8f;
        }
        else if (_state == BuyerState.SittingAndEating)
        {
            // Animasi makan sate saat duduk di kursi plastik: tangan kanan mengangkat sate ke mulut secara berkala
            float biteWave = Mathf.Sin(time * 2.4f) * 0.5f + 0.5f;
            idleRightArmPitch = Mathf.Lerp(-36f, -58f, biteWave);
            idleRightForeArmPitch = Mathf.Lerp(-52f, -84f, biteWave);
            idleRightForeArmYaw = -24f;

            idleLeftArmPitch = -34f;
            idleLeftForeArmPitch = -46f;
            idleLeftForeArmYaw = 18f;
        }

        ApplyCharacterSpaceRotation(
            _leftArm,
            Mathf.Lerp(idleLeftArmPitch, walkLeftArmPitch, walkW),
            Mathf.Lerp(idleLeftArmYaw, 0f, walkW),
            Mathf.Lerp(idleLeftArmRoll, walkLeftArmRoll, walkW),
            lerpFactor
        );

        ApplyCharacterSpaceRotation(
            _rightArm,
            Mathf.Lerp(idleRightArmPitch, walkRightArmPitch, walkW),
            Mathf.Lerp(idleRightArmYaw, 0f, walkW),
            Mathf.Lerp(idleRightArmRoll, walkRightArmRoll, walkW),
            lerpFactor
        );

        ApplyCharacterSpaceRotation(
            _leftForeArm,
            Mathf.Lerp(idleLeftForeArmPitch, walkLeftForeArmPitch, walkW),
            Mathf.Lerp(idleLeftForeArmYaw, 6f, walkW),
            0f,
            lerpFactor
        );

        ApplyCharacterSpaceRotation(
            _rightForeArm,
            Mathf.Lerp(idleRightForeArmPitch, walkRightForeArmPitch, walkW),
            Mathf.Lerp(idleRightForeArmYaw, -6f, walkW),
            0f,
            lerpFactor
        );

        float walkLeftHandPitch = Mathf.Sin(phase - 0.45f) * 8f;
        float walkRightHandPitch = -Mathf.Sin(phase - 0.45f) * 8f;

        ApplyCharacterSpaceRotation(
            _leftHand,
            Mathf.Lerp(Mathf.Sin(time * 2.3f) * 5f, walkLeftHandPitch, walkW),
            0f,
            0f,
            lerpFactor
        );

        ApplyCharacterSpaceRotation(
            _rightHand,
            Mathf.Lerp(rightWristWavePitch + Mathf.Sin(time * 2.5f + 1f) * 5f, walkRightHandPitch, walkW),
            0f,
            Mathf.Lerp(rightWristWaveRoll, 0f, walkW),
            lerpFactor
        );

        float rightGrip = _heldSateProp != null ? 26f : 10f;
        AnimateFingers(_leftFingers, time, 10f, isLeft: true, lerpFactor);
        AnimateFingers(_rightFingers, time + 0.6f, rightGrip, isLeft: false, lerpFactor);
    }

    private void AnimateFingers(List<BoneState> fingers, float time, float baseCurl, bool isLeft, float lerpFactor)
    {
        float sign = isLeft ? 1f : -1f;
        for (int i = 0; i < fingers.Count; i++)
        {
            BoneState f = fingers[i];
            if (f == null || f.bone == null)
                continue;

            float wave = Mathf.Sin(time * 2.2f + f.phaseOffset) * 0.5f + 0.5f;
            float curl = baseCurl + wave * 8f;
            Quaternion targetRot = f.baseLocalRotation * Quaternion.Euler(curl * 0.4f, 0f, curl * sign);
            f.currentLocalRotation = Quaternion.Slerp(f.currentLocalRotation, targetRot, lerpFactor);
            f.bone.localRotation = f.currentLocalRotation;
        }
    }

    private static void ApplyCharacterSpaceRotation(
        BoneState state,
        float pitchRight,
        float yawUp,
        float rollForward,
        float lerpFactor)
    {
        if (state == null || state.bone == null)
            return;

        Quaternion delta =
            Quaternion.AngleAxis(pitchRight, state.localCharRight) *
            Quaternion.AngleAxis(yawUp, state.localCharUp) *
            Quaternion.AngleAxis(rollForward, state.localCharForward);

        Quaternion targetLocal = state.baseLocalRotation * delta;
        state.currentLocalRotation = Quaternion.Slerp(state.currentLocalRotation, targetLocal, lerpFactor);
        state.bone.localRotation = state.currentLocalRotation;
    }

    public void SnapToGroundImmediate()
    {
        MeasureCharacterDimensions();
        float groundY = SampleGroundY(transform.position, transform.position.y + _feetOffsetFromRoot);
        transform.position = new Vector3(transform.position.x, groundY - _feetOffsetFromRoot, transform.position.z);
    }

    private float SampleGroundY(Vector3 worldPos, float referenceFeetY)
    {
        float localSearchStartY = referenceFeetY + Mathf.Max(2f, _characterHeight * 0.72f);
        float localSearchDist = Mathf.Max(5f, _characterHeight * 2.2f);

        if (TryRaycastGround(new Vector3(worldPos.x, localSearchStartY, worldPos.z), localSearchDist, referenceFeetY, out float hitY))
        {
            return hitY;
        }

        if (TryRaycastGround(new Vector3(worldPos.x, referenceFeetY + 5000f, worldPos.z), 10000f, referenceFeetY, out float fallbackY))
        {
            return fallbackY;
        }

        return referenceFeetY;
    }

    private bool TryRaycastGround(Vector3 origin, float maxDist, float referenceFeetY, out float groundY)
    {
        groundY = referenceFeetY;
        Ray ray = new Ray(origin, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float bestVerticalDiff = float.PositiveInfinity;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTrans = hit.collider.transform;
            if (hitTrans == transform || hitTrans.IsChildOf(transform))
                continue;
            if (_penjualTransform != null && (hitTrans == _penjualTransform || hitTrans.IsChildOf(_penjualTransform)))
                continue;
            if (_gerobakTransform != null && (hitTrans == _gerobakTransform || hitTrans.IsChildOf(_gerobakTransform)))
                continue;

            if (_environmentRoot != null && hitTrans != _environmentRoot && !hitTrans.IsChildOf(_environmentRoot))
                continue;

            if (hit.normal.y < 0.55f)
                continue;

            float diff = Mathf.Abs(hit.point.y - referenceFeetY);
            if (diff < bestVerticalDiff)
            {
                bestVerticalDiff = diff;
                groundY = hit.point.y;
                found = true;
            }
        }

        return found;
    }

    public static void ShowSharedBanner(string text, Color color, float duration)
    {
        _sharedBannerText = text;
        _sharedBannerColor = color;
        _sharedBannerTimer = duration;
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

    private static Texture2D GetWhiteTex()
    {
        if (_whiteTex == null)
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }
        return _whiteTex;
    }

    private static void DrawRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, GetWhiteTex());
        GUI.color = old;
    }

    public bool TryGetSpeechBubbleInfo(out string bubbleTitle, out string bubbleSpeech, out Color borderCol, out bool isFrontCustomer)
    {
        bubbleTitle = "";
        bubbleSpeech = "";
        borderCol = new Color(0.88f, 0.48f, 0.16f, 1f);
        isFrontCustomer = (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.WaitingForSate || _state == BuyerState.OrderCompleted);

        // Tampilkan bubble HANYA untuk pelanggan utama di depan gerobak atau anomali yang sudah terungkap
        bool isActiveFront = (GetFrontActiveBuyer() == this) &&
                             (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.WaitingForSate || _state == BuyerState.OrderCompleted);
        bool isRevealedAnomaly = isAnomaly && !_isDisguisedAsHuman && IsAnomalyApproachingOrAtGerobak;

        if (!IsVisibleInScene || (!isActiveFront && !isRevealedAnomaly))
            return false;

        if (isRevealedAnomaly)
        {
            bubbleTitle = GameLocalization.L("Anomali", "Anomaly");
            bubbleSpeech = "\"B-baaang...\"";
            borderCol = new Color(0.79f, 0.19f, 0.17f, 0.96f);
            return true;
        }

        string pName = GameLocalization.L("Pelanggan", "Customer");
        switch (_state)
        {
            case BuyerState.GreetingAndOrdering:
                bubbleTitle = $"{pName}  |  {orderedSkewerCount} {GameLocalization.L("Tusuk", "Skewers")}";
                bubbleSpeech = (_isDisguisedAsHuman && !string.IsNullOrEmpty(_disguisedGreetingLine))
                    ? (GameLocalization.IsEnglish ? _disguisedGreetingEn : _disguisedGreetingLine)
                    : GameLocalization.L($"\"Beli {orderedSkewerCount} tusuk ya, Bang.\"", $"\"{orderedSkewerCount} skewers please.\"");
                borderCol = new Color(0.88f, 0.48f, 0.16f, 0.98f);
                return true;
            case BuyerState.WaitingForSate:
                int taken = _sateController != null ? _sateController.TakenSateCount : 0;
                bubbleTitle = $"{pName}  |  {taken}/{orderedSkewerCount}";
                if (_isDisguisedAsHuman && !string.IsNullOrEmpty(_disguisedWaitingLine))
                    bubbleSpeech = GameLocalization.IsEnglish ? _disguisedWaitingEn : _disguisedWaitingLine;
                else
                    bubbleSpeech = taken >= orderedSkewerCount
                        ? GameLocalization.L("\"Sudah siap! [F]\"", "\"Ready! [F]\"")
                        : GameLocalization.L("\"Saya tunggu satenya.\"", "\"Waiting for my order.\"");
                borderCol = new Color(0.24f, 0.62f, 0.39f, 0.98f);
                return true;
            case BuyerState.OrderCompleted:
                bubbleTitle = pName;
                bubbleSpeech = GameLocalization.L("\"Makasih, Bang.\"", "\"Thanks!\"");
                borderCol = new Color(0.24f, 0.62f, 0.39f, 0.98f);
                return true;
            default:
                return false;
        }
    }

    private void OnGUI()
    {
        if (WarungUISystem.Instance != null)
            return;

        if (AnomalyCameraAndSeatSystem.Instance != null &&
            (AnomalyCameraAndSeatSystem.Instance.IsEndingActive ||
             AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
             AnomalyCameraAndSeatSystem.Instance.IsPaused))
            return;

        // Jika sistem HUD terpadu belum ada, gambar fallback HUD kiri atas; jika ada, tampilkan hanya banner singkat jika perlu
        if (_primaryHudOwner == this && AnomalyCameraAndSeatSystem.Instance == null)
        {
            DrawSharedTopLeftCustomerHud();
        }
        else if (_primaryHudOwner == this && _sharedBannerTimer > 0f && !string.IsNullOrEmpty(_sharedBannerText))
        {
            bool heartbeatHudActive = AnomalyCameraAndSeatSystem.Instance != null &&
                                      AnomalyCameraAndSeatSystem.Instance.IsAnomalyThreatActive;
            float bannerY = heartbeatHudActive ? 178f : 62f;
            float bw = Mathf.Clamp(Screen.width - 540f, 320f, 500f);
            float bh = 36f;
            Rect bannerRect = new Rect((Screen.width - bw) * 0.5f, bannerY, bw, bh);
            AnomalyCameraAndSeatSystem.DrawRoundedCard(bannerRect, _sharedBannerColor, new Color(1f, 0.92f, 0.70f, 0.9f));

            GUIStyle bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
            bannerStyle.normal.textColor = Color.white;
            GUI.Label(bannerRect, _sharedBannerText, bannerStyle);
        }

        if (!IsVisibleInScene)
            return;

        if (_orderEffectPulseTimer > 0f && !isAnomaly && GetFrontActiveBuyer() == this)
        {
            DrawOrderAnimationEffectOnScreen();
        }

        bool cameraOpen = AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsCameraOpen;
        if (!cameraOpen)
        {
            DrawOverheadSpeechBubble();
        }

        if (!isAnomaly &&
            GetFrontActiveBuyer() == this &&
            (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.WaitingForSate) &&
            IsPlayerWithinInteractionRange())
        {
            DrawFrontCounterInteractionPrompt();
        }
    }

    private void DrawSharedTopLeftCustomerHud()
    {
        Rect statusPanel = new Rect(18f, 70f, 335f, 84f);
        DrawRect(statusPanel, new Color(0.06f, 0.07f, 0.10f, 0.88f));

        PembeliController front = GetFrontActiveBuyer();
        Color accentColor = new Color(1f, 0.72f, 0.18f, 1f);
        DrawRect(new Rect(statusPanel.x, statusPanel.y, 4f, statusPanel.height), accentColor);

        GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
        headerStyle.normal.textColor = new Color(1f, 0.94f, 0.78f, 1f);

        GUIStyle subStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            fontStyle = FontStyle.Normal
        };
        subStyle.normal.textColor = new Color(0.82f, 0.90f, 1f, 0.95f);

        string activeCustomerLabel = front != null && !front.isAnomaly
            ? $"Antrean Aktif: Pelanggan ({front.GetShortStateLabel()})"
            : "Antrean Pelanggan: Aktif";

        GUI.Label(new Rect(statusPanel.x + 14f, statusPanel.y + 8f, statusPanel.width - 20f, 22f), activeCustomerLabel, headerStyle);
        GUI.Label(
            new Rect(statusPanel.x + 14f, statusPanel.y + 32f, statusPanel.width - 20f, 20f),
            $"Terjual: {_totalPortionsSoldAllBuyers} Porsi  |  Uang: Rp {_totalMoneyEarnedAllBuyers:N0}",
            subStyle
        );
        GUI.Label(
            new Rect(statusPanel.x + 14f, statusPanel.y + 54f, statusPanel.width - 20f, 20f),
            "[F] Layani Order  |  [E] Duduk / Berdiri  |  [C] Kamera",
            subStyle
        );

        if (_sharedBannerTimer > 0f && !string.IsNullOrEmpty(_sharedBannerText))
        {
            float bw = 540f;
            float bh = 42f;
            Rect bannerRect = new Rect((Screen.width - bw) * 0.5f, Screen.height * 0.22f, bw, bh);
            DrawRect(bannerRect, _sharedBannerColor);

            GUIStyle bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            bannerStyle.normal.textColor = Color.white;
            GUI.Label(bannerRect, _sharedBannerText, bannerStyle);
        }
    }

    private void DrawOrderAnimationEffectOnScreen()
    {
        float norm = 1f - Mathf.Clamp01(_orderEffectPulseTimer / 2.4f);
        float alpha = norm < 0.15f ? (norm / 0.15f) : (norm > 0.80f ? (1f - (norm - 0.80f) / 0.20f) : 1f);
        float scaleBounce = 1f + Mathf.Sin(norm * Mathf.PI * 3f) * 0.03f * (1f - norm);

        bool heartbeatHudActive = AnomalyCameraAndSeatSystem.Instance != null &&
                                  AnomalyCameraAndSeatSystem.Instance.IsAnomalyThreatActive;
        float baseY = heartbeatHudActive ? 186f : 108f;

        float cardW = Mathf.Min(430f, Screen.width - 540f) * scaleBounce;
        cardW = Mathf.Max(310f, cardW);
        float cardH = 62f * scaleBounce;
        Rect cardRect = new Rect((Screen.width - cardW) * 0.5f, baseY, cardW, cardH);

        Color bgCol = new Color(0.06f, 0.08f, 0.12f, 0.92f * alpha);
        Color borderCol = new Color(_orderEffectColor.r, _orderEffectColor.g, _orderEffectColor.b, alpha);

        AnomalyCameraAndSeatSystem.DrawRoundedCard(cardRect, bgCol, borderCol);

        GUIStyle tStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };
        tStyle.normal.textColor = borderCol;

        GUIStyle sStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        sStyle.normal.textColor = new Color(1f, 1f, 1f, alpha);

        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 7f, cardRect.width - 20f, 22f), _orderEffectTitle, tStyle);
        GUI.Label(new Rect(cardRect.x + 10f, cardRect.y + 31f, cardRect.width - 20f, 22f), _orderEffectSubtitle, sStyle);
    }

    private void DrawOverheadSpeechBubble()
    {
        Camera cam = GetCachedMainCamera();
        if (cam == null)
            return;

        if (_lastBubbleClearFrame != Time.frameCount)
        {
            ActiveBubbleRectsThisFrame.Clear();
            _lastBubbleClearFrame = Time.frameCount;
        }
        else
        {
            ActiveBubbleRectsThisFrame.Remove(this);
        }

        // Agar layar tetap bersih dan tidak menumpuk, hanya tampilkan balon dialog untuk pelanggan yang sedang:
        // - memesan / menunggu sate di depan gerobak
        // - mengantre dekat gerobak
        // - baru selesai menerima sate
        // - duduk makan di kursi (jika dekat kamera)
        // - atau anomali yang sedang mendekati gerobak
        bool shouldShowBubble =
            _state == BuyerState.GreetingAndOrdering ||
            _state == BuyerState.WaitingForSate ||
            _state == BuyerState.OrderCompleted ||
            _state == BuyerState.QueuedNearGerobak ||
            _state == BuyerState.SittingAndEating ||
            (_state == BuyerState.WalkingToGerobak && Vector3.Distance(cam.transform.position, transform.position) <= 520f) ||
            (isAnomaly && IsAnomalyApproachingOrAtGerobak);

        if (!shouldShowBubble)
            return;

        Vector3 headWorldPos = (_head != null && _head.bone != null)
            ? _head.bone.position + Vector3.up * (_characterHeight * 0.24f)
            : transform.position + Vector3.up * (_characterHeight - _feetOffsetFromRoot + _characterHeight * 0.18f);

        Vector3 screenPos = cam.WorldToScreenPoint(headWorldPos);
        if (screenPos.z <= 0.5f || screenPos.z >= 1350f)
            return;

        // Jangan gambar balon jika karakter berada di pinggir luar pandangan kamera
        if (screenPos.x < -40f || screenPos.x > Screen.width + 40f || screenPos.y < -40f || screenPos.y > Screen.height + 40f)
            return;

        bool isFrontCustomer = (_state == BuyerState.GreetingAndOrdering || _state == BuyerState.WaitingForSate || _state == BuyerState.OrderCompleted);
        float bw = isFrontCustomer ? 276f : 210f;
        float bh = isFrontCustomer ? 56f : 40f;

        // Batasi ketat di area tengah layar agar TIDAK PERNAH menabrak HUD Kiri Atas (lebar 325px) maupun Panel Kamera Kanan (lebar 200px)
        float leftSafeBound = 338f + bw * 0.5f;
        float rightSafeBound = Mathf.Max(leftSafeBound + 10f, Screen.width - 210f - bw * 0.5f);
        float guiX = Mathf.Clamp(screenPos.x, leftSafeBound, rightSafeBound);

        bool heartbeatHudActive = AnomalyCameraAndSeatSystem.Instance != null &&
                                  AnomalyCameraAndSeatSystem.Instance.IsAnomalyThreatActive;
        bool orderBannerActive = _orderEffectPulseTimer > 0f;
        float topSafeBound = heartbeatHudActive ? 228f : (orderBannerActive ? 190f : 118f);
        float bottomSafeBound = Mathf.Max(topSafeBound + bh + 20f, Screen.height - 215f);

        float guiY = Mathf.Clamp(Screen.height - screenPos.y, topSafeBound + bh, bottomSafeBound);

        string bubbleTitle;
        string bubbleSpeech;
        Color borderCol;

        if (isAnomaly)
        {
            if (_state == BuyerState.WalkingAway)
            {
                bubbleTitle = "ANOMALI (KABUR!)";
                bubbleSpeech = "\"Aaaargh...!!\"";
                borderCol = new Color(0.35f, 0.95f, 0.65f, 0.95f);
            }
            else
            {
                bubbleTitle = "??? (MENCURIGAKAN)";
                bubbleSpeech = "\"B-baaang... b-beli s-sate...\"";
                borderCol = new Color(1f, 0.20f, 0.22f, 0.96f);
            }
        }
        else
        {
            string pName = "PELANGGAN";
            switch (_state)
            {
                case BuyerState.WalkingToGerobak:
                    bubbleTitle = pName;
                    bubbleSpeech = "\"Permisi Bang, beli sate...\"";
                    borderCol = new Color(0.35f, 0.82f, 1f, 0.95f);
                    break;
                case BuyerState.QueuedNearGerobak:
                    bubbleTitle = $"{pName} (Mengantre)";
                    bubbleSpeech = $"\"Antre pesan {orderedSkewerCount} tusuk...\"";
                    borderCol = new Color(0.55f, 0.85f, 1f, 0.95f);
                    break;
                case BuyerState.GreetingAndOrdering:
                    bubbleTitle = $"{pName} • Pesan {orderedSkewerCount} Tusuk";
                    bubbleSpeech = $"\"Bang, beli satenya {orderedSkewerCount} tusuk ya!\"";
                    borderCol = new Color(1f, 0.74f, 0.18f, 0.98f);
                    break;
                case BuyerState.WaitingForSate:
                    int taken = _sateController != null ? _sateController.TakenSateCount : 0;
                    bubbleTitle = $"{pName} • Tunggu Sate ({taken}/{orderedSkewerCount})";
                    bubbleSpeech = taken >= orderedSkewerCount
                        ? "\"Satenya sudah siap Bang! [Tekan F]\""
                        : $"\"Saya tunggu {orderedSkewerCount} tusuk satenya ya Bang!\"";
                    borderCol = new Color(0.25f, 0.90f, 0.48f, 0.98f);
                    break;
                case BuyerState.OrderCompleted:
                    bubbleTitle = $"{pName} (Selesai)";
                    bubbleSpeech = _willSitToEatAfterOrder
                        ? "\"Makasih Bang! Makan di kursi ya!\""
                        : "\"Makasih Bang! Langsung pulang ya!\"";
                    borderCol = new Color(0.25f, 0.95f, 0.45f, 0.98f);
                    break;
                case BuyerState.SittingAndEating:
                    bubbleTitle = $"{pName} (Makan di Kursi)";
                    bubbleSpeech = "\"Nyam.. satenya mantap Bang!\"";
                    borderCol = new Color(0.30f, 0.95f, 0.55f, 0.95f);
                    break;
                default:
                    return;
            }
        }

        Rect bubbleRect = new Rect(guiX - bw * 0.5f, guiY - bh, bw, bh);

        // Cegah balon dialog antar-pembeli saling bertumpuk satu sama lain!
        for (int attempt = 0; attempt < 5; attempt++)
        {
            bool overlapped = false;
            foreach (KeyValuePair<PembeliController, Rect> kvp in ActiveBubbleRectsThisFrame)
            {
                if (kvp.Key == null || kvp.Key == this)
                    continue;

                Rect other = kvp.Value;
                Rect expandedOther = new Rect(other.x - 8f, other.y - 8f, other.width + 16f, other.height + 16f);
                if (bubbleRect.Overlaps(expandedOther))
                {
                    overlapped = true;
                    // Geser ke atas atau ke bawah agar rapi berurutan dan tidak tumpang tindih
                    if (other.y - bh - 10f >= topSafeBound)
                        bubbleRect.y = other.y - bh - 10f;
                    else
                        bubbleRect.y = Mathf.Min(bottomSafeBound - bh, other.yMax + 10f);
                    break;
                }
            }
            if (!overlapped)
                break;
        }

        ActiveBubbleRectsThisFrame[this] = bubbleRect;

        AnomalyCameraAndSeatSystem.DrawRoundedCard(bubbleRect, new Color(0.05f, 0.07f, 0.11f, 0.90f), borderCol);

        GUIStyle bTitleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold
        };
        bTitleStyle.normal.textColor = borderCol;

        GUIStyle bTextStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        bTextStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(bubbleRect.x + 6f, bubbleRect.y + 3f, bubbleRect.width - 12f, 16f), bubbleTitle, bTitleStyle);
        GUI.Label(new Rect(bubbleRect.x + 8f, bubbleRect.y + 19f, bubbleRect.width - 16f, bubbleRect.height - 21f), bubbleSpeech, bTextStyle);
    }

    private void DrawFrontCounterInteractionPrompt()
    {
        float promptW = Mathf.Min(450f, Screen.width - 520f);
        promptW = Mathf.Max(320f, promptW);
        float promptH = 38f;
        // Tempatkan di atas Bottom Controls Bar tetapi dengan jarak aman dari panel bakar sate
        Rect promptRect = new Rect((Screen.width - promptW) * 0.5f, Screen.height - 168f, promptW, promptH);
        AnomalyCameraAndSeatSystem.DrawRoundedCard(promptRect, new Color(0.06f, 0.08f, 0.13f, 0.92f), new Color(1f, 0.76f, 0.22f, 1f));

        GUIStyle promptStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        promptStyle.normal.textColor = new Color(1f, 0.90f, 0.40f, 1f);

        string actionPrompt;
        if (_state == BuyerState.GreetingAndOrdering)
        {
            actionPrompt = $"[Tekan F] Terima Pesanan Pelanggan ({orderedSkewerCount} Tusuk Sate)";
        }
        else
        {
            int taken = _sateController != null ? _sateController.TakenSateCount : 0;
            actionPrompt = taken >= orderedSkewerCount
                ? $"[Tekan F] Serahkan {taken} Tusuk Sate ke Pelanggan"
                : $"[Tekan G di Panggangan] Ambil Sate ({taken}/{orderedSkewerCount}) -> lalu [F] Serahkan";
        }

        GUI.Label(promptRect, actionPrompt, promptStyle);
    }

    public string GetShortStateLabel()
    {
        switch (_state)
        {
            case BuyerState.WalkingToGerobak: return GameLocalization.L("Menuju Gerobak", "Approaching Stall");
            case BuyerState.QueuedNearGerobak: return GameLocalization.L("Mengantre", "In Queue");
            case BuyerState.GreetingAndOrdering: return GameLocalization.L("Memesan Sate", "Ordering");
            case BuyerState.WaitingForSate: return GameLocalization.L("Menunggu Sate", "Waiting");
            case BuyerState.OrderCompleted: return GameLocalization.L("Menerima Sate", "Served");
            case BuyerState.WalkingToChairToEat: return GameLocalization.L("Menuju Kursi", "Heading to Chair");
            case BuyerState.SittingAndEating: return GameLocalization.L("Duduk Makan", "Eating");
            case BuyerState.WalkingAway: return GameLocalization.L("Pulang", "Leaving");
            default: return GameLocalization.L("Menunggu", "Waiting");
        }
    }
}
