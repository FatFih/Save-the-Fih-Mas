using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;


[RequireComponent(typeof(CharacterController))]
public class DoomPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;
    public float runMultiplier = 1.6f;
    public float gravity = -30f;

    [Header("Turning")]
    public float mouseSensitivity = 0.15f;
    [Tooltip("Turn speed for the left/right arrow keys (degrees per second).")]
    public float keyTurnSpeed = 180f;
    [Tooltip("How far you can look up/down (degrees).")]
    public float maxLookAngle = 85f;
    public bool invertY = false;
    [Tooltip("Found automatically if left empty.")]
    public Transform cameraTransform;

    public bool canMove = true;

    private CharacterController controller;
    private float verticalVelocity;
    private float pitch;

    public float Pitch => pitch;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
    }

    private void Start() => SetCursorLocked(true);

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null) return;
        float dt = Time.deltaTime;

        // --- Cursor ---
        if (kb.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
        else if (canMove && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                 Cursor.lockState != CursorLockMode.Locked && !IsPointerOverUI()) SetCursorLocked(true);

        // --- Input ---
        float forward = 0f, strafe = 0f, turn = 0f;
        if (canMove)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forward += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forward -= 1f;
            if (kb.dKey.isPressed) strafe += 1f;
            if (kb.aKey.isPressed) strafe -= 1f;
            if (kb.rightArrowKey.isPressed) turn += keyTurnSpeed * dt;
            if (kb.leftArrowKey.isPressed) turn -= keyTurnSpeed * dt;

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                turn += delta.x;

                if (cameraTransform != null)
                {
                    pitch += invertY ? delta.y : -delta.y;
                    pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);
                    cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
            }
        }

        // --- Turn ---
        transform.Rotate(0f, turn, 0f);

        // --- Move ---
        float speed = moveSpeed * (kb.leftShiftKey.isPressed ? runMultiplier : 1f);
        Vector3 move = Vector3.ClampMagnitude(transform.forward * forward + transform.right * strafe, 1f) * speed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * dt;
        move.y = verticalVelocity;

        controller.Move(move * dt);
    }

    // So clicking a UI slider/button (e.g. in a settings menu) doesn't re-lock the mouse.
    private static bool IsPointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
