using System;
using System.IO;
using UnityEngine;

namespace GitWorktreeLabel
{
    [Serializable]
    internal class LabelConfigFile
    {
        public string color;
        public string text;
    }

    internal readonly struct LabelConfig
    {
        public readonly string ColorHex;
        public readonly string Text;

        public LabelConfig(string colorHex, string text)
        {
            ColorHex = colorHex;
            Text = text;
        }
    }

    internal static class LabelConfigLoader
    {
        private const string ColorEnvVar = "UNITY_GIT_WORKTREE_LABEL_COLOR";
        private const string TextEnvVar = "UNITY_GIT_WORKTREE_LABEL_TEXT";
        private const string ConfigFileName = "GitWorktreeLabel.json";

        public static LabelConfig Load()
        {
            string color = Environment.GetEnvironmentVariable(ColorEnvVar);
            string text = Environment.GetEnvironmentVariable(TextEnvVar);

            if (string.IsNullOrEmpty(color) || string.IsNullOrEmpty(text))
            {
                var userSettingsPath = Path.Combine(Application.dataPath, "..", "UserSettings", ConfigFileName);
                ApplyFromFile(userSettingsPath, ref color, ref text);
            }

            if (string.IsNullOrEmpty(color) || string.IsNullOrEmpty(text))
            {
                var projectRootPath = Path.Combine(Application.dataPath, "..", ConfigFileName);
                ApplyFromFile(projectRootPath, ref color, ref text);
            }

            return new LabelConfig(color, text);
        }

        private static void ApplyFromFile(string path, ref string color, ref string text)
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(fullPath);
                var parsed = JsonUtility.FromJson<LabelConfigFile>(json);
                if (parsed == null)
                {
                    return;
                }

                if (string.IsNullOrEmpty(color) && !string.IsNullOrEmpty(parsed.color))
                {
                    color = parsed.color;
                }

                if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(parsed.text))
                {
                    text = parsed.text;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GitWorktreeLabel] Failed to parse config at {fullPath}: {e.Message}");
            }
        }
    }
}
