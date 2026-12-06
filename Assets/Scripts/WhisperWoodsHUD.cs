using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Controls all child-friendly HUD elements for Whisper Woods:
/// Forest Health, XP, Magic Crystals, Mission Objective, Held Item,
/// Interaction Prompt, Lumi/Tiko Dialogue Box, Celebration Banner, and Pause Menu.
/// </summary>
public class WhisperWoodsHUD : MonoBehaviour
{
    [Header("Top-Left Stats")]
    public Slider forestHealthSlider;
    public Image forestHealthFill;
    public TMP_Text forestHealthText;
    public TMP_Text xpText;
    public TMP_Text crystalsText;
    public GameObject heldItemPanel;
    public TMP_Text heldItemText;
    public Image heldItemBadge;

    [Header("Top-Right Objective")]
    public TMP_Text objectiveText;

    [Header("Center Prompt")]
    public GameObject interactionPromptObj;
    public TMP_Text interactionPromptText;

    [Header("Dialogue Box")]
    public GameObject dialoguePanel;
    public TMP_Text speakerNameText;
    public TMP_Text dialogueBodyText;
    public Image speakerBadge;

    [Header("Restoration Celebration Banner")]
    public GameObject celebrationBanner;

    [Header("Pause Menu")]
    public GameObject pausePanel;

    [Header("Level Complete Menu")]
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteStatsText;

    private Coroutine dialogueRoutine;
    private Coroutine bannerRoutine;

    void Start()
    {
        if (interactionPromptObj != null) interactionPromptObj.SetActive(false);
        if (heldItemPanel != null) heldItemPanel.SetActive(false);
        if (celebrationBanner != null) celebrationBanner.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
    }

    public void RefreshStats(float health, int xp, int crystals, string objective)
    {
        if (forestHealthSlider != null)
            forestHealthSlider.value = health / 100f;

        if (forestHealthFill != null)
        {
            Color unhealthy = new Color(0.75f, 0.52f, 0.18f, 1f);
            Color healthy = new Color(0.22f, 0.85f, 0.38f, 1f);
            forestHealthFill.color = Color.Lerp(unhealthy, healthy, health / 100f);
        }

        if (forestHealthText != null)
            forestHealthText.text = $"Forest Health: {Mathf.RoundToInt(health)}%";

        if (xpText != null)
            xpText.text = $"XP: {xp}";

        if (crystalsText != null)
            crystalsText.text = $"Crystals: {crystals}";

        if (objectiveText != null)
            objectiveText.text = objective;
    }

    public void SetHeldItem(WasteItem item)
    {
        if (heldItemPanel == null) return;

        if (item == null)
        {
            heldItemPanel.SetActive(false);
            return;
        }

        heldItemPanel.SetActive(true);
        if (heldItemText != null)
            heldItemText.text = $"Carrying: {item.itemName} ({item.wasteType})";

        if (heldItemBadge != null)
        {
            switch (item.wasteType)
            {
                case WasteType.Plastic: heldItemBadge.color = new Color(0.20f, 0.62f, 0.95f); break;
                case WasteType.Paper: heldItemBadge.color = new Color(0.95f, 0.78f, 0.22f); break;
                case WasteType.Organic: heldItemBadge.color = new Color(0.28f, 0.78f, 0.34f); break;
            }
        }
    }

    public void ShowInteractionPrompt(string prompt)
    {
        if (interactionPromptObj == null) return;

        if (string.IsNullOrEmpty(prompt))
        {
            interactionPromptObj.SetActive(false);
        }
        else
        {
            interactionPromptObj.SetActive(true);
            if (interactionPromptText != null)
                interactionPromptText.text = prompt;
        }
    }

    public void ShowDialogue(string speaker, string message, float duration = 4.5f, bool isLumi = true)
    {
        if (dialoguePanel == null) return;

        if (dialogueRoutine != null)
            StopCoroutine(dialogueRoutine);

        dialoguePanel.SetActive(true);
        if (speakerNameText != null)
            speakerNameText.text = speaker;
        if (dialogueBodyText != null)
            dialogueBodyText.text = message;
        if (speakerBadge != null)
        {
            speakerBadge.color = isLumi
                ? new Color(0.95f, 0.52f, 0.16f, 1f)  // Warm Fox Orange for Lumi
                : new Color(0.22f, 0.72f, 0.45f, 1f); // Friendly Turtle Green for Tiko
        }

        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayDialogue();

        dialogueRoutine = StartCoroutine(HideDialogueAfter(duration));
    }

    private IEnumerator HideDialogueAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    public void ShowRestorationBanner()
    {
        if (celebrationBanner == null) return;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerSequence());
    }

    private IEnumerator BannerSequence()
    {
        celebrationBanner.SetActive(true);
        yield return new WaitForSeconds(4.5f);
        celebrationBanner.SetActive(false);
    }

    public void SetPauseVisible(bool visible)
    {
        if (pausePanel != null)
            pausePanel.SetActive(visible);
    }

    public void ShowLevelComplete(int xp, int crystals, float health)
    {
        if (celebrationBanner != null)
            celebrationBanner.SetActive(false);

        if (levelCompleteStatsText != null)
            levelCompleteStatsText.text = $"Forest Health: {Mathf.RoundToInt(health)}%\nTotal XP Earned: {xp}\nMagic Crystals Collected: {crystals}";

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(true);
    }
}
