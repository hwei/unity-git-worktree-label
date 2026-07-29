using System;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace GitWorktreeLabel
{
    [InitializeOnLoad]
    internal static class GitWorktreeLabelToolbar
    {
        private static GitInfo gitInfo;
        private static LabelConfig config;
        private static string buttonText;
        private static Color backgroundColor;
        private static Color foregroundColor;
        private static GUIStyle buttonStyle;
        private static Texture2D whiteTexture;

        static GitWorktreeLabelToolbar()
        {
            Refresh();
            ToolbarExtender.ToolbarCallback.OnToolbarGUIRight += OnToolbarGUI;
        }

        private static void Refresh()
        {
            gitInfo = GitInfoResolver.Resolve();
            config = LabelConfigLoader.Load();

            buttonText = !string.IsNullOrEmpty(config.Text)
                ? config.Text
                : $"{gitInfo.FolderName} ({gitInfo.Branch})";

            var seed = (gitInfo.RootPath ?? string.Empty) + "\0" + gitInfo.Branch;
            backgroundColor = LabelColor.Resolve(config.ColorHex, seed);
            foregroundColor = LabelColor.ForegroundFor(backgroundColor);
        }

        private static void OnToolbarGUI()
        {
            // EditorStyles.toolbarButton's own background texture is not white (it's the
            // editor skin's dark button chrome), so tinting it via GUI.backgroundColor
            // multiplies against that, not against white -> the rendered color drifts from
            // what LabelColor computed. Swap in a flat white 1x1 texture so the tint is exact.
            if (whiteTexture == null)
            {
                whiteTexture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                whiteTexture.SetPixel(0, 0, Color.white);
                whiteTexture.Apply();
            }

            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(EditorStyles.toolbarButton) { fontStyle = FontStyle.Bold };
                buttonStyle.normal.background = whiteTexture;
                buttonStyle.hover.background = whiteTexture;
                buttonStyle.active.background = whiteTexture;
                buttonStyle.focused.background = whiteTexture;
                buttonStyle.onNormal.background = whiteTexture;
            }

            buttonStyle.normal.textColor = foregroundColor;
            buttonStyle.hover.textColor = foregroundColor;
            buttonStyle.active.textColor = foregroundColor;

            var tooltip = $"{gitInfo.RootPath ?? "unknown"}\nbranch: {gitInfo.Branch}";
            var content = new GUIContent(buttonText, tooltip);
            var buttonRect = GUILayoutUtility.GetRect(content, buttonStyle, GUILayout.ExpandWidth(false));

            var e = Event.current;
            var isHover = buttonRect.Contains(e.mousePosition);

            // Draw manually instead of GUI.Button: GUI.Button's press/release state machine
            // does not distinguish mouse buttons, so a right-click MouseUp would also fire
            // the left-click action. Handling MouseDown directly lets us route by e.button.
            if (e.type == EventType.Repaint)
            {
                var fillColor = isHover ? Color.Lerp(backgroundColor, Color.white, 0.15f) : backgroundColor;

                var prevBackgroundColor = GUI.backgroundColor;
                GUI.backgroundColor = fillColor;
                buttonStyle.Draw(buttonRect, content, isHover, false, false, false);
                GUI.backgroundColor = prevBackgroundColor;
            }

            if (e.type == EventType.MouseDown && isHover)
            {
                if (e.button == 1)
                {
                    ShowContextMenu();
                }
                else if (e.button == 0)
                {
                    RevealGitRoot();
                }

                e.Use();
            }
        }

        private static void ShowContextMenu()
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy path"), false, CopyPath);
            menu.AddItem(new GUIContent("Open in terminal"), false, OpenInTerminal);
            menu.AddItem(new GUIContent("Refresh"), false, Refresh);
            menu.ShowAsContext();
        }

        private static void RevealGitRoot()
        {
            if (string.IsNullOrEmpty(gitInfo.RootPath))
            {
                Debug.LogWarning("[GitWorktreeLabel] git root is unknown, cannot reveal in file manager.");
                return;
            }

            EditorUtility.RevealInFinder(gitInfo.RootPath);
        }

        private static void CopyPath()
        {
            if (string.IsNullOrEmpty(gitInfo.RootPath))
            {
                Debug.LogWarning("[GitWorktreeLabel] git root is unknown, cannot copy path.");
                return;
            }

            EditorGUIUtility.systemCopyBuffer = gitInfo.RootPath;
        }

        private static void OpenInTerminal()
        {
            if (string.IsNullOrEmpty(gitInfo.RootPath))
            {
                Debug.LogWarning("[GitWorktreeLabel] git root is unknown, cannot open terminal.");
                return;
            }

            if (TryStart("wt.exe", $"-d \"{gitInfo.RootPath}\""))
            {
                return;
            }

            TryStart("cmd.exe", $"/K cd /d \"{gitInfo.RootPath}\"");
        }

        private static bool TryStart(string fileName, string arguments)
        {
            try
            {
                Process.Start(new ProcessStartInfo(fileName, arguments)
                {
                    UseShellExecute = true,
                });
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GitWorktreeLabel] Failed to start '{fileName}': {e.Message}");
                return false;
            }
        }
    }
}
