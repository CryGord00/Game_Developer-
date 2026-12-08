using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Organizes root scene objects into clean logical containers without disturbing world transforms
/// or breaking active first-person camera parenting.
/// </summary>
public static class WarungSceneOrganizer
{
    public const string SystemsGroupName = "--- SYSTEMS ---";
    public const string LightingGroupName = "--- LIGHTING & CAMERA ---";
    public const string EnvironmentGroupName = "--- ENVIRONMENT ---";
    public const string WarungGroupName = "--- WARUNG AREA ---";
    public const string DiningGroupName = "--- DINING AREA ---";
    public const string CharactersGroupName = "--- CHARACTERS ---";
    public const string RuntimeGroupName = "--- RUNTIME ---";

    public static void OrganizeSceneHierarchy(Scene scene, bool includeCameraParenting = false)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        Transform systems = EnsureGroup(scene, SystemsGroupName, 0);
        Transform lighting = EnsureGroup(scene, LightingGroupName, 1);
        Transform environment = EnsureGroup(scene, EnvironmentGroupName, 2);
        Transform warung = EnsureGroup(scene, WarungGroupName, 3);
        Transform dining = EnsureGroup(scene, DiningGroupName, 4);
        Transform characters = EnsureGroup(scene, CharactersGroupName, 5);
        Transform runtime = EnsureGroup(scene, RuntimeGroupName, 6);

        HashSet<Transform> groupSet = new HashSet<Transform>
        {
            systems, lighting, environment, warung, dining, characters, runtime
        };

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == null)
                continue;

            Transform t = go.transform;
            if (groupSet.Contains(t))
                continue;

            string lower = go.name.ToLowerInvariant();
            Transform targetGroup = ClassifyRootObject(go, lower, includeCameraParenting, systems, lighting, environment, warung, dining, characters, runtime);
            if (targetGroup != null && t.parent != targetGroup)
            {
                t.SetParent(targetGroup, true);
            }
        }
    }

    public static void MoveRuntimeObjectToGroup(GameObject go, string groupName = RuntimeGroupName)
    {
        if (go == null || !go.scene.IsValid())
            return;

        Transform group = EnsureGroup(go.scene, groupName, 6);
        if (group != null && go.transform.parent != group)
            go.transform.SetParent(group, true);
    }

    private static Transform ClassifyRootObject(
        GameObject go,
        string lower,
        bool includeCameraParenting,
        Transform systems,
        Transform lighting,
        Transform environment,
        Transform warung,
        Transform dining,
        Transform characters,
        Transform runtime)
    {
        if (go.GetComponent<AnomalyCameraAndSeatSystem>() != null ||
            go.GetComponent<WarungUISystem>() != null ||
            go.GetComponent<EndingCutsceneController>() != null ||
            go.GetComponent<PlayerInventorySystem>() != null ||
            go.GetComponent<UnityEngine.EventSystems.EventSystem>() != null ||
            lower.Contains("eventsystem") ||
            lower.Contains("cutscenedirector") ||
            lower.Contains("warungui"))
        {
            return systems;
        }

        if (lower.Contains("secretclue") || lower.Contains("disguisedanomaly"))
            return runtime;

        if (go.GetComponent<PenjualController>() != null ||
            go.GetComponent<PembeliController>() != null ||
            lower.Contains("penjual") ||
            lower.Contains("pembeli") ||
            lower.Contains("anomali"))
        {
            return characters;
        }

        if (go.GetComponent<Light>() != null || lower.Contains("lampu") || lower.Contains("light"))
            return lighting;

        if (go.GetComponent<Camera>() != null || lower == "main camera")
            return includeCameraParenting ? lighting : null;

        if (lower.Contains("gerobak") ||
            lower.Contains("torch") ||
            lower.Contains("sate") ||
            lower == "scene (3)" ||
            FindChildRecursive(go.transform, "SM_Churrasqueira_3") != null ||
            FindChildRecursive(go.transform, "gerobak_mergetex") != null)
        {
            return warung;
        }

        if (lower == "scene (1)" ||
            lower == "scene (2)" ||
            lower == "scene (4)" ||
            lower.Contains("kursi") ||
            lower.Contains("meja") ||
            FindChildRecursive(go.transform, "Cube.010_Meja Plastik 2 _0 (1)") != null)
        {
            return dining;
        }

        if (lower.Contains("stadium") || lower.StartsWith("scene"))
            return environment;

        return environment;
    }

    private static Transform EnsureGroup(Scene scene, string groupName, int siblingIndex)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] != null && roots[i].name == groupName)
                return roots[i].transform;
        }

        GameObject group = new GameObject(groupName);
        if (group.scene != scene)
            SceneManager.MoveGameObjectToScene(group, scene);
        group.transform.SetSiblingIndex(siblingIndex);
        return group.transform;
    }

    private static Transform FindChildRecursive(Transform parent, string exactName)
    {
        if (parent == null)
            return null;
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
}
