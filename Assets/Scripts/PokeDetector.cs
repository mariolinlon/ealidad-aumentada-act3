using System.Collections.Generic;
using UnityEngine;

namespace QuestAR
{
    /// <summary>
    /// Detección de "toque" por proximidad, sin depender del Interaction SDK de
    /// Meta: cada frame mide la distancia entre este objeto y unos transforms
    /// "punteros" (las manos y/o los mandos del rig). Cuando un puntero entra en el
    /// radio de toque, llama a <see cref="InteractableButton.Press"/>. Funciona
    /// igual con manos que con mandos y es sencillo de explicar.
    /// </summary>
    [RequireComponent(typeof(InteractableButton))]
    public class PokeDetector : MonoBehaviour
    {
        [Header("Punteros")]
        [Tooltip("Transforms que cuentan como 'dedo/mando'. Si se deja vacío, se " +
                 "buscan automáticamente por nombre al iniciar (ver 'Auto Find Keywords').")]
        [SerializeField] private Transform[] pokers;
        [Tooltip("Nombres (o parte de ellos) que se buscan en la escena cuando la " +
                 "lista de punteros está vacía. Las anclas de mano/mando del rig de Meta encajan aquí.")]
        [SerializeField] private string[] autoFindKeywords =
            { "HandAnchor", "ControllerAnchor", "IndexTip" };

        [Header("Ajustes de toque")]
        [Tooltip("Distancia (m) a la que se considera que un puntero toca el objeto.")]
        [SerializeField] private float touchRadius = 0.10f;
        [Tooltip("Segundos mínimos entre dos toques del mismo objeto.")]
        [SerializeField] private float rearmSeconds = 0.6f;

        private InteractableButton _button;
        private readonly List<Transform> _pokers = new();
        private float _nextAllowedPress;
        private bool _inside;

        private void Awake() => _button = GetComponent<InteractableButton>();

        private void Start()
        {
            if (pokers != null && pokers.Length > 0)
            {
                foreach (var p in pokers)
                    if (p != null) _pokers.Add(p);
            }
            else
            {
                AutoFindPokers();
            }

            if (_pokers.Count == 0)
                Debug.LogWarning($"[PokeDetector] '{name}' no tiene punteros; no detectará toques. " +
                                 "Arrastra las manos/mandos a 'Pokers' o revisa 'Auto Find Keywords'.");
        }

        // Recorre los transforms de la escena una sola vez y guarda los que encajan.
        private void AutoFindPokers()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                foreach (var key in autoFindKeywords)
                {
                    if (!string.IsNullOrEmpty(key) && t.name.Contains(key))
                    {
                        _pokers.Add(t);
                        break;
                    }
                }
            }
        }

        private void Update()
        {
            if (_pokers.Count == 0) return;

            // Distancia (al cuadrado) al puntero más cercano.
            float minSqr = float.MaxValue;
            Vector3 here = transform.position;
            for (int i = 0; i < _pokers.Count; i++)
            {
                var p = _pokers[i];
                if (p == null) continue;
                float d = (p.position - here).sqrMagnitude;
                if (d < minSqr) minSqr = d;
            }

            float enter2 = touchRadius * touchRadius;
            float exit2 = (touchRadius * 1.3f) * (touchRadius * 1.3f); // histéresis

            if (!_inside)
            {
                // Flanco de entrada: dispara una sola vez y respeta el cooldown.
                if (minSqr <= enter2)
                {
                    _inside = true;
                    if (Time.time >= _nextAllowedPress)
                    {
                        _button.Press();
                        _nextAllowedPress = Time.time + rearmSeconds;
                    }
                }
            }
            else
            {
                // No re-armamos hasta que el puntero sale del radio ampliado, para
                // evitar parpadeos cuando se queda justo en el borde.
                if (minSqr > exit2) _inside = false;
            }
        }
    }
}
