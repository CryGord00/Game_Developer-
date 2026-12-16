using System.Collections.Generic;
using UnityEngine;

public class SateTorchController : MonoBehaviour
{
    [Header("Referensi Sate & Torch")]
    [SerializeField] private GameObject sateRoot;
    [SerializeField] private GameObject torchObject;

    [Header("Pengaturan Klik 3 Detik (Torch)")]
    [SerializeField] private float holdDuration = 3.0f;
    [SerializeField] private float maxInteractDistance = 220f;
    [SerializeField] private bool startTorchOnInPlayMode = false;

    [Header("Pengaturan Ambil Sate (Tombol F Terpadu)")]
    [SerializeField] private KeyCode pickupKey = KeyCode.F;
    [SerializeField] private KeyCode restockKey = KeyCode.F;
    [SerializeField] private float proximityPickupDistance = 115f;
    [SerializeField] private float sateCookDuration = 3f;

    [Header("Audio Bakar Torch")]
    [Tooltip("Sound Bakar saat Torch dinyalakan (Assets/sound/Bakar.mp3).")]
    [SerializeField] private AudioClip bakarSoundClip;
    [SerializeField] private float bakarSoundVolume = 0.65f;
    [Tooltip("Jarak penjual dari panggangan saat suara torch terdengar penuh.")]
    [SerializeField] private float torchFullVolumeDistance = 180f;
    [Tooltip("Jarak penjual dari panggangan saat suara torch mencapai volume jauh.")]
    [SerializeField] private float torchQuietDistance = 900f;
    [Tooltip("Volume torch saat penjual jauh dari panggangan.")]
    [SerializeField, Range(0f, 1f)] private float torchFarVolume = 0.08f;
    [Tooltip("Kecepatan perubahan volume agar peredupan terdengar halus.")]
    [SerializeField] private float torchVolumeChangeSpeed = 1.5f;

    private ParticleSystem[] _torchParticles;
    private Light[] _torchLights;
    private AudioSource _torchAudio;
    private Transform _sellerTransform;
    private Transform _grillTransform;
    private Bounds _grillProximityBounds;
    private bool _hasGrillProximityBounds;

    private readonly List<GameObject> _pickableSateItems = new List<GameObject>();
    private readonly Dictionary<GameObject, Vector3> _sateBaseLocalPositions = new Dictionary<GameObject, Vector3>();
    private readonly Dictionary<GameObject, Quaternion> _sateBaseLocalRotations = new Dictionary<GameObject, Quaternion>();
    private int _takenSateCount;
    private GameObject _highlightedSate;
    private float _sateCookProgress;

    private bool _isTorchOn;
    private bool _isHoveringSate;
    private bool _isNearSate;
    private bool _isHoldingClick;
    private bool _completedHoldThisClick;
    private float _holdTimer;
    private float _eKeyPressTimer;
    private bool _eKeyActiveForTap;
    private Vector2 _clickScreenPos;

    private string _statusBannerText = "";
    private float _statusBannerTimer;
    private Color _statusBannerColor = new Color(0.95f, 0.42f, 0.08f, 0.92f);

    private static Texture2D _whiteTex;
    private Camera _cachedMainCamera;

    private Camera GetCachedMainCamera()
    {
        if (_cachedMainCamera == null || !_cachedMainCamera.isActiveAndEnabled)
            _cachedMainCamera = Camera.main;
        return _cachedMainCamera;
    }

    public static SateTorchController Instance { get; private set; }

    public int TakenSateCount => PlayerInventorySystem.Instance != null ? PlayerInventorySystem.Instance.SateCount : _takenSateCount;
    public int TotalSateCount => Mathf.Max(_pickableSateItems.Count, TakenSateCount);
    public int RemainingSateCount => GetRemainingSateCount();
    public bool IsTorchOn => _isTorchOn;
    public bool IsSateCooked => _sateCookProgress >= sateCookDuration;
    public bool IsHoveringSateOrGrill => _isHoveringSate;
    public bool IsNearSateGrill => _isNearSate;
    public float CookProgressNormalized => Mathf.Clamp01(_sateCookProgress / Mathf.Max(0.1f, sateCookDuration));
    public float CookRemainingSeconds => Mathf.Max(0f, sateCookDuration - _sateCookProgress);
    public bool IsHoldingTorchClick => _isHoldingClick;
    public float HoldClickProgress => Mathf.Clamp01(_holdTimer / Mathf.Max(0.1f, holdDuration));

    private void Awake()
    {
        Instance = this;
        AutoFindReferences();
        ConfigureTorchVisualsAndColliders();
        InitializePickableSateItems();
    }

    private void Start()
    {
        SetTorchState(startTorchOnInPlayMode);
        CharacterHandAnimator.EnsureOnAllCharactersInScene();
    }

    public void AutoFindReferences()
    {
        if (_sellerTransform == null)
        {
            PenjualController seller = FindObjectOfType<PenjualController>();
            if (seller != null)
                _sellerTransform = seller.transform;
        }

        if (sateRoot == null)
        {
            if (FindChildRecursive(transform, "SM_Churrasqueira_3") != null ||
                gameObject.name.ToLowerInvariant().Contains("sate") ||
                gameObject.name == "scene (3)")
            {
                sateRoot = gameObject;
            }
            else
            {
                Transform foundGrill = FindSceneTransformMatching(t =>
                    t.name.ToLowerInvariant().Contains("sate") ||
                    t.name == "scene (3)" ||
                    t.name == "SM_Churrasqueira_3");
                if (foundGrill != null)
                {
                    sateRoot = (foundGrill.name == "SM_Churrasqueira_3" && foundGrill.parent != null)
                        ? foundGrill.parent.gameObject
                        : foundGrill.gameObject;
                }
            }
        }

        if (torchObject == null)
        {
            Transform foundTorch = FindSceneTransformMatching(t =>
                t.name == "Torch" || t.name.ToLowerInvariant().Contains("torch"));
            if (foundTorch != null)
                torchObject = foundTorch.gameObject;
        }

        if (torchObject != null)
        {
            _torchParticles = torchObject.GetComponentsInChildren<ParticleSystem>(true);
            _torchLights = torchObject.GetComponentsInChildren<Light>(true);
            _torchAudio = torchObject.GetComponentInChildren<AudioSource>(true);
            if (_torchAudio == null)
            {
                _torchAudio = torchObject.AddComponent<AudioSource>();
            }
        }
        else if (_torchAudio == null)
        {
            _torchAudio = GetComponent<AudioSource>();
            if (_torchAudio == null)
                _torchAudio = gameObject.AddComponent<AudioSource>();
        }

#if UNITY_EDITOR
        if (bakarSoundClip == null)
        {
            bakarSoundClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sound/Bakar.mp3")
                          ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/Bakar.mp3")
                          ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/karakter/hantu/sound/Bakar.mp3");
            if (bakarSoundClip == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("Bakar t:AudioClip");
                if (guids.Length > 0)
                    bakarSoundClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }
#endif
        if (bakarSoundClip == null)
        {
            bakarSoundClip = Resources.Load<AudioClip>("Sounds/Bakar") ?? Resources.Load<AudioClip>("Bakar");
        }
        if (bakarSoundClip == null)
        {
            AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
            foreach (AudioClip c in loadedClips)
            {
                if (c != null && c.name.ToLowerInvariant().Contains("bakar"))
                {
                    bakarSoundClip = c;
                    break;
                }
            }
        }

        if (bakarSoundClip != null && bakarSoundClip.loadState == AudioDataLoadState.Unloaded)
        {
            bakarSoundClip.LoadAudioData();
        }

        if (_torchAudio != null)
        {
            if (bakarSoundClip != null && (_torchAudio.clip == null || _torchAudio.clip != bakarSoundClip))
            {
                _torchAudio.clip = bakarSoundClip;
            }
            _torchAudio.loop = true;
            _torchAudio.playOnAwake = false;
            _torchAudio.spatialBlend = 0.25f;
            _torchAudio.minDistance = 120f;
            _torchAudio.maxDistance = 1500f;
            _torchAudio.volume = bakarSoundVolume;
        }

        if (sateRoot != null && _grillTransform == null)
        {
            _grillTransform = FindChildRecursive(sateRoot.transform, "SM_Churrasqueira_3");
            if (_grillTransform == null)
                _grillTransform = sateRoot.transform;
        }
    }

    public void ConfigureTorchVisualsAndColliders()
    {
        AutoFindReferences();

        // 1. Pastikan seluruh bagian panggangan sate memiliki Collider agar mudah diklik & diambil
        if (sateRoot != null)
        {
            MeshFilter[] meshFilters = sateRoot.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter mf in meshFilters)
            {
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                {
                    mf.gameObject.AddComponent<BoxCollider>();
                }
            }

            // Tambahkan area klik gabungan di sekitar panggangan sate agar klik tidak lolos di celah tusuk sate
            Transform clickBoxTrans = sateRoot.transform.Find("Sate_Click_Collider");
            Bounds sateBounds = GetHierarchyBounds(sateRoot.transform);
            if (sateBounds.size.sqrMagnitude > 0.1f)
            {
                GameObject clickBoxObj;
                if (clickBoxTrans == null)
                {
                    clickBoxObj = new GameObject("Sate_Click_Collider");
                    clickBoxObj.transform.SetParent(sateRoot.transform, false);
                }
                else
                {
                    clickBoxObj = clickBoxTrans.gameObject;
                }

                clickBoxObj.transform.position = sateBounds.center;
                clickBoxObj.transform.rotation = Quaternion.identity;
                Vector3 lossy = clickBoxObj.transform.lossyScale;
                float sx = Mathf.Max(0.001f, Mathf.Abs(lossy.x));
                float sy = Mathf.Max(0.001f, Mathf.Abs(lossy.y));
                float sz = Mathf.Max(0.001f, Mathf.Abs(lossy.z));

                BoxCollider bc = clickBoxObj.GetComponent<BoxCollider>();
                if (bc == null)
                    bc = clickBoxObj.AddComponent<BoxCollider>();

                bc.center = Vector3.zero;
                bc.size = new Vector3(
                    (sateBounds.size.x + 18f) / sx,
                    (sateBounds.size.y + 18f) / sy,
                    (sateBounds.size.z + 18f) / sz
                );
            }
        }

        // 2. Perbaiki ukuran partikel api & cahaya Torch agar terlihat jelas menyala di atas sate
        if (torchObject != null)
        {
            _torchParticles = torchObject.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem ps in _torchParticles)
            {
                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.scalingMode = ParticleSystemScalingMode.Shape;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(22f, 36f);
                main.startSize = new ParticleSystem.MinMaxCurve(10f, 18f);
                main.startColor = new Color(1f, 0.75f, 0.35f, 1f);
                main.maxParticles = 1000;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 24f;

                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.renderMode = ParticleSystemRenderMode.Billboard;
                    psr.maxParticleSize = 1.5f;
                    if (psr.sharedMaterial != null && psr.sharedMaterial.HasProperty("_TintColor"))
                    {
                        psr.sharedMaterial.SetColor("_TintColor", new Color(1f, 0.62f, 0.22f, 0.80f));
                    }
                }
            }

            _torchLights = torchObject.GetComponentsInChildren<Light>(true);
            foreach (Light l in _torchLights)
            {
                l.type = LightType.Point;
                l.color = new Color(1f, 0.55f, 0.18f, 1f);
                l.intensity = 0.7f;
                l.range = 115f;
                l.shadows = LightShadows.None;
            }
        }
    }

    private void InitializePickableSateItems()
    {
        _pickableSateItems.Clear();
        _sateBaseLocalPositions.Clear();
        _sateBaseLocalRotations.Clear();

        if (sateRoot != null)
        {
            // Cari 3 kelompok tusuk sate di atas panggangan (Medalhao / Object_8, Boi / Object_10, Linguica / Object_12)
            string[] skewerMeshNames = { "Object_10", "Object_12", "Object_8" };
            List<MeshFilter> batchFilters = new List<MeshFilter>();

            foreach (string meshObjName in skewerMeshNames)
            {
                Transform t = FindChildRecursive(sateRoot.transform, meshObjName);
                if (t != null)
                {
                    MeshFilter mf = t.GetComponent<MeshFilter>();
                    if (mf != null)
                        batchFilters.Add(mf);
                }
            }

            // Jika struktur nama berbeda, ambil semua MeshFilter kecuali rangka panggangan (Object_14) dan arang (Object_16)
            if (batchFilters.Count == 0)
            {
                foreach (MeshFilter mf in sateRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null || mf.sharedMesh == null)
                        continue;
                    if (IsGrillFrameOrCharcoal(mf.transform))
                        continue;
                    batchFilters.Add(mf);
                }
            }

            foreach (MeshFilter mf in batchFilters)
            {
                if (Application.isPlaying && TrySplitBatchIntoIndividualSkewers(mf, out List<GameObject> splitSkewers))
                {
                    _pickableSateItems.AddRange(splitSkewers);
                }
                else
                {
                    if (mf.GetComponent<Collider>() == null)
                        mf.gameObject.AddComponent<BoxCollider>();
                    _pickableSateItems.Add(mf.gameObject);
                }
            }
        }

        // Tambahkan juga objek sate_maranggi jika ada di scene
        foreach (MeshFilter mf in FindObjectsOfType<MeshFilter>(true))
        {
            if (mf == null || mf.sharedMesh == null || mf.gameObject.scene != gameObject.scene)
                continue;
            if (sateRoot != null && (mf.transform == sateRoot.transform || mf.transform.IsChildOf(sateRoot.transform)))
                continue;
            if (torchObject != null && (mf.transform == torchObject.transform || mf.transform.IsChildOf(torchObject.transform)))
                continue;

            string lower = mf.name.ToLowerInvariant();
            string parentLower = mf.transform.parent != null ? mf.transform.parent.name.ToLowerInvariant() : "";
            bool isExtraSate = lower == "mesh_0_0" || lower.Contains("sate") || parentLower.Contains("sate");
            if (!isExtraSate)
                continue;

            if (mf.GetComponent<Collider>() == null)
                mf.gameObject.AddComponent<BoxCollider>();
            if (!_pickableSateItems.Contains(mf.gameObject))
                _pickableSateItems.Add(mf.gameObject);
        }

        foreach (GameObject item in _pickableSateItems)
        {
            if (item == null || _sateBaseLocalPositions.ContainsKey(item))
                continue;
            _sateBaseLocalPositions[item] = item.transform.localPosition;
            _sateBaseLocalRotations[item] = item.transform.localRotation;
        }
    }

    private Transform FindSceneTransformMatching(System.Predicate<Transform> predicate)
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            Transform hit = FindTransformRecursivePredicate(root.transform, predicate);
            if (hit != null)
                return hit;
        }
        return null;
    }

    private static Transform FindTransformRecursivePredicate(Transform t, System.Predicate<Transform> predicate)
    {
        if (t == null)
            return null;
        if (predicate(t))
            return t;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform hit = FindTransformRecursivePredicate(t.GetChild(i), predicate);
            if (hit != null)
                return hit;
        }
        return null;
    }

    private static bool IsGrillFrameOrCharcoal(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            string n = cur.name;
            if (n == "Object_14" || n == "Object_16" ||
                n == "SM_Churrasqueira_Churrasqueira_0_7" ||
                n == "SM_Churrasqueira_Carvao_C2_0_8" ||
                n == "Sate_Click_Collider")
            {
                return true;
            }
            cur = cur.parent;
        }
        return false;
    }

    private bool TrySplitBatchIntoIndividualSkewers(MeshFilter mf, out List<GameObject> createdSkewers)
    {
        createdSkewers = new List<GameObject>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
            return false;

        Mesh srcMesh = mf.sharedMesh;
        Vector3[] verts = srcMesh.vertices;
        int[] tris = srcMesh.triangles;
        if (verts == null || tris == null || tris.Length < 18)
            return false;

        int triCount = tris.Length / 3;
        float[] triCenterX = new float[triCount];
        float minX = float.MaxValue;
        float maxX = float.MinValue;

        for (int i = 0; i < triCount; i++)
        {
            float cx = (verts[tris[i * 3]].x + verts[tris[i * 3 + 1]].x + verts[tris[i * 3 + 2]].x) / 3f;
            triCenterX[i] = cx;
            if (cx < minX) minX = cx;
            if (cx > maxX) maxX = cx;
        }

        if (maxX - minX < 3f)
            return false;

        // Bagi menjadi 3 tusuk sate berdasarkan sepertiga rentang sumbu X (kiri, tengah, kanan)
        float width = maxX - minX;
        float splitX1 = minX + width / 3f;
        float splitX2 = minX + (width * 2f) / 3f;

        List<int>[] bucketTris = { new List<int>(), new List<int>(), new List<int>() };
        for (int i = 0; i < triCount; i++)
        {
            float cx = triCenterX[i];
            int b = cx < splitX1 ? 0 : (cx < splitX2 ? 1 : 2);
            bucketTris[b].Add(tris[i * 3]);
            bucketTris[b].Add(tris[i * 3 + 1]);
            bucketTris[b].Add(tris[i * 3 + 2]);
        }

        if (bucketTris[0].Count == 0 || bucketTris[1].Count == 0 || bucketTris[2].Count == 0)
            return false;

        MeshRenderer srcRenderer = mf.GetComponent<MeshRenderer>();
        Vector3[] normals = srcMesh.normals;
        Vector4[] tangents = srcMesh.tangents;
        Vector2[] uv = srcMesh.uv;

        for (int b = 0; b < 3; b++)
        {
            Mesh subMesh = new Mesh();
            subMesh.name = $"{srcMesh.name}_Tusuk_{b + 1}";
            subMesh.vertices = verts;
            if (normals != null && normals.Length == verts.Length)
                subMesh.normals = normals;
            if (tangents != null && tangents.Length == verts.Length)
                subMesh.tangents = tangents;
            if (uv != null && uv.Length == verts.Length)
                subMesh.uv = uv;
            subMesh.triangles = bucketTris[b].ToArray();
            subMesh.RecalculateBounds();

            GameObject skewerObj = new GameObject($"{mf.gameObject.name}_TusukSate_{b + 1}");
            skewerObj.transform.SetParent(mf.transform, false);
            skewerObj.transform.localPosition = Vector3.zero;
            skewerObj.transform.localRotation = Quaternion.identity;
            skewerObj.transform.localScale = Vector3.one;

            MeshFilter subMf = skewerObj.AddComponent<MeshFilter>();
            subMf.sharedMesh = subMesh;

            MeshRenderer subMr = skewerObj.AddComponent<MeshRenderer>();
            if (srcRenderer != null)
            {
                subMr.sharedMaterials = srcRenderer.sharedMaterials;
                subMr.shadowCastingMode = srcRenderer.shadowCastingMode;
                subMr.receiveShadows = srcRenderer.receiveShadows;
            }

            BoxCollider bc = skewerObj.AddComponent<BoxCollider>();
            bc.center = subMesh.bounds.center;
            bc.size = subMesh.bounds.size;

            createdSkewers.Add(skewerObj);
        }

        if (srcRenderer != null)
            srcRenderer.enabled = false;
        Collider srcCol = mf.GetComponent<Collider>();
        if (srcCol != null)
            srcCol.enabled = false;

        return true;
    }

    public void SetTorchState(bool turnOn)
    {
        bool justLitTorch = turnOn && !_isTorchOn;
        _isTorchOn = turnOn;
        AutoFindReferences();

        if (justLitTorch)
        {
            ShowBanner(
                GameLocalization.L("TORCH MENYALA - SATE MULAI DIBAKAR", "GRILL LIT - SATAY COOKING"),
                new Color(0.92f, 0.42f, 0.10f, 0.94f), 2f);
        }

        if (_torchParticles != null)
        {
            foreach (ParticleSystem ps in _torchParticles)
            {
                if (ps == null)
                    continue;

                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                    psr.enabled = turnOn;

                if (turnOn)
                {
                    if (!ps.gameObject.activeSelf)
                        ps.gameObject.SetActive(true);
                    ps.Play(true);
                }
                else
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        if (_torchLights != null)
        {
            foreach (Light l in _torchLights)
            {
                if (l == null)
                    continue;
                l.enabled = turnOn;
                l.intensity = turnOn ? 0.7f : 0f;
            }
        }

        if (_torchAudio != null)
        {
            if (bakarSoundClip != null && _torchAudio.clip != bakarSoundClip)
                _torchAudio.clip = bakarSoundClip;

            _torchAudio.volume = bakarSoundVolume;
            if (turnOn && _torchAudio.clip != null && !_torchAudio.isPlaying)
                _torchAudio.Play();
            else if (!turnOn && _torchAudio.isPlaying)
                _torchAudio.Stop();
        }
    }

    private void Update()
    {
        UpdateTorchVolumeBySellerDistance();

        if (_statusBannerTimer > 0f)
        {
            _statusBannerTimer -= Time.deltaTime;
        }

        if (AnomalyCameraAndSeatSystem.Instance != null &&
            (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
             AnomalyCameraAndSeatSystem.Instance.IsPaused ||
             AnomalyCameraAndSeatSystem.Instance.IsTransitioning ||
             AnomalyCameraAndSeatSystem.Instance.IsEndingActive))
        {
            _isHoldingClick = false;
            _holdTimer = 0f;
            return;
        }

        if (_pickableSateItems.Count == 0)
        {
            InitializePickableSateItems();
        }

        _isNearSate = CheckIfNearSateGrill();
        _isHoveringSate = _isNearSate &&
                          !AnomalyCameraAndSeatSystem.IsMouseOverRightCameraPanel() &&
                          CheckIfAimingOrClickingSate(out _clickScreenPos, out _highlightedSate);
        UpdateSateCooking(Time.deltaTime);
        AnimateSateOnGrill();

        // Jika sistem terpadu aktif, input [F] diatur oleh koordinator terpadu agar tidak bentrok dengan layanan pembeli.
        if (AnomalyCameraAndSeatSystem.Instance == null)
        {
            if (Input.GetKeyDown(pickupKey) && (_isHoveringSate || _isNearSate))
            {
                TryHandleFInteraction();
            }
        }

        // 2. Interaksi Klik & Tahan 3 Detik (opsional selain [F]) untuk Menyalakan / Mematikan Torch
        if (Input.GetMouseButton(0) && _isHoveringSate && !AnomalyCameraAndSeatSystem.IsMouseOverRightCameraPanel())
        {
            if (!_completedHoldThisClick)
            {
                _isHoldingClick = true;
                _holdTimer += Time.deltaTime;

                float progress = Mathf.Clamp01(_holdTimer / Mathf.Max(0.1f, holdDuration));
                ApplyHoldingPreviewEffect(progress);

                if (_holdTimer >= holdDuration)
                {
                    bool nextState = !_isTorchOn;
                    SetTorchState(nextState);
                    _completedHoldThisClick = true;
                    _isHoldingClick = false;
                    _holdTimer = 0f;

                    ShowBanner(
                        nextState
                            ? GameLocalization.L("TORCH SATE MENYALA!", "GRILL TORCH LIT!")
                            : GameLocalization.L("TORCH SATE DIMATIKAN!", "GRILL TORCH OFF!"),
                        nextState ? new Color(0.95f, 0.42f, 0.08f, 0.92f) : new Color(0.18f, 0.35f, 0.52f, 0.92f),
                        2.2f
                    );
                }
            }
        }
        else
        {
            if (!Input.GetMouseButton(0))
            {
                _completedHoldThisClick = false;
            }

            if (_isHoldingClick)
            {
                _isHoldingClick = false;
                _holdTimer = 0f;
                SetTorchState(_isTorchOn);
            }
        }
    }

    private void UpdateTorchVolumeBySellerDistance()
    {
        if (_torchAudio == null)
            return;

        if (_sellerTransform == null)
        {
            PenjualController seller = FindObjectOfType<PenjualController>();
            if (seller != null)
                _sellerTransform = seller.transform;
        }

        if (_grillTransform == null && sateRoot != null)
        {
            _grillTransform = FindChildRecursive(sateRoot.transform, "SM_Churrasqueira_3");
            if (_grillTransform == null)
                _grillTransform = sateRoot.transform;
        }

        float targetVolume = bakarSoundVolume;
        if (_sellerTransform != null && _grillTransform != null)
        {
            Vector3 sellerPosition = _sellerTransform.position;
            Vector3 grillPosition = _grillTransform.position;
            sellerPosition.y = 0f;
            grillPosition.y = 0f;

            float distance = Vector3.Distance(sellerPosition, grillPosition);
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(
                torchFullVolumeDistance,
                Mathf.Max(torchFullVolumeDistance + 0.01f, torchQuietDistance),
                distance));
            targetVolume = Mathf.Lerp(bakarSoundVolume, Mathf.Min(bakarSoundVolume, torchFarVolume), fade);
        }

        _torchAudio.volume = Mathf.MoveTowards(
            _torchAudio.volume,
            targetVolume,
            Mathf.Max(0f, torchVolumeChangeSpeed) * Time.unscaledDeltaTime);
    }

    public bool TryToggleTorchFromHeldItem()
    {
        if (!CheckIfNearSateGrill())
            return false;

        SetTorchState(!_isTorchOn);
        PenjualController.TriggerHandActionOnPlayer();
        return true;
    }

    public bool TryHandleFInteraction()
    {
        if (!CheckIfNearSateGrill())
            return false;

        if (PlayerInventorySystem.Instance != null)
        {
            PlayerInventorySystem.SlotKind active = PlayerInventorySystem.Instance.ActiveSlot;
            if (active == PlayerInventorySystem.SlotKind.PemantikBara)
            {
                return TryToggleTorchFromHeldItem();
            }
            if (active != PlayerInventorySystem.SlotKind.SateMatang)
            {
                ShowBanner(
                    GameLocalization.L(
                        "Pilih Slot [1] Sate atau [2] Bara Torch!",
                        "Select Slot [1] Satay or [2] Grill Torch!"),
                    new Color(0.84f, 0.46f, 0.14f, 0.94f), 2.0f);
                return true;
            }
        }

        int remaining = GetRemainingSateCount();
        if (remaining == 0)
        {
            RestockAllSate();
            return true;
        }

        if (!_isTorchOn)
        {
            ShowBanner(
                GameLocalization.L(
                    "Bara padam! Pilih Slot [2] Bara Torch lalu tekan [F].",
                    "Grill is off! Select Slot [2] Grill Torch and press [F]."),
                new Color(0.84f, 0.46f, 0.14f, 0.94f), 2.2f);
            return true;
        }

        if (!IsSateCooked)
        {
            ShowBanner(
                GameLocalization.L($"SATE SEDANG DIBAKAR ({CookRemainingSeconds:0.0} DETIK)", $"GRILLING SATAY ({CookRemainingSeconds:0.0}s)"),
                new Color(0.86f, 0.48f, 0.12f, 0.94f), 1.8f);
            return true;
        }

        TryPickupSate();
        return true;
    }

    public string GetContextualFPrompt()
    {
        if (PlayerInventorySystem.Instance != null)
        {
            PlayerInventorySystem.SlotKind active = PlayerInventorySystem.Instance.ActiveSlot;
            if (active == PlayerInventorySystem.SlotKind.PemantikBara)
            {
                return _isTorchOn
                    ? GameLocalization.L("[F] Matikan Bara", "[F] Extinguish Grill")
                    : GameLocalization.L("[F] Nyalakan Bara", "[F] Light Grill");
            }
            if (active != PlayerInventorySystem.SlotKind.SateMatang)
            {
                return GameLocalization.L("Pilih [1] Sate / [2] Bara", "Use [1] Satay / [2] Torch");
            }
        }

        int remaining = GetRemainingSateCount();
        if (remaining == 0)
            return GameLocalization.L("[F] Isi Ulang Sate", "[F] Restock Satay");
        if (!_isTorchOn)
            return GameLocalization.L("Nyalakan di Slot [2]", "Light with Slot [2]");
        if (!IsSateCooked)
            return GameLocalization.L($"Membakar ({CookRemainingSeconds:0.0} dtk)", $"Grilling ({CookRemainingSeconds:0.0}s)");
        if (PlayerInventorySystem.Instance != null && TakenSateCount >= PlayerInventorySystem.Instance.MaxSateCapacity)
            return GameLocalization.L("Sate Penuh", "Satay Full");
        return GameLocalization.L($"[F] Ambil Sate ({remaining})", $"[F] Take Satay ({remaining})");
    }

    public void ResetGrillForNewShift()
    {
        foreach (GameObject item in _pickableSateItems)
        {
            if (item != null)
                item.SetActive(true);
        }
        _takenSateCount = 0;
        _sateCookProgress = 0f;
        SetTorchState(startTorchOnInPlayMode);
        if (PlayerInventorySystem.Instance != null)
            PlayerInventorySystem.Instance.SetSateCountSynced(0);
    }

    private void TryPickupSate()
    {
        if (!CheckIfNearSateGrill())
        {
            ShowBanner(
                GameLocalization.L("DEKATI SATE (~1M) UNTUK MENGAMBIL!", "MOVE CLOSER TO THE SATAY (~1M) TO TAKE IT!"),
                new Color(0.84f, 0.24f, 0.20f, 0.94f), 2.0f);
            return;
        }

        if (GetRemainingSateCount() == 0)
        {
            ShowBanner(
                GameLocalization.L("SATE DI PANGGANGAN HABIS. TEKAN [F] UNTUK ISI ULANG", "GRILL EMPTY. PRESS [F] TO RESTOCK"),
                new Color(0.75f, 0.42f, 0.12f, 0.94f), 2.2f);
            return;
        }

        if (!_isTorchOn)
        {
            ShowBanner(
                GameLocalization.L("TEKAN [F] UNTUK NYALAKAN TORCH SATE", "PRESS [F] TO LIGHT GRILL TORCH"),
                new Color(0.82f, 0.40f, 0.12f, 0.94f), 2.2f);
            return;
        }

        if (!IsSateCooked)
        {
            ShowBanner(
                GameLocalization.L($"SATE SEDANG DIBAKAR, TUNGGU {Mathf.Max(0f, sateCookDuration - _sateCookProgress):0.0} DETIK", $"GRILLING SATAY, WAIT {Mathf.Max(0f, sateCookDuration - _sateCookProgress):0.0}s"),
                new Color(0.86f, 0.48f, 0.12f, 0.94f), 2f);
            return;
        }

        if (PlayerInventorySystem.Instance != null && TakenSateCount >= PlayerInventorySystem.Instance.MaxSateCapacity)
        {
            ShowBanner(
                GameLocalization.L("INVENTORY SATE PENUH! SERAHKAN KE PEMBELI DENGAN [F]", "SATAY INVENTORY FULL! SERVE CUSTOMER WITH [F]"),
                new Color(0.82f, 0.42f, 0.12f, 0.94f), 2.2f);
            return;
        }

        GameObject targetSate = _highlightedSate;
        if (targetSate == null || !targetSate.activeInHierarchy)
        {
            targetSate = FindBestAvailableSateToPickup();
        }

        if (targetSate != null && targetSate.activeInHierarchy)
        {
            targetSate.SetActive(false);
            _takenSateCount++;
            if (PlayerInventorySystem.Instance != null)
            {
                PlayerInventorySystem.Instance.TryAddSate(1);
                _takenSateCount = PlayerInventorySystem.Instance.SateCount;
            }
            CharacterHandAnimator.TriggerGrabOnAll();
            PenjualController.TriggerHandActionOnPlayer();

            int total = Mathf.Max(_pickableSateItems.Count, _takenSateCount);
            ShowBanner(
                GameLocalization.L($"SATE MASUK INVENTORY ({_takenSateCount}/{total})", $"SATAY ADDED TO INVENTORY ({_takenSateCount}/{total})"),
                new Color(0.16f, 0.65f, 0.25f, 0.94f),
                2.0f
            );

            if (PembeliController.Instance != null)
            {
                PembeliController.Instance.OnSellerPickedUpSate(_takenSateCount);
            }
        }
        else
        {
            ShowBanner(
                GameLocalization.L("SEMUA SATE SUDAH DIAMBIL! TEKAN [F] UNTUK ISI ULANG", "ALL SATAY TAKEN! PRESS [F] TO RESTOCK"),
                new Color(0.75f, 0.45f, 0.10f, 0.94f),
                2.4f
            );
        }
    }

    private void RestockAllSate()
    {
        foreach (GameObject item in _pickableSateItems)
        {
            if (item != null)
                item.SetActive(true);
        }

        _takenSateCount = PlayerInventorySystem.Instance != null ? PlayerInventorySystem.Instance.SateCount : 0;
        _sateCookProgress = 0f;
        CharacterHandAnimator.TriggerGrabOnAll();
        PenjualController.TriggerHandActionOnPlayer();

        ShowBanner(
            GameLocalization.L("SATE DIISI ULANG KE PANGGANGAN!", "SATAY RESTOCKED ON THE GRILL!"),
            new Color(0.20f, 0.55f, 0.80f, 0.94f),
            2.0f
        );
    }

    public bool HasEnoughTakenSate(int requestedCount)
    {
        return TakenSateCount >= Mathf.Max(0, requestedCount);
    }

    public bool TryConsumeTakenSateForBuyer(int requestedCount, out GameObject sampleSkewer)
    {
        sampleSkewer = null;
        if (_pickableSateItems.Count == 0)
        {
            InitializePickableSateItems();
        }

        if (!HasEnoughTakenSate(requestedCount))
            return false;

        for (int i = 0; i < _pickableSateItems.Count; i++)
        {
            if (_pickableSateItems[i] != null)
            {
                sampleSkewer = _pickableSateItems[i];
                break;
            }
        }

        if (PlayerInventorySystem.Instance != null)
        {
            if (!PlayerInventorySystem.Instance.TryConsumeSate(requestedCount))
                return false;
            _takenSateCount = PlayerInventorySystem.Instance.SateCount;
        }
        else
        {
            _takenSateCount = Mathf.Max(0, _takenSateCount - requestedCount);
        }
        CharacterHandAnimator.TriggerGrabOnAll();
        PenjualController.TriggerHandActionOnPlayer();
        return true;
    }

    private void UpdateSateCooking(float deltaTime)
    {
        if (!_isTorchOn || GetRemainingSateCount() == 0 || IsSateCooked)
            return;

        _sateCookProgress = Mathf.Min(sateCookDuration, _sateCookProgress + deltaTime);
        if (IsSateCooked)
            ShowBanner(
                GameLocalization.L("SATE MATANG! TEKAN [F] UNTUK MENGAMBIL", "SATAY COOKED! PRESS [F] TO TAKE"),
                new Color(0.20f, 0.72f, 0.38f, 0.96f), 2.4f);
    }

    private void AnimateSateOnGrill()
    {
        float cookFactor = _isTorchOn ? Mathf.Clamp01(_sateCookProgress / Mathf.Max(0.1f, sateCookDuration)) : 0f;
        for (int i = 0; i < _pickableSateItems.Count; i++)
        {
            GameObject item = _pickableSateItems[i];
            if (item == null || !_sateBaseLocalPositions.TryGetValue(item, out Vector3 basePosition) ||
                !_sateBaseLocalRotations.TryGetValue(item, out Quaternion baseRotation))
                continue;

            if (!item.activeSelf || cookFactor <= 0f)
            {
                item.transform.localPosition = basePosition;
                item.transform.localRotation = baseRotation;
                continue;
            }

            float phase = Time.time * 4.2f + i * 1.35f;
            float bob = Mathf.Sin(phase) * 0.012f * cookFactor;
            float turn = Mathf.Sin(phase * 0.7f) * 1.8f * cookFactor;
            Vector3 localUp = item.transform.parent != null
                ? item.transform.parent.InverseTransformDirection(Vector3.up).normalized
                : Vector3.up;
            item.transform.localPosition = basePosition + localUp * bob;
            item.transform.localRotation = baseRotation * Quaternion.Euler(turn, 0f, -turn * 0.6f);
        }
    }

    private void DrawCookingProgressHud()
    {
        float progress = Mathf.Clamp01(_sateCookProgress / Mathf.Max(0.1f, sateCookDuration));
        float width = Mathf.Min(360f, Screen.width - 32f);
        float height = 58f;
        float x = (Screen.width - width) * 0.5f;
        float y = Mathf.Min(Screen.height * 0.82f, Screen.height - 116f);
        Rect panel = new Rect(x, y, width, height);
        Color heat = IsSateCooked
            ? new Color(0.28f, 0.92f, 0.48f, 0.98f)
            : new Color(1f, 0.48f + Mathf.Sin(Time.time * 5f) * 0.08f, 0.12f, 0.98f);
        AnomalyCameraAndSeatSystem.DrawRoundedCard(panel, new Color(0.035f, 0.045f, 0.06f, 0.94f), heat);

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        title.normal.textColor = Color.white;
        string status = IsSateCooked
            ? "SATE MATANG — SIAP DIAMBIL [G]"
            : $"MEMBAKAR SATE...  {_sateCookProgress:0.0} / {sateCookDuration:0.0} dtk";
        GUI.Label(new Rect(panel.x + 14f, panel.y + 5f, panel.width - 28f, 20f), status, title);

        Rect bar = new Rect(panel.x + 14f, panel.y + 32f, panel.width - 28f, 12f);
        DrawRect(bar, new Color(0.14f, 0.16f, 0.19f, 1f));
        DrawRect(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * progress, bar.height - 4f), heat);

        float spark = 0.5f + Mathf.Sin(Time.time * 11f) * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            float sparkX = panel.x + panel.width - 22f - i * 8f;
            float sparkY = panel.y + 13f + Mathf.Sin(Time.time * 7f + i * 1.8f) * 3f;
            DrawRect(new Rect(sparkX, sparkY, 3f, 3f), new Color(1f, 0.65f + spark * 0.3f, 0.18f, 0.9f));
        }
    }

    private GameObject FindBestAvailableSateToPickup()
    {
        Camera cam = GetCachedMainCamera();
        Ray lookRay = cam != null
            ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : new Ray(transform.position, transform.forward);

        GameObject bestItem = null;
        float bestScore = float.MaxValue;

        foreach (GameObject item in _pickableSateItems)
        {
            if (item == null || !item.activeInHierarchy)
                continue;

            Renderer r = item.GetComponentInChildren<Renderer>();
            Vector3 center = r != null ? r.bounds.center : item.transform.position;

            // Hitung jarak tegak lurus dari garis pandang kamera ke tusuk sate
            Vector3 toCenter = center - lookRay.origin;
            float proj = Vector3.Dot(toCenter, lookRay.direction);
            Vector3 closestPointOnRay = lookRay.origin + lookRay.direction * Mathf.Max(0f, proj);
            float perpDist = Vector3.Distance(center, closestPointOnRay);

            if (perpDist < bestScore)
            {
                bestScore = perpDist;
                bestItem = item;
            }
        }

        return bestItem;
    }

    private void ShowBanner(string text, Color color, float duration)
    {
        _statusBannerText = text;
        _statusBannerColor = color;
        _statusBannerTimer = duration;
    }

    private void ApplyHoldingPreviewEffect(float progress)
    {
        if (_torchLights == null)
            return;

        float flicker = 0.88f + 0.18f * Mathf.PerlinNoise(Time.time * 14f, 0f);
        foreach (Light l in _torchLights)
        {
            if (l == null)
                continue;

            l.enabled = true;
            if (!_isTorchOn)
            {
                l.intensity = Mathf.Lerp(0.08f, 0.7f, progress) * flicker;
            }
            else
            {
                l.intensity = Mathf.Lerp(0.7f, 0.08f, progress) * flicker;
            }
        }
    }

    private bool CheckIfNearSateGrill()
    {
        return IsSellerNearGrill(proximityPickupDistance);
    }

    public bool IsSellerNearGrill(float maxDistance)
    {
        if (sateRoot == null || _sellerTransform == null)
            AutoFindReferences();

        if (_sellerTransform == null || sateRoot == null)
            return false;

        if (!_hasGrillProximityBounds)
        {
            if (_grillTransform == null)
            {
                _grillTransform = FindChildRecursive(sateRoot.transform, "SM_Churrasqueira_3");
                if (_grillTransform == null)
                    _grillTransform = sateRoot.transform;
            }
            _grillProximityBounds = GetHierarchyBounds(_grillTransform);
            _hasGrillProximityBounds = _grillProximityBounds.size.sqrMagnitude > 0.01f;
        }

        Vector3 target = _hasGrillProximityBounds
            ? _grillProximityBounds.ClosestPoint(_sellerTransform.position)
            : _grillTransform.position;
        Vector2 sellerXZ = new Vector2(_sellerTransform.position.x, _sellerTransform.position.z);
        float minDistXZ = Vector2.Distance(sellerXZ, new Vector2(target.x, target.z));

        for (int i = 0; i < _pickableSateItems.Count; i++)
        {
            GameObject item = _pickableSateItems[i];
            if (item == null || !item.activeInHierarchy)
                continue;

            Renderer r = item.GetComponentInChildren<Renderer>();
            Vector3 itemPoint = r != null ? r.bounds.ClosestPoint(_sellerTransform.position) : item.transform.position;
            float itemDistXZ = Vector2.Distance(sellerXZ, new Vector2(itemPoint.x, itemPoint.z));
            if (itemDistXZ < minDistXZ)
                minDistXZ = itemDistXZ;
        }

        return minDistXZ <= maxDistance;
    }

    private bool CheckIfAimingOrClickingSate(out Vector2 screenPos, out GameObject hitSpecificSate)
    {
        screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        hitSpecificSate = null;

        Camera cam = GetCachedMainCamera();
        if (cam == null)
            return false;

        if (sateRoot == null && torchObject == null)
            AutoFindReferences();

        bool cursorUnlocked = Cursor.lockState != CursorLockMode.Locked;
        if (cursorUnlocked)
        {
            Vector3 mp = Input.mousePosition;
            screenPos = new Vector2(mp.x, Screen.height - mp.y);
            Ray mouseRay = cam.ScreenPointToRay(mp);
            if (RayHitsSateOrTorch(mouseRay, out hitSpecificSate))
                return true;
        }

        screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        return RayHitsSateOrTorch(centerRay, out hitSpecificSate);
    }

    private bool RayHitsSateOrTorch(Ray ray, out GameObject hitSpecificSate)
    {
        hitSpecificSate = null;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxInteractDistance, ~0, QueryTriggerInteraction.Collide);
        bool hitAnySateOrTorch = false;
        float closestSateDist = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform t = hit.collider.transform;

            // Cek apakah ray mengenai salah satu tusuk sate yang bisa diambil
            for (int i = 0; i < _pickableSateItems.Count; i++)
            {
                GameObject item = _pickableSateItems[i];
                if (item != null && item.activeInHierarchy && (t == item.transform || t.IsChildOf(item.transform)))
                {
                    hitAnySateOrTorch = true;
                    if (hit.distance < closestSateDist)
                    {
                        closestSateDist = hit.distance;
                        hitSpecificSate = item;
                    }
                }
            }

            if (sateRoot != null && (t == sateRoot.transform || t.IsChildOf(sateRoot.transform)))
                hitAnySateOrTorch = true;
            if (torchObject != null && (t == torchObject.transform || t.IsChildOf(torchObject.transform)))
                hitAnySateOrTorch = true;
        }

        if (hitAnySateOrTorch)
            return true;

        // Cadangan deteksi Bounding Box panggangan sate agar klik & tombol E selalu responsif dari segala sudut
        if (sateRoot != null)
        {
            Bounds b = GetHierarchyBounds(sateRoot.transform);
            b.Expand(24f);
            if (b.IntersectRay(ray, out float dist) && dist <= maxInteractDistance)
                return true;
        }

        if (torchObject != null)
        {
            Bounds tb = new Bounds(torchObject.transform.position, new Vector3(55f, 55f, 55f));
            if (tb.IntersectRay(ray, out float tDist) && tDist <= maxInteractDistance)
                return true;
        }

        return false;
    }

    private static Bounds GetHierarchyBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(root.position, Vector3.zero);
        bool hasAny = false;
        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer || !r.enabled)
                continue;
            if (!hasAny)
            {
                bounds = r.bounds;
                hasAny = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }
        return bounds;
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

    private int GetRemainingSateCount()
    {
        int count = 0;
        for (int i = 0; i < _pickableSateItems.Count; i++)
        {
            if (_pickableSateItems[i] != null && _pickableSateItems[i].activeInHierarchy)
                count++;
        }
        return count;
    }

    private void OnGUI()
    {
        if (WarungUISystem.Instance != null)
            return;

        if (AnomalyCameraAndSeatSystem.Instance != null &&
            (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
             AnomalyCameraAndSeatSystem.Instance.IsPaused ||
             AnomalyCameraAndSeatSystem.Instance.IsTransitioning ||
             AnomalyCameraAndSeatSystem.Instance.IsEndingActive))
            return;

        Vector2 cx = _clickScreenPos;
        if (cx.sqrMagnitude < 1f)
            cx = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        // 0. HUD Counter Sate yang Diambil (hanya digambar sendiri jika sistem HUD terpadu belum aktif)
        int totalSate = Mathf.Max(_pickableSateItems.Count, _takenSateCount);
        if (totalSate > 0 && AnomalyCameraAndSeatSystem.Instance == null)
        {
            float hudWidth = Mathf.Min(230f, Screen.width - 36f);
            Rect hudRect = new Rect(18f, 18f, hudWidth, 44f);
            DrawRect(hudRect, new Color(0.06f, 0.07f, 0.10f, 0.85f));
            DrawRect(new Rect(hudRect.x, hudRect.y, 4f, hudRect.height), new Color(1f, 0.65f, 0.18f, 1f));

            GUIStyle hudStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            hudStyle.normal.textColor = new Color(1f, 0.92f, 0.72f, 1f);
            GUI.Label(new Rect(hudRect.x + 14f, hudRect.y + 10f, hudRect.width - 20f, 24f),
                $"Sate Diambil: {_takenSateCount} / {totalSate}", hudStyle);
        }

        if (_isTorchOn && GetRemainingSateCount() > 0)
            DrawCookingProgressHud();

        // 1. Gambar Crosshair di layar
        Color crosshairColor = _isHoveringSate
            ? (_isTorchOn ? new Color(0.35f, 0.85f, 1f, 0.95f) : new Color(1f, 0.65f, 0.15f, 0.95f))
            : new Color(1f, 1f, 1f, 0.65f);

        float dotSize = _isHoveringSate ? 8f : 5f;
        DrawRect(new Rect(cx.x - dotSize * 0.5f, cx.y - dotSize * 0.5f, dotSize, dotSize), crosshairColor);

        if (_isHoveringSate)
        {
            float gap = _isHoldingClick ? 12f + Mathf.Sin(Time.time * 16f) * 3f : 10f;
            float len = 10f;
            DrawRect(new Rect(cx.x - gap - len, cx.y - 1.5f, len, 3f), crosshairColor);
            DrawRect(new Rect(cx.x + gap, cx.y - 1.5f, len, 3f), crosshairColor);
            DrawRect(new Rect(cx.x - 1.5f, cx.y - gap - len, 3f, len), crosshairColor);
            DrawRect(new Rect(cx.x - 1.5f, cx.y + gap, 3f, len), crosshairColor);
        }

        // 2. Efek Visual Saat Sedang Klik & Tahan Bagian Sate Selama 3 Detik
        if (_isHoldingClick)
        {
            float progress = Mathf.Clamp01(_holdTimer / Mathf.Max(0.1f, holdDuration));
            bool turningOn = !_isTorchOn;
            Color activeColor = turningOn
                ? new Color(1f, 0.52f, 0.12f, 0.95f)
                : new Color(0.25f, 0.80f, 1f, 0.95f);

            int segments = 16;
            int activeSegments = Mathf.CeilToInt(progress * segments);
            float radius = 34f + Mathf.Sin(Time.time * 14f) * 2.5f;

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                float px = cx.x + Mathf.Cos(angle) * radius;
                float py = cx.y + Mathf.Sin(angle) * radius;
                bool lit = i < activeSegments;
                float segSize = lit ? 7f : 4f;
                Color segCol = lit ? activeColor : new Color(0.2f, 0.2f, 0.2f, 0.65f);
                DrawRect(new Rect(px - segSize * 0.5f, py - segSize * 0.5f, segSize, segSize), segCol);
            }

            float rippleRadius = 16f + ((Time.time * 45f) % 28f);
            float rippleAlpha = Mathf.Clamp01(1f - (rippleRadius - 16f) / 28f) * 0.7f;
            Color rippleCol = new Color(activeColor.r, activeColor.g, activeColor.b, rippleAlpha);
            DrawRect(new Rect(cx.x - rippleRadius, cx.y - rippleRadius, rippleRadius * 2f, 2f), rippleCol);
            DrawRect(new Rect(cx.x - rippleRadius, cx.y + rippleRadius - 2f, rippleRadius * 2f, 2f), rippleCol);
            DrawRect(new Rect(cx.x - rippleRadius, cx.y - rippleRadius, 2f, rippleRadius * 2f), rippleCol);
            DrawRect(new Rect(cx.x + rippleRadius - 2f, cx.y - rippleRadius, 2f, rippleRadius * 2f), rippleCol);

            float boxW = Mathf.Min(360f, Screen.width - 32f);
            float boxH = 74f;
            Rect boxRect = new Rect((Screen.width - boxW) * 0.5f, Screen.height * 0.72f, boxW, boxH);
            DrawRect(boxRect, new Color(0.06f, 0.07f, 0.10f, 0.90f));
            DrawRect(new Rect(boxRect.x, boxRect.y, boxRect.width, 2f), activeColor);
            DrawRect(new Rect(boxRect.x, boxRect.yMax - 2f, boxRect.width, 2f), activeColor);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = Color.white;

            string actionLabel = turningOn
                ? $"MENYALAKAN TORCH SATE... ({_holdTimer:0.0} / {holdDuration:0.0} dtk)"
                : $"MEMATIKAN TORCH SATE... ({_holdTimer:0.0} / {holdDuration:0.0} dtk)";

            GUI.Label(new Rect(boxRect.x, boxRect.y + 8f, boxRect.width, 24f), actionLabel, titleStyle);

            Rect barBg = new Rect(boxRect.x + 20f, boxRect.y + 40f, boxRect.width - 40f, 20f);
            DrawRect(barBg, new Color(0.18f, 0.20f, 0.25f, 0.95f));

            Rect barFill = new Rect(barBg.x + 2f, barBg.y + 2f, (barBg.width - 4f) * progress, barBg.height - 4f);
            DrawRect(barFill, activeColor);

            GUIStyle pctStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
            pctStyle.normal.textColor = Color.white;
            GUI.Label(barBg, $"{Mathf.RoundToInt(progress * 100f)}%", pctStyle);
        }
        else if ((_isHoveringSate || _isNearSate) && _statusBannerTimer <= 0f)
        {
            int remaining = GetRemainingSateCount();
            float hintW = Mathf.Min(470f, Screen.width - 32f);
            float hintH = 54f;
            Rect hintRect = new Rect((Screen.width - hintW) * 0.5f, Screen.height * 0.75f, hintW, hintH);
            DrawRect(hintRect, new Color(0.06f, 0.07f, 0.10f, 0.85f));

            GUIStyle eStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            eStyle.normal.textColor = new Color(0.40f, 1f, 0.55f, 1f);

            string pickupLine;
            if (remaining == 0)
                pickupLine = "[Tekan R] Isi Ulang Panggangan Sate";
            else if (!_isTorchOn)
                pickupLine = "Nyalakan Torch untuk Membakar Sate";
            else if (!IsSateCooked)
                pickupLine = $"Sate Sedang Dibakar... ({Mathf.Max(0f, sateCookDuration - _sateCookProgress):0.0} dtk)";
            else
                pickupLine = $"[Tekan G] Ambil Sate Matang ({remaining} tersisa)";
            GUI.Label(new Rect(hintRect.x, hintRect.y + 4f, hintRect.width, 22f), pickupLine, eStyle);

            GUIStyle torchHintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold
            };
            torchHintStyle.normal.textColor = _isTorchOn
                ? new Color(0.45f, 0.90f, 1f, 1f)
                : new Color(1f, 0.75f, 0.30f, 1f);

            string torchLine = _isTorchOn
                ? "Torch Menyala — Sate Dipanggang"
                : "Arahkan ke Panggangan & Tahan Klik 3 Detik untuk Menyalakan Torch";
            GUI.Label(new Rect(hintRect.x, hintRect.y + 27f, hintRect.width, 22f), torchLine, torchHintStyle);
        }

        // 3. Banner Notifikasi saat Sate diambil atau Torch menyala/mati
        if (_statusBannerTimer > 0f && !string.IsNullOrEmpty(_statusBannerText))
        {
            float bw = Mathf.Min(380f, Screen.width - 32f);
            float bh = 44f;
            Rect bannerRect = new Rect((Screen.width - bw) * 0.5f, Screen.height * 0.18f, bw, bh);
            DrawRect(bannerRect, _statusBannerColor);

            GUIStyle bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };
            bannerStyle.normal.textColor = Color.white;
            GUI.Label(bannerRect, _statusBannerText, bannerStyle);
        }
    }
}
