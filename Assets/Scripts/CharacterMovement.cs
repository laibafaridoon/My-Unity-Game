using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class CharacterMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 10f;

    [Header("Jump & Gravity")]
    public float jumpHeight = 1.8f;
    public float gravity = -20f;

    private CharacterController controller;
    private Animator animator;
    private Vector3 verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null)
            controller = GetComponentInChildren<CharacterController>();

        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator == null)
            animator = GetComponentInParent<Animator>();
    }

    void Update()
    {
        float horizontal = 0f;
        float vertical = 0f;
        bool isRunning = false;
        bool jumpPressed = false;

        // 1. Read input from New Input System (Keyboard & Gamepad)
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;

            if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)
                isRunning = true;

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                jumpPressed = true;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (Mathf.Abs(stick.x) > 0.1f) horizontal = stick.x;
            if (Mathf.Abs(stick.y) > 0.1f) vertical = stick.y;

            if (Gamepad.current.buttonSouth.wasPressedThisFrame)
                jumpPressed = true;

            if (Gamepad.current.leftStickButton.isPressed)
                isRunning = true;
        }
#endif

        // 2. Fallback to Legacy Input (if active / needed)
        try
        {
            if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
            {
                horizontal = Input.GetAxisRaw("Horizontal");
                vertical = Input.GetAxisRaw("Vertical");
            }

            if (!isRunning)
                isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (!jumpPressed)
                jumpPressed = Input.GetKeyDown(KeyCode.Space);
        }
        catch (System.InvalidOperationException)
        {
            // Legacy input disabled in Player Settings, ignore safely
        }

        // 3. Calculate movement direction relative to Main Camera
        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;

        Camera cam = Camera.main;
        if (cam != null)
        {
            forward = cam.transform.forward;
            right = cam.transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
        }

        Vector3 moveDirection = (forward * vertical + right * horizontal);
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        bool isMoving = moveDirection.magnitude > 0.1f;
        float currentSpeed = (isRunning && isMoving) ? runSpeed : walkSpeed;

        // 4. Ground check & Jump
        if (controller.isGrounded && verticalVelocity.y < 0f)
        {
            verticalVelocity.y = -2f;
        }

        if (controller.isGrounded && jumpPressed)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (animator != null)
                animator.SetTrigger("Jump");
        }

        // Apply gravity
        verticalVelocity.y += gravity * Time.deltaTime;

        // 5. Move CharacterController
        Vector3 totalMovement = (moveDirection * currentSpeed + verticalVelocity) * Time.deltaTime;
        controller.Move(totalMovement);

        // 6. Smooth rotation towards movement direction
        if (isMoving && moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // 7. Update Animator parameter
        if (animator != null)
        {
            float animationSpeed = 0f;
            if (isMoving)
                animationSpeed = isRunning ? 1.5f : 1f;

            animator.SetFloat("Speed", animationSpeed);
        }
    }
}