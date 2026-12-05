using UnityEngine;

/// <summary>
/// Adds gentle wind sway to shoreline grass & wildflower clumps.
/// </summary>
public class GrassSway : MonoBehaviour
{
    public float swaySpeed = 1.6f;
    public float swayAngle = 5f;
    private float phase;
    private Quaternion baseRotation;

    void Start()
    {
        baseRotation = transform.localRotation;
        phase = (transform.position.x * 0.7f + transform.position.z * 0.9f);
    }

    void Update()
    {
        float tilt = Mathf.Sin(Time.time * swaySpeed + phase) * swayAngle;
        transform.localRotation = baseRotation * Quaternion.Euler(tilt, 0f, tilt * 0.5f);
    }
}
