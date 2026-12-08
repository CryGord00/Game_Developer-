#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WarungHierarchyMenu
{
    [MenuItem("Tools/Warung Sate/Rapikan Hierarchy Scene")]
    public static void OrganizeActiveSceneMenu()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid() || !active.isLoaded)
            return;

        if (Application.isPlaying)
        {
            WarungSceneOrganizer.OrganizeSceneHierarchy(active, includeCameraParenting: false);
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Rapikan Hierarchy Scene");
        WarungSceneOrganizer.OrganizeSceneHierarchy(active, includeCameraParenting: true);
        EditorSceneManager.MarkSceneDirty(active);
        Debug.Log("[Warung Sate] Hierarchy scene berhasil dirapikan. Simpan scene (Ctrl+S) jika ingin menyimpan permanen.");
    }
}
#endif
