using UnityEngine;

/// <summary>
/// Lumi – the friendly magical fox companion from the Whisper Woods GDD.
/// Follows the player smoothly across terrain, animates legs/tail/ears,
/// gives hints without solving the puzzle directly, and reacts to progress.
/// </summary>
public class LumiCompanion : MonoBehaviour, IInteractable
{
    [Header("Follow Settings")]
    public Transform playerTransform;
    public Vector3 followOffset = new Vector3(-1.6f, 0f, -1.4f);
    public float followDistance = 2.0f;
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 7.0f;
    public float turnSpeed = 8f;

    [Header("Animation Parts")]
    public Transform bodyRoot;
    public Transform tailPivot;
    public Transform[] legs; // FL, FR, BL, BR
    public Transform headPivot;
    public ParticleSystem magicAura;

    private Terrain activeTerrain;
    private float animTimer;
    private int hintIndex = 0;

    void Start()
    {
        activeTerrain = Terrain.activeTerrain;
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
        SnapToTerrain();
    }

    void Update()
    {
        if (playerTransform == null) return;

        // Desired spot beside/behind player
        Vector3 desiredWorld = playerTransform.TransformPoint(followOffset);
        Vector3 toTarget = desiredWorld - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        bool isMoving = false;
        float speedNorm = 0f;

        if (dist > 0.45f)
        {
            float distToPlayer = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(playerTransform.position.x, 0f, playerTransform.position.z));

            if (distToPlayer > followDistance || dist > 1.2f)
            {
                isMoving = true;
                float moveSpeed = distToPlayer > 5.0f ? sprintSpeed : walkSpeed;
                speedNorm = Mathf.Clamp01(moveSpeed / walkSpeed);

                Vector3 dir = toTarget.normalized;
                transform.position += dir * (moveSpeed * Time.deltaTime);

                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);
                }
            }
        }

        if (!isMoving)
        {
            // Look gently toward player when standing beside them
            Vector3 lookToPlayer = playerTransform.position - transform.position;
            lookToPlayer.y = 0f;
            if (lookToPlayer.sqrMagnitude > 0.05f)
            {
                Quaternion lookRot = Quaternion.LookRotation(lookToPlayer.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, (turnSpeed * 0.5f) * Time.deltaTime);
            }
        }

        SnapToTerrain();
        AnimateFox(isMoving, speedNorm);
    }

    private void SnapToTerrain()
    {
        if (activeTerrain == null) activeTerrain = Terrain.activeTerrain;
        if (activeTerrain != null)
        {
            float y = activeTerrain.SampleHeight(transform.position) + activeTerrain.transform.position.y;
            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, y, Time.deltaTime * 15f);
            transform.position = pos;
        }
    }

    private void AnimateFox(bool isMoving, float speedNorm)
    {
        animTimer += Time.deltaTime * (isMoving ? 9f * Mathf.Max(1f, speedNorm) : 2.5f);

        // Gentle breathing / bouncing
        if (bodyRoot != null)
        {
            float bob = isMoving ? Mathf.Abs(Mathf.Sin(animTimer)) * 0.06f : Mathf.Sin(animTimer) * 0.02f;
            Vector3 lp = bodyRoot.localPosition;
            lp.y = bob;
            bodyRoot.localPosition = lp;
        }

        // Cute fluffy tail wag
        if (tailPivot != null)
        {
            float wagAmp = isMoving ? 24f : 12f;
            tailPivot.localRotation = Quaternion.Euler(20f, Mathf.Sin(animTimer * 1.4f) * wagAmp, 0f);
        }

        // Subtle head curiosity tilt
        if (headPivot != null)
        {
            float nod = isMoving ? Mathf.Sin(animTimer * 2f) * 4f : Mathf.Sin(animTimer) * 3f;
            headPivot.localRotation = Quaternion.Euler(nod, 0f, Mathf.Sin(animTimer * 0.5f) * 3f);
        }

        // 4-leg trot animation
        if (legs != null && legs.Length == 4)
        {
            float swing = isMoving ? Mathf.Sin(animTimer) * 32f : 0f;
            if (legs[0] != null) legs[0].localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (legs[1] != null) legs[1].localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (legs[2] != null) legs[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (legs[3] != null) legs[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
        }
    }

    public string GetInteractionPrompt() => "Talk to Lumi (Get Hint)";

    public bool CanInteract(PlayerInteraction player) => true;

    public void Interact(PlayerInteraction player)
    {
        GiveContextHint(player != null ? player.HeldItem : null);
    }

    public void GiveContextHint(WasteItem heldItem)
    {
        if (GameManager.Instance == null || GameManager.Instance.hud == null) return;

        if (GameManager.Instance.pondRestored)
        {
            Say("Look how clear and sparkling the pond is now! Follow the glowing path beyond the gate toward the Heart Tree!");
            return;
        }

        if (heldItem != null)
        {
            string clue = heldItem.wasteType switch
            {
                WasteType.Plastic => $"You're holding {heldItem.itemName}! Think about what it's made of — bottles and cups belong in the Blue Plastic bin!",
                WasteType.Paper => $"That {heldItem.itemName} is made from trees! Look for the Yellow Paper bin near the pond.",
                WasteType.Organic => $"{heldItem.itemName} comes from nature and can become compost! Try the Green Organic bin.",
                _ => "Take that item to the matching recycling bin near the pond!"
            };
            Say(clue);
            return;
        }

        string[] hints = new string[]
        {
            "Look near the pond shore — trash like plastic bottles, paper, and fruit scraps are making the water muddy!",
            "Walk up to any waste item around the pond and press E to pick it up, then bring it to the matching bin.",
            "Remember: Blue is for Plastic, Yellow is for Paper, and Green is for Organic waste. Tiko is counting on us!"
        };

        Say(hints[hintIndex % hints.Length]);
        hintIndex++;
    }

    public void ShowHandsFullHint(WasteItem heldItem)
    {
        Say($"Your hands are already holding {heldItem.itemName}! Sort it into a bin first before picking up more.");
    }

    public void ReactToPickup(WasteType type, string itemName)
    {
        Say($"Nice find! Now let's decide which bin {itemName} belongs in.");
    }

    public void ReactToCorrectSort(WasteType type, string itemName, int done, int total)
    {
        if (done == total / 2)
            Say($"Awesome! That's {done}/{total} cleaned — look! The pond water is already starting to look clearer!");
        else
            Say($"Well done! {itemName} sorted into {type}. ({done}/{total} cleaned)");
    }

    public void GiveSortingHint(WasteType heldType, WasteType wrongBin)
    {
        Say($"Oops, not the {wrongBin} bin! Look closely at the item — it's {heldType}. Try again, you've got this!");
    }

    public void CelebrateRestoration()
    {
        if (magicAura != null)
            magicAura.Play();
        Say("Hooray! We cleaned the Polluted Pond! Look — the water is sparkling and the forest path gate just opened!");
    }

    private void Say(string msg)
    {
        if (GameManager.Instance != null && GameManager.Instance.hud != null)
            GameManager.Instance.hud.ShowDialogue("Lumi", msg, 5.0f, isLumi: true);
    }
}
