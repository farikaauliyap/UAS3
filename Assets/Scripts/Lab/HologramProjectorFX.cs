using UnityEngine;

public class HologramProjectorFX : MonoBehaviour
{
    [SerializeField] private Transform hologramPanel;
    [SerializeField] private Transform outerRing;
    [SerializeField] private Transform innerRing;
    [SerializeField] private bool facePlayerHorizontally = true;
    [SerializeField] private float floatAmplitude = 0.035f;
    [SerializeField] private float floatSpeed = 1.6f;
    [SerializeField] private float ringSpinSpeed = 28f;

    private Vector3 panelBaseLocalPos;

    private void Start()
    {
        if (hologramPanel != null)
            panelBaseLocalPos = hologramPanel.localPosition;
    }

    private void Update()
    {
        if (outerRing != null)
            outerRing.Rotate(Vector3.up, ringSpinSpeed * Time.deltaTime, Space.Self);
        if (innerRing != null)
            innerRing.Rotate(Vector3.up, -ringSpinSpeed * 1.6f * Time.deltaTime, Space.Self);

        if (hologramPanel == null) return;

        float bob = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        hologramPanel.localPosition = panelBaseLocalPos + new Vector3(0f, bob, 0f);
    }

    private void LateUpdate()
    {
        // Lock Y-axis billboard after camera moves so player can never walk behind the hologram
        if (!facePlayerHorizontally || hologramPanel == null || Camera.main == null) return;

        Vector3 toCam = Camera.main.transform.position - hologramPanel.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude > 0.0001f)
            hologramPanel.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
    }
}
