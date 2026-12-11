using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PenjualController : MonoBehaviour
{
    [Header("Gerakan (WASD / Panah: Maju, Mundur, Kanan, Kiri)")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float sprintSpeed = 7.5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Referensi (Opsional)")]
    [Tooltip("Jika kosong, otomatis menggunakan Main Camera.")]
    [SerializeField] private Transform cameraTransform;

    [Header("Audio Langkah Kaki Penjual")]
    [Tooltip("Sound langkah kaki penjual (Assets/sound/langkahkaki.mp3).")]
    [SerializeField] private AudioClip footstepClip;
    [SerializeField] private float footstepVolume = 0.65f;

    private CharacterController _controller;
    private Animator _animator;
    private AudioSource _footstepAudioSource;
    private float _verticalVelocity;
    private Vector3 _smoothedHorizontalVelocity;
    private Vector3 _horizontalVelocityRef;
    private bool _hasSpeedParam;
    private bool _hasIsMovingParam;

    private class SitBoneState
    {
        public Transform bone;
        public Quaternion baseLocalRotation;
        public Quaternion currentLocalRotation;
        public Vector3 baseLocalPosition;
        public Vector3 localCharRight;
        public Vector3 localCharUp;
        public Vector3 localCharForward;
    }

    private SitBoneState _hipsBone;
    private Quaternion _charToHipsParent = Quaternion.identity;
    private float _hipsLocalHeight = 1f;
    private SitBoneState _spineBone;
    private SitBoneState _spine1Bone;
    private SitBoneState _spine2Bone;
    private SitBoneState _neckBone;
    private SitBoneState _headBone;
    private SitBoneState _leftShoulderBone;
    private SitBoneState _leftArmBone;
    private SitBoneState _leftForeArmBone;
    private SitBoneState _leftHandBone;
    private SitBoneState _rightShoulderBone;
    private SitBoneState _rightArmBone;
    private SitBoneState _rightForeArmBone;
    private SitBoneState _rightHandBone;
    private SitBoneState _leftUpLegBone;
    private SitBoneState _leftLegBone;
    private SitBoneState _leftFootBone;
    private SitBoneState _rightUpLegBone;
    private SitBoneState _rightLegBone;
    private SitBoneState _rightFootBone;
    private bool _sitBonesInitialized;
    private bool _wasInProceduralPoseLastFrame;
    private float _walkCyclePhase;
    private float _walkBlendWeight;
    private float _currentHorizSpeed;
    private bool _isMovingThisFrame;
    private float _grabActionTimer;
    private float _itemEquipTimer;
    private float _cachedCharWorldHeight = 1.75f;
    private int _lastHeldSlotIndex = -1;
    private readonly List<SitBoneState> _rightFingerBones = new List<SitBoneState>();
    private PenjualHeldItemVisuals _heldVisuals;
    private PenjualHeldItemVisuals.HeldItemKind _activeHeldKind = PenjualHeldItemVisuals.HeldItemKind.None;

    private static PenjualController _instance;

    public static void TriggerHandActionOnPlayer()
    {
        if (_instance == null)
            _instance = FindObjectOfType<PenjualController>();
        if (_instance != null)
            _instance.TriggerHandAction();
    }

    public void TriggerHandAction(float duration = 0.42f)
    {
        _grabActionTimer = Mathf.Max(_grabActionTimer, duration);
    }

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

    private void Reset()
    {
        ConfigureCharacterControllerBounds();
    }

    private void Awake()
    {
        // Cegah script berjalan jika tidak sengaja terpasang di objek environment/kota atau karakter pembeli
        if (gameObject.name == "scene" || gameObject.name == "Stadium" || transform.Find("Sketchfab_model") != null ||
            gameObject.name.ToLowerInvariant().Contains("pembeli") ||
            gameObject.name.ToLowerInvariant().Contains("anomali") ||
            GetComponent<PembeliController>() != null)
        {
            Debug.LogWarning($"PenjualController dinonaktifkan pada '{gameObject.name}' karena bukan karakter penjual.");
            enabled = false;
            return;
        }

        _instance = this;
        _controller = GetComponent<CharacterController>();
        _animator = GetComponentInChildren<Animator>();

        ConfigureCharacterControllerBounds();
        SnapToGround();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        CacheAnimatorParameters();
        CacheSittingBones();
        SetupFootstepAudio();

        CharacterHandAnimator existingHandAnim = GetComponent<CharacterHandAnimator>();
        if (existingHandAnim != null)
            existingHandAnim.enabled = false;
        CharacterHandAnimator.EnsureOnAllCharactersInScene();
    }

    public void ConfigureCharacterControllerBounds()
    {
        CharacterController cc = GetComponent<CharacterController>();
        if (cc == null)
            return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        float minY = float.PositiveInfinity;
        float maxY = float.NegativeInfinity;
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled)
                continue;
            if (r.GetComponent<Camera>() != null)
                continue;
            minY = Mathf.Min(minY, r.bounds.min.y);
            maxY = Mathf.Max(maxY, r.bounds.max.y);
        }

        float scaleY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
        float scaleXZ = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z)));

        if (!float.IsInfinity(minY) && !float.IsNegativeInfinity(maxY) && maxY > minY + 0.05f)
        {
            float worldHeight = maxY - minY;
            _cachedCharWorldHeight = worldHeight;
            float localHeight = worldHeight / scaleY;
            float localBottom = (minY - transform.position.y) / scaleY;

            cc.height = Mathf.Max(0.5f, localHeight);
            cc.radius = Mathf.Clamp((worldHeight * 0.16f) / scaleXZ, 0.1f, cc.height * 0.45f);
            cc.center = new Vector3(0f, localBottom + cc.height * 0.5f, 0f);
            cc.stepOffset = Mathf.Clamp(cc.height * 0.2f, 0.01f, cc.height * 0.45f);
        }
        else
        {
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
        }

        cc.skinWidth = Mathf.Clamp(0.02f / scaleY, 0.0005f, 0.08f);
        cc.minMoveDistance = 0.0001f;
    }

    private void SnapToGround()
    {
        EnsureGroundColliders();
        Physics.SyncTransforms();

        GameObject environment = GameObject.Find("Stadium") ?? GameObject.Find("scene");
        Transform environmentRoot = environment != null ? environment.transform : null;

        GameObject cart = GameObject.Find("gerobak");
        if (cart != null)
        {
            EnsureCollidersOnHierarchy(cart.transform, useBoxCollider: true);
        }

        PlaceOnGround(transform, environmentRoot);
        ConfigureCharacterControllerBounds();
        Physics.SyncTransforms();
    }

    private void PlaceOnGround(Transform objectRoot, Transform environmentRoot)
    {
        Renderer[] renderers = objectRoot.GetComponentsInChildren<Renderer>();
        float feetY = GetVisibleFeetY(objectRoot, renderers);

        if (float.IsInfinity(feetY))
            return;

        float rayStartY = Mathf.Max(feetY, objectRoot.position.y) + 100000f;
        Ray ray = new Ray(new Vector3(objectRoot.position.x, rayStartY, objectRoot.position.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 200000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearestVerticalDistance = float.PositiveInfinity;
        Vector3 groundPoint = Vector3.zero;
        bool foundGround = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == objectRoot || hit.collider.transform.IsChildOf(objectRoot))
                continue;
            if (environmentRoot != null && hit.collider.transform != environmentRoot && !hit.collider.transform.IsChildOf(environmentRoot))
                continue;
            if (hit.normal.y < 0.65f)
                continue;

            float verticalDistance = Mathf.Abs(hit.point.y - feetY);
            if (verticalDistance < nearestVerticalDistance)
            {
                nearestVerticalDistance = verticalDistance;
                groundPoint = hit.point;
                foundGround = true;
            }
        }

        if (!foundGround)
            return;

        float verticalOffset = groundPoint.y - feetY;
        if (Mathf.Abs(verticalOffset) < 0.005f)
            return;

        bool disableCharacterController = objectRoot == transform && _controller != null && _controller.enabled;
        if (disableCharacterController)
            _controller.enabled = false;

        objectRoot.position += Vector3.up * verticalOffset;

        if (disableCharacterController)
            _controller.enabled = true;
    }

    private static float GetVisibleFeetY(Transform objectRoot, Renderer[] renderers)
    {
        float rendererMinY = float.PositiveInfinity;
        foreach (Renderer objectRenderer in renderers)
        {
            if (objectRenderer == null || !objectRenderer.enabled)
                continue;
            rendererMinY = Mathf.Min(rendererMinY, objectRenderer.bounds.min.y);
        }

        return rendererMinY;
    }

    private static void EnsureCollidersOnHierarchy(Transform root, bool useBoxCollider)
    {
        MeshFilter[] meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null)
                continue;

            if (useBoxCollider)
            {
                mf.gameObject.AddComponent<BoxCollider>();
            }
            else
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }
    }

    private static void EnsureGroundColliders()
    {
        GameObject envRoot = GameObject.Find("Stadium") ?? GameObject.Find("scene");
        if (envRoot != null)
        {
            EnsureCollidersOnHierarchy(envRoot.transform, useBoxCollider: false);
        }
    }

    private void CacheAnimatorParameters()
    {
        if (_animator == null || _animator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in _animator.parameters)
        {
            if (param.nameHash == SpeedHash && param.type == AnimatorControllerParameterType.Float)
                _hasSpeedParam = true;
            else if (param.nameHash == IsMovingHash && param.type == AnimatorControllerParameterType.Bool)
                _hasIsMovingParam = true;
        }
    }

    private void Update()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        // Saat Penjual sedang duduk di kursi, Main Menu terbuka, Pause, Cutscene, atau Ending aktif, hentikan gerak CharacterController & gravitasi
        bool isBlockedByUiOrState = AnomalyCameraAndSeatSystem.Instance != null &&
                                    (AnomalyCameraAndSeatSystem.Instance.IsGameOver ||
                                     AnomalyCameraAndSeatSystem.Instance.IsEndingActive ||
                                     AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
                                     AnomalyCameraAndSeatSystem.Instance.IsPaused ||
                                     AnomalyCameraAndSeatSystem.Instance.IsTransitioning);
        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene)
            isBlockedByUiOrState = true;

        bool isSeatedOrTransitioning = AnomalyCameraAndSeatSystem.Instance != null &&
                                       (AnomalyCameraAndSeatSystem.Instance.IsPlayerSeatedOnChair ||
                                        AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend > 0.01f);

        if (isBlockedByUiOrState || isSeatedOrTransitioning || _controller == null || !_controller.enabled)
        {
            _verticalVelocity = 0f;
            _smoothedHorizontalVelocity = Vector3.zero;
            _currentHorizSpeed = 0f;
            _isMovingThisFrame = false;
            UpdateAnimator(0f, false);
            UpdateFootstepAudio(false, false);
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // Dukung tombol WASD maupun tombol Panah (Kiri, Kanan, Maju, Mundur)
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) horizontal = -1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) horizontal = 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) vertical = -1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) vertical = 1f;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : transform.right;

        forward.y = 0f;
        right.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
            forward = transform.forward;
        if (right.sqrMagnitude < 0.0001f)
            right = transform.right;

        forward.Normalize();
        right.Normalize();

        // Pada mode kamera di kepala (First-Person POV), hadap badan penjual mengikuti arah pandang kamera
        // agar saat berjalan ke kiri (A), kanan (D), atau mundur (S), kepala tidak berputar balik membelakangi gerobak
        ThirdPersonCamera camScript = cameraTransform != null ? cameraTransform.GetComponent<ThirdPersonCamera>() : null;
        bool isFirstPerson = camScript == null || camScript.IsFirstPersonView;

        if (isFirstPerson && forward.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(forward),
                rotationSpeed * Time.deltaTime
            );
        }

        Vector3 moveDir = Vector3.zero;
        bool isMoving = Mathf.Abs(horizontal) > 0.01f || Mathf.Abs(vertical) > 0.01f;

        if (isMoving)
        {
            moveDir = (forward * vertical + right * horizontal).normalized;

            if (!isFirstPerson && moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float horizontalScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float movementScale = Mathf.Max(1f, horizontalScale * 0.55f);
        float currentSpeed = isMoving
            ? (isSprinting ? sprintSpeed : walkSpeed) * movementScale
            : 0f;

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        float verticalScale = Mathf.Max(1f, Mathf.Abs(transform.lossyScale.y) * 0.55f);
        _verticalVelocity += gravity * verticalScale * Time.deltaTime;

        Vector3 targetHorizontalVelocity = moveDir * currentSpeed;
        _smoothedHorizontalVelocity = Vector3.SmoothDamp(
            _smoothedHorizontalVelocity,
            targetHorizontalVelocity,
            ref _horizontalVelocityRef,
            0.10f
        );

        Vector3 velocity = _smoothedHorizontalVelocity;
        velocity.y = _verticalVelocity;

        _controller.Move(velocity * Time.deltaTime);

        _currentHorizSpeed = _smoothedHorizontalVelocity.magnitude;
        _isMovingThisFrame = isMoving && _currentHorizSpeed > 0.15f;
        UpdateAnimator(_currentHorizSpeed, isMoving);
        UpdateFootstepAudio(_isMovingThisFrame, isSprinting);
    }

    private void SetupFootstepAudio()
    {
        _footstepAudioSource = GetComponent<AudioSource>();
        if (_footstepAudioSource == null)
        {
            _footstepAudioSource = gameObject.AddComponent<AudioSource>();
        }

        if (footstepClip == null && _footstepAudioSource.clip != null)
        {
            footstepClip = _footstepAudioSource.clip;
        }

#if UNITY_EDITOR
        if (footstepClip == null)
        {
            footstepClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sound/langkahkaki.mp3")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/langkahkaki.mp3")
                        ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/karakter/hantu/sound/langkahkaki.mp3");
            if (footstepClip == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("langkahkaki t:AudioClip");
                if (guids.Length > 0)
                    footstepClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }
#endif

        if (footstepClip == null)
        {
            footstepClip = Resources.Load<AudioClip>("Sounds/langkahkaki") ?? Resources.Load<AudioClip>("langkahkaki");
        }

        if (footstepClip == null)
        {
            AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
            foreach (AudioClip c in loadedClips)
            {
                if (c != null && c.name.ToLowerInvariant().Contains("langkahkaki"))
                {
                    footstepClip = c;
                    break;
                }
            }
        }

        if (footstepClip != null && footstepClip.loadState == AudioDataLoadState.Unloaded)
        {
            footstepClip.LoadAudioData();
        }

        _footstepAudioSource.clip = footstepClip;
        _footstepAudioSource.loop = true;
        _footstepAudioSource.playOnAwake = false;
        _footstepAudioSource.spatialBlend = 0f;
        _footstepAudioSource.volume = footstepVolume;
    }

    private void UpdateFootstepAudio(bool isMovingNow, bool isSprinting)
    {
        if (_footstepAudioSource == null)
            return;

        if (_footstepAudioSource.clip == null && footstepClip != null)
            _footstepAudioSource.clip = footstepClip;

        if (isMovingNow && _footstepAudioSource.clip != null)
        {
            _footstepAudioSource.pitch = isSprinting ? 1.28f : 1.0f;
            _footstepAudioSource.volume = footstepVolume;
            if (!_footstepAudioSource.isPlaying)
            {
                _footstepAudioSource.Play();
            }
        }
        else
        {
            if (_footstepAudioSource.isPlaying)
            {
                _footstepAudioSource.Pause();
            }
        }
    }

    private void UpdateAnimator(float currentSpeed, bool isMoving)
    {
        if (_animator == null || _animator.runtimeAnimatorController == null)
            return;

        if (_hasSpeedParam)
            _animator.SetFloat(SpeedHash, currentSpeed);

        if (_hasIsMovingParam)
            _animator.SetBool(IsMovingHash, isMoving);
    }

    private void CacheSittingBones()
    {
        Transform hipsT = null, spineT = null, spine1T = null, spine2T = null, neckT = null, headT = null;
        Transform lShoulderT = null, lArmT = null, lForeArmT = null, lHandT = null;
        Transform rShoulderT = null, rArmT = null, rForeArmT = null, rHandT = null;
        Transform lUpLegT = null, lLegT = null, lFootT = null;
        Transform rUpLegT = null, rLegT = null, rFootT = null;

        Transform[] all = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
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
            else if (n.EndsWith("leftupleg") || n.EndsWith("l_thigh"))
                lUpLegT = t;
            else if (n.EndsWith("leftleg") || n.EndsWith("l_calf"))
                lLegT = t;
            else if (n.EndsWith("leftfoot") || n.EndsWith("l_foot"))
                lFootT = t;
            else if (n.EndsWith("rightupleg") || n.EndsWith("r_thigh"))
                rUpLegT = t;
            else if (n.EndsWith("rightleg") || n.EndsWith("r_calf"))
                rLegT = t;
            else if (n.EndsWith("rightfoot") || n.EndsWith("r_foot"))
                rFootT = t;
        }

        // Turunkan kedua lengan dari T-Pose bawaan FBX agar selalu natural di samping tubuh
        RelaxArmFromTPoseIfNeeded(lArmT, lForeArmT, isLeft: true);
        RelaxArmFromTPoseIfNeeded(rArmT, rForeArmT, isLeft: false);

        _hipsBone = CreateSitBoneState(hipsT);
        _spineBone = CreateSitBoneState(spineT);
        _spine1Bone = CreateSitBoneState(spine1T);
        _spine2Bone = CreateSitBoneState(spine2T);
        _neckBone = CreateSitBoneState(neckT);
        _headBone = CreateSitBoneState(headT);
        _leftShoulderBone = CreateSitBoneState(lShoulderT);
        _leftArmBone = CreateSitBoneState(lArmT);
        _leftForeArmBone = CreateSitBoneState(lForeArmT);
        _leftHandBone = CreateSitBoneState(lHandT);
        _rightShoulderBone = CreateSitBoneState(rShoulderT);
        _rightArmBone = CreateSitBoneState(rArmT);
        _rightForeArmBone = CreateSitBoneState(rForeArmT);
        _rightHandBone = CreateSitBoneState(rHandT);
        _leftUpLegBone = CreateSitBoneState(lUpLegT);
        _leftLegBone = CreateSitBoneState(lLegT);
        _leftFootBone = CreateSitBoneState(lFootT);
        _rightUpLegBone = CreateSitBoneState(rUpLegT);
        _rightLegBone = CreateSitBoneState(rLegT);
        _rightFootBone = CreateSitBoneState(rFootT);

        if (_hipsBone != null && _hipsBone.bone != null)
        {
            Transform hipsParent = _hipsBone.bone.parent != null ? _hipsBone.bone.parent : transform;
            _charToHipsParent = Quaternion.Inverse(hipsParent.rotation) * transform.rotation;
            _hipsLocalHeight = Mathf.Max(0.01f, _hipsBone.bone.localPosition.magnitude);
        }

        _sitBonesInitialized = _leftUpLegBone != null || _rightUpLegBone != null || _hipsBone != null || _leftArmBone != null;

        _rightFingerBones.Clear();
        if (_rightHandBone != null && _rightHandBone.bone != null)
        {
            foreach (Transform t in _rightHandBone.bone.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t == _rightHandBone.bone)
                    continue;
                string fn = t.name.ToLowerInvariant();
                if (fn.Contains("_end") || fn.Contains("_skin") || fn.Contains("helditemsocket"))
                    continue;
                if (fn.Contains("thumb") || fn.Contains("index") || fn.Contains("middle") ||
                    fn.Contains("ring") || fn.Contains("pinky") || fn.Contains("finger"))
                {
                    SitBoneState fState = CreateSitBoneState(t);
                    if (fState != null)
                        _rightFingerBones.Add(fState);
                }
            }

            if (_heldVisuals == null)
            {
                _heldVisuals = GetComponent<PenjualHeldItemVisuals>();
                if (_heldVisuals == null)
                    _heldVisuals = gameObject.AddComponent<PenjualHeldItemVisuals>();
            }

            Quaternion baseHandToCharRot = Quaternion.LookRotation(_rightHandBone.localCharForward, _rightHandBone.localCharUp);
            _heldVisuals.Initialize(_rightHandBone.bone, baseHandToCharRot, _cachedCharWorldHeight);
        }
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

        if (angleFromDown > 18f)
        {
            float sideSign = isLeft ? -1f : 1f;
            Vector3 desiredDir = (-transform.up * 0.968f + transform.right * (sideSign * 0.245f) - transform.forward * 0.02f).normalized;
            Quaternion adjust = Quaternion.FromToRotation(currentDir, desiredDir);
            upperArm.rotation = adjust * upperArm.rotation;
        }
    }

    private SitBoneState CreateSitBoneState(Transform bone)
    {
        if (bone == null)
            return null;

        Quaternion charToBone = Quaternion.Inverse(bone.rotation) * transform.rotation;
        return new SitBoneState
        {
            bone = bone,
            baseLocalRotation = bone.localRotation,
            currentLocalRotation = bone.localRotation,
            baseLocalPosition = bone.localPosition,
            localCharRight = (charToBone * Vector3.right).normalized,
            localCharUp = (charToBone * Vector3.up).normalized,
            localCharForward = (charToBone * Vector3.forward).normalized
        };
    }

    private void LateUpdate()
    {
        if (!_sitBonesInitialized)
            return;

        UpdateHeldItemStateAndProps();

        // 1. Cutscene Acting (Happy / Bad / Secret)
        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene)
        {
            _wasInProceduralPoseLastFrame = true;
            WarungEndingType ending = EndingCutsceneController.Instance.CurrentEnding;
            if (ending == WarungEndingType.Bad)
            {
                ApplyGameOverDeathAnimation(EndingCutsceneController.Instance.TotalElapsed);
            }
            else if (ending == WarungEndingType.Secret)
            {
                ApplySecretCutsceneAnimation(
                    EndingCutsceneController.Instance.CurrentBeatIndex,
                    EndingCutsceneController.Instance.CurrentBeatElapsed
                );
            }
            else
            {
                ApplyHappyCutsceneAnimation(
                    EndingCutsceneController.Instance.CurrentBeatIndex,
                    EndingCutsceneController.Instance.CurrentBeatElapsed
                );
            }
            return;
        }

        // 2. Game Over / Bad Ending Pose
        float rawGameOver = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.GameOverAnimBlend
            : 0f;

        if (rawGameOver > 0.001f)
        {
            _wasInProceduralPoseLastFrame = true;
            float elapsed = AnomalyCameraAndSeatSystem.Instance != null
                ? AnomalyCameraAndSeatSystem.Instance.GameOverElapsedTime
                : 1f;
            ApplyGameOverDeathAnimation(elapsed);
            return;
        }

        // 3. Duduk di Kursi Plastik
        float rawSit = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend
            : 0f;

        if (rawSit > 0.001f)
        {
            _wasInProceduralPoseLastFrame = true;
            float smoothSit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rawSit));
            float lerpFactor = 1f - Mathf.Exp(-12f * Mathf.Max(0.0001f, Time.deltaTime));

            if (_hipsBone != null && _hipsBone.bone != null)
                _hipsBone.bone.localPosition = _hipsBone.baseLocalPosition;

            ApplySitBone(_leftUpLegBone, -84f * smoothSit, 0f, -3f * smoothSit, lerpFactor);
            ApplySitBone(_rightUpLegBone, -84f * smoothSit, 0f, 3f * smoothSit, lerpFactor);
            ApplySitBone(_leftLegBone, 84f * smoothSit, 0f, 0f, lerpFactor);
            ApplySitBone(_rightLegBone, 84f * smoothSit, 0f, 0f, lerpFactor);
            ApplySitBone(_leftFootBone, 0f, 0f, 0f, lerpFactor);
            ApplySitBone(_rightFootBone, 0f, 0f, 0f, lerpFactor);
            ApplySitBone(_spineBone, (4f + Mathf.Sin(Time.time * 2.0f) * 1.2f) * smoothSit, 0f, 0f, lerpFactor);
            ApplySitBone(_hipsBone, 0f, 0f, 0f, lerpFactor);

            // Tangan rileks di pangkuan saat duduk
            ApplySitBone(_leftArmBone, -32f * smoothSit, 10f * smoothSit, -4f * smoothSit, lerpFactor);
            ApplySitBone(_rightArmBone, -32f * smoothSit, -10f * smoothSit, 4f * smoothSit, lerpFactor);
            ApplySitBone(_leftForeArmBone, -48f * smoothSit, 12f * smoothSit, 0f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -48f * smoothSit, -12f * smoothSit, 0f, lerpFactor);
            return;
        }

        // 4. Berdiri & Berjalan Natural (tidak pernah T-Pose!)
        ApplyStandingAndWalkingAnimation();
    }

    private void UpdateHeldItemStateAndProps()
    {
        if (_heldVisuals == null)
            return;

        PenjualHeldItemVisuals.HeldItemKind prevKind = _activeHeldKind;
        _activeHeldKind = _heldVisuals.ResolveActiveHeldKind(
            out int sateCount,
            out bool isTorchOn,
            out float igniteProgress,
            out bool isCameraOpen,
            out bool hasAnomalyLock);

        int currentSlot = PlayerInventorySystem.Instance != null ? PlayerInventorySystem.Instance.SelectedSlotIndex : -1;
        if (_activeHeldKind != prevKind || (currentSlot != _lastHeldSlotIndex && _activeHeldKind != PenjualHeldItemVisuals.HeldItemKind.None))
        {
            if (_activeHeldKind != PenjualHeldItemVisuals.HeldItemKind.None)
                _itemEquipTimer = 0.34f;
        }
        _lastHeldSlotIndex = currentSlot;

        float actionProgress = Mathf.Clamp01(_grabActionTimer / 0.42f);
        _heldVisuals.UpdateVisuals(
            _activeHeldKind,
            sateCount,
            isTorchOn,
            igniteProgress,
            isCameraOpen,
            hasAnomalyLock,
            actionProgress,
            Time.unscaledTime);
    }

    private void ApplyStandingAndWalkingAnimation()
    {
        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        float lerpFactor = 1f - Mathf.Exp(-10f * dt);

        _walkBlendWeight = Mathf.MoveTowards(_walkBlendWeight, _isMovingThisFrame ? 1f : 0f, dt * 5.2f);
        if (_isMovingThisFrame)
            _walkCyclePhase += dt * 7.2f;

        if (_grabActionTimer > 0f)
            _grabActionTimer = Mathf.Max(0f, _grabActionTimer - dt);
        if (_itemEquipTimer > 0f)
            _itemEquipTimer = Mathf.Max(0f, _itemEquipTimer - dt);

        float t = Time.time;
        float w = Mathf.SmoothStep(0f, 1f, _walkBlendWeight);
        float s = Mathf.Sin(_walkCyclePhase);
        float c = Mathf.Cos(_walkCyclePhase);

        if (_hipsBone != null && _hipsBone.bone != null)
        {
            float bob = (Mathf.Sin(t * 1.45f) * 0.003f * (1f - w)) + (Mathf.Abs(s) * 0.014f * w);
            Vector3 upDir = (_charToHipsParent * Vector3.up).normalized;
            _hipsBone.bone.localPosition = Vector3.Lerp(
                _hipsBone.bone.localPosition,
                _hipsBone.baseLocalPosition + upDir * (_hipsLocalHeight * bob),
                lerpFactor
            );
        }

        float idleShift = Mathf.Sin(t * 0.62f) * (1f - w);
        ApplySitBone(_hipsBone, 1.5f * w, -s * 4.5f * w + idleShift * 1.6f, c * 2.5f * w + idleShift * 1.2f, lerpFactor);
        float breath = Mathf.Sin(t * 1.45f) * 1.2f + Mathf.Sin(t * 0.62f) * 0.5f;
        ApplySitBone(_spineBone, breath + 2f * w, s * 3.5f * w - idleShift * 1.2f, 0f, lerpFactor);
        ApplySitBone(_spine1Bone, breath * 0.8f, s * 3.5f * w, 0f, lerpFactor);
        ApplySitBone(_spine2Bone, breath * 0.6f, s * 2.0f * w, 0f, lerpFactor);
        ApplySitBone(_neckBone, Mathf.Sin(t * 1.15f) * 1.1f, Mathf.Sin(t * 0.65f) * 2.5f * (1f - w), 0f, lerpFactor);
        ApplySitBone(_headBone, Mathf.Sin(t * 1.15f) * 1.2f, Mathf.Sin(t * 0.65f) * 3.5f * (1f - w), 0f, lerpFactor);

        // Kaki
        float lThigh = Mathf.Lerp(0f, s * 26f, w);
        float rThigh = Mathf.Lerp(0f, -s * 26f, w);
        float lKnee = Mathf.Lerp(2f, Mathf.Max(0f, -c) * 38f, w);
        float rKnee = Mathf.Lerp(2f, Mathf.Max(0f, c) * 38f, w);
        ApplySitBone(_leftUpLegBone, lThigh, 0f, -1.5f, lerpFactor);
        ApplySitBone(_rightUpLegBone, rThigh, 0f, 1.5f, lerpFactor);
        ApplySitBone(_leftLegBone, lKnee, 0f, 0f, lerpFactor);
        ApplySitBone(_rightLegBone, rKnee, 0f, 0f, lerpFactor);
        ApplySitBone(_leftFootBone, -lThigh * 0.25f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightFootBone, -rThigh * 0.25f, 0f, 0f, lerpFactor);

        // Lengan kiri rileks di samping badan & mengayun alami saat berjalan
        float idleSwayL = Mathf.Sin(t * 1.45f) * 2.2f + Mathf.Sin(t * 0.62f) * 1.2f;
        float idleSwayR = Mathf.Sin(t * 1.45f + 1.1f) * 2.2f + Mathf.Sin(t * 0.62f + 0.8f) * 1.2f;
        ApplySitBone(_leftShoulderBone, Mathf.Sin(t * 1.45f) * 0.9f, 0f, Mathf.Sin(t * 1.6f) * 1.4f, lerpFactor);
        ApplySitBone(_leftArmBone, Mathf.Lerp(idleSwayL, -s * 20f, w), 0f, -3.5f, lerpFactor);
        ApplySitBone(_leftForeArmBone, Mathf.Lerp(-16f, -20f - Mathf.Max(0f, s) * 18f, w), 8f, 0f, lerpFactor);
        ApplySitBone(_leftHandBone, Mathf.Sin(t * 1.45f + 0.5f) * 2f, 0f, 0f, lerpFactor);

        // Lengan kanan: pose membawa item natural di sudut kanan-bawah POV & ayunan alami saat diam/jalan
        float actP = _grabActionTimer > 0f ? Mathf.Clamp01(1f - (_grabActionTimer / 0.42f)) : 0f;
        float actionSwing = _grabActionTimer > 0f ? Mathf.Sin(actP * Mathf.PI) * (1f - 0.16f * actP) : 0f;
        float eqP = _itemEquipTimer > 0f ? Mathf.Clamp01(1f - (_itemEquipTimer / 0.34f)) : 0f;
        float equipDip = _itemEquipTimer > 0f ? Mathf.Sin(eqP * Mathf.PI) : 0f;
        float rightArmLerp = _activeHeldKind != PenjualHeldItemVisuals.HeldItemKind.None
            ? (1f - Mathf.Exp(-12f * dt))
            : lerpFactor;

        if (_activeHeldKind == PenjualHeldItemVisuals.HeldItemKind.None)
        {
            ApplySitBone(_rightShoulderBone, -actionSwing * 4f + Mathf.Sin(t * 1.45f) * 0.9f, 0f, -Mathf.Sin(t * 1.6f) * 1.4f, lerpFactor);
            ApplySitBone(_rightArmBone, Mathf.Lerp(idleSwayR, s * 20f, w) - actionSwing * 34f, -actionSwing * 8f, 3.5f, lerpFactor);
            ApplySitBone(_rightForeArmBone, Mathf.Lerp(-16f, -20f - Mathf.Max(0f, -s) * 18f, w) - actionSwing * 28f, -8f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, actionSwing * 12f + Mathf.Sin(t * 1.45f + 0.4f) * 2f, 0f, 0f, lerpFactor);
            ApplyRightFingerCurl(5f, lerpFactor);
        }
        else
        {
            float camPitch = cameraTransform != null
                ? Mathf.Asin(Mathf.Clamp(cameraTransform.forward.y, -0.8f, 0.8f)) * Mathf.Rad2Deg
                : 0f;
            float pitchComp = -Mathf.Clamp(camPitch, -24f, 26f) * 0.30f;

            bool camOpen = AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsCameraOpen;
            bool torchLit = SateTorchController.Instance != null && SateTorchController.Instance.IsTorchOn;

            // Sudut lengan rileks setinggi dada-bawah/kanan agar prop & tangan terasa natural dan tidak terlalu tinggi di POV
            float holdArmPitch = -42f;
            float holdArmYaw = -12f;
            float holdForePitch = -74f;
            float holdForeYaw = -10f;
            float handPitch = 8f;
            float handYaw = -6f;
            float handRoll = -10f;

            switch (_activeHeldKind)
            {
                case PenjualHeldItemVisuals.HeldItemKind.PemantikBara:
                    holdArmPitch = torchLit ? -46f : -40f;
                    holdForePitch = torchLit ? -68f : -74f;
                    handPitch = torchLit ? 12f : 6f;
                    handRoll = -8f;
                    break;

                case PenjualHeldItemVisuals.HeldItemKind.KameraDetektor:
                    holdArmPitch = camOpen ? -52f : -41f;
                    holdArmYaw = camOpen ? -16f : -12f;
                    holdForePitch = camOpen ? -78f : -74f;
                    handPitch = camOpen ? 4f : 8f;
                    handYaw = -6f;
                    handRoll = -6f;
                    break;

                case PenjualHeldItemVisuals.HeldItemKind.CatatanRahasia:
                    holdArmPitch = -44f;
                    holdArmYaw = -18f;
                    holdForePitch = -76f;
                    holdForeYaw = -14f;
                    handPitch = -6f;
                    handYaw = 12f;
                    handRoll = -14f;
                    break;
            }

            float breathHold = Mathf.Sin(t * 1.45f) * 1.1f + Mathf.Sin(t * 0.62f) * 0.5f;
            float walkArmSwing = (-c * 5.0f + Mathf.Sin(_walkCyclePhase * 2f) * 1.8f) * w;
            float walkForeCushion = (Mathf.Sin(_walkCyclePhase * 2f) * 2.6f + c * 1.4f) * w;
            float walkWristLag = (-Mathf.Cos(_walkCyclePhase * 2f) * 2.4f) * w;
            float walkSwayYaw = (s * 3.0f) * w;

            ApplySitBone(_rightShoulderBone, -2f - actionSwing * 3.5f + breathHold * 0.5f, 0f, 2.5f, rightArmLerp);
            ApplySitBone(_rightArmBone,
                holdArmPitch + pitchComp + breathHold + walkArmSwing + equipDip * 24f - actionSwing * 15f,
                holdArmYaw + walkSwayYaw,
                4f,
                rightArmLerp);
            ApplySitBone(_rightForeArmBone,
                holdForePitch - breathHold * 0.7f - walkForeCushion + equipDip * 16f + actionSwing * 22f,
                holdForeYaw,
                -actionSwing * 6f,
                rightArmLerp);
            ApplySitBone(_rightHandBone,
                handPitch + walkWristLag + actionSwing * 14f,
                handYaw,
                handRoll - actionSwing * 8f,
                rightArmLerp);

            float curlDeg = _activeHeldKind == PenjualHeldItemVisuals.HeldItemKind.CatatanRahasia ? 22f : 32f;
            ApplyRightFingerCurl(curlDeg, rightArmLerp);
        }
    }

    private void ApplyRightFingerCurl(float curlDegrees, float lerpFactor)
    {
        for (int i = 0; i < _rightFingerBones.Count; i++)
        {
            float stagger = ((i % 3) - 1) * 4f;
            float yawOffset = (i % 2 == 0) ? 3f : -2f;
            ApplySitBone(_rightFingerBones[i], curlDegrees + stagger, yawOffset, 0f, lerpFactor);
        }
    }

    private void ApplyHappyCutsceneAnimation(int beatIndex, float beatElapsed)
    {
        float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        float lerpFactor = 1f - Mathf.Exp(-7.5f * dt);
        float t = Time.unscaledTime;

        if (_hipsBone != null && _hipsBone.bone != null)
            _hipsBone.bone.localPosition = Vector3.Lerp(_hipsBone.bone.localPosition, _hipsBone.baseLocalPosition, lerpFactor);

        ApplySitBone(_hipsBone, 0f, Mathf.Sin(t * 0.8f) * 3f, 0f, lerpFactor);
        ApplySitBone(_leftUpLegBone, -2f, 0f, -2.5f, lerpFactor);
        ApplySitBone(_rightUpLegBone, 2f, 0f, 2.5f, lerpFactor);
        ApplySitBone(_leftLegBone, 4f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightLegBone, 3f, 0f, 0f, lerpFactor);
        ApplySitBone(_leftFootBone, 0f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightFootBone, 0f, 0f, 0f, lerpFactor);

        float breath = Mathf.Sin(t * 1.8f) * 1.8f;
        ApplySitBone(_spineBone, breath, Mathf.Sin(t * 0.9f) * 3f, 0f, lerpFactor);
        ApplySitBone(_spine1Bone, breath * 0.8f, 0f, 0f, lerpFactor);
        ApplySitBone(_spine2Bone, breath * 0.6f, 0f, 0f, lerpFactor);

        if (beatIndex == 0)
        {
            // Menghela napas lega & menyeka kening dengan tangan kanan
            float wipe = Mathf.Sin(Mathf.Clamp01(beatElapsed / 2.4f) * Mathf.PI);
            ApplySitBone(_neckBone, -4f + wipe * 6f, Mathf.Sin(t * 1.2f) * 6f, 0f, lerpFactor);
            ApplySitBone(_headBone, -5f + wipe * 8f, Mathf.Sin(t * 1.2f) * 8f, 0f, lerpFactor);

            ApplySitBone(_leftShoulderBone, 0f, 0f, -2f, lerpFactor);
            ApplySitBone(_rightShoulderBone, -6f * wipe, 0f, 4f * wipe, lerpFactor);
            ApplySitBone(_leftArmBone, 4f, 8f, -4f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -24f, 10f, 0f, lerpFactor);

            ApplySitBone(_rightArmBone, Mathf.Lerp(2f, -68f, wipe), Mathf.Lerp(-6f, -18f, wipe), Mathf.Lerp(4f, 18f, wipe), lerpFactor);
            ApplySitBone(_rightForeArmBone, Mathf.Lerp(-20f, -92f, wipe), Mathf.Lerp(-8f, -25f, wipe), 0f, lerpFactor);
            ApplySitBone(_rightHandBone, -12f * wipe, 0f, Mathf.Sin(t * 5f) * 8f * wipe, lerpFactor);
        }
        else if (beatIndex == 1)
        {
            // Melambaikan tangan kanan dengan hangat ke arah jalan / meja pembeli
            float wave = Mathf.Sin(t * 5.2f);
            ApplySitBone(_neckBone, -3f, Mathf.Sin(t * 1.1f) * 8f, 0f, lerpFactor);
            ApplySitBone(_headBone, -4f, Mathf.Sin(t * 1.1f) * 10f, Mathf.Sin(t * 1.5f) * 3f, lerpFactor);

            ApplySitBone(_leftShoulderBone, 0f, 0f, -2f, lerpFactor);
            ApplySitBone(_rightShoulderBone, -10f, 0f, 8f, lerpFactor);
            ApplySitBone(_leftArmBone, 3f, 6f, -4f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -22f, 8f, 0f, lerpFactor);

            ApplySitBone(_rightArmBone, -88f, -12f, 22f + wave * 8f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -58f + wave * 12f, -10f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, 0f, 0f, wave * 18f, lerpFactor);
        }
        else
        {
            // Berdiri tenang & bangga di samping gerobak (tangan di pinggang/rileks, mengangguk ringan)
            float nod = Mathf.Sin(t * 2.1f) * 4f;
            ApplySitBone(_neckBone, nod * 0.5f, Mathf.Sin(t * 0.7f) * 6f, 0f, lerpFactor);
            ApplySitBone(_headBone, nod, Mathf.Sin(t * 0.7f) * 8f, 0f, lerpFactor);

            ApplySitBone(_leftShoulderBone, -2f, 0f, -3f, lerpFactor);
            ApplySitBone(_rightShoulderBone, -2f, 0f, 3f, lerpFactor);
            ApplySitBone(_leftArmBone, -12f, 14f, -14f, lerpFactor);
            ApplySitBone(_rightArmBone, -12f, -14f, 14f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -52f, 28f, 0f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -52f, -28f, 0f, lerpFactor);
            ApplySitBone(_leftHandBone, 8f, 0f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, 8f, 0f, 0f, lerpFactor);
        }
    }

    private void ApplySecretCutsceneAnimation(int beatIndex, float beatElapsed)
    {
        float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        float lerpFactor = 1f - Mathf.Exp(-7.5f * dt);
        float t = Time.unscaledTime;

        if (_hipsBone != null && _hipsBone.bone != null)
            _hipsBone.bone.localPosition = Vector3.Lerp(_hipsBone.bone.localPosition, _hipsBone.baseLocalPosition, lerpFactor);

        ApplySitBone(_hipsBone, 0f, 0f, 0f, lerpFactor);
        ApplySitBone(_leftUpLegBone, -2f, 0f, -2.5f, lerpFactor);
        ApplySitBone(_rightUpLegBone, 2f, 0f, 2.5f, lerpFactor);
        ApplySitBone(_leftLegBone, 4f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightLegBone, 3f, 0f, 0f, lerpFactor);
        ApplySitBone(_leftFootBone, 0f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightFootBone, 0f, 0f, 0f, lerpFactor);

        float breath = Mathf.Sin(t * 2.2f) * 1.6f;

        if (beatIndex == 0)
        {
            // Kedua tangan terangkat ke depan dada seperti memegang & membaca Catatan Pengunjung Ke-0
            ApplySitBone(_spineBone, 6f + breath, 0f, 0f, lerpFactor);
            ApplySitBone(_spine1Bone, 5f, 0f, 0f, lerpFactor);
            ApplySitBone(_spine2Bone, 4f, 0f, 0f, lerpFactor);
            ApplySitBone(_neckBone, 12f, Mathf.Sin(t * 1.2f) * 4f, 0f, lerpFactor);
            ApplySitBone(_headBone, 16f, Mathf.Sin(t * 1.2f) * 5f, 0f, lerpFactor);

            ApplySitBone(_leftShoulderBone, -4f, 0f, 2f, lerpFactor);
            ApplySitBone(_rightShoulderBone, -4f, 0f, -2f, lerpFactor);
            ApplySitBone(_leftArmBone, -34f, 18f, -6f, lerpFactor);
            ApplySitBone(_rightArmBone, -34f, -18f, 6f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -68f, 24f, 0f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -68f, -24f, 0f, lerpFactor);
            ApplySitBone(_leftHandBone, -12f, 10f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, -12f, -10f, 0f, lerpFactor);
        }
        else if (beatIndex == 1)
        {
            // Menurunkan tangan dengan waspada, menoleh kiri-kanan mengawasi jalan gelap
            float lookScan = Mathf.Sin(t * 1.65f);
            ApplySitBone(_spineBone, breath, lookScan * 6f, 0f, lerpFactor);
            ApplySitBone(_spine1Bone, breath * 0.8f, lookScan * 5f, 0f, lerpFactor);
            ApplySitBone(_spine2Bone, breath * 0.6f, 0f, 0f, lerpFactor);
            ApplySitBone(_neckBone, -2f, lookScan * 14f, 0f, lerpFactor);
            ApplySitBone(_headBone, -2f, lookScan * 22f, lookScan * 3f, lerpFactor);

            ApplySitBone(_leftShoulderBone, -3f, 0f, -2f, lerpFactor);
            ApplySitBone(_rightShoulderBone, -3f, 0f, 2f, lerpFactor);
            ApplySitBone(_leftArmBone, -8f, 6f, -5f, lerpFactor);
            ApplySitBone(_rightArmBone, -8f, -6f, 5f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -34f, 12f, 0f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -34f, -12f, 0f, lerpFactor);
            ApplySitBone(_leftHandBone, 0f, 0f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, 0f, 0f, 0f, lerpFactor);
        }
        else
        {
            // Berdiri tegap penuh keyakinan menatap fajar
            float nod = Mathf.Sin(t * 1.8f) * 3.5f;
            ApplySitBone(_spineBone, breath - 2f, 0f, 0f, lerpFactor);
            ApplySitBone(_spine1Bone, breath * 0.7f, 0f, 0f, lerpFactor);
            ApplySitBone(_spine2Bone, breath * 0.5f, 0f, 0f, lerpFactor);
            ApplySitBone(_neckBone, nod * 0.4f, Mathf.Sin(t * 0.6f) * 5f, 0f, lerpFactor);
            ApplySitBone(_headBone, nod, Mathf.Sin(t * 0.6f) * 7f, 0f, lerpFactor);

            ApplySitBone(_leftShoulderBone, 0f, 0f, -2f, lerpFactor);
            ApplySitBone(_rightShoulderBone, 0f, 0f, 2f, lerpFactor);
            ApplySitBone(_leftArmBone, 3f + Mathf.Sin(t * 1.5f) * 2f, 4f, -4f, lerpFactor);
            ApplySitBone(_rightArmBone, 3f + Mathf.Sin(t * 1.5f + 1f) * 2f, -4f, 4f, lerpFactor);
            ApplySitBone(_leftForeArmBone, -20f, 10f, 0f, lerpFactor);
            ApplySitBone(_rightForeArmBone, -20f, -10f, 0f, lerpFactor);
            ApplySitBone(_leftHandBone, 0f, 0f, 0f, lerpFactor);
            ApplySitBone(_rightHandBone, 0f, 0f, 0f, lerpFactor);
        }
    }

    private void ApplyGameOverDeathAnimation(float elapsed)
    {
        float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        float lerpFactor = 1f - Mathf.Exp(-10f * dt);

        // Tahap 1 (0.0 - 0.55 dtk): Penjual terkejut, berlutut lemas & memegang kepala/dada
        float kneelStage = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.55f));
        // Tahap 2 (0.45 - 1.35 dtk): Penjual ambruk & terkapar jatuh ke tanah
        float collapseStage = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 0.40f) / 0.85f));
        // Getaran kejang sesaat saat baru diserang anomali
        float convulsion = Mathf.Sin(elapsed * 28f) * Mathf.Clamp01(1f - elapsed / 1.4f);

        // Turunkan posisi pinggul (Hips) ke tanah secara bertahap
        if (_hipsBone != null && _hipsBone.bone != null)
        {
            float dropRatio = Mathf.Lerp(0f, 0.36f, kneelStage);
            dropRatio = Mathf.Lerp(dropRatio, 0.86f, collapseStage);
            Vector3 localDown = (_charToHipsParent * Vector3.down).normalized;
            Vector3 localBack = (_charToHipsParent * -Vector3.forward).normalized;
            Vector3 targetHipsPos = _hipsBone.baseLocalPosition
                                  + localDown * (_hipsLocalHeight * dropRatio)
                                  + localBack * (_hipsLocalHeight * 0.22f * collapseStage);
            _hipsBone.bone.localPosition = Vector3.Lerp(_hipsBone.bone.localPosition, targetHipsPos, lerpFactor);
        }

        // Rotasi Pinggul: Miring lalu rebah ke belakang/samping di tanah
        float hipsPitch = Mathf.Lerp(18f * kneelStage, -78f, collapseStage) + convulsion * 3.5f;
        float hipsYaw = Mathf.Lerp(-8f * kneelStage, 14f, collapseStage);
        float hipsRoll = Mathf.Lerp(6f * kneelStage, 22f, collapseStage);
        ApplySitBone(_hipsBone, hipsPitch, hipsYaw, hipsRoll, lerpFactor);

        // Punggung & Dada: Melengkung kesakitan lalu terkulai di tanah
        float spinePitch = Mathf.Lerp(26f * kneelStage, -12f, collapseStage) + convulsion * 4f;
        ApplySitBone(_spineBone, spinePitch, 5f * collapseStage, 6f * collapseStage, lerpFactor);
        ApplySitBone(_spine1Bone, spinePitch * 0.7f, -4f * collapseStage, 4f * collapseStage, lerpFactor);
        ApplySitBone(_spine2Bone, spinePitch * 0.5f, 0f, 0f, lerpFactor);

        // Leher & Kepala: Terkulai lemas ke samping
        float neckPitch = Mathf.Lerp(24f * kneelStage, -18f, collapseStage) + convulsion * 6f;
        float headYaw = Mathf.Lerp(convulsion * 12f, 38f, collapseStage);
        float headRoll = Mathf.Lerp(0f, 24f, collapseStage);
        ApplySitBone(_neckBone, neckPitch * 0.6f, headYaw * 0.4f, headRoll * 0.4f, lerpFactor);
        ApplySitBone(_headBone, neckPitch, headYaw, headRoll, lerpFactor);

        // Paha & Lutut: Menekuk saat jatuh berlutut lalu merentang lemas di tanah
        float leftThighPitch = Mathf.Lerp(-68f * kneelStage, -22f, collapseStage);
        float rightThighPitch = Mathf.Lerp(-54f * kneelStage, -10f, collapseStage);
        float leftKneePitch = Mathf.Lerp(110f * kneelStage, 34f, collapseStage);
        float rightKneePitch = Mathf.Lerp(95f * kneelStage, 18f, collapseStage);

        ApplySitBone(_leftUpLegBone, leftThighPitch, -10f * collapseStage, -14f * collapseStage, lerpFactor);
        ApplySitBone(_rightUpLegBone, rightThighPitch, 12f * collapseStage, 16f * collapseStage, lerpFactor);
        ApplySitBone(_leftLegBone, leftKneePitch, 0f, 0f, lerpFactor);
        ApplySitBone(_rightLegBone, rightKneePitch, 0f, 0f, lerpFactor);
        ApplySitBone(_leftFootBone, 18f * collapseStage, 0f, 0f, lerpFactor);
        ApplySitBone(_rightFootBone, 24f * collapseStage, 0f, 0f, lerpFactor);

        // Bahu & Tangan: Awalnya terangkat menahan serangan anomali, lalu terkapar terbuka di tanah
        float armRaise = kneelStage * (1f - collapseStage);
        ApplySitBone(_leftShoulderBone, -10f * armRaise, 0f, -12f * collapseStage, lerpFactor);
        ApplySitBone(_rightShoulderBone, -10f * armRaise, 0f, 12f * collapseStage, lerpFactor);

        ApplySitBone(_leftArmBone,
            Mathf.Lerp(-55f * kneelStage, -18f, collapseStage),
            Mathf.Lerp(20f * kneelStage, -28f, collapseStage),
            Mathf.Lerp(-25f * kneelStage, -48f, collapseStage),
            lerpFactor);

        ApplySitBone(_rightArmBone,
            Mathf.Lerp(-50f * kneelStage, -12f, collapseStage),
            Mathf.Lerp(-20f * kneelStage, 32f, collapseStage),
            Mathf.Lerp(25f * kneelStage, 52f, collapseStage),
            lerpFactor);

        ApplySitBone(_leftForeArmBone,
            Mathf.Lerp(-65f * kneelStage, -22f, collapseStage),
            0f,
            Mathf.Lerp(-30f * kneelStage, -15f, collapseStage),
            lerpFactor);

        ApplySitBone(_rightForeArmBone,
            Mathf.Lerp(-60f * kneelStage, -16f, collapseStage),
            0f,
            Mathf.Lerp(30f * kneelStage, 18f, collapseStage),
            lerpFactor);

        ApplySitBone(_leftHandBone, 22f * collapseStage, 0f, -15f * collapseStage, lerpFactor);
        ApplySitBone(_rightHandBone, 18f * collapseStage, 0f, 15f * collapseStage, lerpFactor);
    }

    private void ResetAllBonesToBasePose()
    {
        if (_hipsBone != null && _hipsBone.bone != null)
            _hipsBone.bone.localPosition = _hipsBone.baseLocalPosition;

        ResetSingleBone(_hipsBone);
        ResetSingleBone(_spineBone);
        ResetSingleBone(_spine1Bone);
        ResetSingleBone(_spine2Bone);
        ResetSingleBone(_neckBone);
        ResetSingleBone(_headBone);
        ResetSingleBone(_leftShoulderBone);
        ResetSingleBone(_leftArmBone);
        ResetSingleBone(_leftForeArmBone);
        ResetSingleBone(_leftHandBone);
        ResetSingleBone(_rightShoulderBone);
        ResetSingleBone(_rightArmBone);
        ResetSingleBone(_rightForeArmBone);
        ResetSingleBone(_rightHandBone);
        ResetSingleBone(_leftUpLegBone);
        ResetSingleBone(_leftLegBone);
        ResetSingleBone(_leftFootBone);
        ResetSingleBone(_rightUpLegBone);
        ResetSingleBone(_rightLegBone);
        ResetSingleBone(_rightFootBone);
    }

    private static void ResetSingleBone(SitBoneState state)
    {
        if (state == null || state.bone == null)
            return;
        state.currentLocalRotation = state.baseLocalRotation;
        state.bone.localRotation = state.baseLocalRotation;
    }

    private static void ApplySitBone(SitBoneState state, float pitchRight, float yawUp, float rollForward, float lerpFactor)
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
}
