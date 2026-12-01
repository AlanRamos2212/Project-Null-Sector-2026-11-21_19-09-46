using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource[] sfxSources;
    [SerializeField, Range(1, 8)] private int sfxPoolSize = 4;

    [Header("Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip levelMusic;
    [SerializeField] private AudioClip bossMusic;

    [Header("SFX")]
    [SerializeField] private AudioClip jumpSfx;
    [SerializeField] private AudioClip shootSfx;
    [SerializeField] private AudioClip hitSfx;
    [SerializeField] private AudioClip pickupSfx;
    [SerializeField] private AudioClip enemyDeathSfx;
    [SerializeField] private AudioClip checkpointSfx;
    [SerializeField] private AudioClip uiClickSfx;
    [SerializeField] private AudioClip playerHurtSfx;
    [SerializeField] private AudioClip gameOverSfx;
    [SerializeField] private AudioClip victorySfx;
    [SerializeField] private AudioClip bossRoarSfx;
    private AudioClip bossWarningSfx;
    private AudioClip bossLaserSfx;
    private AudioClip voiceTerminalReceiveSfx;
    private AudioClip voiceTerminalTickSfx;

    private int sfxIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureSources();
        TryAutoLoadClips();
        bossWarningSfx = CreateBossWarningClip();
        bossLaserSfx = CreateBossLaserClip();
        voiceTerminalReceiveSfx = CreateVoiceTerminalReceiveClip();
        voiceTerminalTickSfx = CreateVoiceTerminalTickClip();
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            var go = new GameObject("MusicSource");
            go.transform.SetParent(transform, false);
            musicSource = go.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }

        if (sfxSources == null || sfxSources.Length == 0)
        {
            sfxSources = new AudioSource[sfxPoolSize];
            for (int i = 0; i < sfxPoolSize; i++)
            {
                var go = new GameObject("SFX_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                sfxSources[i] = src;
            }
        }
    }

    private void TryAutoLoadClips()
    {
        // Fallback para prototipo: carga desde Resources/Audio.
        if (menuMusic == null) menuMusic = Resources.Load<AudioClip>("Audio/Music/menu_loop");
        if (levelMusic == null) levelMusic = Resources.Load<AudioClip>("Audio/Music/level_loop");
        if (bossMusic == null) bossMusic = Resources.Load<AudioClip>("Audio/Music/boss_loop");

        if (jumpSfx == null) jumpSfx = Resources.Load<AudioClip>("Audio/SFX/jump");
        if (shootSfx == null) shootSfx = Resources.Load<AudioClip>("Audio/SFX/shoot");
        if (hitSfx == null) hitSfx = Resources.Load<AudioClip>("Audio/SFX/hit");
        if (pickupSfx == null) pickupSfx = Resources.Load<AudioClip>("Audio/SFX/pickup");
        if (enemyDeathSfx == null) enemyDeathSfx = Resources.Load<AudioClip>("Audio/SFX/enemy_death");
        if (checkpointSfx == null) checkpointSfx = Resources.Load<AudioClip>("Audio/SFX/checkpoint");
        if (uiClickSfx == null) uiClickSfx = Resources.Load<AudioClip>("Audio/SFX/ui_click");
        if (playerHurtSfx == null) playerHurtSfx = Resources.Load<AudioClip>("Audio/SFX/player_hurt");
        if (gameOverSfx == null) gameOverSfx = Resources.Load<AudioClip>("Audio/SFX/game_over");
        if (victorySfx == null) victorySfx = Resources.Load<AudioClip>("Audio/SFX/victory");
        if (bossRoarSfx == null) bossRoarSfx = Resources.Load<AudioClip>("Audio/SFX/boss_roar");
        if (bossLaserSfx == null) bossLaserSfx = Resources.Load<AudioClip>("Audio/SFX/boss_laser");
    }

    public void PlayMusic(AudioClip clip, float volume = 0.5f)
    {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.volume = volume;
        musicSource.Play();
    }

    public void PlayMenuMusic() => PlayMusic(menuMusic, 0.45f);
    public void PlayLevelMusic() => PlayMusic(levelMusic, 0.35f);
    public void PlayBossMusic() => PlayMusic(bossMusic, 0.4f);
    public void StopMusic() { if (musicSource != null) musicSource.Stop(); }

    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSources == null || sfxSources.Length == 0) return;
        var src = sfxSources[sfxIndex % sfxSources.Length];
        sfxIndex++;
        src.PlayOneShot(clip, volume);
    }

    public void PlayJump() => PlaySFX(jumpSfx, 0.7f);
    public void PlayShoot() => PlaySFX(shootSfx, 0.7f);
    public void PlayHit() => PlaySFX(hitSfx, 0.7f);
    public void PlayPickup() => PlaySFX(pickupSfx, 0.7f);
    public void PlayEnemyDeath() => PlaySFX(enemyDeathSfx, 0.8f);
    public void PlayCheckpoint() => PlaySFX(checkpointSfx, 0.7f);
    public void PlayUIClick() => PlaySFX(uiClickSfx, 0.6f);
    public void PlayPlayerHurt() => PlaySFX(playerHurtSfx, 0.8f);
    public void PlayGameOver() => PlaySFX(gameOverSfx, 0.9f);
    public void PlayVictory() => PlaySFX(victorySfx, 0.9f);
    public void PlayBossRoar() => PlaySFX(bossRoarSfx, 0.9f);
    public void PlayBossWarning() => PlaySFX(bossWarningSfx, 0.72f);
    public void PlayBossLaser() => PlaySFX(bossLaserSfx, 0.82f);
    public void PlayVoiceTerminalReceive() => PlaySFX(voiceTerminalReceiveSfx, 0.48f);
    public void PlayVoiceTerminalTick() => PlaySFX(voiceTerminalTickSfx, 0.14f);

    private static AudioClip CreateVoiceTerminalReceiveClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.19f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;
            float frequency = time < 0.045f ? 720f : time < 0.095f ? 1120f : time < 0.14f ? 1480f : 880f;
            float envelope = Mathf.Clamp01(time / 0.004f) * Mathf.Clamp01((duration - time) / 0.035f);
            phase += 2f * Mathf.PI * frequency / sampleRate;
            samples[i] = envelope * 0.34f * (Mathf.Sin(phase) + 0.16f * Mathf.Sin(phase * 2f));
        }

        var clip = AudioClip.Create("VoiceTerminal_Receive_Procedural", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateVoiceTerminalTickClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.026f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float progress = (float)i / sampleCount;
            float frequency = Mathf.Lerp(1780f, 1180f, progress);
            float envelope = Mathf.Exp(-progress * 7f) * (1f - progress);
            phase += 2f * Mathf.PI * frequency / sampleRate;
            samples[i] = envelope * 0.22f * Mathf.Sin(phase);
        }

        var clip = AudioClip.Create("VoiceTerminal_Tick_Procedural", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateBossWarningClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.27f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / sampleRate;
            float envelope = 0f;
            float frequency = 760f;
            if (time < 0.095f)
            {
                float t = time / 0.095f;
                envelope = Mathf.Sin(t * Mathf.PI) * 0.55f;
                frequency = Mathf.Lerp(680f, 1040f, t);
            }
            else if (time >= 0.15f)
            {
                float t = Mathf.Clamp01((time - 0.15f) / 0.12f);
                envelope = Mathf.Sin(t * Mathf.PI) * 0.55f;
                frequency = Mathf.Lerp(1040f, 780f, t);
            }

            phase += 2f * Mathf.PI * frequency / sampleRate;
            samples[i] = envelope * (Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2f));
        }

        var clip = AudioClip.Create("BossWarning_Procedural", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateBossLaserClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.35f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = t / duration;
            float envelope = Mathf.Sin(progress * Mathf.PI) * Mathf.Pow(1f - progress, 0.35f);
            float frequency = Mathf.Lerp(2200f, 180f, progress * progress);
            phase += 2f * Mathf.PI * frequency / sampleRate;
            samples[i] = envelope * 0.7f * (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f) + 0.08f * Mathf.Sin(phase * 3f));
        }

        var clip = AudioClip.Create("BossLaser_Procedural", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (bossWarningSfx != null)
            Destroy(bossWarningSfx);
        if (bossLaserSfx != null)
            Destroy(bossLaserSfx);
        if (voiceTerminalReceiveSfx != null)
            Destroy(voiceTerminalReceiveSfx);
        if (voiceTerminalTickSfx != null)
            Destroy(voiceTerminalTickSfx);
    }
}
