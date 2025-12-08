using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 4f; // Tốc độ đi bộ
    public float sprintMultiplier = 1.6f;// Hệ số chạy
    public float rotationSmoothTime = 0.08f;// Thời gian làm mượt quay

    [Header("Jump & Gravity")]
    public float gravity = -18f;// Lực trọng lực
    public float jumpHeight = 1.6f;// Chiều cao nhảy
    [Tooltip("Small downward velocity when grounded to stick to slopes")]
    public float groundedStick = -2f;// Vận tốc nhỏ khi chạm đất để bám vào dốc

    [Header("Ground Check")]
    public Transform groundCheck; // Điểm kiểm tra chạm đất
    public float groundCheckRadius = 0.15f;
    public LayerMask groundMask; // Lớp mặt đất

    [Header("References")]
    public Transform cameraTransform; // Tham chiếu đến camera
    public Animator animator;
    private InputAction moveAction;
    private InputAction sprintAction;
    private InputAction jumpAction;

    CharacterController characterController;
    Vector3 velocity;
    float turnSmoothVelocity;
    Vector2 moveInput = Vector2.zero;
    bool sprintPressed = false;
    bool jumpPressed = false;

    bool groundedCached = false;
    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        moveAction = new InputAction("Move", InputActionType.Value, "<Gamepad>/leftStick");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");

    }
    void OnEnable()
    {
        moveAction.Enable();
        sprintAction.Enable();
        jumpAction.Enable();


        sprintAction.performed += OnSprintPerformed;
        sprintAction.canceled += OnSprintCanceled;
        jumpAction.performed += OnJumpPerformed;

    }
    void OnDisable()
    {
        sprintAction.performed -= OnSprintPerformed;
        sprintAction.canceled -= OnSprintCanceled;
        jumpAction.performed -= OnJumpPerformed;

        moveAction.Disable();
        sprintAction.Disable();
        jumpAction.Disable();

    }
    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        groundedCached = ComputeIsGrounded();
        HandleMovement();
        if (animator != null) UpdateAnimator();
    }
    //void ReadInput()
    //{
    //    // Move vector
    //    if (moveAction != null)
    //        moveInput = moveAction.action.ReadValue<Vector2>();
    //    else
    //        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));

    //    // If buttons aren't assigned, fallback to polling keyboard/mouse
    //    if (sprintAction == null)
    //        sprintPressed = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

    //    if (jumpAction == null)
    //        jumpPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

    //    if (attackAction == null)
    //        attackPressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    //}
    void HandleMovement()
    {
        bool grounded = groundedCached;

        if (grounded && velocity.y < 0f)
            velocity.y = groundedStick;

        // Camera-relative directions
        Vector3 forward = (cameraTransform != null) ? cameraTransform.forward : Vector3.forward;
        Vector3 right = (cameraTransform != null) ? cameraTransform.right : Vector3.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();

        Vector3 desiredMove = forward * moveInput.y + right * moveInput.x;
        float inputMagnitude = Mathf.Clamp01(desiredMove.magnitude);

        float speed = walkSpeed * (sprintPressed ? sprintMultiplier : 1f);

        // Movement + rotation
        if (desiredMove.sqrMagnitude > 0.0001f)
        {
            // rotate toward movement direction
            float targetAngle = Mathf.Atan2(desiredMove.x, desiredMove.z) * Mathf.Rad2Deg;
            float smoothAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

            Vector3 move = desiredMove.normalized * speed * inputMagnitude;
            characterController.Move(move * Time.deltaTime);
        }

        // Jump
        if (jumpPressed && grounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpPressed = false;
            if (animator != null)
                animator.SetTrigger("Jump");
        }

        // Gravity apply
        velocity.y += gravity * Time.deltaTime;
        characterController.Move(velocity * Time.deltaTime);

    }
    bool ComputeIsGrounded()
    {
        if (characterController == null) return false;

        // fast check
        if (characterController.isGrounded) return true;

        if (groundCheck != null)
        {
            // Explicitly ignore trigger colliders and use provided mask.
            Vector3 checkPos = groundCheck.position + Vector3.down * 0.02f;
            return Physics.CheckSphere(checkPos, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
        }

        // fallback
        return characterController.isGrounded;
    }
    void OnSprintPerformed(InputAction.CallbackContext ctx) => sprintPressed = true;
    void OnSprintCanceled(InputAction.CallbackContext ctx) => sprintPressed = false;
    void OnJumpPerformed(InputAction.CallbackContext ctx) => jumpPressed = true;
    
    void UpdateAnimator()
    {

        float speedParam = new Vector2(moveInput.x, moveInput.y).magnitude * (sprintPressed ? sprintMultiplier : 1f);
        animator.SetFloat("Speed", speedParam, 0.05f, Time.deltaTime);
        animator.SetBool("IsGrounded", groundedCached);
        animator.SetBool("isWalking", speedParam > 0.1f);
        animator.SetBool("isRunning", sprintPressed);
    }
    public void ForceJump() => jumpPressed = true;
    public void ForceSprint(bool on) => sprintPressed = on;
    public void DisableAllInput()
    {
        moveAction.Disable();
        sprintAction.Disable();
        jumpAction.Disable();

    }

}
