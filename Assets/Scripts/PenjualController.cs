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

        if (GetComponent<CharacterHandAnimator>() == null)
        {
            gameObject.AddComponent<CharacterHandAnimator>();
        }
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

        // Saat Penjual sedang duduk di kursi (atau dalam transisi duduk) atau sudah Game Over, hentikan gerak CharacterController & gravitasi
        bool isGameOver = AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsGameOver;
        bool isSeatedOrTransitioning = AnomalyCameraAndSeatSystem.Instance != null &&
                                       (AnomalyCameraAndSeatSystem.Instance.IsPlayerSeatedOnChair ||
                                        AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend > 0.01f);

        if (isGameOver || isSeatedOrTransitioning || _controller == null || !_controller.enabled)
        {
            _verticalVelocity = 0f;
            _smoothedHorizontalVelocity = Vector3.zero;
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

        UpdateAnimator(_smoothedHorizontalVelocity.magnitude, isMoving);
        UpdateFootstepAudio(isMoving && _smoothedHorizontalVelocity.magnitude > 0.15f, isSprinting);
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
        Transform[] all = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            if (t == null || t == transform)
                continue;

            string n = t.name.ToLowerInvariant();
            if (n.Contains("_skin") || n.EndsWith("_end"))
                continue;

            if (n.EndsWith("hips") || n.EndsWith("pelvis"))
                _hipsBone = CreateSitBoneState(t);
            else if (n.EndsWith(":spine") || n == "spine")
                _spineBone = CreateSitBoneState(t);
            else if (n.EndsWith("spine1") || n.EndsWith("chest"))
                _spine1Bone = CreateSitBoneState(t);
            else if (n.EndsWith("spine2") || n.EndsWith("upperchest"))
                _spine2Bone = CreateSitBoneState(t);
            else if (n.EndsWith(":neck") || n == "neck")
                _neckBone = CreateSitBoneState(t);
            else if (n.EndsWith(":head") || n == "head")
                _headBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftshoulder") || n.EndsWith("l_clavicle") || n.EndsWith("shoulder.l"))
                _leftShoulderBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftarm") || n.EndsWith("l_upperarm") || n.EndsWith("upper_arm.l"))
                _leftArmBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftforearm") || n.EndsWith("l_forearm") || n.EndsWith("forearm.l"))
                _leftForeArmBone = CreateSitBoneState(t);
            else if (n.EndsWith("lefthand") || n.EndsWith("l_hand") || n.EndsWith("hand.l"))
                _leftHandBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightshoulder") || n.EndsWith("r_clavicle") || n.EndsWith("shoulder.r"))
                _rightShoulderBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightarm") || n.EndsWith("r_upperarm") || n.EndsWith("upper_arm.r"))
                _rightArmBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightforearm") || n.EndsWith("r_forearm") || n.EndsWith("forearm.r"))
                _rightForeArmBone = CreateSitBoneState(t);
            else if (n.EndsWith("righthand") || n.EndsWith("r_hand") || n.EndsWith("hand.r"))
                _rightHandBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftupleg") || n.EndsWith("l_thigh"))
                _leftUpLegBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftleg") || n.EndsWith("l_calf"))
                _leftLegBone = CreateSitBoneState(t);
            else if (n.EndsWith("leftfoot") || n.EndsWith("l_foot"))
                _leftFootBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightupleg") || n.EndsWith("r_thigh"))
                _rightUpLegBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightleg") || n.EndsWith("r_calf"))
                _rightLegBone = CreateSitBoneState(t);
            else if (n.EndsWith("rightfoot") || n.EndsWith("r_foot"))
                _rightFootBone = CreateSitBoneState(t);
        }

        if (_hipsBone != null && _hipsBone.bone != null)
        {
            Transform hipsParent = _hipsBone.bone.parent != null ? _hipsBone.bone.parent : transform;
            _charToHipsParent = Quaternion.Inverse(hipsParent.rotation) * transform.rotation;
            _hipsLocalHeight = Mathf.Max(0.01f, _hipsBone.bone.localPosition.magnitude);
        }

        _sitBonesInitialized = _leftUpLegBone != null || _rightUpLegBone != null || _hipsBone != null;
    }

    private SitBoneState CreateSitBoneState(Transform bone)
    {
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

        float rawGameOver = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.GameOverAnimBlend
            : 0f;

        if (rawGameOver > 0.001f)
        {
            _wasInProceduralPoseLastFrame = true;
            ApplyGameOverDeathAnimation(rawGameOver);
            return;
        }

        float rawSit = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend
            : 0f;

        if (rawSit <= 0.001f)
        {
            if (_wasInProceduralPoseLastFrame)
            {
                _wasInProceduralPoseLastFrame = false;
                ResetAllBonesToBasePose();
            }
            return;
        }

        _wasInProceduralPoseLastFrame = true;
        float smoothSit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rawSit));
        float lerpFactor = 1f - Mathf.Exp(-12f * Mathf.Max(0.0001f, Time.deltaTime));

        if (_hipsBone != null && _hipsBone.bone != null)
            _hipsBone.bone.localPosition = _hipsBone.baseLocalPosition;

        // Animasi duduk smooth pada paha, lutut, kaki, dan punggung Penjual
        ApplySitBone(_leftUpLegBone, -84f * smoothSit, 0f, -3f * smoothSit, lerpFactor);
        ApplySitBone(_rightUpLegBone, -84f * smoothSit, 0f, 3f * smoothSit, lerpFactor);
        ApplySitBone(_leftLegBone, 84f * smoothSit, 0f, 0f, lerpFactor);
        ApplySitBone(_rightLegBone, 84f * smoothSit, 0f, 0f, lerpFactor);
        ApplySitBone(_leftFootBone, 0f, 0f, 0f, lerpFactor);
        ApplySitBone(_rightFootBone, 0f, 0f, 0f, lerpFactor);
        ApplySitBone(_spineBone, (4f + Mathf.Sin(Time.time * 2.0f) * 1.2f) * smoothSit, 0f, 0f, lerpFactor);
        ApplySitBone(_hipsBone, 0f, 0f, 0f, lerpFactor);
    }

    private void ApplyGameOverDeathAnimation(float rawBlend)
    {
        float elapsed = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.GameOverElapsedTime
            : 1f;

        float lerpFactor = 1f - Mathf.Exp(-10f * Mathf.Max(0.0001f, Time.deltaTime));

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
