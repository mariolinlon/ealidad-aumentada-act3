using System.Collections;
using UnityEngine;
using Meta.XR.MRUtilityKit;

namespace QuestAR
{
    /// <summary>
    /// Coloca el contenedor de la experiencia DELANTE del usuario y, si MR Utility
    /// Kit (MRUK) está disponible, lo posa sobre la superficie real (mesa o suelo)
    /// que haya justo debajo de ese punto. Así los dos cubos aparecen siempre al
    /// alcance de la mano y mirando al usuario, en lugar de "teletransportarse" a
    /// una mesa cualquiera de la sala (que podía quedar detrás de una pared).
    ///
    /// El punto se calcula respecto a la cámara (la cabeza), por lo que funciona sin
    /// importar dónde quedó el origen de seguimiento al arrancar. Además, el usuario
    /// puede volver a invocar el contenido frente a él pulsando el botón principal
    /// del mando (A/X), por si arranca mirando hacia otro lado.
    ///
    /// Si MRUK no está en la escena (p. ej. al darle a Play en el editor sin sala
    /// escaneada), se coloca igualmente delante de la cámara, de modo que el
    /// proyecto sigue siendo probable sin gafas.
    /// </summary>
    public class SurfaceAnchorPlacer : MonoBehaviour
    {
        [Header("Colocación delante del usuario")]
        [Tooltip("Distancia (m) por delante del usuario a la que aparece el contenido.")]
        [SerializeField] private float forwardDistance = 0.5f;
        [Tooltip("Cuánto por debajo de los ojos se coloca cuando NO hay superficie real " +
                 "debajo (altura cómoda para las manos).")]
        [SerializeField] private float dropBelowEyes = 0.45f;
        [Tooltip("Metros que se eleva el contenedor sobre la superficie real detectada.")]
        [SerializeField] private float heightOffset = 0f;
        [Tooltip("Intentar posar el contenido sobre la superficie real (mesa/suelo) que haya debajo.")]
        [SerializeField] private bool snapToSurface = true;
        [Tooltip("Girar el contenido para que mire al usuario.")]
        [SerializeField] private bool faceUser = true;
        [Tooltip("Permite volver a colocar el contenido delante de ti con el botón principal del mando (A/X).")]
        [SerializeField] private bool allowResummon = true;

        private void Start()
        {
            if (MRUK.Instance == null)
            {
                Debug.Log("[SurfaceAnchorPlacer] MRUK no presente; coloco el contenido delante de la cámara.");
                StartCoroutine(PlaceAfterFewFrames());
                return;
            }

            // Cuando MRUK termina de cargar la sala, el seguimiento de cabeza ya es
            // fiable. El callback se ejecuta también al instante si ya estaba lista.
            MRUK.Instance.RegisterSceneLoadedCallback(() => StartCoroutine(PlaceAfterFewFrames()));
        }

        private void Update()
        {
            // Red de seguridad: re-invocar el contenido justo delante del usuario.
            // Button.One = A (mando derecho), Button.Three = X (mando izquierdo).
            if (allowResummon &&
                (OVRInput.GetDown(OVRInput.Button.One) || OVRInput.GetDown(OVRInput.Button.Three)))
            {
                PlaceInFrontOfUser();
            }
        }

        private IEnumerator PlaceAfterFewFrames()
        {
            // Unos frames de cortesía para que el head-pose del visor se estabilice
            // antes de leer la posición de la cámara.
            for (int i = 0; i < 5; i++) yield return null;
            PlaceInFrontOfUser();
        }

        private void PlaceInFrontOfUser()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[SurfaceAnchorPlacer] No hay Camera.main; mantengo la posición por defecto.");
                return;
            }

            // 1) Punto delante del usuario, a una altura cómoda para las manos.
            Vector3 eyes = cam.transform.position;
            Vector3 forward = cam.transform.forward;
            forward.y = 0f; // proyectamos al plano horizontal
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 target = eyes + forward * forwardDistance;
            target.y = eyes.y - dropBelowEyes;

            // 2) Si hay sala MRUK, posamos el contenido sobre la superficie REAL que
            //    haya justo debajo de ese punto (mesa, suelo...). Esto es la
            //    integración con el espacio físico: detectamos una superficie real.
            if (snapToSurface && MRUK.Instance != null)
            {
                var room = MRUK.Instance.GetCurrentRoom();
                if (room != null)
                {
                    var origin = new Vector3(target.x, eyes.y + 0.3f, target.z);
                    var ray = new Ray(origin, Vector3.down);
                    if (room.Raycast(ray, 4f, out RaycastHit hit, out MRUKAnchor anchor))
                    {
                        target.y = hit.point.y + heightOffset;
                        string label = anchor != null ? anchor.Label.ToString() : "superficie";
                        Debug.Log($"[SurfaceAnchorPlacer] Posado sobre '{label}' real en {hit.point}.");
                    }
                    else
                    {
                        Debug.Log("[SurfaceAnchorPlacer] No hay superficie real bajo el punto; uso altura cómoda de manos.");
                    }
                }
                else
                {
                    Debug.LogWarning("[SurfaceAnchorPlacer] No hay sala MRUK todavía; uso altura cómoda de manos.");
                }
            }

            transform.position = target;

            // 3) Orientar el contenido hacia el usuario (solo giro horizontal, para
            //    no inclinar los cubos).
            if (faceUser)
            {
                Vector3 toCam = eyes - transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 1e-4f)
                    transform.rotation = Quaternion.LookRotation(toCam, Vector3.up);
            }

            Debug.Log($"[SurfaceAnchorPlacer] Contenido colocado delante del usuario en {transform.position}.");
        }
    }
}
