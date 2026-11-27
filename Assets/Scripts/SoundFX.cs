using UnityEngine;

/// <summary>
/// Generador procedural de efectos de sonido retro (sin archivos externos).
/// </summary>
public class SoundFX : MonoBehaviour
{
    public static SoundFX Instance { get; private set; }

    private AudioSource audioSource;
    private AudioClip gemClip;
    private AudioClip trapClip;
    private AudioClip clickClip;
    private AudioClip winClip;

    public bool IsMuted { get; private set; }

    public static void EnsureExists()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("SoundFX");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SoundFX>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        IsMuted = PlayerPrefs.GetInt("SoundMuted", 0) == 1;

        gemClip = CreateToneClip("GemFX", new float[] { 587.33f, 880f }, 0.14f, 0.25f);
        trapClip = CreateToneClip("TrapFX", new float[] { 220f, 130f }, 0.22f, 0.28f);
        clickClip = CreateToneClip("ClickFX", new float[] { 660f }, 0.06f, 0.15f);
        winClip = CreateToneClip("WinFX", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.45f, 0.25f);
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        PlayerPrefs.SetInt("SoundMuted", IsMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void PlayGem() => Play(gemClip);
    public void PlayTrap() => Play(trapClip);
    public void PlayClick() => Play(clickClip);
    public void PlayWin() => Play(winClip);

    private void Play(AudioClip clip)
    {
        if (IsMuted || audioSource == null || clip == null) return;
        audioSource.PlayOneShot(clip);
    }

    private static AudioClip CreateToneClip(string name, float[] freqs, float duration, float volume)
    {
        int sampleRate = 22050;
        int totalSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[totalSamples];

        int segSamples = Mathf.Max(1, totalSamples / freqs.Length);
        for (int i = 0; i < totalSamples; i++)
        {
            int seg = Mathf.Min(freqs.Length - 1, i / segSamples);
            float t = (float)i / sampleRate;
            float env = 1f - ((float)i / totalSamples);
            samples[i] = Mathf.Sin(2f * Mathf.PI * freqs[seg] * t) * volume * env;
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
