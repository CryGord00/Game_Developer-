using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target Hero / Penjual")]
    [Tooltip("Jika kosong, otomatis mencari objek dengan komponen PenjualController.")]
    [SerializeField] private Transform target;

    [Header("POV Kepala Penjual")]
    [SerializeField] private bool firstPersonView = true;
    [SerializeField] private float firstPersonEyeHeight = 0.855f;
    [SerializeField] private float firstPersonForwardOffset = 0.085f;
    [SerializeField] private float distance = 4.5f;
    [SerializeField] private float lookAtHeight = 1.5f;
    [SerializeField] private float followSmoothTime = 0.08f;

    [Header("Kontrol Mouse")]
    [SerializeField] private bool useMouseOrbit = true;
    [SerializeField] private bool lockCursor = true;
    [SerializeField] private float mouseSensitivity = 2.5f;
    [SerializeField] private float minPitch = -45f;
    [SerializeField] private float maxPitch = 55f;
    [SerializeField] private float defaultPitch = 3.0f;

    [Header("Anti Tembus Dinding")]
    [SerializeField] private bool preventWallClipping = true;
    [SerializeField] private float cameraRadius = 0.25f;
    [SerializeField] private LayerMask collisionLayers = ~0;

    private float _yaw;
    private float _pitch;
    private Vector3 _currentVelocity;
    private Vector3 _smoothedPivot;
    private bool _hasCachedEyeOffset;
    private float _cachedCharacterHeight;
    private Vector3 _cachedEyeOffsetFromTarget;

    public bool IsFirstPersonView => firstPersonView;

    private float _heartbeatVisualPulse;

    public void SetHeartbeatVisualPulse(float pulseAmount)
    {
        _heartbeatVisualPulse = Mathf.Clamp01(pulseAmount);
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        mouseSensitivity = Mathf.Clamp(sensitivity, 0.5f, 8.0f);
    }

    private void Start()
    {
        if (target == null)
        {
            PenjualController penjual = FindObjectOfType<PenjualController>();
            if (penjual != null)
            {
                target = penjual.transform;
            }
        }

        if (target != null)
        {
            if (firstPersonView && transform.parent != target)
            {
                transform.SetParent(target, true);
            }

            _yaw = target.eulerAngles.y;
            _smoothedPivot = GetLookPivot(out _);
        }
        else
        {
            _yaw = transform.eulerAngles.y;
            _smoothedPivot = transform.position;
        }

        _pitch = Mathf.Clamp(defaultPitch, minPitch, maxPitch);

        // Pastikan kursor selalu tampak agar Tombol Kamera di sebelah kanan layar mudah diklik
        lockCursor = false;
        SetCursorLock(lockCursor);

        SnapCameraToHeadImmediate();
    }

    private void Update()
    {
        if (!useMouseOrbit)
            return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            SetCursorLock(false);
        }

        // Jangan putar arah pandang kamera saat Main Menu, Pause, Cutscene, Ending, atau mouse di atas Panel Kamera kanan
        bool uiBlocked = AnomalyCameraAndSeatSystem.IsMouseOverRightCameraPanel();
        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            if (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
                AnomalyCameraAndSeatSystem.Instance.IsPaused ||
                AnomalyCameraAndSeatSystem.Instance.IsTransitioning ||
                AnomalyCameraAndSeatSystem.Instance.IsEndingActive)
            {
                uiBlocked = true;
            }
        }
        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene)
            uiBlocked = true;

        if (uiBlocked)
            return;

        _yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
        _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
    }

    private void LateUpdate()
    {
        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene)
            return;

        if (AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen)
        {
            PositionCameraForMainMenuBackdrop();
            return;
        }

        if (target == null)
            return;

        Vector3 targetPivot = GetLookPivot(out float characterHeight);

        if (AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend > 0.001f)
        {
            float seatedEyeY = AnomalyCameraAndSeatSystem.Instance.GetSeatedCameraEyeY(targetPivot.y, characterHeight);
            float smoothSeat = Mathf.SmoothStep(0f, 1f, AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend);
            targetPivot.y = Mathf.Lerp(targetPivot.y, seatedEyeY, smoothSeat);
        }

        if (!useMouseOrbit)
        {
            _yaw = Mathf.LerpAngle(_yaw, target.eulerAngles.y, Time.deltaTime * 8f);
        }

        if (firstPersonView)
        {
            float gameOverBlend = AnomalyCameraAndSeatSystem.Instance != null
                ? AnomalyCameraAndSeatSystem.Instance.GameOverAnimBlend
                : 0f;

            // Tempatkan kamera tepat di kepala penjual tanpa jeda SmoothDamp agar tidak tembus kepala saat jalan
            float degdeganRoll = _heartbeatVisualPulse > 0.01f
                ? Mathf.Sin(Time.time * 28f) * 0.85f * _heartbeatVisualPulse
                : 0f;
            float degdeganPitchOffset = _heartbeatVisualPulse > 0.01f
                ? _heartbeatVisualPulse * 0.55f
                : 0f;
            Quaternion fpViewRotation = Quaternion.Euler(_pitch - degdeganPitchOffset, _yaw, degdeganRoll);
            Vector3 horizontalForward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            float forwardOffset = firstPersonForwardOffset * Mathf.Max(1f, characterHeight);
            Vector3 fpPosition = targetPivot + horizontalForward * forwardOffset + Vector3.up * (_heartbeatVisualPulse * 0.45f);

            // Saat Game Over, mundurkan kamera secara sinematik ke sudut 3rd-person agar animasi Penjual tumbang di tanah terlihat jelas
            if (gameOverBlend > 0.001f)
            {
                float smoothGo = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gameOverBlend));
                float elapsedGo = AnomalyCameraAndSeatSystem.Instance != null
                    ? AnomalyCameraAndSeatSystem.Instance.GameOverElapsedTime
                    : 0f;

                float orbitAngle = (_yaw + 145f + elapsedGo * 12f) * Mathf.Deg2Rad;
                float camDist = Mathf.Max(180f, characterHeight * 1.45f);
                float camHeight = Mathf.Max(110f, characterHeight * 0.78f);

                Vector3 orbitOffset = new Vector3(Mathf.Sin(orbitAngle) * camDist, camHeight, Mathf.Cos(orbitAngle) * camDist);
                Vector3 fallenBodyFocus = target.position + Vector3.up * (characterHeight * 0.25f);
                Vector3 thirdPersonGoPos = target.position + orbitOffset;
                Quaternion thirdPersonGoRot = Quaternion.LookRotation((fallenBodyFocus - thirdPersonGoPos).normalized, Vector3.up);

                transform.position = Vector3.Lerp(fpPosition, thirdPersonGoPos, smoothGo);
                transform.rotation = Quaternion.Slerp(fpViewRotation, thirdPersonGoRot, smoothGo);
            }
            else
            {
                transform.position = fpPosition;
                transform.rotation = fpViewRotation;
            }

            Camera cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = 60f - (_heartbeatVisualPulse * 2.4f);
            }
            return;
        }

        _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, targetPivot, ref _currentVelocity, followSmoothTime);
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 desiredOffset = rotation * new Vector3(0f, 0f, -distance);
        Vector3 desiredPosition = _smoothedPivot + desiredOffset;

        if (preventWallClipping)
        {
            desiredPosition = ResolveWallCollision(_smoothedPivot, desiredPosition);
        }

        transform.position = desiredPosition;
        transform.LookAt(_smoothedPivot);
    }

    public void SnapCameraToHeadImmediate()
    {
        if (target == null)
            return;

        Vector3 headPivot = GetLookPivot(out float characterHeight);
        Quaternion viewRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 horizontalForward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        float forwardOffset = firstPersonForwardOffset * Mathf.Max(1f, characterHeight);
        transform.position = headPivot + horizontalForward * forwardOffset;
        transform.rotation = viewRotation;
    }

    private Vector3 GetLookPivot(out float characterHeight)
    {
        characterHeight = 1.8f;
        if (target == null)
            return transform.position;

        if (!firstPersonView)
            return target.position + Vector3.up * lookAtHeight;

        if (Application.isPlaying && _hasCachedEyeOffset)
        {
            characterHeight = _cachedCharacterHeight;
            return target.position + _cachedEyeOffsetFromTarget;
        }

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        Bounds combinedBounds = new Bounds(target.position, Vector3.zero);
        int validCount = 0;

        foreach (Renderer characterRenderer in renderers)
        {
            if (characterRenderer == null || !characterRenderer.enabled)
                continue;
            if (characterRenderer is ParticleSystemRenderer)
                continue;
            if (characterRenderer.transform == transform || characterRenderer.transform.IsChildOf(transform))
                continue;

            if (validCount == 0)
            {
                combinedBounds = characterRenderer.bounds;
            }
            else
            {
                combinedBounds.Encapsulate(characterRenderer.bounds);
            }
            validCount++;
        }

        if (validCount == 0)
        {
            characterHeight = 1.8f * Mathf.Abs(target.lossyScale.y);
            return target.position + Vector3.up * (characterHeight * firstPersonEyeHeight);
        }

        float feetY = combinedBounds.min.y;
        float headY = combinedBounds.max.y;
        Vector3 boundsCenter = combinedBounds.center;

        characterHeight = Mathf.Max(0.5f, headY - feetY);
        float eyeY = Mathf.Lerp(feetY, headY, Mathf.Clamp01(firstPersonEyeHeight));
        Vector3 pivot = new Vector3(boundsCenter.x, eyeY, boundsCenter.z);

        if (Application.isPlaying)
        {
            _cachedCharacterHeight = characterHeight;
            _cachedEyeOffsetFromTarget = pivot - target.position;
            _hasCachedEyeOffset = true;
        }

        return pivot;
    }

    private Vector3 ResolveWallCollision(Vector3 pivot, Vector3 desiredPosition)
    {
        Vector3 direction = desiredPosition - pivot;
        float targetDistance = direction.magnitude;
        if (targetDistance <= 0.001f)
            return desiredPosition;

        RaycastHit[] hits = Physics.SphereCastAll(
            pivot,
            cameraRadius,
            direction.normalized,
            targetDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = targetDistance;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.transform.IsChildOf(target) || hit.collider.transform == target)
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = Mathf.Max(0.4f, hit.distance);
            }
        }

        return pivot + direction.normalized * closestDistance;
    }

    private void PositionCameraForMainMenuBackdrop()
    {
        Vector3 cartCenter = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.CartWindowCenterWorld
            : (target != null ? target.position : transform.position);
        Vector3 frontDir = AnomalyCameraAndSeatSystem.Instance != null
            ? AnomalyCameraAndSeatSystem.Instance.CartFrontDirection
            : Vector3.forward;

        Vector3 right = new Vector3(-frontDir.z, 0f, frontDir.x).normalized;
        float sway = Mathf.Sin(Time.unscaledTime * 0.18f) * 28f;
        Vector3 camPos = cartCenter + frontDir * 360f + right * (-160f + sway) + Vector3.up * 175f;
        Vector3 lookPos = cartCenter + right * 40f + Vector3.up * 70f;

        transform.position = Vector3.Lerp(transform.position, camPos, Time.unscaledDeltaTime * 3.5f);
        Quaternion targetRot = Quaternion.LookRotation((lookPos - transform.position).normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.unscaledDeltaTime * 3.5f);
    }

    private static void SetCursorLock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
