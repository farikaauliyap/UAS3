using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRange = 5.5f;
    [SerializeField] private Camera playerCamera;

    private FirstPersonController fps;
    private IInteractable currentTarget;
    private LaptopExplodeController laptopExploder;
    private GUIStyle promptStyle;
    private Texture2D promptBg;

    private void Awake()
    {
        fps = GetComponent<FirstPersonController>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();

        promptBg = new Texture2D(1, 1);
        promptBg.SetPixel(0, 0, new Color(0.04f, 0.12f, 0.20f, 0.86f));
        promptBg.Apply();
    }

    private void Start()
    {
        laptopExploder = FindAnyObjectByType<LaptopExplodeController>();
    }

    private void OnDestroy()
    {
        if (promptBg != null) Destroy(promptBg);
    }

    private void Update()
    {
        currentTarget = null;

        if (fps != null && !fps.IsMovementEnabled) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        // Quick shortcut [X] toggles Exploded View on the central podium laptop
        if (keyboard.xKey.wasPressedThisFrame && laptopExploder != null)
            laptopExploder.ToggleExplode();

        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Ignore))
        {
            IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
            if (candidate != null && !string.IsNullOrEmpty(candidate.GetPromptText()))
            {
                currentTarget = candidate;
                if (keyboard.eKey.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
                    currentTarget.Interact();
            }
        }
    }

    private void OnGUI()
    {
        if (currentTarget == null || Cursor.lockState != CursorLockMode.Locked) return;

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(14, 14, 8, 8)
            };
            promptStyle.normal.textColor = new Color(0.75f, 0.97f, 1f, 1f);
            promptStyle.normal.background = promptBg;
        }

        string text = currentTarget.GetPromptText();
        GUIContent content = new GUIContent(text);
        Vector2 size = promptStyle.CalcSize(content);
        Rect rect = new Rect((Screen.width - size.x) * 0.5f, Screen.height * 0.5f + 26f, size.x, size.y);
        GUI.Box(rect, content, promptStyle);
    }
}
