using UnityEngine;

/// <summary>
/// Synthesizes crisp, zero-dependency arcade sound effects at runtime using AudioClip.Create.
/// Supports persistent mute state and master volume across Windows, Android, and WebGL.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private const string MutePrefKey = "FlappyFly_SoundMuted";
    private const string VolumePrefKey = "FlappyFly_MasterVolume";
    private const int SampleRate = 22050;

    private AudioSource sfxSource;
    private AudioClip flapClip;
    private AudioClip hitClip;
    private AudioClip clickClip;
    private AudioClip newBestClip;
    private AudioClip medalClip;
    private AudioClip[] scoreClips;

    public bool IsMuted { get; private set; }
    public float MasterVolume { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 1f));

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        BuildClips();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
        if (!IsMuted) PlayButton();
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetVolume(float volume)
    {
        MasterVolume = Mathf.Clamp01(volume);
        if (MasterVolume > 0.01f && IsMuted)
        {
            IsMuted = false;
            PlayerPrefs.SetInt(MutePrefKey, 0);
        }
        PlayerPrefs.SetFloat(VolumePrefKey, MasterVolume);
        PlayerPrefs.Save();
    }

    public void StopAllSFX()
    {
        if (sfxSource != null)
        {
            sfxSource.Stop();
        }
    }

    public void PlayFlap()
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || flapClip == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.08f);
        sfxSource.PlayOneShot(flapClip, 0.42f * MasterVolume);
    }

    public void PlayScore(int streak)
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || scoreClips == null) return;
        int idx = Mathf.Clamp(streak % scoreClips.Length, 0, scoreClips.Length - 1);
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(scoreClips[idx], 0.55f * MasterVolume);
    }

    public void PlayNewBest()
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || newBestClip == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(newBestClip, 0.6f * MasterVolume);
    }

    public void PlayMedal()
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || medalClip == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(medalClip, 0.5f * MasterVolume);
    }

    public void PlayHit()
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || hitClip == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(hitClip, 0.68f * MasterVolume);
    }

    public void PlayButton()
    {
        if (IsMuted || MasterVolume <= 0.001f || sfxSource == null || clickClip == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(clickClip, 0.35f * MasterVolume);
    }

    private void BuildClips()
    {
        flapClip = CreateSweepClip("Flap", 0.11f, 240f, 540f, 0.5f, true);
        hitClip = CreateHitClip("Hit", 0.22f);
        clickClip = CreateToneClip("Click", 0.055f, 880f, 1180f, 0.45f);
        newBestClip = CreateArpeggioClip("NewBest", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.075f, 0.22f);
        medalClip = CreateArpeggioClip("Medal", new[] { 587.33f, 739.99f, 880f }, 0.08f, 0.26f);

        float[] notes = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f };
        scoreClips = new AudioClip[notes.Length];
        for (int i = 0; i < notes.Length; i++)
        {
            scoreClips[i] = CreateToneClip($"Score_{i}", 0.18f, notes[i], notes[i] * 1.005f, 0.65f);
        }
    }

    private static AudioClip CreateSweepClip(string name, float duration, float fStart, float fEnd, float amp, bool airy)
    {
        int count = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
            float freq = Mathf.Lerp(fStart, fEnd, t);
            phase += freq / SampleRate;
            float tone = Mathf.Sin(phase * Mathf.PI * 2f);
            float noise = airy ? (Random.value * 2f - 1f) * 0.18f : 0f;
            data[i] = (tone * 0.85f + noise) * env * amp;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateToneClip(string name, float duration, float freqA, float freqB, float amp)
    {
        int count = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 6.5f);
            float freq = Mathf.Lerp(freqA, freqB, t);
            phase += freq / SampleRate;
            float s = Mathf.Sin(phase * Mathf.PI * 2f) * 0.78f + Mathf.Sin(phase * Mathf.PI * 4f) * 0.22f;
            data[i] = s * env * amp;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateArpeggioClip(string name, float[] freqs, float step, float tail)
    {
        float total = step * freqs.Length + tail;
        int count = Mathf.CeilToInt(SampleRate * total);
        float[] data = new float[count];
        for (int n = 0; n < freqs.Length; n++)
        {
            int start = Mathf.FloorToInt(n * step * SampleRate);
            float noteDur = tail + step * 1.4f;
            int noteLen = Mathf.FloorToInt(noteDur * SampleRate);
            float phase = 0f;
            for (int i = 0; i < noteLen && start + i < count; i++)
            {
                float t = i / (float)noteLen;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 4.8f);
                phase += freqs[n] / SampleRate;
                float s = Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f + Mathf.Sin(phase * Mathf.PI * 4f) * 0.2f;
                data[start + i] = Mathf.Clamp(data[start + i] + s * env * 0.42f, -1f, 1f);
            }
        }
        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip CreateHitClip(string name, float duration)
    {
        int count = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float env = Mathf.Exp(-t * 14f);
            float freq = Mathf.Lerp(160f, 52f, t);
            phase += freq / SampleRate;
            float thud = Mathf.Sin(phase * Mathf.PI * 2f);
            float crunch = (Random.value * 2f - 1f) * Mathf.Exp(-t * 22f) * 0.45f;
            data[i] = Mathf.Clamp((thud * 0.75f + crunch) * env * 0.85f, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
