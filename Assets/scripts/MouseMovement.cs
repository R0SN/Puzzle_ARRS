using UnityEngine;
using UnityEngine.InputSystem;

public class MouseMovement : MonoBehaviour
{
    [Header("Player")]
    private Transform player;

    [Header("Camera Settings")]
    public float distance = 4f;
    public float height = 1.6f;
    public float mouseSensitivity = 0.1f;

    [Header("Camera Rotation")]
    public float minPitch = -89f;
    public float maxPitch = 89f;

    [Header("Collision")]
    public float collisionRadius = 0.25f;
    public float collisionPadding = 0.15f;
    public float minDistance = 0.5f;
    public LayerMask collisionLayers = ~0;

    private float yaw;
    private float pitch;

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
        }
        else
        {
            Debug.LogError("Player not found! Make sure your Player has the Player tag.");
            return;
        }

        // Start facing the player's current forward direction
        yaw = player.eulerAngles.y;
        pitch = 0f;

        LockCursor();
    }

    void LateUpdate()
    {
        if (player == null)
            return;

        HandleCursor();
        HandleMouseInput();

        // Player body faces camera yaw ONLY (not pitch, not movement direction).
        // This is the core Minecraft third-person behaviour.
        player.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Camera orbit around the player's head pivot
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = player.position + Vector3.up * height;
        Vector3 direction = orbit * Vector3.back;

        float targetDistance = distance;

        // Camera collision: pull in if something is between pivot and camera
        if (Physics.SphereCast(
            pivot,
            collisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            collisionLayers,
            QueryTriggerInteraction.Ignore))
        {
            targetDistance = Mathf.Max(minDistance, hit.distance - collisionPadding);
        }

        // Instant positioning — no smoothing for Minecraft feel
        transform.position = pivot + direction * targetDistance;
        transform.rotation = orbit;
    }

    void HandleMouseInput()
    {
        if (Mouse.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 mouse = Mouse.current.delta.ReadValue();

        yaw += mouse.x * mouseSensitivity;
        pitch -= mouse.y * mouseSensitivity;

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    void HandleCursor()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor();
        }
    }

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}