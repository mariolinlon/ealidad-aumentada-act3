using UnityEngine;
using UnityEngine.Events;

namespace QuestAR
{
    /// <summary>
    /// Lógica central de la mecánica: si los dos pulsadores se activan dentro de
    /// una ventana de tiempo (por defecto 3 s), dispara <see cref="OnBothActivated"/>.
    /// Se suscribe por código a los eventos de los botones (no hace falta cablearlo
    /// en el Inspector), así que solo hay que asignarle las dos referencias.
    /// </summary>
    public class DualTriggerManager : MonoBehaviour
    {
        [Header("Pulsadores")]
        [SerializeField] private InteractableButton buttonA;
        [SerializeField] private InteractableButton buttonB;

        [Header("Tiempos")]
        [Tooltip("Segundos máximos entre pulsar un botón y el otro para que cuente.")]
        [SerializeField] private float windowSeconds = 3f;
        [Tooltip("Bloqueo tras disparar el evento, para poder repetir la experiencia.")]
        [SerializeField] private float cooldownSeconds = 2f;

        [Header("Evento de éxito")]
        [Tooltip("Conectar aquí, desde el Inspector, el método Celebrate() del efecto.")]
        public UnityEvent OnBothActivated;

        private float _lastPressA = float.NegativeInfinity;
        private float _lastPressB = float.NegativeInfinity;
        private float _lastFire = float.NegativeInfinity;

        private void OnEnable()
        {
            if (buttonA != null) buttonA.OnPressed.AddListener(NotifyButtonA);
            if (buttonB != null) buttonB.OnPressed.AddListener(NotifyButtonB);
        }

        private void OnDisable()
        {
            if (buttonA != null) buttonA.OnPressed.RemoveListener(NotifyButtonA);
            if (buttonB != null) buttonB.OnPressed.RemoveListener(NotifyButtonB);
        }

        private void Update()
        {
            // Cuando un botón lleva activo más que la ventana sin completarse la
            // combinación, se "apaga" para que su luz refleje que ya no cuenta.
            if (buttonA != null && buttonA.IsActive && Time.time - _lastPressA > windowSeconds)
                buttonA.ResetState();
            if (buttonB != null && buttonB.IsActive && Time.time - _lastPressB > windowSeconds)
                buttonB.ResetState();
        }

        public void NotifyButtonA()
        {
            _lastPressA = Time.time;
            TryFire();
        }

        public void NotifyButtonB()
        {
            _lastPressB = Time.time;
            TryFire();
        }

        private void TryFire()
        {
            // Respeta el cooldown para no encadenar disparos.
            if (Time.time - _lastFire < cooldownSeconds) return;

            bool bothPressed = !float.IsNegativeInfinity(_lastPressA) && !float.IsNegativeInfinity(_lastPressB);
            bool withinWindow = Mathf.Abs(_lastPressA - _lastPressB) <= windowSeconds;

            if (bothPressed && withinWindow)
            {
                _lastFire = Time.time;
                OnBothActivated?.Invoke();

                // Reinicia para exigir dos pulsaciones nuevas la próxima vez.
                _lastPressA = float.NegativeInfinity;
                _lastPressB = float.NegativeInfinity;
                if (buttonA != null) buttonA.ResetState();
                if (buttonB != null) buttonB.ResetState();
            }
        }
    }
}
