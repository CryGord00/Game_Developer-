using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AutoFixBolongAsset
{
    private const string MainScenePath = "Assets/GAMEDEV.unity";
    private const string KiasmaAssetPath = "Assets/Scenes/nykytaiteen_museo_kiasma_vuonna_2018/scene.gltf";
    private const string SateMaranggiAssetPath = "Assets/sate_maranggi/scene.gltf";
    private const string DefaultSellerModelPath = "Assets/karakter/Characters1/Male/Character_Male_52.fbx";
    private const string DefaultBuyerModelPath = "Assets/karakter/Characters1/Female/Character_45_Female.fbx";
    private const string Buyer2ModelPath = "Assets/karakter/Characters1/Male/Character_Male_33.fbx";
    private const string Buyer3ModelPath = "Assets/karakter/Characters1/Female/Character_42_Female.fbx";
    private const string AnomalyModelPath = "Assets/karakter/hantu/Killer/Character_Monster_06.fbx";
    private const string Anomaly2ModelPath = "Assets/karakter/hantu/Killer/Character_Killer_10.fbx";
    private const string FallbackAnomalyModelPath = "Assets/karakter/hantu/Killer/Character_Monster_08.fbx";
    private const string FallbackBuyerModelPath = "Assets/karakter/Characters1/Male/Character_01.fbx";
    private const string BakarSoundPath = "Assets/sound/Bakar.mp3";
    private const string CoinSoundPath = "Assets/sound/coin.mp3";
    private const string LangkahKakiSoundPath = "Assets/sound/langkahkaki.mp3";
    private const string MalamBacksoundPath = "Assets/sound/malambacksoundv1.mp3";
    private const string DetakJantungSoundPath = "Assets/sound/detakjatung.mp3";
    private const string FireSoundPath = "Assets/sound/Bakar.mp3";
    private const string FootstepsSoundPath = "Assets/sound/langkahkaki.mp3";
    private const string KiasmaContainerName = "Kiasma_2018_Model_3_sketchfab-raakaversio_0000000.obj.cleaner.materialmerger.gles";
    private const string PatchNodeName = "Cube_Tanah_Penutup";
    private const string LampLightChildName = "Lampu_Cahaya";
    private const string GerobakLightChildName = "Lampu_Gerobak";
    private const string SpookyLightingSessionKey = "GameUAS_SpookyLightingApplied_v3";
    private const string PenjualSetupSessionKey = "GameUAS_PenjualHeadCamSetup_v3";
    private const string SateTorchSetupSessionKey = "GameUAS_SateTorchSetup_v5";
    private const string PembeliSetupSessionKey = "GameUAS_Pembeli123_2Anomali_v5";

    static AutoFixBolongAsset()
    {
        EditorApplication.delayCall += RunAutoFix;
        EditorApplication.playModeStateChanged -= OnEditorPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnEditorPlayModeStateChanged;
    }

    private static void OnEditorPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            SetupPenjualAndHeadCamera(forcePositionAndAlignView: false);
            SetupSateAndTorch(forceUpdate: false);
            SetupPembeli1(forceUpdate: false);
        }
    }

    private static AudioClip LoadSoundAssetRobust(string primaryPath, string clipNameKeyword)
    {
        if (!string.IsNullOrEmpty(primaryPath))
        {
            AudioClip direct = AssetDatabase.LoadAssetAtPath<AudioClip>(primaryPath);
            if (direct != null)
                return direct;
        }

        string[] guids = AssetDatabase.FindAssets($"{clipNameKeyword} t:AudioClip");
        for (int i = 0; i < guids.Length; i++)
        {
            string foundPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(foundPath);
            if (clip != null)
                return clip;
        }

        return null;
    }

    [MenuItem("Tools/Setup Pembeli 1 Otomatis Jalan ke Gerobak & Beli Sate")]
    public static void RunSetupPembeli1Menu()
    {
        EnsureGameDevIsMainScene(forceOpenScene: true);
        SetupPembeli1(forceUpdate: true);
    }

    [MenuItem("Tools/Setup Torch & Sate (Klik Tahan 3 Detik)")]
    public static void RunSetupSateTorchMenu()
    {
        EnsureGameDevIsMainScene(forceOpenScene: true);
        SetupSateAndTorch(forceUpdate: true);
    }

    [MenuItem("Tools/Setup Penjual & Kamera Pas di Kepala (GAMEDEV)")]
    public static void RunSetupPenjualMenu()
    {
        EnsureGameDevIsMainScene(forceOpenScene: true);
        SetupPenjualAndHeadCamera(forcePositionAndAlignView: true);
    }

    [MenuItem("Tools/Perbaiki Asset Bolong di GAMEDEV & Jadikan Scene Utama")]
    public static void RunAutoFixMenu()
    {
        EnsureGameDevIsMainScene(forceOpenScene: true);
        AssetDatabase.ImportAsset(KiasmaAssetPath, ImportAssetOptions.ForceUpdate);
        ApplyFixToActiveScene(logAlways: true);
        ApplySpookyLightingAndOpenExplorer(openLightExplorer: false, forceApply: true);
        SetupPenjualAndHeadCamera(forcePositionAndAlignView: false);
        SetupSateAndTorch(forceUpdate: true);
        SetupPembeli1(forceUpdate: true);
    }

    [MenuItem("Tools/Atur Suasana Gelap & Menyeramkan + Buka Light Explorer")]
    public static void RunSpookyLightingMenu()
    {
        EnsureGameDevIsMainScene(forceOpenScene: true);
        ApplySpookyLightingAndOpenExplorer(openLightExplorer: true, forceApply: true);
    }

    private static void RunAutoFix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EnsureGameDevIsMainScene(forceOpenScene: true);
        ApplyFixToActiveScene(logAlways: false);

        bool firstLightingRun = !SessionState.GetBool(SpookyLightingSessionKey, false);
        if (firstLightingRun)
        {
            SessionState.SetBool(SpookyLightingSessionKey, true);
            ApplySpookyLightingAndOpenExplorer(openLightExplorer: false, forceApply: true);
        }
        else
        {
            ApplySpookyLightingAndOpenExplorer(openLightExplorer: false, forceApply: false);
        }

        // Jangan paksa ubah posisi Penjual jika Penjual sudah dipindahkan oleh user di dekat panggangan sate
        SessionState.SetBool(PenjualSetupSessionKey, true);
        SetupPenjualAndHeadCamera(forcePositionAndAlignView: false);

        bool firstTorchRun = !SessionState.GetBool(SateTorchSetupSessionKey, false);
        if (firstTorchRun)
        {
            SessionState.SetBool(SateTorchSetupSessionKey, true);
            if (System.IO.File.Exists(SateMaranggiAssetPath))
            {
                AssetDatabase.ImportAsset(SateMaranggiAssetPath, ImportAssetOptions.ForceUpdate);
            }
            SetupSateAndTorch(forceUpdate: true);
        }
        else
        {
            SetupSateAndTorch(forceUpdate: false);
        }

        bool firstPembeliRun = !SessionState.GetBool(PembeliSetupSessionKey, false);
        SessionState.SetBool(PembeliSetupSessionKey, true);
        SetupPembeli1(forceUpdate: firstPembeliRun);
    }

    private static void SetupSateAndTorch(bool forceUpdate)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.path != MainScenePath)
            return;

        GameObject sateRoot = null;
        GameObject torchObj = null;

        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (sateRoot == null && (FindChildRecursive(root.transform, "SM_Churrasqueira_3") != null ||
                                     root.name.ToLowerInvariant().Contains("sate") ||
                                     root.name == "scene (3)"))
            {
                sateRoot = root;
            }

            if (torchObj == null)
            {
                if (root.name.ToLowerInvariant().Contains("torch"))
                {
                    torchObj = root;
                }
                else
                {
                    Transform childTorch = FindChildRecursive(root.transform, "Torch");
                    if (childTorch != null)
                        torchObj = childTorch.gameObject;
                }
            }
        }

        if (sateRoot == null && torchObj == null)
            return;

        bool changed = false;
        GameObject hostObj = sateRoot != null ? sateRoot : torchObj;

        SateTorchController controller = hostObj.GetComponent<SateTorchController>();
        if (controller == null)
        {
            controller = Undo.AddComponent<SateTorchController>(hostObj);
            changed = true;
        }

        SerializedObject so = new SerializedObject(controller);
        SerializedProperty sateProp = so.FindProperty("sateRoot");
        SerializedProperty torchProp = so.FindProperty("torchObject");
        SerializedProperty bakarClipProp = so.FindProperty("bakarSoundClip");
        AudioClip bakarClip = LoadSoundAssetRobust(BakarSoundPath, "Bakar");
        if (sateProp != null && sateProp.objectReferenceValue != sateRoot)
        {
            sateProp.objectReferenceValue = sateRoot;
            changed = true;
        }
        if (torchProp != null && torchProp.objectReferenceValue != torchObj)
        {
            torchProp.objectReferenceValue = torchObj;
            changed = true;
        }
        if (bakarClipProp != null && bakarClip != null && bakarClipProp.objectReferenceValue != bakarClip)
        {
            bakarClipProp.objectReferenceValue = bakarClip;
            changed = true;
        }
        so.ApplyModifiedProperties();

        if (torchObj != null)
        {
            // Pasang AudioSource suara Bakar (Assets/karakter/hantu/sound/Bakar.mp3) pada Torch
            if (bakarClip != null)
            {
                AudioSource audioSource = torchObj.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = Undo.AddComponent<AudioSource>(torchObj);
                    changed = true;
                }
                if (audioSource.clip != bakarClip)
                {
                    audioSource.clip = bakarClip;
                    audioSource.loop = true;
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0.25f;
                    audioSource.volume = 0.85f;
                    EditorUtility.SetDirty(audioSource);
                    changed = true;
                }
            }

            // Jika posisi Torch belum pas di bagian bara/tusuk sate (misal Y=182 di bawah meja panggangan),
            // naikkan tepat ke permukaan panggangan sate (SM_Churrasqueira_Carvao_C2_0_8)
            if (sateRoot != null)
            {
                Transform charcoalNode = FindChildRecursive(sateRoot.transform, "SM_Churrasqueira_Carvao_C2_0_8")
                                      ?? FindChildRecursive(sateRoot.transform, "Object_16");
                if (charcoalNode != null)
                {
                    Renderer charcoalRenderer = charcoalNode.GetComponentInChildren<Renderer>();
                    if (charcoalRenderer != null)
                    {
                        Bounds cb = charcoalRenderer.bounds;
                        // Jika Torch berada di bawah permukaan arang sate, naikkan ke permukaan arang sate
                        if (Mathf.Abs(torchObj.transform.position.y - cb.max.y) > 25f)
                        {
                            Undo.RecordObject(torchObj.transform, "Posisikan Torch Tepat di Atas Sate");
                            torchObj.transform.position = new Vector3(cb.center.x, cb.max.y + 2f, cb.center.z);
                            EditorUtility.SetDirty(torchObj.transform);
                            changed = true;
                        }
                    }
                }
            }
        }

        if (forceUpdate || changed)
        {
            controller.ConfigureTorchVisualsAndColliders();

            if (torchObj != null)
            {
                foreach (ParticleSystem ps in torchObj.GetComponentsInChildren<ParticleSystem>(true))
                {
                    EditorUtility.SetDirty(ps);
                    ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                    if (psr != null)
                        EditorUtility.SetDirty(psr);
                    ps.Play(true);
                }
                foreach (Light l in torchObj.GetComponentsInChildren<Light>(true))
                {
                    EditorUtility.SetDirty(l);
                }
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            SceneView.RepaintAll();
            Debug.Log("[AutoFixBolongAsset] Sate & Torch berhasil diperbaiki: Tekan E untuk mengambil sate, tekan R untuk isi ulang sate, dan klik tahan 3 detik pada sate untuk menyalakan/mematikan Torch.");
        }
    }

    private static void EnsureGameDevIsMainScene(bool forceOpenScene)
    {
        if (!System.IO.File.Exists(MainScenePath))
            return;

        EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;
        bool needsBuildSettingsUpdate = currentScenes == null || currentScenes.Length == 0 ||
                                        currentScenes[0].path != MainScenePath || !currentScenes[0].enabled;

        if (needsBuildSettingsUpdate)
        {
            List<EditorBuildSettingsScene> newScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            if (currentScenes != null)
            {
                foreach (EditorBuildSettingsScene s in currentScenes)
                {
                    if (s.path != MainScenePath && System.IO.File.Exists(s.path))
                        newScenes.Add(s);
                }
            }

            if (newScenes.Count == 1 && System.IO.File.Exists("Assets/Scenes/SampleScene.unity"))
            {
                newScenes.Add(new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true));
            }

            EditorBuildSettings.scenes = newScenes.ToArray();
            Debug.Log("[AutoFixBolongAsset] GAMEDEV.unity dijadikan Scene Utama (Index 0) di Build Settings.");
        }

        SceneAsset mainSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath);
        if (mainSceneAsset != null && EditorSceneManager.playModeStartScene != mainSceneAsset)
        {
            EditorSceneManager.playModeStartScene = mainSceneAsset;
        }

        if (forceOpenScene && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != MainScenePath)
            {
                if (activeScene.IsValid() && activeScene.isDirty)
                {
                    EditorSceneManager.SaveScene(activeScene);
                }
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                Debug.Log("[AutoFixBolongAsset] Membuka GAMEDEV.unity sebagai scene utama.");
            }
        }
    }

    private static void SetupPenjualAndHeadCamera(bool forcePositionAndAlignView)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.path != MainScenePath)
            return;

        bool changed = false;

        GameObject gerobak = FindGerobakRoot(activeScene);
        GameObject penjual = FindPenjualRoot(activeScene);
        bool newlyCreatedPenjual = false;

        if (penjual == null && System.IO.File.Exists(DefaultSellerModelPath))
        {
            GameObject sellerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultSellerModelPath);
            if (sellerPrefab != null)
            {
                penjual = (GameObject)PrefabUtility.InstantiatePrefab(sellerPrefab, activeScene);
                penjual.name = "Penjual";
                Undo.RegisterCreatedObjectUndo(penjual, "Buat Karakter Penjual");
                newlyCreatedPenjual = true;
                changed = true;
            }
        }

        if (penjual == null)
            return;

        foreach (PenjualController childPc in penjual.GetComponentsInChildren<PenjualController>(true))
        {
            if (childPc.gameObject != penjual)
            {
                Undo.DestroyObjectImmediate(childPc);
                changed = true;
            }
        }
        foreach (CharacterController childCc in penjual.GetComponentsInChildren<CharacterController>(true))
        {
            if (childCc.gameObject != penjual)
            {
                Undo.DestroyObjectImmediate(childCc);
                changed = true;
            }
        }

        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = GameObject.Find("Main Camera");
            if (camObj != null)
                mainCam = camObj.GetComponent<Camera>();
        }

        if (gerobak != null && (forcePositionAndAlignView || newlyCreatedPenjual))
        {
            Transform cartBody = FindChildRecursive(gerobak.transform, "gerobak_mergetex");
            Transform bulb = FindChildRecursive(gerobak.transform, "Cylinder.008");

            Vector3 cartBasePos = cartBody != null ? cartBody.position : new Vector3(-2132.94f, 217.0f, -1022.92f);
            Vector3 bulbPos = bulb != null ? bulb.position : new Vector3(-2138.58f, 387.0f, -990.92f);

            float groundY = cartBasePos.y;
            float bulbHeightAboveGround = Mathf.Max(120f, bulbPos.y - groundY);

            Vector3 cartRight = bulbPos - cartBasePos;
            cartRight.y = 0f;
            if (cartRight.sqrMagnitude < 0.001f)
                cartRight = new Vector3(-0.1736f, 0f, 0.9848f);
            else
                cartRight.Normalize();

            Vector3 sellerForward = new Vector3(-cartRight.z, 0f, cartRight.x).normalized;
            GameObject tentObj = GameObject.Find("scene");
            if (tentObj != null)
            {
                Vector3 toTent = tentObj.transform.position - cartBasePos;
                toTent.y = 0f;
                if (Vector3.Dot(sellerForward, toTent) < 0f)
                    sellerForward = -sellerForward;
            }

            Vector3 windowCenterXZ = Vector3.Lerp(cartBasePos, bulbPos, 0.35f);
            Vector3 targetSellerPos = new Vector3(windowCenterXZ.x, groundY, windowCenterXZ.z) - sellerForward * (bulbHeightAboveGround * 0.62f);
            Quaternion targetSellerRot = Quaternion.LookRotation(sellerForward, Vector3.up);

            Undo.RecordObject(penjual.transform, "Posisikan Penjual di Belakang Gerobak");
            penjual.transform.rotation = targetSellerRot;

            float desiredHeight = bulbHeightAboveGround * 0.965f;
            GetCharacterBounds(penjual.transform, out float minY, out float maxY, out _);
            float currentHeight = maxY - minY;
            if (currentHeight > 0.01f)
            {
                float scaleFactor = desiredHeight / currentHeight;
                if (Mathf.Abs(scaleFactor - 1f) > 0.02f)
                {
                    penjual.transform.localScale *= scaleFactor;
                }
            }

            GetCharacterBounds(penjual.transform, out float newMinY, out _, out _);
            float feetOffset = float.IsInfinity(newMinY) ? 0f : (newMinY - penjual.transform.position.y);
            penjual.transform.position = new Vector3(targetSellerPos.x, groundY - feetOffset, targetSellerPos.z);
            EditorUtility.SetDirty(penjual.transform);
            changed = true;
        }

        CharacterController cc = penjual.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = Undo.AddComponent<CharacterController>(penjual);
            changed = true;
        }

        PenjualController pc = penjual.GetComponent<PenjualController>();
        if (pc == null)
        {
            pc = Undo.AddComponent<PenjualController>(penjual);
            changed = true;
        }

        // Pasang sound langkah kaki (Assets/sound/langkahkaki.mp3) pada Penjual
        AudioClip langkahClip = LoadSoundAssetRobust(LangkahKakiSoundPath, "langkahkaki");
        if (langkahClip != null)
        {
            AudioSource penjualAudio = penjual.GetComponent<AudioSource>();
            if (penjualAudio == null)
            {
                penjualAudio = Undo.AddComponent<AudioSource>(penjual);
                changed = true;
            }
            if (penjualAudio.clip != langkahClip)
            {
                penjualAudio.clip = langkahClip;
                penjualAudio.loop = true;
                penjualAudio.playOnAwake = false;
                penjualAudio.spatialBlend = 0f;
                penjualAudio.volume = 0.65f;
                EditorUtility.SetDirty(penjualAudio);
                changed = true;
            }

            SerializedObject soPcAudio = new SerializedObject(pc);
            SerializedProperty footstepProp = soPcAudio.FindProperty("footstepClip");
            if (footstepProp != null && footstepProp.objectReferenceValue != langkahClip)
            {
                footstepProp.objectReferenceValue = langkahClip;
                soPcAudio.ApplyModifiedProperties();
                changed = true;
            }
        }

        if (penjual.GetComponent<CharacterHandAnimator>() == null)
        {
            Undo.AddComponent<CharacterHandAnimator>(penjual);
            changed = true;
        }

        foreach (GameObject rootObj in activeScene.GetRootGameObjects())
        {
            if (rootObj == null)
                continue;
            string rName = rootObj.name.ToLowerInvariant();
            if (rName.Contains("pembeli") || rName.Contains("anomali") || rootObj.GetComponent<PembeliController>() != null)
                continue;
            if (FindChildRecursive(rootObj.transform, "mixamorig:RightHand") != null ||
                FindChildRecursive(rootObj.transform, "mixamorig:LeftHand") != null)
            {
                if (rootObj.GetComponent<CharacterHandAnimator>() == null)
                {
                    Undo.AddComponent<CharacterHandAnimator>(rootObj);
                    changed = true;
                }
            }
        }

        pc.ConfigureCharacterControllerBounds();
        EditorUtility.SetDirty(cc);
        EditorUtility.SetDirty(pc);

        if (mainCam != null)
        {
            if (mainCam.transform.parent != penjual.transform)
            {
                Undo.SetTransformParent(mainCam.transform, penjual.transform, "Pasang Kamera di Kepala Penjual");
                changed = true;
            }

            ThirdPersonCamera camScript = mainCam.GetComponent<ThirdPersonCamera>();
            if (camScript == null)
            {
                camScript = Undo.AddComponent<ThirdPersonCamera>(mainCam.gameObject);
                changed = true;
            }

            SerializedObject soCam = new SerializedObject(camScript);
            SerializedProperty targetProp = soCam.FindProperty("target");
            if (targetProp != null && targetProp.objectReferenceValue != penjual.transform)
            {
                targetProp.objectReferenceValue = penjual.transform;
                changed = true;
            }

            SerializedProperty fpProp = soCam.FindProperty("firstPersonView");
            if (fpProp != null && !fpProp.boolValue)
            {
                fpProp.boolValue = true;
                changed = true;
            }

            SerializedProperty eyeProp = soCam.FindProperty("firstPersonEyeHeight");
            if (eyeProp != null && Mathf.Abs(eyeProp.floatValue - 0.90f) > 0.005f)
            {
                eyeProp.floatValue = 0.90f;
                changed = true;
            }

            SerializedProperty fwdProp = soCam.FindProperty("firstPersonForwardOffset");
            if (fwdProp != null && Mathf.Abs(fwdProp.floatValue - 0.085f) > 0.005f)
            {
                fwdProp.floatValue = 0.085f;
                changed = true;
            }

            SerializedProperty pitchProp = soCam.FindProperty("defaultPitch");
            if (pitchProp != null && Mathf.Abs(pitchProp.floatValue - 1.5f) > 0.1f)
            {
                pitchProp.floatValue = 1.5f;
                changed = true;
            }

            soCam.ApplyModifiedProperties();

            SerializedObject soPc = new SerializedObject(pc);
            SerializedProperty camTransProp = soPc.FindProperty("cameraTransform");
            if (camTransProp != null && camTransProp.objectReferenceValue != mainCam.transform)
            {
                camTransProp.objectReferenceValue = mainCam.transform;
                soPc.ApplyModifiedProperties();
                changed = true;
            }

            GetCharacterBounds(penjual.transform, out float feetY, out float headY, out Vector3 boundsCenter);
            if (!float.IsInfinity(feetY) && !float.IsNegativeInfinity(headY))
            {
                float charHeight = Mathf.Max(1f, headY - feetY);
                float eyeY = Mathf.Lerp(feetY, headY, 0.90f);
                Vector3 headPivot = new Vector3(boundsCenter.x, eyeY, boundsCenter.z);
                Vector3 forwardDir = penjual.transform.forward;
                forwardDir.y = 0f;
                if (forwardDir.sqrMagnitude < 0.001f)
                    forwardDir = Vector3.forward;
                forwardDir.Normalize();

                Vector3 desiredCamPos = headPivot + forwardDir * (charHeight * 0.085f);
                Quaternion desiredCamRot = Quaternion.Euler(1.5f, penjual.transform.eulerAngles.y, 0f);

                if (forcePositionAndAlignView || newlyCreatedPenjual || Vector3.Distance(mainCam.transform.position, desiredCamPos) > 1.0f)
                {
                    Undo.RecordObject(mainCam.transform, "Tempatkan Kamera Pas di Kepala Penjual");
                    mainCam.transform.position = desiredCamPos;
                    mainCam.transform.rotation = desiredCamRot;
                    EditorUtility.SetDirty(mainCam.transform);
                    changed = true;
                }
            }

            if (Mathf.Abs(mainCam.nearClipPlane - 1.5f) > 0.1f || mainCam.farClipPlane < 10000f)
            {
                Undo.RecordObject(mainCam, "Sesuaikan Clip Plane Kamera Kepala");
                mainCam.nearClipPlane = 1.5f;
                mainCam.farClipPlane = 15000f;
                mainCam.fieldOfView = 60f;
                EditorUtility.SetDirty(mainCam);
                changed = true;
            }

            if (forcePositionAndAlignView && SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.AlignViewToObject(mainCam.transform);
                SceneView.lastActiveSceneView.Repaint();
            }
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[AutoFixBolongAsset] Penjual sudah dipasangi kontrol gerak (WASD/Panah: Kanan, Kiri, Maju, Mundur) dan Main Camera sudah ditempatkan pas di kepala Penjual.");
        }
    }

    private static void SetupPembeli1(bool forceUpdate)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.path != MainScenePath)
            return;

        bool changed = false;
        GameObject penjual = FindPenjualRoot(activeScene);
        GameObject gerobak = FindGerobakRoot(activeScene);

        // 1. Setup Pembeli 1
        GameObject pembeli1 = FindSpecificVisitorRoot(activeScene, penjual, "pembeli1", 1, isAnomaly: false);
        changed |= ConfigureSingleVisitorInScene(
            activeScene,
            ref pembeli1,
            "Pembeli1",
            buyerNumber: 1,
            isAnomaly: false,
            preferredModelPath: DefaultBuyerModelPath,
            fallbackModelPath: FallbackBuyerModelPath,
            defaultPos: new Vector3(-2458.17f, 220.46f, -1050.47f),
            penjual,
            gerobak,
            forceUpdate
        );

        Vector3 basePos = pembeli1 != null ? pembeli1.transform.position : new Vector3(-2458.17f, 220.46f, -1050.47f);

        // 2. Setup Pembeli 2
        GameObject pembeli2 = FindSpecificVisitorRoot(activeScene, penjual, "pembeli2", 2, isAnomaly: false);
        changed |= ConfigureSingleVisitorInScene(
            activeScene,
            ref pembeli2,
            "Pembeli2",
            buyerNumber: 2,
            isAnomaly: false,
            preferredModelPath: Buyer2ModelPath,
            fallbackModelPath: FallbackBuyerModelPath,
            defaultPos: new Vector3(basePos.x - 135f, basePos.y, basePos.z + 32f),
            penjual,
            gerobak,
            forceUpdate
        );

        // 3. Setup Pembeli 3
        GameObject pembeli3 = FindSpecificVisitorRoot(activeScene, penjual, "pembeli3", 3, isAnomaly: false);
        changed |= ConfigureSingleVisitorInScene(
            activeScene,
            ref pembeli3,
            "Pembeli3",
            buyerNumber: 3,
            isAnomaly: false,
            preferredModelPath: Buyer3ModelPath,
            fallbackModelPath: DefaultBuyerModelPath,
            defaultPos: new Vector3(basePos.x - 260f, basePos.y, basePos.z - 28f),
            penjual,
            gerobak,
            forceUpdate
        );

        // 4. Setup Anomali 1
        GameObject anomali1 = FindSpecificVisitorRoot(activeScene, penjual, "anomali1", 91, isAnomaly: true);
        changed |= ConfigureSingleVisitorInScene(
            activeScene,
            ref anomali1,
            "Anomali1",
            buyerNumber: 91,
            isAnomaly: true,
            preferredModelPath: AnomalyModelPath,
            fallbackModelPath: FallbackAnomalyModelPath,
            defaultPos: new Vector3(basePos.x - 380f, basePos.y, basePos.z + 15f),
            penjual,
            gerobak,
            forceUpdate
        );

        // 5. Setup Anomali 2
        GameObject anomali2 = FindSpecificVisitorRoot(activeScene, penjual, "anomali2", 92, isAnomaly: true);
        changed |= ConfigureSingleVisitorInScene(
            activeScene,
            ref anomali2,
            "Anomali2",
            buyerNumber: 92,
            isAnomaly: true,
            preferredModelPath: Anomaly2ModelPath,
            fallbackModelPath: FallbackAnomalyModelPath,
            defaultPos: new Vector3(basePos.x - 490f, basePos.y, basePos.z - 35f),
            penjual,
            gerobak,
            forceUpdate
        );

        // 6. Pasang AnomalyCameraAndSeatSystem pada Gerobak (atau Pembeli1) + Sound MalamBacksound & DetakJantung
        GameObject managerHost = gerobak != null ? gerobak : pembeli1;
        if (managerHost != null)
        {
            AnomalyCameraAndSeatSystem sys = Object.FindObjectOfType<AnomalyCameraAndSeatSystem>();
            if (sys == null)
            {
                sys = Undo.AddComponent<AnomalyCameraAndSeatSystem>(managerHost);
                EditorUtility.SetDirty(managerHost);
                changed = true;
            }

            if (sys != null)
            {
                AudioClip malamClip = LoadSoundAssetRobust(MalamBacksoundPath, "malambacksoundv1");
                AudioClip detakClip = LoadSoundAssetRobust(DetakJantungSoundPath, "detakjatung");

                SerializedObject soSys = new SerializedObject(sys);
                SerializedProperty malamProp = soSys.FindProperty("malamBacksoundClip");
                SerializedProperty detakProp = soSys.FindProperty("detakJantungClip");
                if (malamProp != null && malamClip != null && malamProp.objectReferenceValue != malamClip)
                {
                    malamProp.objectReferenceValue = malamClip;
                    changed = true;
                }
                if (detakProp != null && detakClip != null && detakProp.objectReferenceValue != detakClip)
                {
                    detakProp.objectReferenceValue = detakClip;
                    changed = true;
                }
                soSys.ApplyModifiedProperties();

                // Pastikan ada 2 AudioSource di host AnomalyCameraAndSeatSystem (1 untuk Detak Jantung, 1 untuk Malam Backsound)
                AudioSource[] hostSources = sys.gameObject.GetComponents<AudioSource>();
                AudioSource detakSource = hostSources.Length > 0 ? hostSources[0] : Undo.AddComponent<AudioSource>(sys.gameObject);
                AudioSource malamSource = hostSources.Length > 1 ? hostSources[1] : Undo.AddComponent<AudioSource>(sys.gameObject);

                if (detakClip != null && detakSource.clip != detakClip)
                {
                    detakSource.clip = detakClip;
                    detakSource.loop = true;
                    detakSource.playOnAwake = false;
                    detakSource.spatialBlend = 0f;
                    detakSource.volume = 0.95f;
                    EditorUtility.SetDirty(detakSource);
                    changed = true;
                }

                if (malamClip != null && (malamSource.clip != malamClip || !malamSource.playOnAwake || !malamSource.loop || Mathf.Abs(malamSource.volume - 0.72f) > 0.02f))
                {
                    malamSource.clip = malamClip;
                    malamSource.loop = true;
                    malamSource.playOnAwake = true;
                    malamSource.spatialBlend = 0f;
                    malamSource.priority = 16;
                    malamSource.volume = 0.72f;
                    EditorUtility.SetDirty(malamSource);
                    changed = true;
                }
            }
        }

        if (changed || forceUpdate)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            SceneView.RepaintAll();
            Debug.Log("[AutoFixBolongAsset] Pembeli 1-3, Anomali 1 & Anomali 2, Nyawa 3 Hati, Duduk di Atas Kursi, dan Kamera Detektor berhasil dikonfigurasi di GAMEDEV.");
        }
    }

    private static bool ConfigureSingleVisitorInScene(
        Scene activeScene,
        ref GameObject visitor,
        string expectedName,
        int buyerNumber,
        bool isAnomaly,
        string preferredModelPath,
        string fallbackModelPath,
        Vector3 defaultPos,
        GameObject penjual,
        GameObject gerobak,
        bool forceUpdate)
    {
        bool changed = false;
        bool newlyCreated = false;

        if (visitor == null)
        {
            string modelPath = System.IO.File.Exists(preferredModelPath) ? preferredModelPath : fallbackModelPath;
            if (System.IO.File.Exists(modelPath))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (prefab != null)
                {
                    visitor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, activeScene);
                    visitor.name = expectedName;
                    Undo.RegisterCreatedObjectUndo(visitor, $"Buat {expectedName}");

                    float targetScale = penjual != null ? Mathf.Max(80f, penjual.transform.localScale.y) : 83f;
                    visitor.transform.localScale = Vector3.one * targetScale;
                    visitor.transform.position = defaultPos;
                    newlyCreated = true;
                    changed = true;
                }
            }
        }

        if (visitor == null)
            return false;

        PenjualController wrongPc = visitor.GetComponent<PenjualController>();
        if (wrongPc != null)
        {
            Undo.DestroyObjectImmediate(wrongPc);
            changed = true;
        }

        AudioSource visitorFootAudio = visitor.GetComponent<AudioSource>();
        if (visitorFootAudio != null && visitorFootAudio.clip != null && visitorFootAudio.clip.name.ToLowerInvariant().Contains("langkahkaki"))
        {
            Undo.RecordObject(visitorFootAudio, $"Reset Footstep Audio pada {expectedName}");
            visitorFootAudio.clip = null;
            EditorUtility.SetDirty(visitorFootAudio);
            changed = true;
        }

        CharacterHandAnimator wrongHand = visitor.GetComponent<CharacterHandAnimator>();
        if (wrongHand != null)
        {
            Undo.DestroyObjectImmediate(wrongHand);
            changed = true;
        }

        CharacterController wrongCc = visitor.GetComponent<CharacterController>();
        if (wrongCc != null)
        {
            Undo.DestroyObjectImmediate(wrongCc);
            changed = true;
        }

        GetCharacterBounds(visitor.transform, out float minY, out float maxY, out _);
        float currentHeight = maxY - minY;
        if (!float.IsInfinity(minY) && !float.IsNegativeInfinity(maxY) && currentHeight > 0.01f && currentHeight < 35f)
        {
            float desiredHeight = 160f;
            if (penjual != null)
            {
                GetCharacterBounds(penjual.transform, out float sMinY, out float sMaxY, out _);
                if (!float.IsInfinity(sMinY) && !float.IsNegativeInfinity(sMaxY) && sMaxY > sMinY + 10f)
                    desiredHeight = sMaxY - sMinY;
            }
            float factor = desiredHeight / currentHeight;
            Undo.RecordObject(visitor.transform, $"Sesuaikan Skala {expectedName}");
            visitor.transform.localScale *= factor;
            EditorUtility.SetDirty(visitor.transform);
            changed = true;
        }

        if (gerobak != null && (newlyCreated || forceUpdate))
        {
            Transform cartBody = FindChildRecursive(gerobak.transform, "gerobak_mergetex");
            Vector3 cartPos = cartBody != null ? cartBody.position : new Vector3(-2132.94f, 217.0f, -1022.92f);
            Vector3 toCart = cartPos - visitor.transform.position;
            toCart.y = 0f;
            if (toCart.sqrMagnitude > 1f)
            {
                Quaternion lookRot = Quaternion.LookRotation(toCart.normalized, Vector3.up);
                if (Quaternion.Angle(visitor.transform.rotation, lookRot) > 5f)
                {
                    Undo.RecordObject(visitor.transform, $"Hadapkan {expectedName} ke Gerobak");
                    visitor.transform.rotation = lookRot;
                    EditorUtility.SetDirty(visitor.transform);
                    changed = true;
                }
            }
        }

        PembeliController ctrl = visitor.GetComponent<PembeliController>();
        if (ctrl == null)
        {
            ctrl = Undo.AddComponent<PembeliController>(visitor);
            changed = true;
        }

        SerializedObject soCtrl = new SerializedObject(ctrl);
        SerializedProperty numProp = soCtrl.FindProperty("buyerNumber");
        SerializedProperty anomProp = soCtrl.FindProperty("isAnomaly");
        SerializedProperty coinClipProp = soCtrl.FindProperty("coinSoundClip");
        AudioClip coinClip = LoadSoundAssetRobust(CoinSoundPath, "coin");
        if (numProp != null && numProp.intValue != buyerNumber)
        {
            numProp.intValue = buyerNumber;
            changed = true;
        }
        if (anomProp != null && anomProp.boolValue != isAnomaly)
        {
            anomProp.boolValue = isAnomaly;
            changed = true;
        }
        if (coinClipProp != null && coinClip != null && coinClipProp.objectReferenceValue != coinClip)
        {
            coinClipProp.objectReferenceValue = coinClip;
            changed = true;
        }
        soCtrl.ApplyModifiedProperties();

        Physics.SyncTransforms();
        ctrl.SnapToGroundImmediate();

        if (changed)
        {
            EditorUtility.SetDirty(visitor);
            EditorUtility.SetDirty(ctrl);
        }

        return changed;
    }

    private static GameObject FindSpecificVisitorRoot(Scene scene, GameObject penjual, string nameKeyword, int buyerNumber, bool isAnomaly)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || root == penjual)
                continue;

            string lower = root.name.ToLowerInvariant().Replace(" ", "");
            if (lower.Contains(nameKeyword))
                return root;

            PembeliController pc = root.GetComponent<PembeliController>();
            if (pc != null && pc.IsAnomaly == isAnomaly && pc.BuyerNumber == buyerNumber)
                return root;
        }

        if (buyerNumber == 91 && isAnomaly)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || root == penjual)
                    continue;
                string lower = root.name.ToLowerInvariant().Replace(" ", "");
                if (lower.Contains("anomali") && !lower.Contains("2"))
                    return root;
            }
        }

        if (buyerNumber == 1 && !isAnomaly)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || root == penjual)
                    continue;
                string lower = root.name.ToLowerInvariant();
                if (lower.Contains("pembeli") && !lower.Contains("2") && !lower.Contains("3"))
                    return root;
            }
        }

        return null;
    }

    private static GameObject FindGerobakRoot(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name.ToLowerInvariant().Contains("gerobak"))
                return root;
            if (FindChildRecursive(root.transform, "gerobak_mergetex") != null)
                return root;
        }
        return null;
    }

    private static GameObject FindPenjualRoot(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string lower = root.name.ToLowerInvariant();
            if (lower.Contains("pembeli") || lower.Contains("anomali") || root.GetComponent<PembeliController>() != null)
                continue;
            if (lower.Contains("penjual") || root.GetComponent<PenjualController>() != null)
                return root;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string lower = root.name.ToLowerInvariant();
            if (lower.Contains("pembeli") || lower.Contains("anomali") || root.GetComponent<PembeliController>() != null)
                continue;
            if (lower == "stadium" || lower.Contains("gerobak") || lower.StartsWith("lampu") ||
                lower.Contains("camera") || lower.Contains("light") || lower.StartsWith("scene") ||
                lower.Contains("torch"))
                continue;
            if (lower.Contains("pocong") || lower.Contains("kuntilanak") || lower.Contains("tuyul") || lower.Contains("hantu"))
                continue;

            if (root.GetComponentInChildren<Animator>() != null || root.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                return root;
        }

        return null;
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

    private static void GetCharacterBounds(Transform characterRoot, out float minY, out float maxY, out Vector3 center)
    {
        minY = float.PositiveInfinity;
        maxY = float.NegativeInfinity;
        center = characterRoot.position;
        Renderer[] renderers = characterRoot.GetComponentsInChildren<Renderer>();

        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled)
                continue;
            if (r.GetComponent<Camera>() != null)
                continue;
            minY = Mathf.Min(minY, r.bounds.min.y);
            maxY = Mathf.Max(maxY, r.bounds.max.y);
            center = r.bounds.center;
        }
    }

    private static void ApplyFixToActiveScene(bool logAlways)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded)
            return;

        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(KiasmaAssetPath);
        Mesh patchMesh = null;
        Material kiasmaMat = null;

        if (subAssets != null)
        {
            foreach (Object obj in subAssets)
            {
                if (obj is Mesh m && m.name == PatchNodeName)
                    patchMesh = m;
                else if (obj is Material mat)
                    kiasmaMat = mat;
            }
        }

        bool isUnlit = kiasmaMat != null && kiasmaMat.shader != null &&
                       kiasmaMat.shader.name.ToLowerInvariant().Contains("unlit");

        if ((patchMesh == null || isUnlit) && System.IO.File.Exists(KiasmaAssetPath))
        {
            AssetDatabase.ImportAsset(KiasmaAssetPath, ImportAssetOptions.ForceUpdate);
            subAssets = AssetDatabase.LoadAllAssetsAtPath(KiasmaAssetPath);
            if (subAssets != null)
            {
                foreach (Object obj in subAssets)
                {
                    if (obj is Mesh m && m.name == PatchNodeName)
                        patchMesh = m;
                    else if (obj is Material mat)
                        kiasmaMat = mat;
                }
            }
        }

        GameObject[] rootObjects = activeScene.GetRootGameObjects();
        bool fixedAny = false;

        foreach (GameObject root in rootObjects)
        {
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
            {
                if (t.name == KiasmaContainerName)
                {
                    if (kiasmaMat == null)
                    {
                        MeshRenderer siblingMr = t.GetComponentInChildren<MeshRenderer>();
                        if (siblingMr != null)
                            kiasmaMat = siblingMr.sharedMaterial;
                    }

                    Transform existingPatch = t.Find(PatchNodeName);
                    if (existingPatch == null)
                    {
                        GameObject patchObj = new GameObject(PatchNodeName);
                        patchObj.transform.SetParent(t, false);
                        patchObj.transform.localPosition = Vector3.zero;
                        patchObj.transform.localRotation = Quaternion.identity;
                        patchObj.transform.localScale = Vector3.one;

                        Mesh meshToUse = patchMesh != null ? patchMesh : CreateProceduralKiasmaPatchMesh();

                        MeshFilter mf = patchObj.AddComponent<MeshFilter>();
                        mf.sharedMesh = meshToUse;

                        MeshRenderer mr = patchObj.AddComponent<MeshRenderer>();
                        if (kiasmaMat != null)
                            mr.sharedMaterial = kiasmaMat;

                        MeshCollider mc = patchObj.AddComponent<MeshCollider>();
                        mc.sharedMesh = meshToUse;

                        fixedAny = true;
                    }
                    else
                    {
                        MeshFilter mf = existingPatch.GetComponent<MeshFilter>();
                        if (mf == null)
                            mf = existingPatch.gameObject.AddComponent<MeshFilter>();

                        if (mf.sharedMesh == null)
                        {
                            mf.sharedMesh = patchMesh != null ? patchMesh : CreateProceduralKiasmaPatchMesh();
                            fixedAny = true;
                        }

                        MeshRenderer mr = existingPatch.GetComponent<MeshRenderer>();
                        if (mr == null)
                            mr = existingPatch.gameObject.AddComponent<MeshRenderer>();

                        if (mr.sharedMaterial == null && kiasmaMat != null)
                        {
                            mr.sharedMaterial = kiasmaMat;
                            fixedAny = true;
                        }

                        MeshCollider mc = existingPatch.GetComponent<MeshCollider>();
                        if (mc == null)
                        {
                            mc = existingPatch.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = mf.sharedMesh;
                            fixedAny = true;
                        }
                        else if (mc.sharedMesh == null && mf.sharedMesh != null)
                        {
                            mc.sharedMesh = mf.sharedMesh;
                            fixedAny = true;
                        }
                    }

                    break;
                }
            }
        }

        if (fixedAny)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            SceneView.RepaintAll();
            Debug.Log("[AutoFixBolongAsset] Bagian bolong di scene GAMEDEV berhasil ditutup dengan Cube_Tanah_Penutup.");
        }
        else if (logAlways)
        {
            SceneView.RepaintAll();
            Debug.Log("[AutoFixBolongAsset] Bagian bolong di scene GAMEDEV sudah tertutup rapi dan GAMEDEV sudah menjadi scene utama.");
        }
    }

    private static void ApplySpookyLightingAndOpenExplorer(bool openLightExplorer, bool forceApply)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.path != MainScenePath)
            return;

        bool changed = false;

        GameObject dirLightObj = GameObject.Find("Directional Light");
        if (dirLightObj != null)
        {
            Light dirLight = dirLightObj.GetComponent<Light>();
            if (dirLight != null && (forceApply || Mathf.Abs(dirLight.intensity - 0.35f) > 0.03f))
            {
                Undo.RecordObject(dirLight, "Turunkan Directional Light");
                dirLight.color = new Color(0.50f, 0.60f, 0.82f, 1f);
                dirLight.intensity = 0.35f;
                dirLight.shadows = LightShadows.Soft;
                dirLight.shadowStrength = 0.75f;
                EditorUtility.SetDirty(dirLight);
                changed = true;
            }
        }

        if (forceApply || Mathf.Abs(RenderSettings.ambientSkyColor.r - 0.20f) > 0.02f)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.24f, 0.35f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.18f, 0.26f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.12f, 0.18f, 1f);
            RenderSettings.ambientIntensity = 0.85f;
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.subtractiveShadowColor = new Color(0.12f, 0.15f, 0.22f, 1f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.14f, 1f);
            RenderSettings.fogDensity = 0.00008f;
            changed = true;
        }

        GameObject[] roots = activeScene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            string lowerName = root.name.ToLowerInvariant();

            if (lowerName.Contains("gerobak") || root.name == "scene (1)")
            {
                Transform existingGerobakLight = root.transform.Find(GerobakLightChildName);
                if (existingGerobakLight != null)
                {
                    Undo.DestroyObjectImmediate(existingGerobakLight.gameObject);
                    changed = true;
                }
            }

            if (lowerName.StartsWith("lampu"))
            {
                Renderer lampRenderer = root.GetComponentInChildren<Renderer>();
                Vector3 lightWorldPos = root.transform.position + Vector3.up * 220f;
                if (lampRenderer != null)
                {
                    Bounds b = lampRenderer.bounds;
                    lightWorldPos = new Vector3(b.center.x, b.max.y - b.size.y * 0.12f, b.center.z);
                }

                Transform existingLightTransform = root.transform.Find(LampLightChildName);
                GameObject lightObj;
                if (existingLightTransform == null)
                {
                    lightObj = new GameObject(LampLightChildName);
                    Undo.RegisterCreatedObjectUndo(lightObj, "Tambah Cahaya Lampu Jalan");
                    lightObj.transform.SetParent(root.transform, true);
                    changed = true;
                }
                else
                {
                    lightObj = existingLightTransform.gameObject;
                }

                lightObj.transform.position = lightWorldPos;

                Light pointLight = lightObj.GetComponent<Light>();
                if (pointLight == null)
                    pointLight = lightObj.AddComponent<Light>();

                if (forceApply || Mathf.Abs(pointLight.intensity - 1.8f) > 0.05f || Mathf.Abs(pointLight.range - 650f) > 10f)
                {
                    Undo.RecordObject(pointLight, "Redupkan Sedikit Cahaya Lampu Jalan");
                    pointLight.type = LightType.Point;
                    pointLight.color = new Color(1.0f, 0.68f, 0.32f, 1f);
                    pointLight.intensity = 1.8f;
                    pointLight.range = 650f;
                    pointLight.shadows = LightShadows.Soft;
                    pointLight.shadowStrength = 0.75f;
                    EditorUtility.SetDirty(pointLight);
                    changed = true;
                }
            }
        }

        foreach (SceneView sv in SceneView.sceneViews)
        {
            if (sv != null)
            {
                sv.sceneLighting = true;
                sv.Repaint();
            }
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[AutoFixBolongAsset] Lampu pada gerobak telah dihapus dan keterangan lampu jalan & suasana malam telah diturunkan sedikit.");
        }

        if (openLightExplorer)
        {
            EditorApplication.ExecuteMenuItem("Window/Rendering/Light Explorer");
        }
    }

    private static Mesh CreateProceduralKiasmaPatchMesh()
    {
        const int NX = 80;
        const int NZ = 28;
        const float zNorth = 31.10f;
        const float zSouth = 39.15f;
        const float xwNorth = 51.35f;
        const float xwSouth = 44.80f;
        const float xEast = 100.10f;

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        int[,] grid = new int[NZ + 1, NX + 1];
        for (int iz = 0; iz <= NZ; iz++)
        {
            float t = (float)iz / NZ;
            float pz = Mathf.Lerp(zNorth, zSouth, t);
            float xw = Mathf.Lerp(xwNorth, xwSouth, t);
            for (int ix = 0; ix <= NX; ix++)
            {
                float s = (float)ix / NX;
                float px = Mathf.Lerp(xw, xEast, s);
                float py = (px >= 49.1f && px <= 56.6f && pz >= 37.15f && pz <= 38.30f) ? -7.65f : -8.02f;
                float u = Mathf.Clamp(0.4360f + 0.004744f * px, 0.685f, 0.898f);
                float vGltf = 0.0794f + 0.0010f * t;

                grid[iz, ix] = verts.Count;
                verts.Add(new Vector3(-px, py, pz));
                norms.Add(new Vector3(0f, -1f, 0f));
                uvs.Add(new Vector2(u, 1f - vGltf));
            }
        }

        for (int iz = 0; iz < NZ; iz++)
        {
            for (int ix = 0; ix < NX; ix++)
            {
                int v00 = grid[iz, ix];
                int v10 = grid[iz, ix + 1];
                int v01 = grid[iz + 1, ix];
                int v11 = grid[iz + 1, ix + 1];
                tris.Add(v00);
                tris.Add(v11);
                tris.Add(v10);
                tris.Add(v00);
                tris.Add(v01);
                tris.Add(v11);
            }
        }

        Mesh mesh = new Mesh
        {
            name = PatchNodeName
        };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
