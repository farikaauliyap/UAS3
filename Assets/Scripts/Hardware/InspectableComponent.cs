using UnityEngine;

public class InspectableComponent : MonoBehaviour, IInteractable
{
    public string componentName = "Komponen Laptop";
    public string category = "Hardware";
    public string shortSpec = "-";
    [TextArea(3, 8)]
    public string description = "Deskripsi komponen.";

    [Tooltip("Jika true, komponen hanya bisa diklik saat Exploded View aktif.")]
    public bool requiresExplodedView;

    private bool interactionAllowed = true;

    public void Configure(string nameText, string categoryText, string specText, string descText, bool needsExplode = false)
    {
        componentName = nameText;
        category = categoryText;
        shortSpec = specText;
        description = descText;
        requiresExplodedView = needsExplode;
        interactionAllowed = !needsExplode;
    }

    public void SetInteractionAllowed(bool allowed)
    {
        interactionAllowed = allowed;
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
            col.enabled = allowed;
    }

    public string GetPromptText()
    {
        if (!interactionAllowed) return null;
        return $"Tekan E atau klik untuk lihat {componentName}";
    }

    public void Interact()
    {
        if (!interactionAllowed) return;
        InspectManager mgr = InspectManager.Instance != null
            ? InspectManager.Instance
            : FindAnyObjectByType<InspectManager>();
        if (mgr != null) mgr.BeginInspect(this);
    }
}
