using System;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Rinval.SaveSystem
{
    [CustomEditor(typeof(SaveConfig))]
    public class SaveConfigInspector : Editor
    {
        SerializedProperty _storageMode;
        SerializedProperty _defaultFileName;
        SerializedProperty _encryption;
        SerializedProperty _integrity;
        SerializedProperty _encryptionKey;
        SerializedProperty _prettyPrintJson;
        SerializedProperty _currentSaveVersion;

        bool _showAdvanced;

        void OnEnable()
        {
            _storageMode        = serializedObject.FindProperty(nameof(SaveConfig.storageMode));
            _defaultFileName    = serializedObject.FindProperty(nameof(SaveConfig.defaultFileName));
            _encryption         = serializedObject.FindProperty(nameof(SaveConfig.encryption));
            _integrity          = serializedObject.FindProperty(nameof(SaveConfig.integrity));
            _encryptionKey      = serializedObject.FindProperty(nameof(SaveConfig.encryptionKey));
            _prettyPrintJson    = serializedObject.FindProperty(nameof(SaveConfig.prettyPrintJson));
            _currentSaveVersion = serializedObject.FindProperty(nameof(SaveConfig.currentSaveVersion));
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(4);
            DrawHeader();
            EditorGUILayout.Space(8);

            // Storage
            EditorGUILayout.LabelField("Where saves live", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_storageMode);
            EditorGUILayout.PropertyField(_defaultFileName);
            DrawStorageHint();

            EditorGUILayout.Space(8);

            // Security
            EditorGUILayout.LabelField("Security", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_encryption);
            EditorGUILayout.PropertyField(_integrity);

            // Encryption key only matters when encryption is on.
            if ((EncryptionMode)_encryption.enumValueIndex != EncryptionMode.None)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(_encryptionKey);
                    if (GUILayout.Button("Generate", GUILayout.Width(80)))
                    {
                        if (EditorUtility.DisplayDialog(
                                "Generate new encryption key",
                                "This produces a new random 32-character key.\n\n" +
                                "Any save files written with the OLD key will become unreadable. " +
                                "Continue?",
                                "Generate", "Cancel"))
                        {
                            _encryptionKey.stringValue = GenerateKey();
                        }
                    }
                }
                if (_encryptionKey.stringValue == "RinvalSaveSystemDevKey32CharsLong!")
                {
                    EditorGUILayout.HelpBox(
                        "You're using the bundled DEV key. Click Generate before shipping " +
                        "or any user can decrypt your saves with the same library.",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.Space(8);

            // Format / advanced
            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "Format & Advanced", true);
            if (_showAdvanced)
            {
                EditorGUILayout.PropertyField(_prettyPrintJson);
                EditorGUILayout.PropertyField(_currentSaveVersion);
            }

            EditorGUILayout.Space(12);
            DrawActionButtons();

            serializedObject.ApplyModifiedProperties();
        }

        // ===== UI helpers =====

        void DrawHeader()
        {
            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("Save System Pro - Configuration", EditorStyles.boldLabel);
                EditorGUILayout.LabelField(
                    "Drop this asset in a Resources/ folder named 'SaveConfig' for the runtime to find it. " +
                    "Without one, the system falls back to safe defaults.",
                    EditorStyles.wordWrappedMiniLabel);
            }
        }

        void DrawStorageHint()
        {
            var mode = (StorageMode)_storageMode.enumValueIndex;
            switch (mode)
            {
                case StorageMode.File:
                    EditorGUILayout.HelpBox(
                        "Writes to Application.persistentDataPath. Recommended for most games.\n" +
                        "Atomic write-then-rename and .bak rotation are automatic.",
                        MessageType.None);
                    break;
                case StorageMode.PlayerPrefs:
                    EditorGUILayout.HelpBox(
                        "Writes Base64-encoded blobs to PlayerPrefs. Smaller saves only " +
                        "(iOS truncates >1MB). Best for WebGL and tiny settings files.",
                        MessageType.None);
                    break;
            }
        }

        void DrawActionButtons()
        {
            EditorGUILayout.LabelField("Quick actions", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open Save Inspector"))
                    SaveInspectorWindow.Open();
                if (GUILayout.Button("Reveal Save Folder"))
                    EditorUtility.RevealInFinder(Application.persistentDataPath);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Wipe Active Save"))
                    SaveSystemMenu.ClearActiveSave();
                if (GUILayout.Button("Restore .bak"))
                    SaveSystemMenu.RestoreBackup();
            }
        }

        // ===== Key generation =====

        static string GenerateKey()
        {
            // 32 ASCII printable characters drawn from a CSRNG. Long enough to
            // brute-force-resist; readable in the inspector.
            const string charset = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789!@#$%&*-_+=";
            var sb = new StringBuilder(32);
            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] buf = new byte[4];
                for (int i = 0; i < 32; i++)
                {
                    rng.GetBytes(buf);
                    uint v = BitConverter.ToUInt32(buf, 0);
                    sb.Append(charset[(int)(v % charset.Length)]);
                }
            }
            return sb.ToString();
        }
    }
}
