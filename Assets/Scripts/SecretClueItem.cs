using UnityEngine;

public class SecretClueItem : MonoBehaviour
{
    public static SecretClueItem Instance { get; private set; }

    [SerializeField] private string clueTitle = "Catatan Pengunjung Ke-0";
    [SerializeField] private float pickupDistance = 280f;

    private bool _collected;
    private Vector3 _basePosition;
    private Light _clueLight;
    private Transform _sellerTransform;
    private MeshRenderer[] _renderers;

    public bool IsCollected => _collected;
    public string ClueTitle => clueTitle;

    public static SecretClueItem EnsureInScene(Vector3 cartCenter, Vector3 cartFrontDir, Transform seller)
    {
        if (Instance == null)
        {
            Instance = FindObjectOfType<SecretClueItem>(true);
        }

        if (Instance == null)
        {
            GameObject host = new GameObject("SecretClue_CatatanGerobak");
            Instance = host.AddComponent<SecretClueItem>();
            Instance.BuildVisualProp();
        }

        Instance._sellerTransform = seller;
        Instance.PlaceNearWarung(cartCenter, cartFrontDir);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void BuildVisualProp()
    {
        // Buat prop catatan / jimat lipat sederhana tanpa asset eksternal
        GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "CluePaper";
        paper.transform.SetParent(transform, false);
        paper.transform.localScale = new Vector3(26f, 2.8f, 34f);
        paper.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

        Renderer paperRend = paper.GetComponent<Renderer>();
        if (paperRend != null)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.92f, 0.84f, 0.66f, 1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.45f, 0.25f, 0.05f, 1f));
            paperRend.material = mat;
        }

        GameObject seal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        seal.name = "ClueSeal";
        seal.transform.SetParent(transform, false);
        seal.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        seal.transform.localScale = new Vector3(9f, 1.5f, 9f);

        Renderer sealRend = seal.GetComponent<Renderer>();
        if (sealRend != null)
        {
            Material sealMat = new Material(Shader.Find("Standard"));
            sealMat.color = new Color(0.80f, 0.20f, 0.16f, 1f);
            sealMat.EnableKeyword("_EMISSION");
            sealMat.SetColor("_EmissionColor", new Color(0.65f, 0.16f, 0.08f, 1f));
            sealRend.material = sealMat;
        }

        GameObject lightObj = new GameObject("ClueGlowLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 24f, 0f);
        _clueLight = lightObj.AddComponent<Light>();
        _clueLight.type = LightType.Point;
        _clueLight.color = new Color(1f, 0.72f, 0.30f, 1f);
        _clueLight.intensity = 0.85f;
        _clueLight.range = 140f;
        _clueLight.shadows = LightShadows.None;

        _renderers = GetComponentsInChildren<MeshRenderer>(true);
    }

    public void PlaceNearWarung(Vector3 cartCenter, Vector3 cartFrontDir)
    {
        Vector3 right = new Vector3(-cartFrontDir.z, 0f, cartFrontDir.x).normalized;
        // Letakkan di samping sudut meja/gerobak agar terlihat saat pemain berkeliling warung
        Vector3 candidate = cartCenter + right * 215f - cartFrontDir * 60f;
        float groundY = SampleGroundY(candidate, cartCenter.y);
        _basePosition = new Vector3(candidate.x, groundY + 4f, candidate.z);
        transform.position = _basePosition;
    }

    public void ResetForShift(bool alreadyCollected)
    {
        _collected = alreadyCollected;
        SetVisible(!_collected);
    }

    private void Update()
    {
        if (_collected)
            return;

        if (_sellerTransform == null)
        {
            PenjualController pc = FindObjectOfType<PenjualController>();
            if (pc != null)
                _sellerTransform = pc.transform;
        }

        float bob = Mathf.Sin(Time.time * 2.4f) * 2.2f;
        transform.position = _basePosition + Vector3.up * bob;
        transform.Rotate(0f, Time.deltaTime * 22f, 0f);

        if (_clueLight != null)
        {
            _clueLight.intensity = 0.70f + Mathf.Sin(Time.time * 3.2f) * 0.20f;
        }
    }

    public bool IsSellerNearOrLooking()
    {
        if (_collected || _sellerTransform == null)
            return false;

        Vector2 sXZ = new Vector2(_sellerTransform.position.x, _sellerTransform.position.z);
        Vector2 cXZ = new Vector2(transform.position.x, transform.position.z);
        float dist = Vector2.Distance(sXZ, cXZ);
        if (dist <= pickupDistance)
            return true;

        Camera cam = Camera.main;
        if (cam != null && dist <= pickupDistance * 1.45f)
        {
            Ray r = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(r, out RaycastHit hit, pickupDistance * 1.6f))
            {
                if (hit.collider != null && (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform)))
                    return true;
            }
        }

        return false;
    }

    public bool TryCollect()
    {
        if (_collected)
            return false;

        _collected = true;
        SetVisible(false);

        if (PlayerInventorySystem.Instance != null)
        {
            PlayerInventorySystem.Instance.CollectSecretClue(clueTitle);
        }
        PenjualController.TriggerHandActionOnPlayer();
        return true;
    }

    private void SetVisible(bool visible)
    {
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<MeshRenderer>(true);

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = visible;
        }

        Collider[] cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] != null)
                cols[i].enabled = visible;
        }

        if (_clueLight != null)
            _clueLight.enabled = visible;
    }

    private static float SampleGroundY(Vector3 pos, float fallbackY)
    {
        Ray ray = new Ray(new Vector3(pos.x, fallbackY + 400f, pos.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 1200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float bestY = fallbackY;
        float bestDiff = float.PositiveInfinity;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null || hits[i].normal.y < 0.6f)
                continue;
            float diff = Mathf.Abs(hits[i].point.y - fallbackY);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestY = hits[i].point.y;
            }
        }
        return bestY;
    }
}
