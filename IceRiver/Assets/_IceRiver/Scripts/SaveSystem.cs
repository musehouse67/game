using System;
using System.IO;
using UnityEngine;

// Versioned JSON save, atomic tmp->bak->replace (build-24).
// JSON is authoritative; PlayerPrefs only for settings (mute).
[Serializable]
public class SaveData
{
    public int version = 1;
    public string brokenBitmaskB64 = "";
    public int manualBroken;
    public int autoBroken;
    public int shards;
    public int widthTier;
    public int lineTier;
    public int boatTier;
    public bool tutorialDone;
    public bool zoneComplete;
    public int bestChain;
    public float bestClearSeconds;
    public string savedAtUtc = "";
}

public static class SaveSystem
{
    static string Dir => Application.persistentDataPath;
    static string MainPath => Path.Combine(Dir, "ice-river-save.json");
    static string BakPath => Path.Combine(Dir, "ice-river-save.bak.json");
    static string TmpPath => Path.Combine(Dir, "ice-river-save.tmp.json");

    public static bool Exists => File.Exists(MainPath) || File.Exists(BakPath);

    public static SaveData Load()
    {
        foreach (string path in new[] { MainPath, BakPath })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null && data.version == 1) return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"save load failed ({path}): {e.Message}");
            }
        }
        return null;
    }

    public static void Save(SaveData data)
    {
        try
        {
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(data);
            File.WriteAllText(TmpPath, json);
            if (File.Exists(MainPath)) File.Copy(MainPath, BakPath, true);
            if (File.Exists(MainPath)) File.Delete(MainPath);
            File.Move(TmpPath, MainPath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"save failed: {e.Message}");
        }
    }

    public static void Delete()
    {
        foreach (string p in new[] { MainPath, BakPath, TmpPath })
            try { if (File.Exists(p)) File.Delete(p); } catch { }
    }
}

// Local JSONL telemetry, whitelisted events only, no PII (build-32).
public static class Telemetry
{
    static string PathFile => Path.Combine(Application.persistentDataPath, "ice-river-telemetry.jsonl");
    static float sessionStart;

    public static void SessionStart()
    {
        sessionStart = Time.realtimeSinceStartup;
        Log("SessionStart", "");
    }

    public static void Log(string evt, string fields)
    {
        try
        {
            float t = Time.realtimeSinceStartup - sessionStart;
            string line = $"{{\"t\":{t:F1},\"event\":\"{evt}\"{(string.IsNullOrEmpty(fields) ? "" : "," + fields)}}}\n";
            if (File.Exists(PathFile) && new FileInfo(PathFile).Length > 2_000_000)
                File.Delete(PathFile);
            File.AppendAllText(PathFile, line);
        }
        catch { }
    }
}
