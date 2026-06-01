using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace QuestAR.EditorTools
{
    /// <summary>
    /// Compila la APK con un solo clic y, opcionalmente, la instala y la lanza en el
    /// Quest conectado por USB. Evita los diálogos manuales de "Build And Run" (y sus
    /// errores típicos: carpeta repetida, nombre de archivo vacío) porque la ruta de
    /// salida ya está fijada aquí: Builds/RealidadAumentada.apk.
    ///
    /// No entra en la build (está en Assets/Editor). Se usa desde el menú
    /// "Tools/QuestAR".
    /// </summary>
    public static class QuestBuilder
    {
        private const string OutputDir = "Builds";
        private const string ApkName = "RealidadAumentada.apk";

        [MenuItem("Tools/QuestAR/Build And Run (Quest)")]
        public static void BuildAndRun() => Build(autoRun: true);

        [MenuItem("Tools/QuestAR/Build APK only")]
        public static void BuildApkOnly() => Build(autoRun: false);

        private static void Build(bool autoRun)
        {
            // 1) Asegurar plataforma Android (no-op si ya lo está).
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[QuestBuilder] Cambiando plataforma a Android...");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            // 2) Escenas activas en Build Settings (al menos Main.unity).
            var enabled = Array.FindAll(EditorBuildSettings.scenes, s => s.enabled);
            if (enabled.Length == 0)
            {
                Debug.LogError("[QuestBuilder] No hay escenas en Build Settings. " +
                               "Abre la escena y usa Tools/QuestAR/Wire Scene.");
                return;
            }
            string[] scenePaths = Array.ConvertAll(enabled, s => s.path);

            // 3) Ruta de salida fija (creamos la carpeta si hace falta).
            Directory.CreateDirectory(OutputDir);
            string outPath = Path.Combine(OutputDir, ApkName);

            var options = new BuildPlayerOptions
            {
                scenes = scenePaths,
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = autoRun ? BuildOptions.AutoRunPlayer : BuildOptions.None,
            };

            Debug.Log($"[QuestBuilder] Compilando APK en '{outPath}' (autoRun={autoRun})...");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[QuestBuilder] OK: build correcta ({summary.totalSize} bytes) en '{summary.outputPath}'." +
                          (autoRun ? " Instalando y lanzando en el visor..." : ""));
            }
            else
            {
                Debug.LogError($"[QuestBuilder] Build FALLIDA: {summary.result}, {summary.totalErrors} errores. " +
                               "Revisa la consola.");
            }
        }
    }
}
