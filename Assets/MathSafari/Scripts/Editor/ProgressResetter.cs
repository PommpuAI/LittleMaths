using System.IO;
using UnityEditor;
using UnityEngine;

public static class ProgressResetter {
    [MenuItem("Math Safari/Reset All Progress & Tutorials")]
    public static void ResetAllProgress() {
        if (!EditorUtility.DisplayDialog("Reset Progress", 
                "Are you sure you want to reset all game progress and tutorials? This cannot be undone.", 
                "Reset", "Cancel")) {
            return;
        }

        // Delete all PlayerPrefs keys (clears tutorials and legacy progress keys)
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // Delete progress JSON files in persistentDataPath
        string path = Application.persistentDataPath;
        if (Directory.Exists(path)) {
            string[] files = Directory.GetFiles(path, "progress_*.json");
            int deletedCount = 0;
            foreach (string file in files) {
                try {
                    File.Delete(file);
                    deletedCount++;
                } catch (System.Exception e) {
                    Debug.LogError($"[ProgressResetter] Failed to delete {file}: {e.Message}");
                }
            }
            Debug.Log($"[ProgressResetter] Deleted {deletedCount} progress JSON files from persistentDataPath.");
        }

        Debug.Log("[ProgressResetter] All progress and tutorial flags have been successfully reset.");
        EditorUtility.DisplayDialog("Success", "All progress and tutorials have been reset.", "OK");
    }
}
