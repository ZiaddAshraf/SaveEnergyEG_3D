using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SaveEnergyEG
{
    // Short synthesized effects and an original, gentle music loop.
    public sealed class GameAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private static GameAudio instance;
        private AudioSource effects;
        private AudioSource ambience;
        private AudioSource tension;
        private float timePressure;
        private AudioListener fallbackListener;
        private AudioClip click;
        private AudioClip switchOff;
        private AudioClip switchOn;
        private AudioClip victory;
        private AudioClip failure;
        private AudioClip step;
        private AudioClip tick;
        private AudioClip penalty;
        private AudioClip combo;
        private AudioClip surgeAlarm;
        private AudioClip surgeDefused;
        private AudioClip hazardBump;

        public static float MusicGain { get; set; } = 0.25f;
        public static float SfxGain { get; set; } = 0.65f;
        public static bool IsMuted { get; private set; }
        public static event Action<bool> OnMuteChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var root = new GameObject("Save Energy EG Audio");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            IsMuted = PlayerPrefs.GetInt("SaveEnergyEG_Muted", 0) == 1;
            MusicGain = Mathf.Clamp01(PlayerPrefs.GetFloat("SaveEnergyEG_P9_Music", 0.25f));
            SfxGain = Mathf.Clamp01(PlayerPrefs.GetFloat("SaveEnergyEG_P9_Sfx", 0.65f));
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0f;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.spatialBlend = 0f;
            ambience.loop = true;
            tension = gameObject.AddComponent<AudioSource>();
            tension.playOnAwake = false;
            tension.spatialBlend = 0f;
            tension.loop = true;
            tension.clip = TensionLoop();
            tension.volume = 0f;
            tension.Play();
            click = Tone("Soft UI click", 0.045f, t => 0.55f * Math.Sin(2 * Math.PI * (650 + 350 * t) * t));
            switchOff = Tone("Energy saved", 0.16f, t => Math.Sin(2 * Math.PI * (650 + 550 * t) * t) + 0.2 * Math.Sin(2 * Math.PI * 1600 * t));
            switchOn = Tone("Power on", 0.13f, t => Math.Sin(2 * Math.PI * (570 - 180 * t) * t));
            step = Tone("Soft step", 0.035f, t => 0.35f * Math.Sin(2 * Math.PI * (190 - 90 * t) * t));
            tick = Tone("Timer tick", 0.055f, t => 0.65f * Math.Sin(2 * Math.PI * 1120 * t));
            penalty = ErrorWarning();
            victory = Notes("Victory", new[] { 523.25, 659.25, 783.99 }, 0.48f);
            failure = Notes("Try again", new[] { 392.0, 329.63, 261.63 }, 0.48f);
            combo = Notes("Combo chime", new[] { 523.25, 659.25, 783.99, 1046.5 }, 0.24f);
            surgeAlarm = Tone("Surge alarm", 0.22f, t => 0.65f * Math.Sin(2 * Math.PI * (880 + 150 * Math.Sin(24 * Math.PI * t)) * t));
            surgeDefused = Notes("Surge defused", new[] { 783.99, 1046.5, 1318.5 }, 0.36f);
            hazardBump = Tone("Hazard bump", 0.16f, t => 0.5f * Math.Sin(2 * Math.PI * (160 - 80 * t) * t));
            ambience.clip = Resources.Load<AudioClip>("Audio/CalmRoomLoop");
            if (ambience.clip == null) ambience.clip = Ambient();
            ambience.volume = IsMuted ? 0f : MusicGain;
            ambience.Play();
            SceneManager.sceneLoaded += HookButtons;
            EnsureListener();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HookButtons;
            if (instance == this) instance = null;
        }

        private void Update()
        {
            float blend = Mathf.SmoothStep(0f, 1f, timePressure);
            float targetVol = IsMuted ? 0f : MusicGain;
            if (ambience != null) ambience.volume = Mathf.MoveTowards(ambience.volume, targetVol * (1f - blend * .7f), Time.unscaledDeltaTime * .7f);
            if (tension != null) tension.volume = Mathf.MoveTowards(tension.volume, targetVol * blend * .75f, Time.unscaledDeltaTime * .7f);
        }

        public static void SetTimePressure(float amount)
        {
            if (instance != null) instance.timePressure = Mathf.Clamp01(amount);
        }

        public static void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt("SaveEnergyEG_Muted", muted ? 1 : 0);
            PlayerPrefs.Save();
            if (instance != null && instance.ambience != null)
                instance.ambience.volume = muted ? 0f : MusicGain;
            OnMuteChanged?.Invoke(muted);
        }

        public static void SetMusicGain(float value)
        {
            MusicGain = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("SaveEnergyEG_P9_Music", MusicGain);
            PlayerPrefs.Save();
            if (instance != null && instance.ambience != null) instance.ambience.volume = IsMuted ? 0f : MusicGain;
        }

        public static void SetSfxGain(float value)
        {
            SfxGain = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("SaveEnergyEG_P9_Sfx", SfxGain);
            PlayerPrefs.Save();
        }

        public static bool ToggleMute()
        {
            SetMuted(!IsMuted);
            if (!IsMuted) PlayClick();
            return IsMuted;
        }

        private void HookButtons(Scene scene, LoadSceneMode mode)
        {
            timePressure = 0f;
            EnsureListener();
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
                button.onClick.AddListener(PlayClick);
        }

        private void EnsureListener()
        {
            if (fallbackListener == null) fallbackListener = gameObject.AddComponent<AudioListener>();
            bool anotherListener = false;
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude))
                if (listener != fallbackListener) { anotherListener = true; break; }
            fallbackListener.enabled = !anotherListener;
        }

        private static void PlayClick() => Play(instance != null ? instance.click : null, 0.35f);
        public static void PlayUiClick() => PlayClick();
        public static void PlaySwitchOff() => Play(instance != null ? instance.switchOff : null, 0.55f);
        public static void PlaySwitchOn() => Play(instance != null ? instance.switchOn : null, 0.42f);
        public static void PlayStep() => Play(instance != null ? instance.step : null, 0.16f);
        public static void PlayTick() => Play(instance != null ? instance.tick : null, 0.28f);
        public static void PlayPenalty() => Play(instance != null ? instance.penalty : null, 0.9f);
        public static void PlayResult(bool won) => Play(instance != null ? won ? instance.victory : instance.failure : null, 0.58f);
        public static void PlayCombo(int tier)
        {
            if (IsMuted || instance == null || instance.combo == null) return;
            float pitch = 1f + Mathf.Clamp(tier - 1, 0, 4) * 0.15f;
            instance.effects.pitch = pitch;
            instance.effects.PlayOneShot(instance.combo, SfxGain * 0.65f);
            instance.effects.pitch = 1f;
        }
        public static void PlaySurgeAlarm() => Play(instance != null ? instance.surgeAlarm : null, 0.68f);
        public static void PlaySurgeDefused() => Play(instance != null ? instance.surgeDefused : null, 0.72f);
        public static void PlayHazardBump() => Play(instance != null ? instance.hazardBump : null, 0.55f);

        private static void Play(AudioClip clip, float loudness)
        {
            if (IsMuted || instance == null || clip == null) return;
            instance.effects.PlayOneShot(clip, SfxGain * loudness);
        }

        private static AudioClip ErrorWarning()
        {
            // Two separated, descending warning pulses; each gets its own envelope
            // so the second pulse remains audible over the room music.
            const float pulse = .17f, gap = .07f;
            int count = Mathf.CeilToInt((pulse * 2f + gap) * SampleRate);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                bool second = time >= pulse + gap;
                float local = second ? time - pulse - gap : time;
                if (local >= pulse) continue;
                float envelope = Mathf.Clamp01(local / .008f) * Mathf.Clamp01((pulse - local) / .035f);
                double frequency = second ? 330.0 : 440.0;
                double phase = 2 * Math.PI * frequency * local;
                samples[i] = (float)(Math.Sin(phase) + .28 * Math.Sin(3 * phase)) * envelope * .52f;
            }
            var clip = AudioClip.Create("Wrong device - double warning", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Tone(string name, float length, Func<float, double> wave)
        {
            int count = Mathf.RoundToInt(length * SampleRate);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Mathf.Min(1f, i / (SampleRate * 0.005f), (count - i - 1) / (SampleRate * 0.005f));
                samples[i] = (float)wave(t) * Mathf.Max(0f, envelope) * Mathf.Exp(-t * 15f) * 0.7f;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Notes(string name, double[] frequencies, float length)
        {
            int count = Mathf.RoundToInt(length * SampleRate);
            var samples = new float[count];
            int noteLength = count / frequencies.Length;
            for (int i = 0; i < count; i++)
            {
                int note = Mathf.Min(frequencies.Length - 1, i / noteLength);
                int local = i - note * noteLength;
                float t = (float)local / SampleRate;
                float envelope = Mathf.Min(1f, local / (SampleRate * 0.005f), (noteLength - local - 1) / (SampleRate * 0.045f));
                samples[i] = (float)(Math.Sin(2 * Math.PI * frequencies[note] * t) + 0.15 * Math.Sin(4 * Math.PI * frequencies[note] * t)) * Mathf.Max(0f, envelope) * 0.35f;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip Ambient()
        {
            // Fallback when the imported music asset is unavailable.
            const int seconds = 16;
            int count = SampleRate * seconds;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double note = new[] { 261.63, 329.63, 392.0, 329.63 }[(int)(t / 4)];
                double phase = t % 4;
                double envelope = Math.Min(1, phase / 0.08) * Math.Exp(-phase * 0.9);
                samples[i] = (float)(0.18 * envelope * (Math.Sin(2 * Math.PI * note * t) + 0.12 * Math.Sin(4 * Math.PI * note * t)));
            }
            var clip = AudioClip.Create("Warm room ambience", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip TensionLoop()
        {
            const int seconds = 4;
            var samples = new float[SampleRate * seconds];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / SampleRate;
                double pulse = t % .5;
                double envelope = Math.Exp(-pulse * 11.0);
                double seam = Math.Min(1.0, Math.Min(t, seconds - t) * 25.0);
                samples[i] = (float)(seam * .20 * envelope *
                    (Math.Sin(2 * Math.PI * 110 * t) + .3 * Math.Sin(2 * Math.PI * 220 * t)));
            }
            var clip = AudioClip.Create("Final seconds tension", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
