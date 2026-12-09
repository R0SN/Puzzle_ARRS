using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintMultiplier = 1.6f;

    [Header("Jump & Gravity")]
    public float jumpHeight = 2f;
    public float gravity = -30f;           // Base gravity (pulling you down)
    public float fallMultiplier = 2.5f;    // Multiplies gravity when falling for a snappy drop
    public float lowJumpMultiplier = 2f;   // Multiplies gravity if you release Space early (Jump Cutting)

    [Header("Jump Feel")]
    public float coyoteTime = 0.15f;
    public float jumpBufferTime = 0.15f;
    public LayerMask groundLayers = ~0;

    [Header("Camera")]
    public Transform cameraTransform;

    [Header("Animator")]
    public Animator animator;
    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int IsSprintingHash = Animator.StringToHash("isSprinting");

    private CharacterController controller;
    private float verticalVelocity;
    private float coyoteCounter;
    private float jumpBufferCounter;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // 1. Jump Input
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        // 2. Movement Input
        float horizontal = 0f;
        float vertical = 0f;
        if (Keyboard.current.aKey.isPressed) horizontal--;
        if (Keyboard.current.dKey.isPressed) horizontal++;
        if (Keyboard.current.sKey.isPressed) vertical--;
        if (Keyboard.current.wKey.isPressed) vertical++;

        Vector3 input = Vector3.ClampMagnitude(new Vector3(horizontal, 0f, vertical), 1f);
        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed && Keyboard.current.wKey.isPressed;

        // 3. Camera-Relative Direction
        Vector3 moveDirection = Vector3.zero;
        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward; forward.y = 0; forward.Normalize();
            Vector3 right = cameraTransform.right; right.y = 0; right.Normalize();
            moveDirection = forward * input.z + right * input.x;
        }
        else
        {
            moveDirection = transform.forward * input.z + transform.right * input.x;
        }

        // 4. Ground Check
        bool grounded = controller.isGrounded;
        if (!grounded)
        {
            Vector3 bottom = transform.position + controller.center + Vector3.down * (controller.height * 0.5f);
            grounded = Physics.CheckSphere(bottom + Vector3.up * 0.1f, 0.2f, groundLayers, QueryTriggerInteraction.Ignore);
        }

        if (grounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = -2f;
            coyoteCounter = coyoteTime;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        // 5. Jump Execution
        if (coyoteCounter > 0f && jumpBufferCounter > 0f)
        {
            // Equation derived from Physics: v = sqrt(-2 * g * h)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            coyoteCounter = 0f;
            jumpBufferCounter = 0f;
        }

        // 6. Dynamic Gravity (The Secret Sauce for Game Feel)
        float currentGravity = gravity;
        
        if (verticalVelocity < 0)
        {
            // Falling: Apply extra gravity for a snappy drop
            currentGravity *= fallMultiplier;
        }
        else if (verticalVelocity > 0 && !Keyboard.current.spaceKey.isPressed)
        {
            // Jumping up, but released Space early (Jump Cutting / Short Hop)
            currentGravity *= lowJumpMultiplier;
        }

        verticalVelocity += currentGravity * Time.deltaTime;

        // 7. Move
        float currentSpeed = moveSpeed * (wantsSprint ? sprintMultiplier : 1f);
        Vector3 velocity = moveDirection * currentSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // 8. Animator Sync
        if (animator != null)
        {
            bool hasInput = input.sqrMagnitude > 0.01f;
            animator.SetBool(IsWalkingHash, hasInput);
            animator.SetBool(IsSprintingHash, hasInput && wantsSprint);
        }
    }
}