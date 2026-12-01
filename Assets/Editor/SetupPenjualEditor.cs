using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupPenjualEditor
{
    private const string ConfiguredSceneName = "SampleScene";

    // The project already contains a dedicated seller model. Configure it when the
    // scene opens so the Game view works without requiring a manual menu action.
    [InitializeOnLoadMethod]
    private static void ConfigureSampleSceneOnOpen()
    {
        EditorApplication.delayCall += ConfigureSampleSceneIfReady;
    }

    private static void ConfigureSampleSceneIfReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != ConfiguredSceneName)
            return;

        bool changed = EnsureGroundPlaneCollider();
        GameObject seller = GameObject.Find("Character_Male_52") ?? GameObject.Find("Penjual");
        Camera mainCam = Camera.main;
        if (seller != null && mainCam != null)
            changed |= ConfigureSellerAndCamera(seller, mainCam);

        MeshCollider ground = FindGroundPlaneCollider();
        GameObject environment = GameObject.Find("scene");
        Transform environmentRoot = environment != null ? environment.transform : null;
        if (ground != null && environmentRoot != null)
        {
            GameObject cart = GameObject.Find("scene (1)");
            if (cart != null)
                changed |= AlignObjectToGround(cart.transform, environmentRoot, "Gerobak");
            if (seller != null)
                changed |= AlignObjectToGround(seller.transform, environmentRoot, "Penjual");
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SetupPenjualEditor] Collider MeshCollider dipasang pada Plane.001_Material.002_0 dan SampleScene disimpan.");
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.delayCall += ConfigureSampleSceneIfReady;
    }

    [MenuItem("Tools/Setup Penjual & Kamera (WASD + POV Belakang)")]
    public static void SetupSelectedPenjual()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            EditorUtility.DisplayDialog(
                "Pilih Objek Penjual",
                "Pilih GameObject karakter penjual di Hierarchy terlebih dahulu, lalu jalankan menu ini lagi.",
                "OK"
            );
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        Camera mainCam = Camera.main;
        ConfigureSellerAndCamera(selected, mainCam);

        Undo.CollapseUndoOperations(undoGroup);

        EditorUtility.DisplayDialog(
            "Setup Selesai",
            $"'{selected.name}' sudah dipasangi PenjualController (WASD) dan Main Camera sudah diatur ke POV belakang hero.",
            "Mantap!"
        );
    }

    private static bool ConfigureSellerAndCamera(GameObject selected, Camera mainCam)
    {
        bool changed = false;

        // Pasang CharacterController & PenjualController pada karakter penjual.
        CharacterController cc = selected.GetComponent<CharacterController>();
        if (cc == null)
        {
            cc = Application.isPlaying
                ? selected.AddComponent<CharacterController>()
                : Undo.AddComponent<CharacterController>(selected);
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            changed = true;
        }

        PenjualController penjual = selected.GetComponent<PenjualController>();
        if (penjual == null)
        {
            penjual = Application.isPlaying
                ? selected.AddComponent<PenjualController>()
                : Undo.AddComponent<PenjualController>(selected);
            changed = true;
        }

        // Pasang ThirdPersonCamera pada Main Camera dan hubungkan ke penjual.
        if (mainCam != null)
        {
            ThirdPersonCamera camScript = mainCam.GetComponent<ThirdPersonCamera>();
            if (camScript == null)
            {
                camScript = Application.isPlaying
                    ? mainCam.gameObject.AddComponent<ThirdPersonCamera>()
                    : Undo.AddComponent<ThirdPersonCamera>(mainCam.gameObject);
                changed = true;
            }

            SerializedObject soCam = new SerializedObject(camScript);
            SerializedProperty targetProp = soCam.FindProperty("target");
            if (targetProp != null)
            {
                changed |= targetProp.objectReferenceValue != selected.transform;
                targetProp.objectReferenceValue = selected.transform;
                soCam.ApplyModifiedProperties();
            }

            SerializedProperty firstPersonProp = soCam.FindProperty("firstPersonView");
            if (firstPersonProp != null)
            {
                changed |= !firstPersonProp.boolValue;
                firstPersonProp.boolValue = true;
            }

            SerializedProperty pitchProp = soCam.FindProperty("defaultPitch");
            if (pitchProp != null)
            {
                changed |= !Mathf.Approximately(pitchProp.floatValue, 1.5f);
                pitchProp.floatValue = 1.5f;
            }

            soCam.ApplyModifiedProperties();

            if (firstPersonProp != null && firstPersonProp.boolValue && mainCam.transform.parent != selected.transform)
            {
                Undo.SetTransformParent(mainCam.transform, selected.transform, "Attach POV Camera to Penjual");
                changed = true;
            }

            SerializedObject soPenjual = new SerializedObject(penjual);
            SerializedProperty camTransformProp = soPenjual.FindProperty("cameraTransform");
            if (camTransformProp != null)
            {
                changed |= camTransformProp.objectReferenceValue != mainCam.transform;
                camTransformProp.objectReferenceValue = mainCam.transform;
                soPenjual.ApplyModifiedProperties();
            }
        }
        return changed;
    }

    private static bool EnsureGroundPlaneCollider()
    {
        foreach (MeshFilter meshFilter in Object.FindObjectsOfType<MeshFilter>())
        {
            if (meshFilter.gameObject.name != "Plane.001_Material.002_0" || meshFilter.sharedMesh == null)
                continue;

            MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();
            bool changed = false;
            if (meshCollider == null)
            {
                meshCollider = Undo.AddComponent<MeshCollider>(meshFilter.gameObject);
                changed = true;
            }

            if (meshCollider.sharedMesh != meshFilter.sharedMesh)
            {
                meshCollider.sharedMesh = meshFilter.sharedMesh;
                changed = true;
            }

            return changed;
        }

        Debug.LogWarning("[SetupPenjualEditor] Mesh 'Plane.001_Material.002_0' tidak ditemukan; collider belum dipasang.");
        return false;
    }

    private static MeshCollider FindGroundPlaneCollider()
    {
        foreach (MeshFilter meshFilter in Object.FindObjectsOfType<MeshFilter>())
        {
            if (meshFilter.gameObject.name == "Plane.001_Material.002_0")
                return meshFilter.GetComponent<MeshCollider>();
        }

        return null;
    }

    private static bool AlignObjectToGround(Transform objectRoot, Transform environmentRoot, string label)
    {
        Renderer[] renderers = objectRoot.GetComponentsInChildren<Renderer>();
        float feetY = GetVisibleFeetY(objectRoot, renderers);

        if (float.IsInfinity(feetY))
            return false;

        float rayStartY = Mathf.Max(feetY, objectRoot.position.y) + 100000f;
        Ray ray = new Ray(new Vector3(objectRoot.position.x, rayStartY, objectRoot.position.z), Vector3.down);
        Physics.SyncTransforms();
        RaycastHit[] hits = Physics.RaycastAll(ray, 200000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearestVerticalDistance = float.PositiveInfinity;
        Vector3 groundPoint = Vector3.zero;
        bool foundGround = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == objectRoot || hit.collider.transform.IsChildOf(objectRoot))
                continue;
            if (hit.collider.transform != environmentRoot && !hit.collider.transform.IsChildOf(environmentRoot))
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
            return false;

        Vector3 newPosition = objectRoot.position + Vector3.up * (groundPoint.y - feetY);

        if ((newPosition - objectRoot.position).sqrMagnitude < 0.0025f)
            return false;

        Undo.RecordObject(objectRoot, "Place " + label + " on Ground Plane");
        CharacterController characterController = objectRoot.GetComponent<CharacterController>();
        if (characterController != null)
        {
            Undo.RecordObject(characterController, "Align " + label + " Character Controller");
            float scaleY = Mathf.Max(0.001f, Mathf.Abs(objectRoot.lossyScale.y));
            float verticalOffset = newPosition.y - objectRoot.position.y;
            characterController.center += Vector3.up * (-verticalOffset / scaleY);
        }
        objectRoot.position = newPosition;
        EditorUtility.SetDirty(objectRoot);
        Debug.Log($"[SetupPenjualEditor] {label} diposisikan di atas Plane.001_Material.002_0.");
        return true;
    }

    private static float GetVisibleFeetY(Transform objectRoot, Renderer[] renderers)
    {
        float rendererMinY = float.PositiveInfinity;
        float rendererMaxY = float.NegativeInfinity;
        foreach (Renderer objectRenderer in renderers)
        {
            if (!objectRenderer.enabled)
                continue;
            rendererMinY = Mathf.Min(rendererMinY, objectRenderer.bounds.min.y);
            rendererMaxY = Mathf.Max(rendererMaxY, objectRenderer.bounds.max.y);
        }

        Animator animator = objectRoot.GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (leftFoot != null && rightFoot != null)
            {
                float modelHeight = Mathf.Max(0f, rendererMaxY - rendererMinY);
                return Mathf.Min(leftFoot.position.y, rightFoot.position.y) - modelHeight * 0.04f;
            }
        }

        return rendererMinY;
    }
}
