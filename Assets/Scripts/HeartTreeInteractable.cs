using UnityEngine;

/// <summary>
/// Final objective in Level 1: once the Polluted Pond is restored, the player walks
/// through the unlocked Forest Gate to the Heart Tree and presses E to awaken it.
/// </summary>
public class HeartTreeInteractable : MonoBehaviour, IInteractable
{
    public ParticleSystem awakeningBurst;
    public Light heartLight;
    public GameObject waypointBeam;

    private bool awakened = false;

    public string GetInteractionPrompt()
    {
        return "Awaken the Heart Tree";
    }

    public bool CanInteract(PlayerInteraction player)
    {
        return !awakened && GameManager.Instance != null && GameManager.Instance.pondRestored;
    }

    public void Interact(PlayerInteraction player)
    {
        if (awakened) return;
        awakened = true;

        if (awakeningBurst != null)
            awakeningBurst.Play();

        if (heartLight != null)
            heartLight.intensity = 9.0f;

        if (waypointBeam != null)
            waypointBeam.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.OnHeartTreeAwakened();
    }
}
