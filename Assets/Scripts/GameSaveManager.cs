using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum WarungEndingType
{
    None = 0,
    Happy = 1,
    Bad = 2,
    Secret = 3
}

[Serializable]
public class WarungLevelConfig
{
    public int levelNumber;
    public string shiftTitle;
    public int targetPortions;
    public float minBuyerInterval;
    public float maxBuyerInterval;
    public float minAnomalyInterval;
    public float maxAnomalyInterval;
    public float disguisedAnomalyChance;
    public float anomalyClueFrequency;
    public float anomalyDamageDelay;
    public float scannerDuration;
    public float speechTellChance;
    public bool falseAccusationCostsHeart;
}

[Serializable]
public class WarungSaveSlotData
{
    public int slotIndex;
    public bool hasData;
    public int currentLevel = 1;
    public int totalScore;
    public int totalMoney;
    public int totalPortionsSoldLifetime;
    public int totalAnomaliesPurgedLifetime;
    public string savedAtIso = "";
    public string lastEndingLabel = "Belum Selesai";
    public bool secretClueCollectedInShift;
}

public static class GameLocalization
{
    public static bool IsEnglish => GameSaveManager.Database.languageIndex == 1;

    public static string LocalizeSavedLabel(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return L("Kosong", "Empty");
        if (!IsEnglish)
            return raw;

        if (raw == "Belum Selesai") return "Not Finished";
        if (raw == "Shift Berjalan") return "Ongoing Shift";
        if (raw == "Shift Baru") return "New Shift";
        if (raw.Contains("(Berjalan)"))
            return raw.Replace("Malam ", "Night ").Replace("(Berjalan)", "(Ongoing)");
        if (raw.EndsWith(" Selesai") && raw.StartsWith("Malam "))
            return raw.Replace("Malam ", "Night ").Replace(" Selesai", " Complete");
        if (raw.StartsWith("Malam "))
            return raw.Replace("Malam ", "Night ");
        return raw;
    }

    public static string L(string indo, string english)
    {
        return IsEnglish ? english : indo;
    }
}

[Serializable]
public class WarungSaveDatabase
{
    public int lastActiveSlotIndex = -1;
    public bool happyEndingUnlocked;
    public bool badEndingUnlocked;
    public bool secretEndingUnlocked;
    public int bestScore;
    public int highestLevelReached = 1;
    public float masterVolume = 0.85f;
    public float mouseSensitivity = 2.5f;
    public int graphicsQualityTier = 1; // 0 = Rendah/Low, 1 = Sedang/Medium, 2 = Tinggi/High
    public int targetFps = 60;          // 30 atau 60
    public int languageIndex = 0;       // 0 = Indonesia, 1 = English
    public int difficultyTier = 1;      // 0 = Mudah/Easy, 1 = Normal, 2 = Susah/Hard
    public bool isFullscreen = true;
    public bool hasCompletedTutorial;
    public List<WarungSaveSlotData> slots = new List<WarungSaveSlotData>();
}

public static class GameSaveManager
{
    private const int SlotCount = 3;
    private static WarungSaveDatabase _cachedDb;
    private static string _lastLoadError = "";

    public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "warung_sate_saves.json");
    public static string LastLoadError => _lastLoadError;

    public static WarungSaveDatabase Database
    {
        get
        {
            if (_cachedDb == null)
                LoadDatabase();
            return _cachedDb;
        }
    }

    public static int ActiveSlotIndex { get; private set; } = 0;

    public static void LoadDatabase()
    {
        _lastLoadError = "";
        try
        {
            if (File.Exists(SaveFilePath))
            {
                string json = File.ReadAllText(SaveFilePath);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    WarungSaveDatabase parsed = JsonUtility.FromJson<WarungSaveDatabase>(json);
                    if (parsed != null)
                    {
                        _cachedDb = parsed;
                    }
                    else
                    {
                        _lastLoadError = GameLocalization.L("File simpanan tidak dapat dibaca (format rusak).", "Save file could not be read (corrupted format).");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _lastLoadError = GameLocalization.L($"Gagal memuat data simpanan: {ex.Message}", $"Failed to load save data: {ex.Message}");
        }

        if (_cachedDb == null)
        {
            _cachedDb = new WarungSaveDatabase();
        }

        EnsureSlotsInitialized(_cachedDb);
        ApplyAllSettings();
    }

    private static void EnsureSlotsInitialized(WarungSaveDatabase db)
    {
        if (db.slots == null)
            db.slots = new List<WarungSaveSlotData>();

        while (db.slots.Count < SlotCount)
        {
            db.slots.Add(new WarungSaveSlotData
            {
                slotIndex = db.slots.Count,
                hasData = false,
                currentLevel = 1
            });
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (db.slots[i] == null)
            {
                db.slots[i] = new WarungSaveSlotData { slotIndex = i, hasData = false, currentLevel = 1 };
            }
            db.slots[i].slotIndex = i;
            if (db.slots[i].currentLevel < 1)
                db.slots[i].currentLevel = 1;
        }
    }

    public static bool SaveDatabaseToDisk(out string errorMessage)
    {
        errorMessage = "";
        try
        {
            EnsureSlotsInitialized(Database);
            string dir = Path.GetDirectoryName(SaveFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonUtility.ToJson(Database, true);
            File.WriteAllText(SaveFilePath, json);
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = GameLocalization.L($"Gagal menyimpan ke disk: {ex.Message}", $"Failed to save to disk: {ex.Message}");
            return false;
        }
    }

    public static WarungSaveSlotData GetSlot(int slotIndex)
    {
        EnsureSlotsInitialized(Database);
        int idx = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
        return Database.slots[idx];
    }

    public static bool HasAnySaveData()
    {
        EnsureSlotsInitialized(Database);
        for (int i = 0; i < SlotCount; i++)
        {
            if (Database.slots[i].hasData)
                return true;
        }
        return false;
    }

    public static int GetMostRecentSlotIndex()
    {
        EnsureSlotsInitialized(Database);
        if (Database.lastActiveSlotIndex >= 0 &&
            Database.lastActiveSlotIndex < SlotCount &&
            Database.slots[Database.lastActiveSlotIndex].hasData)
        {
            return Database.lastActiveSlotIndex;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (Database.slots[i].hasData)
                return i;
        }
        return 0;
    }

    public static void SetActiveSlot(int slotIndex)
    {
        ActiveSlotIndex = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
        Database.lastActiveSlotIndex = ActiveSlotIndex;
    }

    public static bool SaveShiftProgress(
        int slotIndex,
        int levelNumber,
        int totalScore,
        int totalMoney,
        int portionsSoldDelta,
        int anomaliesPurgedDelta,
        string endingLabel,
        bool secretClueCollected,
        out string errorMessage)
    {
        int idx = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
        ActiveSlotIndex = idx;
        WarungSaveSlotData slot = GetSlot(idx);
        slot.hasData = true;
        slot.currentLevel = Mathf.Max(1, levelNumber);
        slot.totalScore = Mathf.Max(0, totalScore);
        slot.totalMoney = Mathf.Max(0, totalMoney);
        slot.totalPortionsSoldLifetime += Mathf.Max(0, portionsSoldDelta);
        slot.totalAnomaliesPurgedLifetime += Mathf.Max(0, anomaliesPurgedDelta);
        slot.lastEndingLabel = string.IsNullOrEmpty(endingLabel) ? "Shift Berjalan" : endingLabel;
        slot.secretClueCollectedInShift = secretClueCollected;
        slot.savedAtIso = DateTime.Now.ToString("dd MMM yyyy HH:mm");

        Database.lastActiveSlotIndex = idx;
        Database.highestLevelReached = Mathf.Max(Database.highestLevelReached, slot.currentLevel);
        Database.bestScore = Mathf.Max(Database.bestScore, slot.totalScore);

        return SaveDatabaseToDisk(out errorMessage);
    }

    public static bool StartNewGameInSlot(int slotIndex, out string errorMessage)
    {
        int idx = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
        ActiveSlotIndex = idx;
        WarungSaveSlotData slot = GetSlot(idx);
        slot.hasData = true;
        slot.currentLevel = 1;
        slot.totalScore = 0;
        slot.totalMoney = 0;
        slot.totalPortionsSoldLifetime = 0;
        slot.totalAnomaliesPurgedLifetime = 0;
        slot.lastEndingLabel = "Shift Baru";
        slot.secretClueCollectedInShift = false;
        slot.savedAtIso = DateTime.Now.ToString("dd MMM yyyy HH:mm");

        Database.lastActiveSlotIndex = idx;
        return SaveDatabaseToDisk(out errorMessage);
    }

    public static bool DeleteSlot(int slotIndex, out string errorMessage)
    {
        int idx = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
        Database.slots[idx] = new WarungSaveSlotData
        {
            slotIndex = idx,
            hasData = false,
            currentLevel = 1
        };

        if (Database.lastActiveSlotIndex == idx)
        {
            Database.lastActiveSlotIndex = -1;
            for (int i = 0; i < SlotCount; i++)
            {
                if (Database.slots[i].hasData)
                {
                    Database.lastActiveSlotIndex = i;
                    break;
                }
            }
        }

        return SaveDatabaseToDisk(out errorMessage);
    }

    public static void UnlockEnding(WarungEndingType endingType)
    {
        if (endingType == WarungEndingType.Happy)
            Database.happyEndingUnlocked = true;
        else if (endingType == WarungEndingType.Bad)
            Database.badEndingUnlocked = true;
        else if (endingType == WarungEndingType.Secret)
            Database.secretEndingUnlocked = true;

        SaveDatabaseToDisk(out _);
    }

    public static bool IsEndingUnlocked(WarungEndingType endingType)
    {
        switch (endingType)
        {
            case WarungEndingType.Happy: return Database.happyEndingUnlocked;
            case WarungEndingType.Bad: return Database.badEndingUnlocked;
            case WarungEndingType.Secret: return Database.secretEndingUnlocked;
            default: return false;
        }
    }

    public static void ResetEndingsArchive()
    {
        Database.happyEndingUnlocked = false;
        Database.badEndingUnlocked = false;
        Database.secretEndingUnlocked = false;
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateSettings(float volume, float sensitivity)
    {
        Database.masterVolume = Mathf.Clamp01(volume);
        Database.mouseSensitivity = Mathf.Clamp(sensitivity, 0.8f, 6.0f);
        ApplyAllSettings();
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateGraphicsQuality(int tier)
    {
        Database.graphicsQualityTier = Mathf.Clamp(tier, 0, 2);
        ApplyAllSettings();
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateTargetFps(int fps)
    {
        Database.targetFps = (fps <= 30) ? 30 : 60;
        ApplyAllSettings();
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateLanguage(int langIndex)
    {
        Database.languageIndex = Mathf.Clamp(langIndex, 0, 1);
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateDifficulty(int tier)
    {
        Database.difficultyTier = Mathf.Clamp(tier, 0, 2);
        SaveDatabaseToDisk(out _);
    }

    public static void SetTutorialCompleted(bool completed)
    {
        if (Database.hasCompletedTutorial == completed)
            return;
        Database.hasCompletedTutorial = completed;
        SaveDatabaseToDisk(out _);
    }

    public static void UpdateFullscreen(bool fullscreen)
    {
        Database.isFullscreen = fullscreen;
        ApplyAllSettings();
        SaveDatabaseToDisk(out _);
    }

    public static void ApplyAudioAndCameraSettings()
    {
        ApplyAllSettings();
    }

    public static void ApplyAllSettings()
    {
        if (_cachedDb == null)
            return;

        AudioListener.volume = Mathf.Clamp01(_cachedDb.masterVolume);
        ThirdPersonCamera cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;
        if (cam != null)
        {
            cam.SetMouseSensitivity(_cachedDb.mouseSensitivity);
        }

        // Terapkan Kualitas Grafik dengan perbedaan visual & performa nyata untuk skala scene (100x cm)
        int tier = Mathf.Clamp(_cachedDb.graphicsQualityTier, 0, 2);
        int levelCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
        if (levelCount > 0)
        {
            int targetIdx = tier == 0
                ? Mathf.Min(1, levelCount - 1)
                : (tier == 1 ? Mathf.Clamp(2, 0, levelCount - 1) : levelCount - 1);
            if (levelCount <= 3)
                targetIdx = Mathf.Clamp(tier, 0, levelCount - 1);
            QualitySettings.SetQualityLevel(targetIdx, true);
        }

        if (tier == 0)
        {
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowDistance = 0f;
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.globalTextureMipmapLimit = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.softParticles = false;
            QualitySettings.lodBias = 0.55f;

            RenderSettings.fog = false;
            if (cam != null && cam.GetComponent<Camera>() != null)
                cam.GetComponent<Camera>().farClipPlane = 4500f;
        }
        else if (tier == 1)
        {
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 2600f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 2;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.softParticles = false;
            QualitySettings.lodBias = 1.0f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.043f, 0.059f, 0.090f, 1f);
            RenderSettings.fogDensity = 0.00018f;
            if (cam != null && cam.GetComponent<Camera>() != null)
                cam.GetComponent<Camera>().farClipPlane = 8800f;
        }
        else
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 5800f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.softParticles = true;
            QualitySettings.lodBias = 1.85f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.047f, 0.067f, 0.102f, 1f);
            RenderSettings.fogDensity = 0.00024f;
            if (cam != null && cam.GetComponent<Camera>() != null)
                cam.GetComponent<Camera>().farClipPlane = 15000f;
        }

        if (Screen.fullScreen != _cachedDb.isFullscreen)
            Screen.fullScreen = _cachedDb.isFullscreen;

        // Terapkan Target FPS (Matikan VSync agar targetFrameRate berlaku akurat)
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = (_cachedDb.targetFps <= 30) ? 30 : 60;
    }

    public static WarungLevelConfig GetLevelConfig(int levelNumber)
    {
        int lvl = Mathf.Max(1, levelNumber);
        int diff = Mathf.Clamp(Database.difficultyTier, 0, 2); // 0 = Easy, 1 = Normal, 2 = Hard
        WarungLevelConfig cfg;

        switch (lvl)
        {
            case 1:
                cfg = new WarungLevelConfig
                {
                    levelNumber = 1,
                    shiftTitle = GameLocalization.L("Malam 1: Gerobak Pertama", "Night 1: First Stall Shift"),
                    targetPortions = 8,
                    minBuyerInterval = 3.8f,
                    maxBuyerInterval = 6.8f,
                    minAnomalyInterval = 22f,
                    maxAnomalyInterval = 32f,
                    disguisedAnomalyChance = 0.50f,
                    anomalyClueFrequency = 1.0f,
                    anomalyDamageDelay = 6.2f,
                    scannerDuration = 1.6f,
                    speechTellChance = 0.85f,
                    falseAccusationCostsHeart = false
                };
                break;

            case 2:
                cfg = new WarungLevelConfig
                {
                    levelNumber = 2,
                    shiftTitle = GameLocalization.L("Malam 2: Gerimis Tengah Malam", "Night 2: Midnight Drizzle"),
                    targetPortions = 9,
                    minBuyerInterval = 3.2f,
                    maxBuyerInterval = 6.0f,
                    minAnomalyInterval = 17f,
                    maxAnomalyInterval = 26f,
                    disguisedAnomalyChance = 0.72f,
                    anomalyClueFrequency = 0.65f,
                    anomalyDamageDelay = 5.4f,
                    scannerDuration = 2.0f,
                    speechTellChance = 0.55f,
                    falseAccusationCostsHeart = false
                };
                break;

            case 3:
                cfg = new WarungLevelConfig
                {
                    levelNumber = 3,
                    shiftTitle = GameLocalization.L("Malam 3: Tamu Tak Diundang", "Night 3: Uninvited Guests"),
                    targetPortions = 10,
                    minBuyerInterval = 2.8f,
                    maxBuyerInterval = 5.2f,
                    minAnomalyInterval = 14f,
                    maxAnomalyInterval = 22f,
                    disguisedAnomalyChance = 0.88f,
                    anomalyClueFrequency = 0.40f,
                    anomalyDamageDelay = 4.6f,
                    scannerDuration = 2.4f,
                    speechTellChance = 0.35f,
                    falseAccusationCostsHeart = true
                };
                break;

            default:
                int extra = lvl - 3;
                cfg = new WarungLevelConfig
                {
                    levelNumber = lvl,
                    shiftTitle = GameLocalization.L($"Malam {lvl}: Shift Tanpa Ujung", $"Night {lvl}: Endless Shift"),
                    targetPortions = 10 + extra * 2,
                    minBuyerInterval = Mathf.Max(2.0f, 2.8f - extra * 0.2f),
                    maxBuyerInterval = Mathf.Max(3.8f, 5.2f - extra * 0.25f),
                    minAnomalyInterval = Mathf.Max(10f, 14f - extra * 1.0f),
                    maxAnomalyInterval = Mathf.Max(16f, 22f - extra * 1.2f),
                    disguisedAnomalyChance = 0.95f,
                    anomalyClueFrequency = Mathf.Max(0.22f, 0.40f - extra * 0.05f),
                    anomalyDamageDelay = Mathf.Max(3.6f, 4.6f - extra * 0.2f),
                    scannerDuration = Mathf.Min(3.0f, 2.4f + extra * 0.15f),
                    speechTellChance = Mathf.Max(0.18f, 0.35f - extra * 0.05f),
                    falseAccusationCostsHeart = true
                };
                break;
        }

        // Terapkan pengubah kesulitan (0 = Mudah/Easy, 1 = Normal, 2 = Susah/Hard)
        if (diff == 0)
        {
            cfg.targetPortions = Mathf.Max(3, cfg.targetPortions - 1);
            cfg.minBuyerInterval *= 1.20f;
            cfg.maxBuyerInterval *= 1.22f;
            cfg.minAnomalyInterval *= 1.32f;
            cfg.maxAnomalyInterval *= 1.32f;
            cfg.disguisedAnomalyChance *= 0.72f;
            cfg.anomalyClueFrequency = Mathf.Min(1.25f, cfg.anomalyClueFrequency * 1.25f);
            cfg.anomalyDamageDelay += 1.6f;
            cfg.scannerDuration = Mathf.Max(1.0f, cfg.scannerDuration * 0.78f);
            cfg.speechTellChance = Mathf.Clamp01(cfg.speechTellChance + 0.15f);
            cfg.falseAccusationCostsHeart = false;
        }
        else if (diff == 2)
        {
            cfg.targetPortions += (lvl == 1 ? 1 : 2);
            cfg.minBuyerInterval = Mathf.Max(1.8f, cfg.minBuyerInterval * 0.85f);
            cfg.maxBuyerInterval = Mathf.Max(3.0f, cfg.maxBuyerInterval * 0.85f);
            cfg.minAnomalyInterval = Mathf.Max(8f, cfg.minAnomalyInterval * 0.76f);
            cfg.maxAnomalyInterval = Mathf.Max(13f, cfg.maxAnomalyInterval * 0.76f);
            cfg.disguisedAnomalyChance = Mathf.Min(0.96f, cfg.disguisedAnomalyChance + 0.12f);
            cfg.anomalyClueFrequency = Mathf.Max(0.18f, cfg.anomalyClueFrequency * 0.72f);
            cfg.anomalyDamageDelay = Mathf.Max(2.8f, cfg.anomalyDamageDelay - 1.1f);
            cfg.scannerDuration = Mathf.Min(3.2f, cfg.scannerDuration * 1.25f);
            cfg.speechTellChance = Mathf.Max(0.15f, cfg.speechTellChance * 0.72f);
            cfg.falseAccusationCostsHeart = lvl >= 2;
        }

        return cfg;
    }
}
