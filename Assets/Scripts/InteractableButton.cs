using UnityEngine;
using UnityEngine.Events;

namespace QuestAR
{
    /// <summary>
    /// Representa uno de los dos objetos interactivos (un "pulsador").
    /// Su método público <see cref="Press"/> se conecta desde el Inspector al
    /// evento de selección del Building Block de interacción de Meta
    /// (p. ej. el "WhenSelect" del Poke Interaction).
    /// No depende del SDK de Meta, así que compila desde el primer momento.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class InteractableButton : MonoBehaviour
    {
        [Header("Colores de feedback")]
        [SerializeField] private Color idleColor = new Color(0.20f, 0.45f, 1f);   // azul en reposo
        [SerializeField] private Color activeColor = new Color(0.25f, 1f, 0.35f); // verde al pulsar
        [SerializeField] private float emissionIntensity = 1.5f;

        [Header("Animación de pulsación")]
        [SerializeField] private float pressScalePunch = 0.15f; // "rebote" al pulsar (15%)
        [SerializeField] private float returnSpeed = 8f;

        [Header("Sonido (generado por código, sin assets)")]
        [SerializeField] private float beepFrequency = 880f;
        [SerializeField] private float beepDuration = 0.12f;

        [Header("Evento")]
        [Tooltip("Se dispara cada vez que se pulsa el objeto.")]
        public UnityEvent OnPressed;

        /// <summary>True desde que se pulsa hasta que el manager lo reinicia.</summary>
        public bool IsActive { get; private set; }

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseScale;
        private AudioSource _audio;
        private AudioClip _beep;

        // IDs de propiedades de shader (Built-in usa _Color; URP usa _BaseColor).
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
            _baseScale = transform.localScale;
            ApplyColor(idleColor, 0f);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f; // 3D: el sonido se oye desde la posición del objeto
            _beep = ProceduralTone.Create(beepFrequency, beepDuration);
        }

        private void Update()
        {
            // Devuelve la escala a su tamaño original de forma suave tras el "rebote".
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Time.deltaTime * returnSpeed);
        }

        /// <summary>Activa el pulsador. Llamar desde el evento del Building Block o desde código.</summary>
        public void Press()
        {
            IsActive = true;
            ApplyColor(activeColor, emissionIntensity);
            transform.localScale = _baseScale * (1f + pressScalePunch);
            if (_beep != null) _audio.PlayOneShot(_beep);
            OnPressed?.Invoke();
        }

        /// <summary>El manager lo llama cuando expira la ventana de tiempo sin completarse la combinación.</summary>
        public void ResetState()
        {
            IsActive = false;
            ApplyColor(idleColor, 0f);
        }

        private void ApplyColor(Color c, float emission)
        {
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorId, c);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(EmissionId, c * emission);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
