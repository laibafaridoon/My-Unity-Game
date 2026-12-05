using UnityEngine;

/// <summary>
/// Collectible environmental waste item around the Polluted Pond.
/// </summary>
public class WasteItem : MonoBehaviour, IInteractable
{
    public string itemName = "Plastic Bottle";
    public WasteType wasteType = WasteType.Plastic;

    private bool isPickedUp = false;
    private Vector3 basePos;
    private float phase;

    void Start()
    {
        basePos = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (!isPickedUp)
        {
            // Gentle bob/highlight pulse so young children can spot waste easily
            float offset = Mathf.Sin(Time.time * 2.2f + phase) * 0.04f;
            transform.position = basePos + Vector3.up * offset;
            transform.Rotate(0f, 18f * Time.deltaTime, 0f, Space.World);
        }
    }

    public string GetInteractionPrompt() => $"Pick Up {itemName}";

    public bool CanInteract(PlayerInteraction player)
    {
        return !isPickedUp;
    }

    public void Interact(PlayerInteraction player)
    {
        if (player != null)
            player.PickupWaste(this);
    }

    public void OnPickedUp(Transform anchor)
    {
        isPickedUp = true;

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        transform.SetParent(anchor);
        transform.localPosition = new Vector3(0f, 1.35f, 0.55f);
        transform.localRotation = Quaternion.identity;
        transform.localScale *= 0.75f;
    }
}
