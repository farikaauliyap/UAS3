using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float sprintSpeed = 5.5f;
    [SerializeField] private float gravity = -15f;

    [Header("Mouse Look")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Crosshair")]
    [SerializeField] private bool showCrosshair = true;
    [SerializeField] private float crosshairSize = 6f;

    private CharacterController controller;
    private float pitch;
    private float verticalVelocity;
    private bool movementEnabled = true;
    private bool skipNextLookFrame;
    private Texture2D crosshairTex;

    public bool IsMovementEnabled => movementEnabled;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }

        if (cameraTransform != null)
        {
            float rawPitch = cameraTransform.localEulerAngles.x;
            pitch = rawPitch > 180f ? rawPitch - 360f : rawPitch;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        crosshairTex = new Texture2D(1, 1);
        crosshairTex.SetPixel(0, 0, new Color(0.75f, 0.96f, 1f, 0.9f));
        crosshairTex.Apply();
    }

    private void Start()
    {
        if (movementEnabled)
            SetCursorLocked(true);
    }

    private void OnDestroy()
    {
        if (crosshairTex != null) Destroy(crosshairTex);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        if (skipNextLookFrame)
        {
            skipNextLookFrame = false;
            return;
        }

        // Esc unlocks cursor for UI/stopping Play mode; left-click re-locks when free-roaming
        if (keyboard.escapeKey.wasPressedThisFrame && movementEnabled)
        {
            SetCursorLocked(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (movementEnabled && mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);
            return;
        }

        if (!movementEnabled) return;

        HandleLook(mouse);
        HandleMove(keyboard);
    }

    // Called later when entering/exiting Inspect mode to lock WASD & free the cursor
    public void SetMovementEnabled(bool enabled)
    {
        movementEnabled = enabled;
        SetCursorLocked(enabled);
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        skipNextLookFrame = locked;
    }

    private void HandleLook(Mouse mouse)
    {
        if (skipNextLookFrame)
        {
            skipNextLookFrame = false;
            return;
        }

        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(Vector3.up * delta.x);

        if (cameraTransform != null)
        {
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    private void HandleMove(Keyboard keyboard)
    {
        float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);

        Vector3 moveDir = transform.right * x + transform.forward * z;
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

        float speed = keyboard.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (!showCrosshair || !movementEnabled || Cursor.lockState != CursorLockMode.Locked) return;

        float half = crosshairSize * 0.5f;
        Rect rect = new Rect(Screen.width * 0.5f - half, Screen.height * 0.5f - half, crosshairSize, crosshairSize);
        GUI.DrawTexture(rect, crosshairTex);
    }
}
