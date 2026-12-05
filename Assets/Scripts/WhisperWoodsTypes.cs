using UnityEngine;

public enum WasteType
{
    Plastic,
    Paper,
    Organic
}

public enum EnvironmentState
{
    Polluted,
    Recovering,
    Restored
}

public interface IInteractable
{
    string GetInteractionPrompt();
    bool CanInteract(PlayerInteraction player);
    void Interact(PlayerInteraction player);
}
