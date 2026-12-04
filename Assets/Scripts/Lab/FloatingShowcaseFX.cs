using UnityEngine;

public class FloatingShowcaseFX : MonoBehaviour
{
    [SerializeField] private float floatAmplitude = 0.045f;
    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float spinSpeed = 22f;
    [SerializeField] private float phaseOffset;

    private Vector3 baseLocalPos;

    public void SetPhaseOffset(float offset)
    {
        phaseOffset = offset;
    }

    private void Start()
    {
        baseLocalPos = transform.localPosition;
    }

    private void Update()
    {
        float y = Mathf.Sin(Time.time * floatSpeed + phaseOffset) * floatAmplitude;
        transform.localPosition = baseLocalPos + new Vector3(0f, y, 0f);
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }
}
