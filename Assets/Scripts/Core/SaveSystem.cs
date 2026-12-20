using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastLift.Core
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int chapter = 0;
        public string checkpointId = "";
        public float playerX, playerY, playerZ;
        public float yaw, pitch;
        public int currentFloor = 47;
        public float flashlightBattery = 1f;
        public float fear = 0f;
        public float playSeconds = 0f;
        public List<string> evidence = new List<string>();
        public List<string> notebook = new List<string>();
        public List<string> acceptedPassengers = new List<string>();
        public List<string> rejectedPassengers = new List<string>();
        public List<string> flags = new List<string>();
        public List<string> collectedIdentities = new List<string>();
        public string endingUnlocked = "";
        public string savedAtUtc = "";

        public bool HasFlag(string f) { return flags.Contains(f); }
        public void SetFlag(string f) { if (!flags.Contains(f)) flags.Add(f); }
    }

    /// <summary>
    /// Local JSON save. One slot plus an autosave slot. Written atomically
    /// (temp file then move) so a kill during write cannot corrupt the slot.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;

        static string Dir => Path.Combine(Application.persistentDataPath, "saves");

        static string PathFor(int slot) => Path.Combine(Dir, "slot" + slot + ".json");

        public static bool Exists(int slot = 0)
        {
            try { return File.Exists(PathFor(slot)); } catch { return false; }
        }

        public static void Write(SaveData data, int slot = 0)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(data, true);
                string target = PathFor(slot);
                string temp = target + ".tmp";
                File.WriteAllText(temp, json);
                if (File.Exists(target)) File.Delete(target);
                File.Move(temp, target);
                Debug.Log("[Save] wrote slot " + slot + " (" + json.Length + " bytes)");
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] failed: " + e.Message);
            }
        }

        public static SaveData Read(int slot = 0)
        {
            try
            {
                string p = PathFor(slot);
                if (!File.Exists(p)) return null;
                string json = File.ReadAllText(p);
                var d = JsonUtility.FromJson<SaveData>(json);
                return d;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] read failed: " + e.Message);
                return null;
            }
        }

        public static void Delete(int slot = 0)
        {
            try
            {
                string p = PathFor(slot);
                if (File.Exists(p)) File.Delete(p);
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] delete failed: " + e.Message);
            }
        }
    }
}
