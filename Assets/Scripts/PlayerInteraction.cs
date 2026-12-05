using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Handles player interaction (Press E) with nearby NPCs, waste items, sorting bins, and crystals,
/// plus Press H for a friendly hint from Lumi.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float interactionRange = 3.0f;
    public Transform carryAnchor;

    public WasteItem HeldItem { get; private set; }
    private IInteractable currentTarget;

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            return;

        FindClosestInteractable();

        bool interactPressed = false;
        bool hintPressed = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame) interactPressed = true;
            if (Keyboard.current.hKey.wasPressedThisFrame) hintPressed = true;
        }
#endif
        try
        {
            if (!interactPressed && Input.GetKeyDown(KeyCode.E)) interactPressed = true;
            if (!hintPressed && Input.GetKeyDown(KeyCode.H)) hintPressed = true;
        }
        catch (System.InvalidOperationException) { }

        if (interactPressed && currentTarget != null)
        {
            currentTarget.Interact(this);
        }

        if (hintPressed && GameManager.Instance != null && GameManager.Instance.lumi != null)
        {
            GameManager.Instance.lumi.GiveContextHint(HeldItem);
        }
    }

    private void FindClosestInteractable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.8f, interactionRange);
        float bestDist = float.MaxValue;
        IInteractable bestTarget = null;

        foreach (var hit in hits)
        {
            if (hit == null || hit.gameObject == gameObject) continue;

            var interactable = hit.GetComponentInParent<IInteractable>();
            if (interactable == null) continue;
            if (!interactable.CanInteract(this)) continue;

            float dist = Vector3.Distance(transform.position, hit.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                bestTarget = interactable;
            }
        }

        currentTarget = bestTarget;

        if (GameManager.Instance != null && GameManager.Instance.hud != null)
        {
            string prompt = currentTarget != null ? $"[E] {currentTarget.GetInteractionPrompt()}" : "";
            GameManager.Instance.hud.ShowInteractionPrompt(prompt);
        }
    }

    public bool PickupWaste(WasteItem item)
    {
        if (HeldItem != null)
        {
            if (GameManager.Instance != null && GameManager.Instance.lumi != null)
                GameManager.Instance.lumi.ShowHandsFullHint(HeldItem);
            return false;
        }

        HeldItem = item;
        item.OnPickedUp(carryAnchor != null ? carryAnchor : transform);

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.hud != null)
                GameManager.Instance.hud.SetHeldItem(HeldItem);
            GameManager.Instance.OnWastePickedUp(item);
        }
        return true;
    }

    public void ConsumeHeldWaste()
    {
        if (HeldItem != null)
        {
            Destroy(HeldItem.gameObject);
            HeldItem = null;
        }

        if (GameManager.Instance != null && GameManager.Instance.hud != null)
            GameManager.Instance.hud.SetHeldItem(null);
    }
}
