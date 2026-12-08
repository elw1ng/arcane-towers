using UnityEngine;

namespace ArcaneTowers
{
    public sealed class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        private AudioSource music;
        private AudioSource effects;
        private bool finalMinute;

        public static void Create()
        {
            if (instance != null) return;
            GameObject go = new GameObject("Audio Manager");
            instance = go.AddComponent<AudioManager>();
            instance.music = go.AddComponent<AudioSource>();
            instance.effects = go.AddComponent<AudioSource>();
            instance.music.clip = RuntimeArt.Sound("music");
            instance.music.loop = true;
            instance.music.volume = 0.32f;
            instance.effects.volume = 0.7f;
            if (instance.music.clip != null) instance.music.Play();
        }

        public static void Play(string id, float volume = 1f)
        {
            if (instance == null || instance.effects == null) return;
            AudioClip clip = RuntimeArt.Sound(id);
            if (clip != null) instance.effects.PlayOneShot(clip, volume);
        }

        public static void SetFinalMinute(bool enabled)
        {
            if (instance == null || instance.finalMinute == enabled) return;
            instance.finalMinute = enabled;
            AudioClip clip = RuntimeArt.Sound(enabled ? "music_final" : "music");
            if (clip == null) return;
            instance.music.clip = clip;
            instance.music.Play();
        }

        public static void ToggleMute()
        {
            AudioListener.volume = AudioListener.volume > 0.01f ? 0f : 1f;
        }
    }
}
