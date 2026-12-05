using UnityEngine;

/// <summary>
/// Forest Gate / magical barrier leading toward the Heart Tree area.
/// Automatically opens once the Polluted Pond is restored (per GDD progression loop).
/// </summary>
public class ForestGate : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;
    public GameObject magicBarrier;
    public Collider blockingCollider;

    private bool unlocked = false;
    private float openProgress = 0f;

    public void UnlockPath()
    {
        unlocked = true;
        if (magicBarrier != null)
            magicBarrier.SetActive(false);
        if (blockingCollider != null)
            blockingCollider.enabled = false;
    }

    void Update()
    {
        if (unlocked && openProgress < 1f)
        {
            openProgress = Mathf.MoveTowards(openProgress, 1f, Time.deltaTime * 0.8f);
            float angle = Mathf.SmoothStep(0f, 85f, openProgress);

            if (leftDoor != null)
                leftDoor.localRotation = Quaternion.Euler(0f, -angle, 0f);
            if (rightDoor != null)
                rightDoor.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
