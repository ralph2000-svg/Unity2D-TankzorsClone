using UnityEngine;

public class LevelMusicManager : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioClip levelMusic;
    [Range(0f, 1f)]
    public float volume = 0.5f;
    public bool playOnStart = true;
    public bool loop = true;

    private AudioSource audioSource;

    void Awake()
    {
        // Setup the AudioSource component automatically
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = levelMusic;
        audioSource.volume = volume;
        audioSource.loop = loop;
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        if (playOnStart && levelMusic != null)
        {
            PlayMusic();
        }
    }

    public void PlayMusic()
    {
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void StopMusic()
    {
        audioSource.Stop();
    }

    // Call this for the "Victory" screen to lower the music volume
    public void SetVolume(float newVolume)
    {
        audioSource.volume = newVolume;
    }
}