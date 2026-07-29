// Vendored minimal reflection shim, adapted in spirit from
// https://github.com/marijnz/unity-toolbar-extender (MIT).
// Targets Unity's VisualElement-based main toolbar (2021.1+).
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GitWorktreeLabel.ToolbarExtender
{
    internal static class ToolbarCallback
    {
        private static readonly Type ToolbarType = typeof(Editor).Assembly.GetType("UnityEditor.Toolbar");
        private static ScriptableObject currentToolbar;

        public static event Action OnToolbarGUILeft;
        public static event Action OnToolbarGUIRight;

        static ToolbarCallback()
        {
            EditorApplication.update -= OnUpdate;
            EditorApplication.update += OnUpdate;
        }

        private static void OnUpdate()
        {
            if (currentToolbar != null || ToolbarType == null)
            {
                return;
            }

            var toolbars = Resources.FindObjectsOfTypeAll(ToolbarType);
            if (toolbars.Length == 0)
            {
                return;
            }

            currentToolbar = (ScriptableObject)toolbars[0];

            var rootField = ToolbarType.GetField("m_Root", BindingFlags.NonPublic | BindingFlags.Instance);
            if (rootField == null || !(rootField.GetValue(currentToolbar) is VisualElement root))
            {
                return;
            }

            RegisterZone(root, "ToolbarZoneLeftAlign", () => OnToolbarGUILeft?.Invoke());
            RegisterZone(root, "ToolbarZoneRightAlign", () => OnToolbarGUIRight?.Invoke());
        }

        private static void RegisterZone(VisualElement root, string zoneName, Action onGUI)
        {
            var zone = root.Q(zoneName);
            if (zone == null)
            {
                return;
            }

            var container = new IMGUIContainer(() =>
            {
                GUILayout.BeginHorizontal();
                onGUI();
                GUILayout.EndHorizontal();
            })
            {
                style = { flexGrow = 1 }
            };
            zone.Add(container);
        }
    }
}
