using UnityEngine;

namespace Jois.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource sfxSource;

        private AudioClip clickClip;
        private AudioClip successClip;
        private AudioClip errorClip;
        private AudioClip levelCompleteClip;
        private AudioClip victoryClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = GetComponent<AudioSource>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            GenerateProceduralClips();
        }

        private void GenerateProceduralClips()
        {
            clickClip = CreateToneClip("SFX_Click", new float[] { 660f }, 0.05f, 0.2f);
            successClip = CreateToneClip("SFX_Success", new float[] { 523.25f, 659.25f }, 0.12f, 0.28f);
            errorClip = CreateToneClip("SFX_Error", new float[] { 260f, 196f }, 0.14f, 0.28f);
            levelCompleteClip = CreateToneClip("SFX_LevelComplete", new float[] { 523.25f, 659.25f, 783.99f }, 0.11f, 0.3f);
            victoryClip = CreateToneClip("SFX_Victory", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.14f, 0.35f);
        }

        private AudioClip CreateToneClip(string name, float[] frequencies, float noteDuration, float volume)
        {
            int sampleRate = 44100;
            int samplesPerNote = Mathf.RoundToInt(sampleRate * noteDuration);
            int totalSamples = samplesPerNote * frequencies.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < frequencies.Length; n++)
            {
                float freq = frequencies[n];
                int offset = n * samplesPerNote;

                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / sampleRate;
                    float progress = (float)i / samplesPerNote;
                    // Smooth attack and exponential decay envelope
                    float envelope = Mathf.Sin(Mathf.Min(progress * 8f, 1f) * Mathf.PI * 0.5f) * (1f - progress);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * t);
                    data[offset + i] = wave * envelope * volume;
                }
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayClick()
        {
            if (sfxSource != null && clickClip != null) sfxSource.PlayOneShot(clickClip);
        }

        public void PlaySuccess()
        {
            if (sfxSource != null && successClip != null) sfxSource.PlayOneShot(successClip);
        }

        public void PlayError()
        {
            if (sfxSource != null && errorClip != null) sfxSource.PlayOneShot(errorClip);
        }

        public void PlayLevelComplete()
        {
            if (sfxSource != null && levelCompleteClip != null) sfxSource.PlayOneShot(levelCompleteClip);
        }

        public void PlayVictory()
        {
            if (sfxSource != null && victoryClip != null) sfxSource.PlayOneShot(victoryClip);
        }
    }
}
