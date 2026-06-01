using UnityEngine;

namespace QuestAR
{
    /// <summary>
    /// Genera clips de audio (tonos sinusoidales) por código, para no depender
    /// de archivos de sonido externos. Útil para feedback de pulsación y de éxito.
    /// </summary>
    public static class ProceduralTone
    {
        public static AudioClip Create(float frequency, float duration, float volume = 0.5f, int sampleRate = 44100)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            AudioClip clip = AudioClip.Create("tone_" + Mathf.RoundToInt(frequency), samples, 1, sampleRate, false);

            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                // Envolvente que decae a 0 al final para evitar el "click" del corte.
                float envelope = Mathf.Clamp01(1f - t / duration);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * volume * envelope;
            }

            clip.SetData(data, 0);
            return clip;
        }
    }
}
