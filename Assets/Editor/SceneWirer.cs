using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace QuestAR.EditorTools
{
    /// <summary>
    /// Herramienta de editor (no entra en la build) que deja la escena lista de un
    /// solo paso: añade los componentes que faltan (PokeDetector en cada botón y
    /// SurfaceAnchorPlacer en el contenedor), cablea las referencias internas (los
    /// dos botones del DualTriggerManager, el burst y la recompensa del
    /// CelebrationController), conecta el evento OnBothActivated -> Celebrate y
    /// registra la escena en Build Settings. Se ejecuta desde "Tools/QuestAR/Wire
    /// Scene" o automáticamente tras recargar scripts si detecta algo sin cablear.
    /// </summary>
    public static class SceneWirer
    {
        private const string ScenePathFallback = "Assets/Scenes/Main.unity";

        // Se autoejecuta tras recargar scripts. Sondea unos cuantos frames hasta que
        // la escena esté disponible (tras un domain reload no lo está al instante) y
        // solo cablea si aún hace falta.
        private static int _ticks;

        [InitializeOnLoadMethod]
        private static void AutoWireOnce()
        {
            Debug.Log("[SceneWirer] AutoWire programado tras recarga de scripts.");
            _ticks = 0;
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (Application.isPlaying) { EditorApplication.update -= Poll; return; }

            var managersGo = GameObject.Find("Managers");
            if (managersGo != null)
            {
                EditorApplication.update -= Poll;
                if (NeedsWiring(managersGo)) Wire();
                else Debug.Log("[SceneWirer] Nada que cablear (ya estaba hecho).");
                return;
            }

            if (++_ticks > 120) // ~unos segundos
            {
                EditorApplication.update -= Poll;
                Debug.LogWarning("[SceneWirer] No encontré 'Managers' tras esperar; usa Tools/QuestAR/Wire Scene manualmente.");
            }
        }

        // True si falta algún componente, referencia o el registro en Build Settings.
        private static bool NeedsWiring(GameObject managersGo)
        {
            var experienceGo = GameObject.Find("Experience");
            if (experienceGo == null) return false;

            var mgr = managersGo.GetComponent<DualTriggerManager>();
            if (mgr == null) return false;
            if (new SerializedObject(mgr).FindProperty("buttonA").objectReferenceValue == null) return true;

            if (experienceGo.GetComponent<SurfaceAnchorPlacer>() == null) return true;
            var a = experienceGo.transform.Find("ButtonA");
            var b = experienceGo.transform.Find("ButtonB");
            if (a != null && a.GetComponent<PokeDetector>() == null) return true;
            if (b != null && b.GetComponent<PokeDetector>() == null) return true;

            string path = managersGo.scene.path;
            if (!string.IsNullOrEmpty(path) &&
                Array.FindIndex(EditorBuildSettings.scenes, s => s.path == path) < 0) return true;

            return false;
        }

        [MenuItem("Tools/QuestAR/Wire Scene")]
        public static void Wire()
        {
            var experienceGo = GameObject.Find("Experience");
            var managersGo = GameObject.Find("Managers");
            if (experienceGo == null || managersGo == null)
            {
                Debug.LogError("[SceneWirer] No encuentro 'Experience' o 'Managers' en la escena.");
                return;
            }

            var experience = experienceGo.transform;
            var buttonAGo = experience.Find("ButtonA")?.gameObject;
            var buttonBGo = experience.Find("ButtonB")?.gameObject;
            var burst = experience.Find("Burst")?.GetComponent<ParticleSystem>();
            var reward = experience.Find("Reward");

            var manager = managersGo.GetComponent<DualTriggerManager>();
            var celebration = managersGo.GetComponent<CelebrationController>();

            if (buttonAGo == null || buttonBGo == null || burst == null || reward == null ||
                manager == null || celebration == null)
            {
                Debug.LogError($"[SceneWirer] Falta alguna referencia. A={buttonAGo} B={buttonBGo} " +
                               $"burst={burst} reward={reward} manager={manager} celebration={celebration}");
                return;
            }

            // 1) Componentes que faltan (idempotente): anclaje a superficie y detección de toque.
            EnsureComponent<SurfaceAnchorPlacer>(experienceGo);
            EnsureComponent<PokeDetector>(buttonAGo);
            EnsureComponent<PokeDetector>(buttonBGo);

            var buttonA = buttonAGo.GetComponent<InteractableButton>();
            var buttonB = buttonBGo.GetComponent<InteractableButton>();

            // 2) Referencias del manager y del efecto de celebración.
            var mgrSo = new SerializedObject(manager);
            mgrSo.FindProperty("buttonA").objectReferenceValue = buttonA;
            mgrSo.FindProperty("buttonB").objectReferenceValue = buttonB;
            mgrSo.ApplyModifiedProperties();

            var celSo = new SerializedObject(celebration);
            celSo.FindProperty("burst").objectReferenceValue = burst;
            celSo.FindProperty("reward").objectReferenceValue = reward;
            celSo.ApplyModifiedProperties();

            // 3) Evento OnBothActivated -> Celebrate, de forma idempotente.
            int count = manager.OnBothActivated.GetPersistentEventCount();
            for (int i = count - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(manager.OnBothActivated, i);
            UnityEventTools.AddPersistentListener(manager.OnBothActivated, celebration.Celebrate);

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(celebration);

            var scene = managersGo.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 4) Registrar la escena en Build Settings (idempotente).
            EnsureInBuildSettings(string.IsNullOrEmpty(scene.path) ? ScenePathFallback : scene.path);

            Debug.Log("[SceneWirer] OK: componentes, referencias, evento y Build Settings listos; escena guardada.");
        }

        private static void EnsureComponent<T>(GameObject go) where T : Component
        {
            if (go.GetComponent<T>() == null)
            {
                go.AddComponent<T>();
                EditorUtility.SetDirty(go);
                Debug.Log($"[SceneWirer] Añadido {typeof(T).Name} a '{go.name}'.");
            }
        }

        private static void EnsureInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == scenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[SceneWirer] Escena añadida a Build Settings: {scenePath}");
        }
    }
}
