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

    [SerializeField] private Transform linkedShowcase;
    private bool interactionAllowed = true;
    public Transform LinkedShowcase => linkedShowcase;

    public void Configure(string nameText, string categoryText, string specText, string descText,
        bool needsExplode = false, Transform showcase = null)
    {
        componentName = nameText;
        category = categoryText;
        shortSpec = specText;
        description = descText;
        requiresExplodedView = needsExplode;
        linkedShowcase = showcase;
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
        if (linkedShowcase != null)
            return $"Tekan E atau klik untuk lihat {componentName} dan tandai pajangannya";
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
