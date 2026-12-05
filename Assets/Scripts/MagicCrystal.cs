using UnityEngine;

/// <summary>
/// Collectible glowing Magic Crystal reward unlocked after restoring the pond.
/// </summary>
public class MagicCrystal : MonoBehaviour, IInteractable
{
    public int crystalValue = 1;
    public int xpReward = 20;

    private Vector3 startPos;
    private bool collected = false;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        if (collected) return;
        transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.12f);
    }

    public string GetInteractionPrompt() => "Collect Magic Crystal";

    public bool CanInteract(PlayerInteraction player) => !collected;

    public void Interact(PlayerInteraction player)
    {
        Collect();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!collected && other.CompareTag("Player"))
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (collected) return;
        collected = true;
        if (GameManager.Instance != null)
            GameManager.Instance.OnCrystalCollected(crystalValue, xpReward);
        Destroy(gameObject);
    }
}
