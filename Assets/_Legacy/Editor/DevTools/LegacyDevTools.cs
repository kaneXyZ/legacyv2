#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Legacy.Client.Config;

namespace Legacy.EditorTools
{
    public class LegacyDevTools : EditorWindow
    {
        private NetworkSettings networkSettings;
        private Color originalBackgroundColor;

        private int major = 0;
        private int minor = 1;
        private int patch = 0;
        private string buildSuffix = "-client-alpha";

        [MenuItem("DevTools/Legacy Dev Tools")]
        public static void ShowWindow()
        {
            GetWindow<LegacyDevTools>("Legacy Dev Tools");
        }

        private void OnEnable()
        {
            originalBackgroundColor = GUI.backgroundColor;
            TryAutoFindNetworkSettings();
            ParseCurrentVersion(PlayerSettings.bundleVersion);
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            GUILayout.Label("Legacy Dev Tools", EditorStyles.boldLabel);
            GUILayout.Space(8);

            DrawNetworkSection();

            GUILayout.Space(20);
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            GUILayout.Space(8);
            DrawBuildManagerSection();
        }

        private void TryAutoFindNetworkSettings()
        {
            if (networkSettings != null)
                return;

            string[] guids = AssetDatabase.FindAssets("t:NetworkSettings");
            if (guids.Length == 0)
                return;

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            networkSettings = AssetDatabase.LoadAssetAtPath<NetworkSettings>(path);
        }

        private void DrawNetworkSection()
        {
            GUILayout.Label("Entorno de Red", EditorStyles.boldLabel);

            networkSettings = (NetworkSettings)EditorGUILayout.ObjectField(
                "NetworkSettings Asset",
                networkSettings,
                typeof(NetworkSettings),
                false
            );

            if (networkSettings == null)
            {
                EditorGUILayout.HelpBox(
                    "Asigna tu asset NetworkSettings para ver o cambiar la configuración.",
                    MessageType.Warning
                );
                return;
            }

            GUILayout.Space(6);

            bool isProduction = networkSettings.IsProduction;

            GUI.backgroundColor = isProduction ? new Color(0.85f, 0.3f, 0.3f) : new Color(0.3f, 0.8f, 0.3f);
            string envLabel = isProduction ? "PRODUCCIÓN" : "DESARROLLO LOCAL";

            if (GUILayout.Button(envLabel, GUILayout.Height(30)))
            {
                Undo.RecordObject(networkSettings, "Toggle Network Environment");
                networkSettings.SetForceProductionInEditor(!networkSettings.ForceProductionInEditor);
                EditorUtility.SetDirty(networkSettings);
                AssetDatabase.SaveAssets();
            }

            GUI.backgroundColor = originalBackgroundColor;

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Master Server URL", networkSettings.MasterServerBaseUrl);
            EditorGUILayout.LabelField("Auth Endpoint", networkSettings.AuthEndpoint);
            EditorGUILayout.LabelField("Join Ticket Endpoint", networkSettings.JoinTicketEndpoint);
            EditorGUILayout.LabelField("Server List Endpoint", networkSettings.ServerListEndpoint);
        }

        private void DrawBuildManagerSection()
        {
            GUILayout.Label("Sistema de Versionado", EditorStyles.boldLabel);

            if (GUILayout.Button("Leer versión de PlayerSettings"))
            {
                ParseCurrentVersion(PlayerSettings.bundleVersion);
            }

            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("MAJOR +1.0.0"))
            {
                major++;
                minor = 0;
                patch = 0;
            }

            if (GUILayout.Button("MINOR +0.1.0"))
            {
                minor++;
                patch = 0;
            }

            if (GUILayout.Button("PATCH +0.0.1"))
            {
                patch++;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            major = Mathf.Max(0, EditorGUILayout.IntField("Major", major));
            minor = Mathf.Max(0, EditorGUILayout.IntField("Minor", minor));
            patch = Mathf.Max(0, EditorGUILayout.IntField("Patch", patch));

            buildSuffix = EditorGUILayout.TextField("Sufijo", buildSuffix);

            string baseVersion = $"{major}.{minor}.{patch}";
            string gitHash = GetGitHash();

            EditorGUILayout.HelpBox(
                $"Preview: v{baseVersion} (build {gitHash}{buildSuffix})",
                MessageType.Info
            );

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.2f);
            if (GUILayout.Button("🔥 Hornear versión y aplicar 🔥", GUILayout.Height(35)))
            {
                BakeVersion(baseVersion);
            }
            GUI.backgroundColor = originalBackgroundColor;
        }

        private void BakeVersion(string newBaseVersion)
        {
            PlayerSettings.bundleVersion = newBaseVersion;

            string hash = GetGitHash();
            string fullVersionString = $"v{newBaseVersion} (build {hash}{buildSuffix})";

            string resourcesFolder = Path.Combine(Application.dataPath, "Resources");
            if (!Directory.Exists(resourcesFolder))
            {
                Directory.CreateDirectory(resourcesFolder);
            }

            string versionFilePath = Path.Combine(resourcesFolder, "ClientVersion.txt");
            File.WriteAllText(versionFilePath, fullVersionString);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            UnityEngine.Debug.Log($"✅ Legacy actualizado a la versión {fullVersionString}");
            EditorUtility.DisplayDialog("Versión aplicada", $"Nueva versión:\n{fullVersionString}", "OK");
        }

        private void ParseCurrentVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
                return;

            string clean = version.Trim();

            if (clean.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(1);

            string[] parts = clean.Split('.');
            if (parts.Length >= 1) int.TryParse(ExtractNumericPrefix(parts[0]), out major);
            if (parts.Length >= 2) int.TryParse(ExtractNumericPrefix(parts[1]), out minor);
            if (parts.Length >= 3) int.TryParse(ExtractNumericPrefix(parts[2]), out patch);
        }

        private string ExtractNumericPrefix(string input)
        {
            if (string.IsNullOrEmpty(input))
                return "0";

            int length = 0;
            while (length < input.Length && char.IsDigit(input[length]))
                length++;

            return length > 0 ? input.Substring(0, length) : "0";
        }

        private string GetGitHash()
        {
            try
            {
                using Process process = new Process();
                process.StartInfo.FileName = "git";
                process.StartInfo.Arguments = "rev-parse --short=7 HEAD";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();
                string output = process.StandardOutput.ReadToEnd().Trim();
                string error = process.StandardError.ReadToEnd().Trim();
                process.WaitForExit();

                if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                    return output;

                UnityEngine.Debug.LogWarning($"No se pudo obtener Git hash: {error}");
                return "local";
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"Git no disponible: {ex.Message}");
                return "nohash";
            }
        }
    }
}
#endif