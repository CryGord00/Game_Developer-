using UnityEngine;

/// <summary>
/// Builds and animates 3D handheld props attached to the seller's right hand bone
/// for every usable inventory item (Sate Matang, Pemantik Bara, Bio-Scanner, Catatan Rahasia).
/// All mesh dimensions are authored in real-world meters inside a scaled hand socket.
/// </summary>
public class PenjualHeldItemVisuals : MonoBehaviour
{
    public enum HeldItemKind
    {
        None = 0,
        SateMatang = 1,
        PemantikBara = 2,
        KameraDetektor = 3,
        CatatanRahasia = 4
    }

    private Transform _socket;
    private GameObject _sateGroup;
    private GameObject[] _sateSkewers;
    private GameObject _torchGroup;
    private GameObject _torchFlameOuter;
    private GameObject _torchFlameInner;
    private Material _torchEmberMat;
    private Light _torchLight;
    private GameObject _scannerGroup;
    private Material _scannerLedMat;
    private Material _scannerScreenMat;
    private GameObject _clueGroup;

    private bool _initialized;
    private HeldItemKind _lastKind = HeldItemKind.None;
    private int _lastSateVisible = -1;

    public bool IsInitialized => _initialized;

    public void Initialize(Transform rightHandBone, Quaternion baseHandToCharRot, float characterWorldHeight)
    {
        if (_initialized || rightHandBone == null)
            return;

        float safeHeight = Mathf.Max(0.2f, characterWorldHeight);
        float meterToWorld = safeHeight / 1.75f;

        Vector3 handLossy = rightHandBone.lossyScale;
        float avgBoneScale = Mathf.Max(
            0.0001f,
            (Mathf.Abs(handLossy.x) + Mathf.Abs(handLossy.y) + Mathf.Abs(handLossy.z)) / 3f
        );
        float socketScale = meterToWorld / avgBoneScale;

        GameObject socketObj = new GameObject("HeldItemSocket");
        _socket = socketObj.transform;
        _socket.SetParent(rightHandBone, false);
        _socket.gameObject.layer = rightHandBone.gameObject.layer;

        // Pusatkan titik genggaman di telapak tangan kanan pada ruang karakter
        Vector3 palmLocalMeters = new Vector3(-0.018f, -0.072f, 0.024f);
        _socket.localPosition = baseHandToCharRot * (palmLocalMeters * socketScale);
        _socket.localRotation = baseHandToCharRot;
        _socket.localScale = Vector3.one * socketScale;

        BuildSateProps();
        BuildTorchProps(safeHeight);
        BuildScannerProps();
        BuildSecretNoteProps();

        SetActiveKind(HeldItemKind.None, 0, false, 0f, false, false, false);
        _initialized = true;
    }

    public HeldItemKind ResolveActiveHeldKind(out int visibleSateCount, out bool isTorchOn, out float igniteProgress, out bool isCameraOpen, out bool hasAnomalyLock)
    {
        visibleSateCount = 0;
        isTorchOn = false;
        igniteProgress = 0f;
        isCameraOpen = false;
        hasAnomalyLock = false;

        if (EndingCutsceneController.Instance != null && EndingCutsceneController.Instance.IsPlayingCutscene)
        {
            if (EndingCutsceneController.Instance.CurrentEnding == WarungEndingType.Secret &&
                EndingCutsceneController.Instance.CurrentBeatIndex == 0)
            {
                return HeldItemKind.CatatanRahasia;
            }
            return HeldItemKind.None;
        }

        if (AnomalyCameraAndSeatSystem.Instance != null)
        {
            if (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
                AnomalyCameraAndSeatSystem.Instance.IsGameOver ||
                AnomalyCameraAndSeatSystem.Instance.IsEndingActive ||
                AnomalyCameraAndSeatSystem.Instance.IsPlayerSeatedOnChair ||
                AnomalyCameraAndSeatSystem.Instance.PlayerSeatedBlend > 0.15f)
            {
                return HeldItemKind.None;
            }

            isCameraOpen = AnomalyCameraAndSeatSystem.Instance.IsCameraOpen;
            hasAnomalyLock = AnomalyCameraAndSeatSystem.Instance.CurrentScannerTarget != null &&
                             AnomalyCameraAndSeatSystem.Instance.CurrentScannerTarget.IsAnomaly;
        }

        if (SateTorchController.Instance != null)
        {
            isTorchOn = SateTorchController.Instance.IsTorchOn;
            igniteProgress = SateTorchController.Instance.IsHoldingTorchClick ? SateTorchController.Instance.HoldClickProgress : 0f;
        }

        PlayerInventorySystem inv = PlayerInventorySystem.Instance;
        if (inv == null)
        {
            return isCameraOpen ? HeldItemKind.KameraDetektor : HeldItemKind.None;
        }

        visibleSateCount = Mathf.Clamp(inv.SateCount, 0, 3);
        if (isCameraOpen)
            return HeldItemKind.KameraDetektor;

        switch ((PlayerInventorySystem.SlotKind)inv.SelectedSlotIndex)
        {
            case PlayerInventorySystem.SlotKind.SateMatang:
                return inv.SateCount > 0 ? HeldItemKind.SateMatang : HeldItemKind.None;

            case PlayerInventorySystem.SlotKind.PemantikBara:
                return HeldItemKind.PemantikBara;

            case PlayerInventorySystem.SlotKind.KameraDetektor:
                return HeldItemKind.KameraDetektor;

            case PlayerInventorySystem.SlotKind.CatatanRahasia:
                return inv.HasSecretClue ? HeldItemKind.CatatanRahasia : HeldItemKind.None;

            default:
                return HeldItemKind.None;
        }
    }

    public void UpdateVisuals(
        HeldItemKind kind,
        int sateCount,
        bool isTorchOn,
        float igniteProgress,
        bool isCameraOpen,
        bool hasAnomalyLock,
        float actionProgress,
        float unscaledTime)
    {
        if (!_initialized || _socket == null)
            return;

        SetActiveKind(kind, sateCount, isTorchOn, igniteProgress, isCameraOpen, hasAnomalyLock, actionProgress > 0.01f);

        if (kind == HeldItemKind.PemantikBara)
        {
            AnimateTorch(isTorchOn, igniteProgress, unscaledTime);
        }
        else if (kind == HeldItemKind.KameraDetektor)
        {
            AnimateScanner(isCameraOpen, hasAnomalyLock, actionProgress, unscaledTime);
        }
        else if (kind == HeldItemKind.CatatanRahasia && _clueGroup != null)
        {
            float inspectSway = Mathf.Sin(unscaledTime * 2.1f) * 3.5f;
            _clueGroup.transform.localRotation = Quaternion.Euler(-24f, -14f + inspectSway, 10f);
        }
    }

    private void SetActiveKind(
        HeldItemKind kind,
        int sateCount,
        bool isTorchOn,
        float igniteProgress,
        bool isCameraOpen,
        bool hasAnomalyLock,
        bool isActing)
    {
        int clampedSkewers = Mathf.Clamp(sateCount, 0, 3);
        if (kind != _lastKind || clampedSkewers != _lastSateVisible)
        {
            if (_sateGroup != null) _sateGroup.SetActive(kind == HeldItemKind.SateMatang && clampedSkewers > 0);
            if (_sateSkewers != null)
            {
                for (int i = 0; i < _sateSkewers.Length; i++)
                {
                    if (_sateSkewers[i] != null)
                        _sateSkewers[i].SetActive(kind == HeldItemKind.SateMatang && i < clampedSkewers);
                }
            }
            if (_torchGroup != null) _torchGroup.SetActive(kind == HeldItemKind.PemantikBara);
            if (_scannerGroup != null) _scannerGroup.SetActive(kind == HeldItemKind.KameraDetektor);
            if (_clueGroup != null) _clueGroup.SetActive(kind == HeldItemKind.CatatanRahasia);

            _lastKind = kind;
            _lastSateVisible = clampedSkewers;
        }

        if (kind != HeldItemKind.PemantikBara && _torchLight != null)
            _torchLight.enabled = false;
    }

    private void AnimateTorch(bool isTorchOn, float igniteProgress, float t)
    {
        bool showFlame = isTorchOn || igniteProgress > 0.15f;
        float flicker = 0.85f + Mathf.Sin(t * 24f) * 0.12f + Mathf.Sin(t * 41f) * 0.08f;
        float heightScale = showFlame ? (isTorchOn ? flicker : igniteProgress * flicker) : 0f;

        if (_torchFlameOuter != null)
        {
            _torchFlameOuter.SetActive(showFlame);
            if (showFlame)
            {
                float wobble = Mathf.Sin(t * 19f) * 8f;
                _torchFlameOuter.transform.localScale = new Vector3(0.022f, 0.044f * Mathf.Max(0.3f, heightScale), 0.022f);
                _torchFlameOuter.transform.localRotation = Quaternion.Euler(wobble, t * 90f, wobble * 0.6f);
            }
        }

        if (_torchFlameInner != null)
        {
            _torchFlameInner.SetActive(showFlame);
            if (showFlame)
            {
                _torchFlameInner.transform.localScale = new Vector3(0.011f, 0.026f * Mathf.Max(0.3f, heightScale), 0.011f);
            }
        }

        if (_torchEmberMat != null)
        {
            Color em = showFlame
                ? new Color(1.0f, 0.42f, 0.06f, 1f) * (1.4f * heightScale)
                : new Color(0.06f, 0.02f, 0.01f, 1f);
            _torchEmberMat.SetColor("_EmissionColor", em);
        }

        if (_torchLight != null)
        {
            _torchLight.enabled = showFlame;
            if (showFlame)
                _torchLight.intensity = (isTorchOn ? 0.85f : 0.45f) * flicker;
        }
    }

    private void AnimateScanner(bool isCameraOpen, bool hasAnomalyLock, float actionProgress, float t)
    {
        if (_scannerLedMat != null)
        {
            Color ledCol;
            if (actionProgress > 0.05f)
                ledCol = new Color(0.75f, 1.0f, 0.85f, 1f) * 1.8f;
            else if (hasAnomalyLock)
                ledCol = new Color(1.0f, 0.18f, 0.14f, 1f) * (1.2f + Mathf.Sin(t * 14f) * 0.6f);
            else if (isCameraOpen)
                ledCol = new Color(0.18f, 0.92f, 0.62f, 1f) * (0.95f + Mathf.Sin(t * 5f) * 0.25f);
            else
                ledCol = new Color(0.10f, 0.34f, 0.24f, 1f) * 0.35f;

            _scannerLedMat.SetColor("_EmissionColor", ledCol);
        }

        if (_scannerScreenMat != null)
        {
            Color scr = isCameraOpen
                ? new Color(0.10f, 0.42f, 0.34f, 1f) * 0.9f
                : new Color(0.04f, 0.08f, 0.08f, 1f) * 0.2f;
            _scannerScreenMat.SetColor("_EmissionColor", scr);
        }
    }

    private void BuildSateProps()
    {
        _sateGroup = CreateChild("Prop_SateMatang", _socket);
        _sateGroup.transform.localPosition = Vector3.zero;
        _sateGroup.transform.localRotation = Quaternion.Euler(-46f, 10f, -14f);

        Material bambooMat = CreateMat(new Color(0.84f, 0.70f, 0.45f, 1f), 0.15f, 0.22f);
        Material meatMat = CreateMat(new Color(0.46f, 0.20f, 0.09f, 1f), 0.05f, 0.56f);
        Material searMat = CreateMat(new Color(0.24f, 0.10f, 0.05f, 1f), 0.02f, 0.48f);

        _sateSkewers = new GameObject[3];
        Vector3[] offsets =
        {
            new Vector3(0.000f, 0.00f, 0.000f),
            new Vector3(-0.015f, 0.005f, 0.006f),
            new Vector3(0.015f, -0.003f, -0.005f)
        };
        Vector3[] tilts =
        {
            Vector3.zero,
            new Vector3(-4f, 0f, 9f),
            new Vector3(5f, 0f, -9f)
        };

        for (int s = 0; s < 3; s++)
        {
            GameObject skewer = CreateChild($"Skewer_{s}", _sateGroup.transform);
            skewer.transform.localPosition = offsets[s];
            skewer.transform.localRotation = Quaternion.Euler(tilts[s]);

            // Tusuk bambu tipis sepanjang ~26 cm
            AddPart(PrimitiveType.Cylinder, "BambooStick", skewer.transform,
                new Vector3(0f, 0.065f, 0f), Quaternion.identity,
                new Vector3(0.0065f, 0.135f, 0.0065f), bambooMat);

            // 4 potong daging sate berbumbu & bakar arang
            float[] chunkHeights = { 0.042f, 0.088f, 0.134f, 0.178f };
            for (int m = 0; m < chunkHeights.Length; m++)
            {
                bool charred = (m % 2 == 1);
                AddPart(PrimitiveType.Cube, $"Meat_{m}", skewer.transform,
                    new Vector3(0f, chunkHeights[m], 0f),
                    Quaternion.Euler(8f * (m - 1.5f), 26f * m + s * 15f, 5f * (charred ? 1f : -1f)),
                    new Vector3(0.024f, 0.032f, 0.020f), charred ? searMat : meatMat);
            }

            _sateSkewers[s] = skewer;
        }
    }

    private void BuildTorchProps(float charWorldHeight)
    {
        _torchGroup = CreateChild("Prop_PemantikBara", _socket);
        _torchGroup.transform.localPosition = Vector3.zero;
        _torchGroup.transform.localRotation = Quaternion.Euler(-48f, 6f, -8f);

        Material woodMat = CreateMat(new Color(0.30f, 0.17f, 0.10f, 1f), 0.10f, 0.25f);
        Material brassMat = CreateMat(new Color(0.76f, 0.56f, 0.28f, 1f), 0.85f, 0.65f);
        Material ironMat = CreateMat(new Color(0.22f, 0.21f, 0.20f, 1f), 0.72f, 0.45f);

        _torchEmberMat = CreateMat(new Color(0.28f, 0.12f, 0.06f, 1f), 0.1f, 0.2f);
        _torchEmberMat.EnableKeyword("_EMISSION");
        _torchEmberMat.SetColor("_EmissionColor", Color.black);

        Material outerFlameMat = CreateMat(new Color(1.0f, 0.48f, 0.10f, 0.92f), 0f, 0.1f);
        outerFlameMat.EnableKeyword("_EMISSION");
        outerFlameMat.SetColor("_EmissionColor", new Color(1.0f, 0.42f, 0.06f, 1f) * 1.45f);

        Material innerFlameMat = CreateMat(new Color(1.0f, 0.88f, 0.42f, 1f), 0f, 0.1f);
        innerFlameMat.EnableKeyword("_EMISSION");
        innerFlameMat.SetColor("_EmissionColor", new Color(1.0f, 0.84f, 0.34f, 1f) * 1.85f);

        // Gagang kayu pemantik
        AddPart(PrimitiveType.Cylinder, "TorchHandle", _torchGroup.transform,
            new Vector3(0f, 0.015f, 0f), Quaternion.identity,
            new Vector3(0.032f, 0.085f, 0.032f), woodMat);

        // Cincin kuningan & leher besi
        AddPart(PrimitiveType.Cylinder, "BrassCollar", _torchGroup.transform,
            new Vector3(0f, 0.104f, 0f), Quaternion.identity,
            new Vector3(0.038f, 0.012f, 0.038f), brassMat);

        AddPart(PrimitiveType.Cylinder, "NozzleNeck", _torchGroup.transform,
            new Vector3(0f, 0.148f, 0f), Quaternion.identity,
            new Vector3(0.022f, 0.038f, 0.022f), ironMat);

        // Mangkuk pembakar + bara inti
        AddPart(PrimitiveType.Cylinder, "BurnerCup", _torchGroup.transform,
            new Vector3(0f, 0.192f, 0f), Quaternion.identity,
            new Vector3(0.044f, 0.016f, 0.044f), ironMat);

        AddPart(PrimitiveType.Sphere, "EmberCore", _torchGroup.transform,
            new Vector3(0f, 0.208f, 0f), Quaternion.identity,
            new Vector3(0.034f, 0.022f, 0.034f), _torchEmberMat);

        _torchFlameOuter = AddPart(PrimitiveType.Sphere, "FlameOuter", _torchGroup.transform,
            new Vector3(0f, 0.244f, 0f), Quaternion.identity,
            new Vector3(0.022f, 0.044f, 0.022f), outerFlameMat);

        _torchFlameInner = AddPart(PrimitiveType.Sphere, "FlameInner", _torchGroup.transform,
            new Vector3(0f, 0.232f, 0f), Quaternion.identity,
            new Vector3(0.011f, 0.026f, 0.011f), innerFlameMat);

        GameObject lightObj = CreateChild("TorchTipLight", _torchGroup.transform);
        lightObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        _torchLight = lightObj.AddComponent<Light>();
        _torchLight.type = LightType.Point;
        _torchLight.color = new Color(1.0f, 0.56f, 0.18f, 1f);
        _torchLight.intensity = 0.8f;
        _torchLight.range = Mathf.Max(1.8f, charWorldHeight * 1.15f);
        _torchLight.shadows = LightShadows.None;
        _torchLight.enabled = false;
    }

    private void BuildScannerProps()
    {
        _scannerGroup = CreateChild("Prop_BioScanner", _socket);
        _scannerGroup.transform.localPosition = new Vector3(0f, 0.018f, 0.010f);
        _scannerGroup.transform.localRotation = Quaternion.Euler(-22f, -12f, -6f);

        Material bodyMat = CreateMat(new Color(0.16f, 0.17f, 0.18f, 1f), 0.45f, 0.42f);
        Material trimMat = CreateMat(new Color(0.62f, 0.56f, 0.48f, 1f), 0.72f, 0.55f);
        Material lensMat = CreateMat(new Color(0.08f, 0.28f, 0.24f, 1f), 0.90f, 0.88f);
        lensMat.EnableKeyword("_EMISSION");
        lensMat.SetColor("_EmissionColor", new Color(0.05f, 0.26f, 0.20f, 1f));

        _scannerLedMat = CreateMat(new Color(0.20f, 0.85f, 0.56f, 1f), 0.2f, 0.6f);
        _scannerLedMat.EnableKeyword("_EMISSION");
        _scannerLedMat.SetColor("_EmissionColor", new Color(0.10f, 0.34f, 0.24f, 1f));

        _scannerScreenMat = CreateMat(new Color(0.06f, 0.22f, 0.19f, 1f), 0.15f, 0.75f);
        _scannerScreenMat.EnableKeyword("_EMISSION");
        _scannerScreenMat.SetColor("_EmissionColor", new Color(0.04f, 0.08f, 0.08f, 1f));

        // Bodi utama kamera scanner
        AddPart(PrimitiveType.Cube, "ScannerBody", _scannerGroup.transform,
            new Vector3(0f, 0.025f, 0.015f), Quaternion.identity,
            new Vector3(0.115f, 0.072f, 0.046f), bodyMat);

        // Pegangan ergonomis bawah
        AddPart(PrimitiveType.Cube, "ScannerGrip", _scannerGroup.transform,
            new Vector3(0.036f, -0.026f, 0.008f), Quaternion.Euler(8f, 0f, -6f),
            new Vector3(0.036f, 0.064f, 0.038f), trimMat);

        // Lensa moncong menghadap depan (+Z)
        AddPart(PrimitiveType.Cylinder, "LensBarrel", _scannerGroup.transform,
            new Vector3(-0.012f, 0.024f, 0.052f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.054f, 0.024f, 0.054f), trimMat);

        AddPart(PrimitiveType.Cylinder, "LensGlass", _scannerGroup.transform,
            new Vector3(-0.012f, 0.024f, 0.074f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.040f, 0.005f, 0.040f), lensMat);

        // Layar bidik belakang menghadap pemain (-Z)
        AddPart(PrimitiveType.Cube, "RearScreen", _scannerGroup.transform,
            new Vector3(-0.006f, 0.025f, -0.009f), Quaternion.identity,
            new Vector3(0.072f, 0.046f, 0.004f), _scannerScreenMat);

        // LED indikator status di atas kamera
        AddPart(PrimitiveType.Sphere, "StatusLED", _scannerGroup.transform,
            new Vector3(0.034f, 0.066f, 0.014f), Quaternion.identity,
            new Vector3(0.016f, 0.012f, 0.016f), _scannerLedMat);
    }

    private void BuildSecretNoteProps()
    {
        _clueGroup = CreateChild("Prop_CatatanRahasia", _socket);
        _clueGroup.transform.localPosition = new Vector3(-0.01f, 0.042f, 0.016f);
        _clueGroup.transform.localRotation = Quaternion.Euler(-24f, -14f, 10f);

        Material paperMat = CreateMat(new Color(0.92f, 0.84f, 0.66f, 1f), 0.02f, 0.14f);
        paperMat.EnableKeyword("_EMISSION");
        paperMat.SetColor("_EmissionColor", new Color(0.16f, 0.10f, 0.03f, 1f));

        Material inkMat = CreateMat(new Color(0.24f, 0.16f, 0.12f, 1f), 0f, 0.1f);
        Material sealMat = CreateMat(new Color(0.78f, 0.18f, 0.14f, 1f), 0.12f, 0.45f);
        sealMat.EnableKeyword("_EMISSION");
        sealMat.SetColor("_EmissionColor", new Color(0.28f, 0.06f, 0.04f, 1f));

        // Lembaran catatan lusuh
        AddPart(PrimitiveType.Cube, "NoteParchment", _clueGroup.transform,
            Vector3.zero, Quaternion.identity,
            new Vector3(0.118f, 0.155f, 0.0045f), paperMat);

        // Baris tulisan nama di kedua sisi kertas agar terlihat di sudut 1st maupun 3rd person
        float[] lineYs = { 0.046f, 0.024f, 0.002f, -0.020f };
        float[] lineWidths = { 0.076f, 0.068f, 0.072f, 0.056f };
        for (int i = 0; i < lineYs.Length; i++)
        {
            AddPart(PrimitiveType.Cube, $"InkLine_{i}", _clueGroup.transform,
                new Vector3(0f, lineYs[i], 0f), Quaternion.identity,
                new Vector3(lineWidths[i], 0.006f, 0.0065f), inkMat);
        }

        // Segel lilin merah khas Catatan Pengunjung Ke-0
        AddPart(PrimitiveType.Cylinder, "WaxSeal", _clueGroup.transform,
            new Vector3(0.026f, -0.048f, 0f), Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.028f, 0.006f, 0.028f), sealMat);
    }

    private GameObject CreateChild(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.layer = parent != null ? parent.gameObject.layer : 0;
        return obj;
    }

    private static GameObject AddPart(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Quaternion localRot,
        Vector3 localScale,
        Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localRotation = localRot;
        part.transform.localScale = localScale;
        if (parent != null)
            part.layer = parent.gameObject.layer;

        Collider col = part.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying)
                Destroy(col);
            else
                DestroyImmediate(col);
        }

        Renderer rend = part.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        return part;
    }

    private static Material CreateMat(Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Standard") ?? Shader.Find("Diffuse");
        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", smoothness);
        return mat;
    }
}
