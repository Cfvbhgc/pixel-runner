using UnityEngine;
using System.Collections.Generic;

namespace PixelRunner.Core
{
    public class AudioManager : Utils.Singleton<AudioManager>
    {
        [System.Serializable]
        public class SoundEffect
        {
            public string name;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0.5f, 1.5f)] public float pitchVariation = 1f;
        }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private SoundEffect[] soundEffects;
        [SerializeField] [Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.5f;
        [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;

        private Dictionary<string, SoundEffect> _sfxLookup = new Dictionary<string, SoundEffect>();

        protected override void Awake()
        {
            base.Awake();

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            // Build lookup dictionary
            if (soundEffects != null)
            {
                foreach (var sfx in soundEffects)
                {
                    if (!string.IsNullOrEmpty(sfx.name) && !_sfxLookup.ContainsKey(sfx.name))
                    {
                        _sfxLookup[sfx.name] = sfx;
                    }
                }
            }
        }

        private void Start()
        {
            PlayMusic();
        }

        public void PlaySFX(string name)
        {
            if (!_sfxLookup.TryGetValue(name, out SoundEffect sfx)) return;
            if (sfx.clip == null) return;

            float pitch = Random.Range(2f - sfx.pitchVariation, sfx.pitchVariation);
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(sfx.clip, sfx.volume * sfxVolume * masterVolume);
        }

        public void PlayMusic()
        {
            if (backgroundMusic == null || musicSource == null) return;
            musicSource.clip = backgroundMusic;
            musicSource.volume = musicVolume * masterVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            if (musicSource != null) musicSource.volume = musicVolume * masterVolume;
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null) musicSource.volume = musicVolume * masterVolume;
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
        }

        public void PauseMusic()
        {
            if (musicSource != null) musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (musicSource != null) musicSource.UnPause();
        }
    }
}
