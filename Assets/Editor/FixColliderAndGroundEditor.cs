using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FixColliderAndGroundEditor
{
    static FixColliderAndGroundEditor()
    {
        EditorApplication.delayCall += RunAutoFix;
    }

    private static void RunAutoFix()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        FixSceneCollidersAndGrounding(showDialog: false);
    }

    [MenuItem("Tools/Perbaiki Collider & Posisi (Anti Melayang)")]
    public static void FixSceneMenu()
    {
        FixSceneCollidersAndGrounding(showDialog: true);
    }

    private static void FixSceneCollidersAndGrounding(bool showDialog)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded)
            return;

        bool changed = false;

        // 1. Bersihkan komponen PenjualController/CharacterController yang salah pasang di environment ("scene" / "Stadium")
        //    dan pastikan semua mesh environment memiliki MeshCollider
        GameObject envRoot = GameObject.Find("Stadium") ?? GameObject.Find("scene");
        if (envRoot != null)
        {
            PenjualController wrongController = envRoot.GetComponent<PenjualController>();
            if (wrongController != null)
            {
                Undo.DestroyObjectImmediate(wrongController);
                changed = true;
            }

            CharacterController wrongCc = envRoot.GetComponent<CharacterController>();
            if (wrongCc != null)
            {
                Undo.DestroyObjectImmediate(wrongCc);
                changed = true;
            }

            if (AddCollidersToMeshes(envRoot.transform, useBoxCollider: false))
                changed = true;
        }

        // Cari ground collider utama
        MeshCollider groundCollider = FindGroundCollider();
        if (groundCollider != null)
        {
            Physics.SyncTransforms();

            // 2. Tambahkan BoxCollider pada gerobak ("gerobak" / "scene (1)") dan tempelkan ke tanah
            GameObject cart = GameObject.Find("gerobak") ?? GameObject.Find("scene (1)");
            if (cart != null)
            {
                if (AddCollidersToMeshes(cart.transform, useBoxCollider: true))
                    changed = true;

                if (SnapObjectToGround(cart.transform, groundCollider))
                    changed = true;
            }

            // 3. Perbaiki skinWidth CharacterController pada Penjual dan tempelkan ke tanah
            GameObject penjual = GameObject.Find("Penjual");
            if (penjual != null)
            {
                CharacterController cc = penjual.GetComponent<CharacterController>();
                if (cc != null)
                {
                    float scaleY = Mathf.Abs(penjual.transform.lossyScale.y);
                    if (scaleY > 0.01f)
                    {
                        float targetSkinWidth = Mathf.Clamp(0.02f / scaleY, 0.0005f, 0.08f);
                        if (Mathf.Abs(cc.skinWidth - targetSkinWidth) > 0.001f)
                        {
                            Undo.RecordObject(cc, "Sesuaikan SkinWidth CharacterController");
                            cc.skinWidth = targetSkinWidth;
                            cc.minMoveDistance = 0.0001f;
                            changed = true;
                        }
                    }
                }

                if (SnapObjectToGround(penjual.transform, groundCollider))
                    changed = true;

                // Pastikan Main Camera menargetkan Penjual
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    ThirdPersonCamera camScript = mainCam.GetComponent<ThirdPersonCamera>();
                    if (camScript != null)
                    {
                        SerializedObject soCam = new SerializedObject(camScript);
                        SerializedProperty targetProp = soCam.FindProperty("target");
                        if (targetProp != null && targetProp.objectReferenceValue != penjual.transform)
                        {
                            targetProp.objectReferenceValue = penjual.transform;
                            soCam.ApplyModifiedProperties();
                            changed = true;
                        }
                    }
                }
            }
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
        }

        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Perbaikan Selesai",
                changed
                    ? "Collider sudah ditambahkan ke environment & gerobak, dan posisi penjual + gerobak sudah ditempelkan ke tanah. Jangan lupa tekan Ctrl+S untuk menyimpan scene."
                    : "Semua collider dan posisi penjual + gerobak sudah rapi dan menapak tanah.",
                "OK"
            );
        }
    }

    private static bool AddCollidersToMeshes(Transform root, bool useBoxCollider)
    {
        bool addedAny = false;
        MeshFilter[] meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null)
                continue;

            if (useBoxCollider)
            {
                Undo.AddComponent<BoxCollider>(mf.gameObject);
            }
            else
            {
                MeshCollider mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                mc.sharedMesh = mf.sharedMesh;
            }

            addedAny = true;
        }

        return addedAny;
    }

    private static MeshCollider FindGroundCollider()
    {
        GameObject groundObj = GameObject.Find("Plane.001_Material.002_0");
        if (groundObj != null)
        {
            MeshCollider mc = groundObj.GetComponent<MeshCollider>();
            if (mc != null)
                return mc;
        }

        return null;
    }

    private static bool SnapObjectToGround(Transform objectRoot, MeshCollider ground)
    {
        Renderer[] renderers = objectRoot.GetComponentsInChildren<Renderer>();
        float feetY = float.PositiveInfinity;
        foreach (Renderer r in renderers)
        {
            if (r.enabled)
                feetY = Mathf.Min(feetY, r.bounds.min.y);
        }

        if (float.IsInfinity(feetY))
            return false;

        float rayStartY = Mathf.Max(feetY + 1f, ground.bounds.max.y + 100f);
        Ray ray = new Ray(new Vector3(objectRoot.position.x, rayStartY, objectRoot.position.z), Vector3.down);
        float rayDistance = rayStartY - ground.bounds.min.y + 100f;

        Vector3 groundPoint;
        if (ground.Raycast(ray, out RaycastHit hit, rayDistance))
        {
            groundPoint = hit.point;
        }
        else
        {
            groundPoint = ground.ClosestPoint(ray.origin);
        }

        float verticalOffset = groundPoint.y - feetY;
        if (Mathf.Abs(verticalOffset) < 0.005f)
            return false;

        Undo.RecordObject(objectRoot, "Tempelkan Objek ke Tanah");
        objectRoot.position += Vector3.up * verticalOffset;
        Physics.SyncTransforms();
        return true;
    }
}
