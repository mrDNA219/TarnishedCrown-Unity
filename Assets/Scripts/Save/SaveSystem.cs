using System.IO;
using UnityEngine;

public static class SaveSystem
{
    static readonly string SavePath = Path.Combine(Application.persistentDataPath, "save.json");

    public static void Save(PartySaveData data)
    {
        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
    }

    public static PartySaveData Load()
    {
        if (!File.Exists(SavePath)) return null;
        return JsonUtility.FromJson<PartySaveData>(File.ReadAllText(SavePath));
    }

    public static bool SaveExists() => File.Exists(SavePath);

    public static void DeleteSave()
    {
        if (File.Exists(SavePath))
            File.Delete(SavePath);
    }
}
