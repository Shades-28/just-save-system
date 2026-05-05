using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Rinval.SaveSystem
{
    /// <summary>
    /// PlayerPrefs-style inspector for save files. Decrypts on open, lets you
    /// view/edit/delete keys, refresh, and reveal the file on disk.
    /// </summary>
    public class SaveInspectorWindow : EditorWindow
    {
        const string Title = "Save Inspector";

        string _fileName;
        SaveData _data;
        Vector2 _scroll;
        string _filter = "";
        Dictionary<string, bool> _expanded = new Dictionary<string, bool>();
        Dictionary<string, string> _editBuffer = new Dictionary<string, string>();
        bool _showRawJson;

        static SaveInspectorWindow _open;

        public static void Open()
        {
            var w = GetWindow<SaveInspectorWindow>(false, Title, true);
            w.minSize = new Vector2(500, 360);
            w._fileName = SaveSystem.DefaultFile;
            w.Refresh();
            w.Show();
            _open = w;
        }

        public static void RefreshIfOpen()
        {
            if (_open != null) _open.Refresh();
        }

        void OnEnable() { _open = this; }
        void OnDisable() { if (_open == this) _open = null; }

        void Refresh()
        {
            SaveManager.DropCache();
            _data = SaveManager.Load(_fileName);
            _editBuffer.Clear();
            Repaint();
        }

        void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space(4);
            DrawFileInfo();
            EditorGUILayout.Space(6);
            DrawEntries();
            EditorGUILayout.Space(4);
            DrawFooter();
        }

        void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70))) Refresh();
                if (GUILayout.Button("Reveal File", EditorStyles.toolbarButton, GUILayout.Width(85))) SaveSystemMenu.RevealActiveSave();

                GUILayout.FlexibleSpace();

                _showRawJson = GUILayout.Toggle(_showRawJson, "Raw JSON", EditorStyles.toolbarButton, GUILayout.Width(80));

                GUILayout.Space(8);
                GUILayout.Label("Filter", GUILayout.Width(40));
                _filter = GUILayout.TextField(_filter ?? "", EditorStyles.toolbarSearchField, GUILayout.Width(180));
            }
        }

        void DrawFileInfo()
        {
            string path = SaveSystem.ResolvePath(_fileName);
            bool exists = File.Exists(path);
            long fileSize = exists ? new FileInfo(path).Length : 0;
            int entryCount = _data?.entries?.Count ?? 0;

            EditorGUILayout.HelpBox(
                $"File: {_fileName}\n" +
                $"Path: {path}\n" +
                $"Status: {(exists ? $"{fileSize:N0} bytes on disk" : "not yet written")}  |  " +
                $"Entries: {entryCount}  |  " +
                $"Version: {_data?.version}  |  " +
                $"Encrypted: {SaveConfig.Instance.encryptionEnabled}  |  " +
                $"Checksum: {SaveConfig.Instance.checksumEnabled}",
                MessageType.None);
        }

        void DrawEntries()
        {
            if (_showRawJson)
            {
                DrawRawJson();
                return;
            }

            if (_data == null || _data.entries == null || _data.entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No saved keys yet.\n\nWrite something with SaveSystem.Save(\"key\", value) and click Refresh.", MessageType.Info);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            string filter = (_filter ?? "").Trim();
            var sortedKeys = new List<string>(_data.entries.Keys);
            sortedKeys.Sort();

            foreach (var key in sortedKeys)
            {
                if (!string.IsNullOrEmpty(filter) && key.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                DrawEntry(key, _data.entries[key]);
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawEntry(string key, string value)
        {
            if (!_expanded.TryGetValue(key, out var expanded)) expanded = false;
            if (!_editBuffer.TryGetValue(key, out var buf)) buf = value;

            using (new EditorGUILayout.VerticalScope("box"))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    expanded = EditorGUILayout.Foldout(expanded, key, true, EditorStyles.foldout);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(PreviewSummary(value), EditorStyles.miniLabel, GUILayout.MaxWidth(280));

                    if (GUILayout.Button("Copy", EditorStyles.miniButton, GUILayout.Width(50)))
                        EditorGUIUtility.systemCopyBuffer = value ?? "";

                    if (GUILayout.Button("Delete", EditorStyles.miniButton, GUILayout.Width(60)))
                    {
                        if (EditorUtility.DisplayDialog("Delete key", $"Delete \"{key}\"?", "Delete", "Cancel"))
                        {
                            SaveSystem.Delete(key, _fileName);
                            Refresh();
                            return;
                        }
                    }
                }

                if (expanded)
                {
                    EditorGUILayout.LabelField("Value (decrypted JSON):", EditorStyles.miniBoldLabel);
                    buf = EditorGUILayout.TextArea(buf ?? "", GUILayout.MinHeight(60));

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.FlexibleSpace();
                        GUI.enabled = buf != value;
                        if (GUILayout.Button("Save Edit", GUILayout.Width(90)))
                        {
                            _data.Set(key, buf);
                            SaveManager.Save(_fileName, _data);
                            Refresh();
                            return;
                        }
                        GUI.enabled = true;
                        if (GUILayout.Button("Revert", GUILayout.Width(70)))
                        {
                            buf = value;
                        }
                    }
                }
            }

            _expanded[key] = expanded;
            _editBuffer[key] = buf;
        }

        void DrawRawJson()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"version\": {_data?.version ?? 0},");
            sb.AppendLine($"  \"timestamp\": {_data?.timestamp ?? 0},");
            sb.AppendLine("  \"entries\": {");
            if (_data?.entries != null)
            {
                int i = 0; int total = _data.entries.Count;
                foreach (var kv in _data.entries)
                {
                    sb.Append($"    \"{kv.Key}\": {kv.Value}");
                    sb.AppendLine(++i < total ? "," : "");
                }
            }
            sb.AppendLine("  }");
            sb.AppendLine("}");
            EditorGUILayout.TextArea(sb.ToString(), GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }

        void DrawFooter()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clear This File")) SaveSystemMenu.ClearActiveSave();
                if (GUILayout.Button("Corrupt (test)")) SaveSystemMenu.CorruptActiveSave();
                if (GUILayout.Button("Restore .bak")) SaveSystemMenu.RestoreBackup();
                GUILayout.FlexibleSpace();
                GUILayout.Label($"persistentDataPath: {Application.persistentDataPath}", EditorStyles.miniLabel);
            }
        }

        static string PreviewSummary(string value)
        {
            if (string.IsNullOrEmpty(value)) return "(empty)";
            if (value.Length <= 60) return value;
            return value.Substring(0, 57) + "...";
        }
    }
}
