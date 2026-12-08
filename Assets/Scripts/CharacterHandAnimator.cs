using System.Collections.Generic;
using UnityEngine;

public class CharacterHandAnimator : MonoBehaviour
{
    [Header("Pengaturan Gerakan Tangan & Jari (Smooth)")]
    [SerializeField] private float movementSpeed = 1.15f;
    [SerializeField] private float rotationSmoothness = 7.5f;
    [SerializeField] private float armSwingAmplitude = 7.5f;
    [SerializeField] private float forearmSwingAmplitude = 12f;
    [SerializeField] private float wristMoveAmplitude = 15f;
    [SerializeField] private float fingerCurlAmplitude = 20f;

    private class BoneState
    {
        public Transform bone;
        public Quaternion baseRotation;
        public Quaternion currentRotation;
        public float phaseOffset;
    }

    private BoneState _leftShoulder;
    private BoneState _leftArm;
    private BoneState _leftForeArm;
    private BoneState _leftHand;

    private BoneState _rightShoulder;
    private BoneState _rightArm;
    private BoneState _rightForeArm;
    private BoneState _rightHand;

    private readonly List<BoneState> _leftFingers = new List<BoneState>();
    private readonly List<BoneState> _rightFingers = new List<BoneState>();

    private float _grabPulseTimer;
    private float _smoothedGrabFactor;
    private float _grabVelocity;
    private float _instancePhase;
    private bool _initialized;

    private static readonly List<CharacterHandAnimator> ActiveAnimators = new List<CharacterHandAnimator>();

    private void Awake()
    {
        string lower = gameObject.name.ToLowerInvariant();
        if (GetComponent<PembeliController>() != null || GetComponent<PenjualController>() != null ||
            lower.Contains("pembeli") || lower.Contains("anomali") || lower.Contains("penjual"))
        {
            enabled = false;
            return;
        }

        _instancePhase = Mathf.Abs(gameObject.GetInstanceID() % 100) * 0.17f;
        CacheBones();
    }

    private void OnEnable()
    {
        if (!ActiveAnimators.Contains(this))
            ActiveAnimators.Add(this);
    }

    private void OnDisable()
    {
        ActiveAnimators.Remove(this);
    }

    public static void EnsureOnAllCharactersInScene()
    {
        Animator[] animators = FindObjectsOfType<Animator>(true);
        foreach (Animator anim in animators)
        {
            if (anim == null)
                continue;
            string animName = anim.gameObject.name.ToLowerInvariant();
            if (anim.GetComponent<PembeliController>() != null || anim.GetComponent<PenjualController>() != null ||
                animName.Contains("pembeli") || animName.Contains("anomali") || animName.Contains("penjual"))
                continue;
            if (HasHandOrArmBones(anim.transform))
            {
                if (anim.GetComponent<CharacterHandAnimator>() == null)
                {
                    anim.gameObject.AddComponent<CharacterHandAnimator>();
                }
            }
        }

        SkinnedMeshRenderer[] skinnedMeshes = FindObjectsOfType<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer smr in skinnedMeshes)
        {
            if (smr == null)
                continue;
            Animator parentAnim = smr.GetComponentInParent<Animator>();
            Transform root = parentAnim != null ? parentAnim.transform : ResolveNonGroupAncestor(smr.transform);
            if (root != null && root.GetComponent<PembeliController>() == null &&
                root.GetComponent<PenjualController>() == null &&
                !root.name.ToLowerInvariant().Contains("pembeli") &&
                !root.name.ToLowerInvariant().Contains("anomali") &&
                !root.name.ToLowerInvariant().Contains("penjual") &&
                HasHandOrArmBones(root))
            {
                if (root.GetComponent<CharacterHandAnimator>() == null)
                {
                    root.gameObject.AddComponent<CharacterHandAnimator>();
                }
            }
        }
    }

    private static Transform ResolveNonGroupAncestor(Transform child)
    {
        Transform cur = child;
        while (cur != null && cur.parent != null)
        {
            if (cur.parent.name.StartsWith("--- "))
                break;
            cur = cur.parent;
        }
        return cur;
    }

    public static void TriggerGrabOnAll()
    {
        for (int i = 0; i < ActiveAnimators.Count; i++)
        {
            if (ActiveAnimators[i] != null)
            {
                ActiveAnimators[i].TriggerGrabPulse();
            }
        }
    }

    public void TriggerGrabPulse()
    {
        _grabPulseTimer = 1.1f;
    }

    private static bool HasHandOrArmBones(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("righthand") || n.Contains("lefthand") || n.Contains("rightarm") || n.Contains("leftarm"))
                return true;
        }
        return false;
    }

    private void CacheBones()
    {
        _leftFingers.Clear();
        _rightFingers.Clear();

        Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allTransforms)
        {
            if (t == null)
                continue;

            string n = t.name.ToLowerInvariant();

            if (n.EndsWith("leftshoulder") || n.EndsWith("l_clavicle") || n.EndsWith("shoulder.l"))
                _leftShoulder = CreateState(t, 0.0f);
            else if (n.EndsWith("leftarm") || n.EndsWith("l_upperarm") || n.EndsWith("upper_arm.l"))
                _leftArm = CreateState(t, 0.35f);
            else if (n.EndsWith("leftforearm") || n.EndsWith("l_forearm") || n.EndsWith("forearm.l"))
                _leftForeArm = CreateState(t, 0.75f);
            else if (n.EndsWith("lefthand") || n.EndsWith("l_hand") || n.EndsWith("hand.l"))
                _leftHand = CreateState(t, 1.15f);
            else if (n.EndsWith("rightshoulder") || n.EndsWith("r_clavicle") || n.EndsWith("shoulder.r"))
                _rightShoulder = CreateState(t, 1.55f);
            else if (n.EndsWith("rightarm") || n.EndsWith("r_upperarm") || n.EndsWith("upper_arm.r"))
                _rightArm = CreateState(t, 1.90f);
            else if (n.EndsWith("rightforearm") || n.EndsWith("r_forearm") || n.EndsWith("forearm.r"))
                _rightForeArm = CreateState(t, 2.30f);
            else if (n.EndsWith("righthand") || n.EndsWith("r_hand") || n.EndsWith("hand.r"))
                _rightHand = CreateState(t, 2.70f);
            else if (n.Contains("lefthand") && IsFingerBone(n))
                _leftFingers.Add(CreateState(t, GetFingerPhase(n)));
            else if (n.Contains("righthand") && IsFingerBone(n))
                _rightFingers.Add(CreateState(t, GetFingerPhase(n)));
        }

        _initialized = _leftHand != null || _rightHand != null ||
                       _leftArm != null || _rightArm != null;
    }

    private static bool IsFingerBone(string lowerName)
    {
        if (lowerName.EndsWith("4") || lowerName.EndsWith("_end"))
            return false;
        return lowerName.Contains("thumb") ||
               lowerName.Contains("index") ||
               lowerName.Contains("middle") ||
               lowerName.Contains("ring") ||
               lowerName.Contains("pinky");
    }

    private static float GetFingerPhase(string lowerName)
    {
        float jointOffset = 0f;
        if (lowerName.EndsWith("2")) jointOffset = 0.22f;
        else if (lowerName.EndsWith("3")) jointOffset = 0.44f;

        if (lowerName.Contains("thumb")) return 0.0f + jointOffset;
        if (lowerName.Contains("index")) return 0.45f + jointOffset;
        if (lowerName.Contains("middle")) return 0.90f + jointOffset;
        if (lowerName.Contains("ring")) return 1.35f + jointOffset;
        if (lowerName.Contains("pinky")) return 1.80f + jointOffset;
        return jointOffset;
    }

    private static BoneState CreateState(Transform bone, float phase)
    {
        return new BoneState
        {
            bone = bone,
            baseRotation = bone.localRotation,
            currentRotation = bone.localRotation,
            phaseOffset = phase
        };
    }

    private static float SmoothWave(float time, float phase)
    {
        // Gabungan gelombang sinus halus dan Perlin noise lembut agar transisi organik & tidak patah-patah
        float s1 = Mathf.Sin(time + phase);
        float s2 = Mathf.Sin(time * 0.53f + phase * 1.3f) * 0.45f;
        float noise = (Mathf.PerlinNoise(time * 0.35f + phase, phase * 0.7f) - 0.5f) * 0.5f;
        return (s1 + s2 + noise) / 1.7f;
    }

    private void LateUpdate()
    {
        if (!_initialized)
            return;

        if (AnomalyCameraAndSeatSystem.Instance != null && AnomalyCameraAndSeatSystem.Instance.IsGameOver)
            return;

        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        float lerpFactor = 1f - Mathf.Exp(-rotationSmoothness * dt);
        float t = Time.time * movementSpeed + _instancePhase;

        float targetGrab = 0f;
        if (_grabPulseTimer > 0f)
        {
            _grabPulseTimer -= dt;
            float norm = 1f - Mathf.Clamp01(_grabPulseTimer / 1.1f);
            float bell = Mathf.Sin(norm * Mathf.PI);
            targetGrab = Mathf.SmoothStep(0f, 1f, bell);
        }
        _smoothedGrabFactor = Mathf.SmoothDamp(_smoothedGrabFactor, targetGrab, ref _grabVelocity, 0.14f);

        // 1. Bahu Kiri & Kanan (gerakan bernapas lembut)
        ApplySmoothBoneRotation(_leftShoulder, new Vector3(
            SmoothWave(t * 0.75f, 0.1f) * 2.5f,
            SmoothWave(t * 0.85f, 0.9f) * 3.0f,
            SmoothWave(t * 0.95f, 1.7f) * 2.5f
        ), lerpFactor);

        ApplySmoothBoneRotation(_rightShoulder, new Vector3(
            SmoothWave(t * 0.75f, 1.3f) * 2.5f,
            SmoothWave(t * 0.85f, 2.1f) * 3.0f,
            SmoothWave(t * 0.95f, 2.9f) * 2.5f
        ), lerpFactor);

        // 2. Lengan Atas (LeftArm & RightArm) - mengayun halus di atas panggangan sate
        ApplySmoothBoneRotation(_leftArm, new Vector3(
            SmoothWave(t * 0.95f, 0.3f) * armSwingAmplitude + _smoothedGrabFactor * 9f,
            SmoothWave(t * 0.75f, 1.1f) * (armSwingAmplitude * 0.75f),
            SmoothWave(t * 1.10f, 1.9f) * (armSwingAmplitude * 0.6f) - _smoothedGrabFactor * 6f
        ), lerpFactor);

        ApplySmoothBoneRotation(_rightArm, new Vector3(
            SmoothWave(t * 0.95f, 1.7f) * armSwingAmplitude + _smoothedGrabFactor * 9f,
            SmoothWave(t * 0.75f, 2.5f) * (armSwingAmplitude * 0.75f),
            SmoothWave(t * 1.10f, 3.3f) * (armSwingAmplitude * 0.6f) + _smoothedGrabFactor * 6f
        ), lerpFactor);

        // 3. Lengan Bawah / Siku (LeftForeArm & RightForeArm) - menekuk & bergerak mulus
        ApplySmoothBoneRotation(_leftForeArm, new Vector3(
            SmoothWave(t * 1.15f, 0.5f) * (forearmSwingAmplitude * 0.65f),
            SmoothWave(t * 1.05f, 1.4f) * forearmSwingAmplitude + _smoothedGrabFactor * 14f,
            SmoothWave(t * 1.25f, 2.2f) * (forearmSwingAmplitude * 0.7f)
        ), lerpFactor);

        ApplySmoothBoneRotation(_rightForeArm, new Vector3(
            SmoothWave(t * 1.15f, 2.0f) * (forearmSwingAmplitude * 0.65f),
            SmoothWave(t * 1.05f, 2.8f) * forearmSwingAmplitude - _smoothedGrabFactor * 14f,
            SmoothWave(t * 1.25f, 3.6f) * (forearmSwingAmplitude * 0.7f)
        ), lerpFactor);

        // 4. Pergelangan Tangan (LeftHand & RightHand) - rotasi halus & tidak patah-patah
        ApplySmoothBoneRotation(_leftHand, new Vector3(
            SmoothWave(t * 1.35f, 0.8f) * wristMoveAmplitude + _smoothedGrabFactor * 16f,
            SmoothWave(t * 1.15f, 1.6f) * (wristMoveAmplitude * 0.7f),
            SmoothWave(t * 1.05f, 2.4f) * (wristMoveAmplitude * 0.8f)
        ), lerpFactor);

        ApplySmoothBoneRotation(_rightHand, new Vector3(
            SmoothWave(t * 1.35f, 2.1f) * wristMoveAmplitude + _smoothedGrabFactor * 16f,
            SmoothWave(t * 1.15f, 2.9f) * (wristMoveAmplitude * 0.7f),
            SmoothWave(t * 1.05f, 3.7f) * (wristMoveAmplitude * 0.8f)
        ), lerpFactor);

        // 5. Jari-jari Tangan Kiri & Kanan - menekuk halus dengan interpolasi Slerp
        AnimateFingersSmooth(_leftFingers, t, _smoothedGrabFactor, isLeft: true, lerpFactor);
        AnimateFingersSmooth(_rightFingers, t + 0.7f, _smoothedGrabFactor, isLeft: false, lerpFactor);
    }

    private void AnimateFingersSmooth(List<BoneState> fingers, float t, float grabFactor, bool isLeft, float lerpFactor)
    {
        for (int i = 0; i < fingers.Count; i++)
        {
            BoneState f = fingers[i];
            if (f == null || f.bone == null)
                continue;

            float rawWave = SmoothWave(t * 1.45f, f.phaseOffset) * 0.5f + 0.5f;
            float smoothWave = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rawWave));
            float curl = smoothWave * fingerCurlAmplitude + grabFactor * 28f;
            float side = SmoothWave(t * 0.9f, f.phaseOffset + 1.2f) * 3.5f;
            float sign = isLeft ? 1f : -1f;

            Quaternion targetRot = f.baseRotation * Quaternion.Euler(curl * 0.55f, side, curl * sign);
            f.currentRotation = Quaternion.Slerp(f.currentRotation, targetRot, lerpFactor);
            f.bone.localRotation = f.currentRotation;
        }
    }

    private static void ApplySmoothBoneRotation(BoneState state, Vector3 eulerOffset, float lerpFactor)
    {
        if (state == null || state.bone == null)
            return;

        Quaternion targetRot = state.baseRotation * Quaternion.Euler(eulerOffset);
        state.currentRotation = Quaternion.Slerp(state.currentRotation, targetRot, lerpFactor);
        state.bone.localRotation = state.currentRotation;
    }
}
