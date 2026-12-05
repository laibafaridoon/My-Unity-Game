using UnityEngine;

/// <summary>
/// Color-coded recycling/sorting bin (Plastic, Paper, or Organic) near the Polluted Pond.
/// Correct sort advances restoration; wrong sort gives friendly Lumi feedback without punishment.
/// </summary>
public class SortingBin : MonoBehaviour, IInteractable
{
    public WasteType acceptedType = WasteType.Plastic;
    public string binLabel = "Plastic Bin";
    public ParticleSystem sortBurst;

    public string GetInteractionPrompt()
    {
        return $"Sort into {binLabel}";
    }

    public bool CanInteract(PlayerInteraction player)
    {
        return player != null && player.HeldItem != null;
    }

    public void Interact(PlayerInteraction player)
    {
        if (player == null || player.HeldItem == null) return;

        WasteItem held = player.HeldItem;

        if (held.wasteType == acceptedType)
        {
            string itemName = held.itemName;
            player.ConsumeHeldWaste();

            if (sortBurst != null)
                sortBurst.Play();

            if (GameManager.Instance != null)
                GameManager.Instance.OnWasteSortedCorrectly(acceptedType, itemName);
        }
        else
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnWrongBinAttempt(held.wasteType, acceptedType);
        }
    }
}
