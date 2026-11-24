using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum Sfx { Step, Jump, Dash, Sword, Hit, Fire, Hurt, EnemyDie, Save, Portal, Ulti, MuncherRoar, MuncherCharge, Slam, BossWake, Death }
public enum Music { None, Menu, Castle, Cellar, Boss }

public class AudioManager : MonoBehaviour
{
    [Serializable]
    public struct Sound
    {
        public Sfx id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume;
    }

    [Serializable]
    public struct Track
    {
        public Music id;
        public AudioClip clip;
    }

    public Sound[] sounds;
    public Track[] tracks;
    public float musicVolume = 0.35f;
    public float fadeTime = 1.2f;
    public float pitchRange = 0.08f;

    static AudioManager instance;
    AudioSource sfxSource;
    AudioSource[] musicSources;
    int activeSource;
    Music current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab != null)
            DontDestroyOnLoad(Instantiate(prefab));
    }

    public static void Play(Sfx id)
    {
        if (instance != null)
            instance.PlaySound(id);
    }

    public static void SetMusic(Music id)
    {
        if (instance != null)
            instance.ChangeMusic(id);
    }

    void Awake()
    {
        instance = this;
        sfxSource = gameObject.AddComponent<AudioSource>();
        musicSources = new[] { gameObject.AddComponent<AudioSource>(), gameObject.AddComponent<AudioSource>() };
        foreach (AudioSource source in musicSources)
        {
            source.loop = true;
            source.volume = 0f;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameEvents.OnEnemyKilled += OnEnemyKilled;
        GameEvents.OnGameSaved += OnGameSaved;
        GameEvents.OnPlayerDied += OnPlayerDied;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameEvents.OnEnemyKilled -= OnEnemyKilled;
        GameEvents.OnGameSaved -= OnGameSaved;
        GameEvents.OnPlayerDied -= OnPlayerDied;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "World")
            ChangeMusic(Music.Castle);
        else if (scene.name == "TrueBattle")
            ChangeMusic(Music.Boss);
        else
            ChangeMusic(Music.Menu);
    }

    void OnEnemyKilled(GameObject enemy) => PlaySound(Sfx.EnemyDie);
    void OnGameSaved() => PlaySound(Sfx.Save);
    void OnPlayerDied() => PlaySound(Sfx.Death);

    void PlaySound(Sfx id)
    {
        foreach (Sound sound in sounds)
        {
            if (sound.id != id || sound.clips.Length == 0)
                continue;
            sfxSource.pitch = 1f + UnityEngine.Random.Range(-pitchRange, pitchRange);
            sfxSource.PlayOneShot(sound.clips[UnityEngine.Random.Range(0, sound.clips.Length)], sound.volume);
            return;
        }
    }

    void ChangeMusic(Music id)
    {
        if (id == current)
            return;
        current = id;
        activeSource = 1 - activeSource;
        AudioSource source = musicSources[activeSource];
        source.clip = null;
        foreach (Track track in tracks)
            if (track.id == id)
                source.clip = track.clip;
        if (source.clip != null)
            source.Play();
    }

    void Update()
    {
        float step = Time.unscaledDeltaTime / fadeTime * musicVolume;
        for (int i = 0; i < musicSources.Length; i++)
        {
            AudioSource source = musicSources[i];
            float target = i == activeSource && source.clip != null ? musicVolume : 0f;
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (i != activeSource && source.volume == 0f && source.isPlaying)
                source.Stop();
        }
    }
}
