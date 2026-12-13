using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Restory
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;

        public const float MaxSfxVolume = 0.45f;
        public const float MaxMusicVolume = 0.32f;
        public const float SfxMultiplier = 0.6f;
        public const float SfxCooldown = 0.06f;

        private readonly List<AudioSource> sfxSources = new List<AudioSource>();
        private readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        private AudioSource musicA;
        private AudioSource musicB;
        private bool musicAIsCurrent = true;

        private float musicVolume = MaxMusicVolume;
        private float sfxVolume = MaxSfxVolume;
        private int sfxIndex;
        private readonly Dictionary<string, float> lastSfx = new Dictionary<string, float>();

        public int ActiveLoopCount { get { return loops.Count; } }
        public float MusicVolume { get { return musicVolume; } }
        public float SfxVolume { get { return sfxVolume; } }

        private void Awake()
        {
            I = this;
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("SFX" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfxSources.Add(src);
            }

            musicA = CreateMusicSource("MusicA");
            musicB = CreateMusicSource("MusicB");
        }

        private AudioSource CreateMusicSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private AudioClip Clip(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            AudioClip c;
            if (cache.TryGetValue(path, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + path);
            if (c == null) Debug.LogWarning("[Audio] missing clip Audio/" + path);
            cache[path] = c;
            return c;
        }

        public void Sfx(string path, float vol = 1f)
        {
            var clip = Clip(path);
            if (clip == null) return;
            float now = Time.unscaledTime;
            float last;
            if (lastSfx.TryGetValue(path, out last) && now - last < SfxCooldown) return;
            lastSfx[path] = now;

            var src = sfxSources[sfxIndex];
            sfxIndex = (sfxIndex + 1) % sfxSources.Count;
            src.pitch = Random.Range(0.97f, 1.03f);
            src.PlayOneShot(clip, Mathf.Clamp01(vol * sfxVolume * SfxMultiplier));
        }

        public void Loop(string id, string path, float vol = 1f)
        {
            if (string.IsNullOrEmpty(id) || loops.ContainsKey(id)) return;
            var clip = Clip(path);
            if (clip == null) return;
            var go = new GameObject("Loop_" + id);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = Mathf.Clamp01(vol * sfxVolume * 0.5f);
            src.playOnAwake = false;
            src.Play();
            loops[id] = src;
        }

        public void StopLoop(string id)
        {
            AudioSource src;
            if (!string.IsNullOrEmpty(id) && loops.TryGetValue(id, out src))
            {
                if (src != null)
                {
                    src.Stop();
                    Destroy(src.gameObject);
                }
                loops.Remove(id);
            }
        }

        public void StopAllLoops()
        {
            foreach (var kv in loops)
            {
                if (kv.Value != null)
                {
                    kv.Value.Stop();
                    Destroy(kv.Value.gameObject);
                }
            }
            loops.Clear();
        }

        public void Music(string path, float fade = 1.5f)
        {
            var clip = Clip(path);
            if (clip == null) return;

            StopAllCoroutines();
            StartCoroutine(Crossfade(clip, fade));
        }

        private IEnumerator Crossfade(AudioClip clip, float fade)
        {
            AudioSource from = musicAIsCurrent ? musicA : musicB;
            AudioSource to = musicAIsCurrent ? musicB : musicA;
            musicAIsCurrent = !musicAIsCurrent;

            to.clip = clip;
            to.volume = 0f;
            to.Play();

            float fromStart = from.volume;
            float t = 0f;
            if (fade <= 0.01f) fade = 0.01f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fade);
                to.volume = musicVolume * k;
                from.volume = fromStart * (1f - k);
                yield return null;
            }

            to.volume = musicVolume;
            from.Stop();
            from.volume = 0f;
        }

        public void SetMusicVolume(float v)
        {
            musicVolume = Mathf.Clamp(v, 0f, MaxMusicVolume);
            var current = musicAIsCurrent ? musicA : musicB;
            if (current != null && current.isPlaying) current.volume = musicVolume;
        }

        public void SetSfxVolume(float v)
        {
            sfxVolume = Mathf.Clamp(v, 0f, MaxSfxVolume);
        }
    }
}
