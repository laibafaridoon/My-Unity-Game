using UnityEngine;

/// <summary>
/// Tiko – the friendly turtle by the Polluted Pond (from GDD Part 2 Sec 6).
/// Appears worried while the pond is polluted, gives the initial clue, and cheers when restored.
/// </summary>
public class TikoNPC : MonoBehaviour, IInteractable
{
    public Transform headTransform;
    public ParticleSystem happyHearts;
    private bool isRestored = false;
    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        // Worried slow head shake vs happy bobbing
        float t = Time.time;
        if (headTransform != null)
        {
            if (!isRestored)
            {
                headTransform.localRotation = Quaternion.Euler(12f, Mathf.Sin(t * 2.2f) * 14f, 0f);
            }
            else
            {
                headTransform.localRotation = Quaternion.Euler(-8f + Mathf.Sin(t * 4f) * 6f, 0f, 0f);
            }
        }

        if (isRestored)
        {
            // Happy little bounce
            transform.position = startPos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 3.5f)) * 0.12f;
        }
    }

    public void SetRestoredState()
    {
        isRestored = true;
        if (happyHearts != null)
            happyHearts.Play();
    }

    public string GetInteractionPrompt() => isRestored ? "Talk to Tiko (Happy!)" : "Talk to Tiko";

    public bool CanInteract(PlayerInteraction player) => true;

    public void Interact(PlayerInteraction player)
    {
        if (GameManager.Instance == null || GameManager.Instance.hud == null) return;

        if (isRestored)
        {
            GameManager.Instance.hud.ShowDialogue(
                "Tiko",
                "Thank you, young explorer! My pond is clean and sparkling again! The Heart Tree's path is open for you!",
                5.0f,
                isLumi: false
            );
        }
        else
        {
            GameManager.Instance.OnTalkedToTiko();
            GameManager.Instance.hud.ShowDialogue(
                "Tiko",
                "Oh dear... Someone dumped plastic, paper, and food waste near my pond! Please pick them up and sort them into the 3 bins!",
                5.5f,
                isLumi: false
            );
        }
    }
}
