using System;
using UnityEngine;

public class PlayerInventorySystem : MonoBehaviour
{
    public static PlayerInventorySystem Instance { get; private set; }

    public enum SlotKind
    {
        SateMatang = 0,
        PemantikBara = 1,
        KameraDetektor = 2,
        CatatanRahasia = 3
    }

    [Serializable]
    public struct InventorySlotView
    {
        public SlotKind kind;
        public string title;
        public string countLabel;
        public string hint;
        public bool isOwned;
        public bool isActive;
    }

    [SerializeField] private int maxSateCapacity = 9;

    private int _sateCount;
    private bool _hasSecretClue;
    private string _secretClueTitle = "Catatan Pengunjung Ke-0";
    private int _selectedSlotIndex;

    public int SateCount => _sateCount;
    public int MaxSateCapacity => Mathf.Max(3, maxSateCapacity);
    public bool HasSecretClue => _hasSecretClue;
    public string SecretClueTitle => _secretClueTitle;
    public int SelectedSlotIndex => _selectedSlotIndex;
    public SlotKind ActiveSlot => (SlotKind)_selectedSlotIndex;

    public bool IsHoldingSlot(SlotKind kind)
    {
        return _selectedSlotIndex == (int)kind;
    }

    public event Action OnInventoryChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (AnomalyCameraAndSeatSystem.Instance != null &&
            (AnomalyCameraAndSeatSystem.Instance.IsMainMenuOpen ||
             AnomalyCameraAndSeatSystem.Instance.IsPaused ||
             AnomalyCameraAndSeatSystem.Instance.IsTransitioning ||
             AnomalyCameraAndSeatSystem.Instance.IsEndingActive))
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectSlot(2);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectSlot(3);
        else if (Input.GetKeyDown(KeyCode.Tab)) SelectSlot((_selectedSlotIndex + 1) % 4);
    }

    public void SelectSlot(int index)
    {
        _selectedSlotIndex = Mathf.Clamp(index, 0, 3);
        if (_selectedSlotIndex != (int)SlotKind.KameraDetektor &&
            AnomalyCameraAndSeatSystem.Instance != null &&
            AnomalyCameraAndSeatSystem.Instance.IsCameraOpen)
        {
            AnomalyCameraAndSeatSystem.Instance.CloseAnomalyCamera();
        }
        OnInventoryChanged?.Invoke();
    }

    public void ResetForNewShift(bool restoreSecretClue = false, string secretTitle = "Catatan Pengunjung Ke-0")
    {
        _sateCount = 0;
        _hasSecretClue = restoreSecretClue;
        _secretClueTitle = string.IsNullOrEmpty(secretTitle) ? "Catatan Pengunjung Ke-0" : secretTitle;
        _selectedSlotIndex = 0;
        OnInventoryChanged?.Invoke();
    }

    public bool TryAddSate(int amount = 1)
    {
        if (amount <= 0)
            return false;
        if (_sateCount >= MaxSateCapacity)
            return false;

        _sateCount = Mathf.Min(MaxSateCapacity, _sateCount + amount);
        _selectedSlotIndex = 0;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool HasEnoughSate(int required)
    {
        return _sateCount >= Mathf.Max(0, required);
    }

    public bool TryConsumeSate(int amount)
    {
        if (amount <= 0)
            return true;
        if (_sateCount < amount)
            return false;

        _sateCount -= amount;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void SetSateCountSynced(int count)
    {
        _sateCount = Mathf.Clamp(count, 0, MaxSateCapacity);
        OnInventoryChanged?.Invoke();
    }

    public void CollectSecretClue(string title)
    {
        _hasSecretClue = true;
        if (!string.IsNullOrEmpty(title))
            _secretClueTitle = title;
        _selectedSlotIndex = 3;
        OnInventoryChanged?.Invoke();
    }

    public InventorySlotView[] GetSlotViews(bool torchOn, bool cameraOpen)
    {
        return new[]
        {
            new InventorySlotView
            {
                kind = SlotKind.SateMatang,
                title = GameLocalization.L("Sate Matang", "Cooked Satay"),
                countLabel = $"{_sateCount}/{MaxSateCapacity}",
                hint = GameLocalization.L("[F] Ambil di panggangan / Serahkan", "[F] Pick up at grill / Serve"),
                isOwned = _sateCount > 0,
                isActive = _sateCount > 0
            },
            new InventorySlotView
            {
                kind = SlotKind.PemantikBara,
                title = GameLocalization.L("Bara Torch", "Grill Torch"),
                countLabel = torchOn ? GameLocalization.L("NYALA", "LIT") : GameLocalization.L("PADAM", "OFF"),
                hint = GameLocalization.L("[F] di panggangan untuk nyalakan", "[F] near grill to ignite"),
                isOwned = true,
                isActive = torchOn
            },
            new InventorySlotView
            {
                kind = SlotKind.KameraDetektor,
                title = "Bio-Scanner",
                countLabel = cameraOpen ? GameLocalization.L("AKTIF", "ACTIVE") : GameLocalization.L("SIAGA", "READY"),
                hint = GameLocalization.L("[C] Buka kamera & deteksi penyamaran", "[C] Open camera & detect disguises"),
                isOwned = true,
                isActive = cameraOpen
            },
            new InventorySlotView
            {
                kind = SlotKind.CatatanRahasia,
                title = _hasSecretClue ? GameLocalization.L("Jimat Gerobak", "Stall Charm") : GameLocalization.L("Slot Rahasia", "Secret Slot"),
                countLabel = _hasSecretClue ? "1/1" : "0/1",
                hint = _hasSecretClue
                    ? GameLocalization.L("Tersimpan: syarat Secret Ending aktif", "Collected: Secret Ending condition active")
                    : GameLocalization.L("Cari catatan bercahaya di sekitar warung [F]", "Find the glowing note near the stall [F]"),
                isOwned = _hasSecretClue,
                isActive = _hasSecretClue
            }
        };
    }
}
