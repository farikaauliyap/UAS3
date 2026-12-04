using UnityEngine;

public class LaptopConsoleTrigger : MonoBehaviour, IInteractable
{
    [SerializeField] private LaptopExplodeController explodeController;

    public void SetController(LaptopExplodeController controller)
    {
        explodeController = controller;
    }

    public string GetPromptText()
    {
        if (explodeController == null)
            explodeController = FindAnyObjectByType<LaptopExplodeController>();
        if (explodeController == null) return null;

        return explodeController.IsExploded
            ? "Tekan E atau klik untuk merakit kembali laptop"
            : "Tekan E atau klik untuk membedah laptop";
    }

    public void Interact()
    {
        if (explodeController == null)
            explodeController = FindAnyObjectByType<LaptopExplodeController>();
        if (explodeController != null)
            explodeController.ToggleExplode();
    }
}
