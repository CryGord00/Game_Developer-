using System;
using UnityEngine;

public class EndingCutsceneController : MonoBehaviour
{
    public static EndingCutsceneController Instance { get; private set; }

    [Serializable]
    public struct CutsceneBeat
    {
        public string speaker;
        public string line;
        public float duration;
        public Vector3 cameraOffsetFromAnchor;
        public Vector3 lookOffsetFromAnchor;
    }

    private bool _isPlaying;
    private bool _isFinished;
    private bool _isArchiveReplay;
    private WarungEndingType _currentEnding = WarungEndingType.None;
    private CutsceneBeat[] _beats = Array.Empty<CutsceneBeat>();
    private int _beatIndex;
    private float _beatElapsed;
    private float _totalElapsed;

    private Vector3 _anchorPosition;
    private Vector3 _anchorForward;
    private Vector3 _camStartPos;
    private Quaternion _camStartRot;
    private Transform _sellerTransform;
    private Quaternion _sellerOriginalRot;
    private bool _hasSavedSellerRot;
    private AudioSource _cutsceneAudioSource;
    private AudioClip _cryingClip;
    private AudioClip _coinClip;

    public bool IsPlayingCutscene => _isPlaying;
    public bool IsCutsceneFinished => _isFinished;
    public bool IsArchiveReplay => _isArchiveReplay;
    public WarungEndingType CurrentEnding => _currentEnding;
    public int CurrentBeatIndex => _beatIndex;
    public float CurrentBeatElapsed => _beatElapsed;
    public float TotalElapsed => _totalElapsed;

    public string CurrentSpeaker => (_beats != null && _beatIndex >= 0 && _beatIndex < _beats.Length) ? _beats[_beatIndex].speaker : "";
    public string CurrentSubtitle => (_beats != null && _beatIndex >= 0 && _beatIndex < _beats.Length) ? _beats[_beatIndex].line : "";
    public float BeatProgress => (_beats != null && _beatIndex >= 0 && _beatIndex < _beats.Length && _beats[_beatIndex].duration > 0.01f)
        ? Mathf.Clamp01(_beatElapsed / _beats[_beatIndex].duration)
        : 1f;
    public int CurrentBeatNumber => _beatIndex + 1;
    public int TotalBeatCount => _beats != null ? _beats.Length : 0;

    public event Action<WarungEndingType> OnCutsceneCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        SetupAudio();
    }

    private void SetupAudio()
    {
        _cutsceneAudioSource = gameObject.AddComponent<AudioSource>();
        _cutsceneAudioSource.playOnAwake = false;
        _cutsceneAudioSource.loop = false;
        _cutsceneAudioSource.spatialBlend = 0f;

#if UNITY_EDITOR
        _cryingClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sound/suaranangis.mp3");
        _coinClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/sound/coin.mp3");
#endif
        if (_cryingClip == null)
        {
            foreach (AudioClip c in Resources.FindObjectsOfTypeAll<AudioClip>())
            {
                if (c == null) continue;
                string n = c.name.ToLowerInvariant();
                if (_cryingClip == null && n.Contains("suaranangis"))
                    _cryingClip = c;
                else if (_coinClip == null && n.Contains("coin"))
                    _coinClip = c;
            }
        }
    }

    public void StartEndingCutscene(
        WarungEndingType endingType,
        Vector3 cartCenter,
        Vector3 cartFrontDir,
        Vector3 sellerPos,
        bool isArchiveReplay = false)
    {
        _currentEnding = endingType;
        _isArchiveReplay = isArchiveReplay;
        _isPlaying = true;
        _isFinished = false;
        _beatIndex = 0;
        _beatElapsed = 0f;
        _totalElapsed = 0f;

        _anchorForward = cartFrontDir.sqrMagnitude > 0.01f ? cartFrontDir.normalized : Vector3.forward;
        _anchorPosition = endingType == WarungEndingType.Bad ? sellerPos : cartCenter;

        PenjualController seller = FindObjectOfType<PenjualController>();
        if (seller != null)
        {
            _sellerTransform = seller.transform;
            _sellerOriginalRot = _sellerTransform.rotation;
            _hasSavedSellerRot = true;

            if (endingType != WarungEndingType.Bad)
            {
                // Hadapkan penjual ke arah 3/4 depan gerobak agar ekspresi & gerak tangannya terlihat jelas
                Vector3 rightDir = new Vector3(-_anchorForward.z, 0f, _anchorForward.x).normalized;
                Vector3 faceDir = (_anchorForward * 0.85f + rightDir * 0.45f).normalized;
                if (faceDir.sqrMagnitude > 0.01f)
                    _sellerTransform.rotation = Quaternion.LookRotation(faceDir, Vector3.up);
            }
        }

        Camera cam = Camera.main;
        if (cam != null)
        {
            _camStartPos = cam.transform.position;
            _camStartRot = cam.transform.rotation;
        }

        _beats = BuildBeatsForEnding(endingType);
        PlayOpeningAudioCue(endingType);
    }

    public void StopCutscene()
    {
        _isPlaying = false;
        _isFinished = false;
        _currentEnding = WarungEndingType.None;
        if (_sellerTransform != null && _hasSavedSellerRot)
        {
            _sellerTransform.rotation = _sellerOriginalRot;
            _hasSavedSellerRot = false;
        }
        if (_cutsceneAudioSource != null && _cutsceneAudioSource.isPlaying)
            _cutsceneAudioSource.Stop();
    }

    public void SkipOrAdvanceBeat()
    {
        if (!_isPlaying)
            return;

        if (_beatIndex + 1 < _beats.Length)
        {
            _beatIndex++;
            _beatElapsed = 0f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                _camStartPos = cam.transform.position;
                _camStartRot = cam.transform.rotation;
            }
        }
        else
        {
            FinishCutscene();
        }
    }

    public void SkipEntireCutscene()
    {
        if (!_isPlaying)
            return;
        FinishCutscene();
    }

    private void FinishCutscene()
    {
        _isPlaying = false;
        _isFinished = true;
        OnCutsceneCompleted?.Invoke(_currentEnding);
    }

    private void PlayOpeningAudioCue(WarungEndingType endingType)
    {
        if (_cutsceneAudioSource == null)
            return;

        _cutsceneAudioSource.Stop();
        if (endingType == WarungEndingType.Bad && _cryingClip != null)
        {
            _cutsceneAudioSource.clip = _cryingClip;
            _cutsceneAudioSource.volume = 0.85f;
            _cutsceneAudioSource.Play();
        }
        else if (endingType == WarungEndingType.Secret && _cryingClip != null)
        {
            _cutsceneAudioSource.clip = _cryingClip;
            _cutsceneAudioSource.volume = 0.55f;
            _cutsceneAudioSource.Play();
        }
        else if (endingType == WarungEndingType.Happy && _coinClip != null)
        {
            _cutsceneAudioSource.PlayOneShot(_coinClip, 0.85f);
        }
    }

    private CutsceneBeat[] BuildBeatsForEnding(WarungEndingType endingType)
    {
        switch (endingType)
        {
            case WarungEndingType.Happy:
                return new[]
                {
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Penjual Sate", "Satay Seller"),
                        line = GameLocalization.L(
                            "Porsi terakhir sudah dibungkus. Asap panggangan mulai mereda, jalanan kembali tenang.",
                            "The last order is wrapped. The grill smoke settles and the street grows quiet again."),
                        duration = 4.2f,
                        cameraOffsetFromAnchor = new Vector3(175f, 138f, 245f),
                        lookOffsetFromAnchor = new Vector3(-35f, 92f, -35f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Narasi Malam", "Night Narration"),
                        line = GameLocalization.L(
                            "Setiap penyamaran terbongkar tepat waktu. Tidak ada satu pun pelanggan manusia yang terluka.",
                            "Every disguise was uncovered in time. Not a single human customer was harmed tonight."),
                        duration = 4.4f,
                        cameraOffsetFromAnchor = new Vector3(-195f, 155f, 275f),
                        lookOffsetFromAnchor = new Vector3(0f, 88f, -20f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Penjual Sate", "Satay Seller"),
                        line = GameLocalization.L(
                            "Uang hasil dagangan aman di laci gerobak. Saatnya bersiap menghadapi shift malam berikutnya.",
                            "Tonight's earnings are safe in the cart drawer. Time to prepare for the next night shift."),
                        duration = 4.2f,
                        cameraOffsetFromAnchor = new Vector3(240f, 165f, 340f),
                        lookOffsetFromAnchor = new Vector3(0f, 85f, -30f)
                    }
                };

            case WarungEndingType.Bad:
                return new[]
                {
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Anomali", "Anomaly"),
                        line = GameLocalization.L(
                            "Kau terlalu sibuk menghitung tusuk sate... sampai lupa melihat siapa yang berdiri di depan gerobak.",
                            "You were too busy counting satay skewers... you forgot to look at who was standing at your cart."),
                        duration = 4.3f,
                        cameraOffsetFromAnchor = new Vector3(155f, 95f, 165f),
                        lookOffsetFromAnchor = new Vector3(0f, 45f, 0f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Narasi Malam", "Night Narration"),
                        line = GameLocalization.L(
                            "Lampu warung berkedip lalu padam. Kursi plastik kosong bergeser pelan tanpa ada yang menyentuh.",
                            "The stall bulb flickers and goes dark. An empty plastic chair slides slowly on its own."),
                        duration = 4.4f,
                        cameraOffsetFromAnchor = new Vector3(-195f, 130f, 195f),
                        lookOffsetFromAnchor = new Vector3(0f, 55f, 0f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Suara Jalanan", "Voice in the Dark"),
                        line = GameLocalization.L(
                            "Gerobak sate tetap menyala di pinggir jalan, menunggu penjual berikutnya yang tidak sempat duduk.",
                            "The satay cart remains lit by the roadside, waiting for the next seller who fails to sit in time."),
                        duration = 4.5f,
                        cameraOffsetFromAnchor = new Vector3(-280f, 195f, 280f),
                        lookOffsetFromAnchor = new Vector3(0f, 40f, 0f)
                    }
                };

            case WarungEndingType.Secret:
                return new[]
                {
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Catatan Pengunjung Ke-0", "Visitor Zero Note"),
                        line = GameLocalization.L(
                            "Di balik segel merah itu tertulis daftar nama penjual sate sebelum dirimu, semuanya hilang pukul 03.00.",
                            "Behind the red seal is a list of every satay seller before you, all vanished at 03:00 AM."),
                        duration = 4.6f,
                        cameraOffsetFromAnchor = new Vector3(165f, 132f, 235f),
                        lookOffsetFromAnchor = new Vector3(-25f, 95f, -45f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Narasi Rahasia", "Hidden Truth"),
                        line = GameLocalization.L(
                            "Anomali tidak datang mencari sate. Mereka meniru wajah para pelanggan yang dulu pernah makan di kursi ini.",
                            "The anomalies never came for satay. They wear the faces of customers who once sat at these tables."),
                        duration = 4.8f,
                        cameraOffsetFromAnchor = new Vector3(-220f, 155f, 290f),
                        lookOffsetFromAnchor = new Vector3(20f, 82f, 25f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Penjual Sate", "Satay Seller"),
                        line = GameLocalization.L(
                            "Dengan catatan utuh, nyawa sempurna, dan nol kesalahan deteksi, gerobak ini akhirnya lepas dari kutukan.",
                            "With the note intact, full health, and zero false calls, the stall is finally free from the curse."),
                        duration = 4.8f,
                        cameraOffsetFromAnchor = new Vector3(210f, 148f, 280f),
                        lookOffsetFromAnchor = new Vector3(-25f, 92f, -35f)
                    },
                    new CutsceneBeat
                    {
                        speaker = GameLocalization.L("Fajar Pertama", "First Dawn"),
                        line = GameLocalization.L(
                            "Secret Ending Terbuka: Penjaga Sejati Warung Sate Malam.",
                            "Secret Ending Unlocked: True Keeper of the Midnight Satay Stall."),
                        duration = 3.8f,
                        cameraOffsetFromAnchor = new Vector3(310f, 205f, 380f),
                        lookOffsetFromAnchor = new Vector3(0f, 85f, -20f)
                    }
                };

            default:
                return Array.Empty<CutsceneBeat>();
        }
    }

    private void Update()
    {
        if (!_isPlaying || _beats == null || _beats.Length == 0)
            return;

        float dt = Time.unscaledDeltaTime;
        _beatElapsed += dt;
        _totalElapsed += dt;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            SkipOrAdvanceBeat();
            return;
        }

        if (_beatElapsed >= _beats[_beatIndex].duration)
        {
            SkipOrAdvanceBeat();
        }
    }

    private void LateUpdate()
    {
        if (!_isPlaying || _beats == null || _beats.Length == 0)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        CutsceneBeat beat = _beats[Mathf.Clamp(_beatIndex, 0, _beats.Length - 1)];
        Quaternion basis = Quaternion.LookRotation(_anchorForward, Vector3.up);
        Vector3 worldOffset = basis * beat.cameraOffsetFromAnchor;
        Vector3 targetPos = _anchorPosition + worldOffset;
        Vector3 lookTarget = _anchorPosition + (basis * beat.lookOffsetFromAnchor);

        // Orbit sinematik halus sepanjang durasi beat
        float driftAngle = Mathf.Sin(_beatElapsed * 0.45f) * 8f;
        Vector3 orbitRel = Quaternion.Euler(0f, driftAngle, 0f) * (targetPos - lookTarget);
        Vector3 desiredPos = lookTarget + orbitRel;
        Quaternion desiredRot = Quaternion.LookRotation((lookTarget - desiredPos).normalized, Vector3.up);

        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_beatElapsed / 1.15f));
        cam.transform.position = Vector3.Lerp(_camStartPos, desiredPos, t);
        cam.transform.rotation = Quaternion.Slerp(_camStartRot, desiredRot, t);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, _currentEnding == WarungEndingType.Bad ? 52f : 56f, Time.unscaledDeltaTime * 3f);
    }
}
