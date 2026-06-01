using UnityEngine;

namespace QuestAR
{
    /// <summary>
    /// Efecto de recompensa al activar ambos pulsadores: lanza un sistema de
    /// partículas, hace aparecer un objeto que sube y gira, y reproduce un
    /// sonido de éxito. Todo sin assets externos.
    /// Conectar <see cref="Celebrate"/> a DualTriggerManager.OnBothActivated.
    /// </summary>
    public class CelebrationController : MonoBehaviour
    {
        [Header("Referencias en la escena")]
        [SerializeField] private ParticleSystem burst;
        [Tooltip("Objeto (primitiva) que aparece como recompensa. Empieza oculto.")]
        [SerializeField] private Transform reward;

        [Header("Animación de la recompensa")]
        [SerializeField] private float riseHeight = 0.25f;
        [SerializeField] private float riseSpeed = 4f;
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField] private float visibleSeconds = 3f;

        [Header("Sonido de éxito (generado por código)")]
        [SerializeField] private float successFrequency = 523.25f; // Do5
        [SerializeField] private float successDuration = 0.45f;

        private AudioSource _audio;
        private AudioClip _success;
        private Vector3 _rewardStartLocal;
        private Vector3 _rewardTopLocal;
        private float _hideAt = -1f;

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            _success = ProceduralTone.Create(successFrequency, successDuration);

            // Garantiza que el burst sea un disparo único y no se vea hasta Celebrate().
            if (burst != null)
            {
                var main = burst.main;
                main.loop = false;
                main.playOnAwake = false;
                main.duration = 1.5f;
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (reward != null)
            {
                _rewardStartLocal = reward.localPosition;
                _rewardTopLocal = _rewardStartLocal + Vector3.up * riseHeight;
                reward.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (reward == null || !reward.gameObject.activeSelf) return;

            reward.localPosition = Vector3.Lerp(reward.localPosition, _rewardTopLocal, Time.deltaTime * riseSpeed);
            reward.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);

            if (Time.time >= _hideAt)
                reward.gameObject.SetActive(false);
        }

        /// <summary>Dispara la celebración. Llamar desde OnBothActivated.</summary>
        public void Celebrate()
        {
            if (burst != null) burst.Play();
            if (_success != null) _audio.PlayOneShot(_success);

            if (reward != null)
            {
                reward.localPosition = _rewardStartLocal;
                reward.gameObject.SetActive(true);
                _hideAt = Time.time + visibleSeconds;
            }
        }
    }
}
