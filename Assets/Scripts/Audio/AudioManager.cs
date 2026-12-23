using UnityEngine;

namespace USR
{
    /// <summary>Singleton lintas scene: musik dan efek suara 2D/3D memakai pool AudioSource.</summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        private AudioSource music;
        private ObjectPool<AudioSource> pool;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<AudioManager>();
                    instance.Build();
                }
                return instance;
            }
        }

        public static float Sfx { get { return SaveSystem.Data.settings.sfxVolume; } }

        private void Build()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.ignoreListenerPause = true;
            pool = new ObjectPool<AudioSource>(10, i =>
            {
                GameObject go = new GameObject("Sfx" + i);
                go.transform.SetParent(transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                return s;
            });
        }

        public void PlayMusic(bool race)
        {
            AudioClip clip = ProceduralAudio.Music(race);
            music.volume = SaveSystem.Data.settings.musicVolume;
            if (music.clip == clip && music.isPlaying) return;
            music.clip = clip;
            music.Play();
        }

        public void RefreshVolume() { music.volume = SaveSystem.Data.settings.musicVolume; }

        public void Play(AudioClip clip, float volume = 1f)
        {
            AudioSource s = pool.Next();
            s.spatialBlend = 0f;
            s.PlayOneShot(clip, volume * Sfx);
        }

        public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
        {
            AudioSource s = pool.Next();
            s.transform.position = position;
            s.spatialBlend = 1f;
            s.minDistance = 6f;
            s.PlayOneShot(clip, volume * Sfx);
        }
    }
}
