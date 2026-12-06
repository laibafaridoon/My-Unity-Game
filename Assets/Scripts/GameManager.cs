using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Central coordinator for Whisper Woods (Polluted Pond 60% vertical slice).
/// Manages mission state, XP, Magic Crystals, Forest Health, and environment restoration.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Progression & Rewards")]
    public int xp = 0;
    public int magicCrystals = 0;
    [Range(0f, 100f)] public float forestHealth = 25f;

    [Header("Polluted Pond Mission")]
    public int totalWasteItems = 6;
    public int sortedWasteCount = 0;
    public bool talkedToTiko = false;
    public bool pondRestored = false;
    public bool heartTreeAwakened = false;

    [Header("Scene References")]
    public PondEnvironment pondEnvironment;
    public LumiCompanion lumi;
    public TikoNPC tiko;
    public ForestGate forestGate;
    public WhisperWoodsHUD hud;
    public GameObject rewardCrystalsRoot;
    public GameObject heartTreeWaypoint;

    public bool IsPaused { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (rewardCrystalsRoot != null)
            rewardCrystalsRoot.SetActive(false);

        if (heartTreeWaypoint != null)
            heartTreeWaypoint.SetActive(false);

        UpdateAllUI();

        // Opening welcome from Lumi
        if (hud != null)
        {
            hud.ShowDialogue(
                "Lumi",
                "Welcome to Whisper Woods! Look ahead — something is wrong with the pond. Let's check on Tiko the turtle!",
                4.8f,
                isLumi: true
            );
        }
    }

    void Update()
    {
        bool escapePressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            escapePressed = true;
#endif
        try
        {
            if (!escapePressed && Input.GetKeyDown(KeyCode.Escape))
                escapePressed = true;
        }
        catch (System.InvalidOperationException) { }

        if (escapePressed)
        {
            TogglePause();
        }
    }

    public void OnTalkedToTiko()
    {
        if (!talkedToTiko)
        {
            talkedToTiko = true;
            AddRewards(15, 0);
            UpdateAllUI();
        }
    }

    public void OnWastePickedUp(WasteItem item)
    {
        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayPickup();

        if (lumi != null)
            lumi.ReactToPickup(item.wasteType, item.itemName);

        UpdateAllUI();
    }

    public void OnWasteSortedCorrectly(WasteType type, string itemName)
    {
        sortedWasteCount++;
        float progress = Mathf.Clamp01((float)sortedWasteCount / Mathf.Max(1, totalWasteItems));
        forestHealth = Mathf.Lerp(25f, 100f, progress);

        AddRewards(25, 1);

        if (pondEnvironment != null)
            pondEnvironment.SetRestorationProgress(progress);

        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlaySuccess();

        if (sortedWasteCount >= totalWasteItems && !pondRestored)
        {
            CompletePondRestoration();
        }
        else if (lumi != null)
        {
            lumi.ReactToCorrectSort(type, itemName, sortedWasteCount, totalWasteItems);
        }

        UpdateAllUI();
    }

    public void OnWrongBinAttempt(WasteType heldType, WasteType binType)
    {
        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayHint();

        if (lumi != null)
            lumi.GiveSortingHint(heldType, binType);
    }

    public void OnCrystalCollected(int crystalAmount, int xpBonus)
    {
        AddRewards(xpBonus, crystalAmount);
        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayReward();
        UpdateAllUI();
    }

    private void CompletePondRestoration()
    {
        pondRestored = true;
        forestHealth = 100f;
        AddRewards(100, 3);

        if (pondEnvironment != null)
            pondEnvironment.SetRestorationProgress(1f);

        if (tiko != null)
            tiko.SetRestoredState();

        if (forestGate != null)
            forestGate.UnlockPath();

        if (rewardCrystalsRoot != null)
            rewardCrystalsRoot.SetActive(true);

        if (heartTreeWaypoint != null)
            heartTreeWaypoint.SetActive(true);

        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayUnlock();

        if (lumi != null)
            lumi.CelebrateRestoration();

        if (hud != null)
            hud.ShowRestorationBanner();
    }

    public void OnHeartTreeAwakened()
    {
        if (heartTreeAwakened) return;
        heartTreeAwakened = true;
        AddRewards(150, 2);

        if (AudioFeedbackManager.Instance != null)
            AudioFeedbackManager.Instance.PlayUnlock();

        if (hud != null)
        {
            hud.ShowDialogue(
                "Lumi",
                "You awakened the Heart Tree! Look how bright the forest shines now — Level 1 Complete!",
                6.0f,
                isLumi: true
            );
            hud.ShowLevelComplete(xp, magicCrystals, forestHealth);
        }

        UpdateAllUI();
    }

    public void AddRewards(int xpAmount, int crystalAmount)
    {
        xp += xpAmount;
        magicCrystals += crystalAmount;
        UpdateAllUI();
    }

    public string GetCurrentObjectiveText()
    {
        if (heartTreeAwakened)
            return "Level 1 Complete! The Polluted Pond is clean and the Heart Tree is awakened!";
        if (pondRestored)
            return "Pond Restored! Walk through the Wooden Gate & press [E] at the Heart Tree!";
        if (!talkedToTiko && sortedWasteCount == 0)
            return "Investigate the Polluted Pond & talk to Tiko or Lumi [Press E]";
        return $"Clean the Polluted Pond: Sort waste into bins ({sortedWasteCount}/{totalWasteItems})";
    }

    public void UpdateAllUI()
    {
        if (hud != null)
            hud.RefreshStats(forestHealth, xp, magicCrystals, GetCurrentObjectiveText());
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f;
        if (hud != null)
            hud.SetPauseVisible(IsPaused);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (hud != null)
            hud.SetPauseVisible(false);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Main menu");
    }
}
