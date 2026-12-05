using UnityEngine;

/// <summary>
/// Manages procedural and clip-based UI/gameplay sound feedback for Whisper Woods.
/// </summary>
public class AudioFeedbackManager : MonoBehaviour
{
    public static AudioFeedbackManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource sfxSource;
    public AudioSource ambienceSource;
    public AudioSource musicSource;

    [Header("SFX Clips")]
    public AudioClip pickupClip;
    public AudioClip successClip;
    public AudioClip hintClip;
    public AudioClip rewardClip;
    public AudioClip unlockClip;
    public AudioClip dialogueClip;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void PlayPickup() => PlayClip(pickupClip, 0.85f);
    public void PlaySuccess() => PlayClip(successClip, 0.9f);
    public void PlayHint() => PlayClip(hintClip, 0.7f);
    public void PlayReward() => PlayClip(rewardClip, 0.95f);
    public void PlayUnlock() => PlayClip(unlockClip, 1.0f);
    public void PlayDialogue() => PlayClip(dialogueClip, 0.55f);

    public void SetMusicVolume(float volume)
    {
        if (musicSource != null)
            musicSource.volume = Mathf.Clamp01(volume);
    }

    private void PlayClip(AudioClip clip, float volume)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
