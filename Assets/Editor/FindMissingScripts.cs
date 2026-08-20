using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

// Scans for GameObjects with a "Missing (Mono Script)" component — a component slot whose
// script reference Unity can no longer resolve (usually from a script being deleted/renamed
// outside Unity's asset database). Only scans scenes already loaded/open in the Editor (so it
// can't discard unsaved changes elsewhere) plus every prefab asset in the project.
public static class FindMissingScripts
{
    [MenuItem("Tools/Find Missing Scripts")]
    public static void Find()
    {
        int count = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            foreach (GameObject root in scene.GetRootGameObjects())
                count += ScanHierarchy(root.transform, $"Scene '{scene.name}'");
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            count += ScanHierarchy(prefab.transform, $"Prefab '{path}'");
        }

        if (count == 0)
            Debug.Log("Find Missing Scripts: none found in loaded scenes or project prefabs.");
        else
            Debug.Log($"Find Missing Scripts: found {count} missing script reference(s) — see warnings above for exact paths.");
    }

    static int ScanHierarchy(Transform root, string sourceLabel)
    {
        int count = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            Component[] components = t.gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    Debug.LogWarning($"Missing script on '{GetPath(t)}' ({sourceLabel})", t.gameObject);
                    count++;
                }
            }
        }
        return count;
    }

    static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
