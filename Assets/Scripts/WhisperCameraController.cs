using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Smooth, non-spinning third-person follow camera for Whisper Woods.
/// Supports gentle mouse-drag orbit (Right Mouse Button) or Q/E keys,
/// scroll-wheel zoom, and terrain height clamping so hills never block the view.
/// </summary>
public class WhisperCameraController : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 1.3f, 0f);

    [Header("Orbit & Distance")]
    public float distance = 6.2f;
    public float minDistance = 3.8f;
    public float maxDistance = 9.5f;
    public float yaw = -115f;     // Initial angle looking from player spawn toward Pond & Heart Tree
    public float pitch = 22f;
    public float minPitch = 10f;
    public float maxPitch = 52f;

    [Header("Responsiveness")]
    public float followSmooth = 10f;
    public float orbitSpeed = 140f;
    public float keyOrbitSpeed = 85f;
    public float zoomSpeed = 2.5f;

    private Vector3 currentLookTarget;
    private bool initialized = false;

    void Start()
    {
        if (target == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
        }
        if (target != null)
        {
            currentLookTarget = target.position + targetOffset;
            initialized = true;
            UpdateCameraTransform(instant: true);
        }
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        if (!initialized)
        {
            currentLookTarget = target.position + targetOffset;
            initialized = true;
        }

        HandleInput();
        UpdateCameraTransform(instant: false);
    }

    private void HandleInput()
    {
        float yawDelta = 0f;
        float pitchDelta = 0f;
        float scrollDelta = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            if (Mouse.current.rightButton.isPressed)
            {
                Vector2 md = Mouse.current.delta.ReadValue();
                yawDelta += md.x * 0.25f;
                pitchDelta -= md.y * 0.20f;
            }
            scrollDelta = Mouse.current.scroll.ReadValue().y * 0.01f;
        }
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed) yawDelta -= keyOrbitSpeed * Time.deltaTime;
            if (Keyboard.current.rKey.isPressed) yawDelta += keyOrbitSpeed * Time.deltaTime;
        }
#endif
        try
        {
            if (Mathf.Approximately(yawDelta, 0f) && Input.GetMouseButton(1))
            {
                yawDelta += Input.GetAxis("Mouse X") * orbitSpeed * Time.deltaTime;
                pitchDelta -= Input.GetAxis("Mouse Y") * orbitSpeed * Time.deltaTime;
            }
            if (Mathf.Approximately(scrollDelta, 0f))
            {
                scrollDelta = Input.GetAxis("Mouse ScrollWheel") * 4f;
            }
        }
        catch (System.InvalidOperationException) { }

        yaw += yawDelta;
        pitch = Mathf.Clamp(pitch + pitchDelta, minPitch, maxPitch);
        distance = Mathf.Clamp(distance - scrollDelta * zoomSpeed, minDistance, maxDistance);
    }

    private void UpdateCameraTransform(bool instant)
    {
        Vector3 desiredLook = target.position + targetOffset;
        currentLookTarget = instant
            ? desiredLook
            : Vector3.Lerp(currentLookTarget, desiredLook, followSmooth * Time.deltaTime);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPos = currentLookTarget - (rot * Vector3.forward) * distance;

        // Keep camera above terrain so hills never clip the view
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float groundY = t.SampleHeight(desiredPos) + t.transform.position.y + 1.0f;
            if (desiredPos.y < groundY)
                desiredPos.y = groundY;
        }

        transform.position = instant
            ? desiredPos
            : Vector3.Lerp(transform.position, desiredPos, followSmooth * Time.deltaTime);

        transform.LookAt(currentLookTarget);
    }
}
