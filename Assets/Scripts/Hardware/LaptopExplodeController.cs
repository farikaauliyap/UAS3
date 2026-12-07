using System;
using System.Collections.Generic;
using UnityEngine;

public class LaptopExplodeController : MonoBehaviour
{
    [Serializable]
    public class ExplodePart
    {
        public Transform partTransform;
        public InspectableComponent inspectable;
        public Vector3 assembledLocalPos;
        public Vector3 explodedLocalPos;
        public bool hideWhenAssembled;

        [NonSerialized] public BoxCollider hoverBounds;
        [NonSerialized] public List<MeshCollider> hoverSurfaces;
    }

    [SerializeField] private float transitionSpeed = 3.2f;
    [SerializeField] private List<ExplodePart> parts = new List<ExplodePart>();

    private bool isExploded;
    private float currentT;

    public bool IsExploded => isExploded;
    public float ExplodeProgress => currentT;

    public void SetParts(List<ExplodePart> newParts)
    {
        parts = newParts;
    }

    private void Start()
    {
        foreach (ExplodePart part in parts)
        {
            if (part.partTransform == null || part.inspectable == null) continue;

            part.hoverBounds = part.partTransform.GetComponent<BoxCollider>();
            part.hoverSurfaces = new List<MeshCollider>();
            foreach (MeshFilter filter in part.partTransform.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                    continue;

                var surface = new GameObject("Hover Surface");
                surface.layer = LayerMask.NameToLayer("Ignore Raycast");
                surface.transform.SetParent(filter.transform, false);
                var collider = surface.AddComponent<MeshCollider>();
                collider.excludeLayers = ~0;
                collider.sharedMesh = filter.sharedMesh;
                part.hoverSurfaces.Add(collider);
            }
        }

        ApplyProgress(0f);
    }

    public InspectableComponent FindHoverTarget(Ray ray, float maxDistance)
    {
        InspectableComponent surfaceTarget = null;
        InspectableComponent boundsTarget = null;
        float nearestSurface = maxDistance;
        float nearestBounds = maxDistance;
        foreach (ExplodePart part in parts)
        {
            if (part.hoverBounds == null || !part.hoverBounds.enabled || !part.hoverBounds.gameObject.activeInHierarchy)
                continue;
            if (!part.hoverBounds.Raycast(ray, out RaycastHit boundsHit, maxDistance)) continue;

            if (boundsHit.distance < nearestBounds)
            {
                nearestBounds = boundsHit.distance;
                boundsTarget = part.inspectable;
            }

            foreach (MeshCollider surface in part.hoverSurfaces)
            {
                if (!surface.gameObject.activeInHierarchy || !surface.Raycast(ray, out RaycastHit hit, nearestSurface)) continue;
                nearestSurface = hit.distance;
                surfaceTarget = part.inspectable;
            }
        }

        return surfaceTarget != null ? surfaceTarget : boundsTarget;
    }

    private void Update()
    {
        float target = isExploded ? 1f : 0f;
        if (Mathf.Approximately(currentT, target)) return;

        currentT = Mathf.MoveTowards(currentT, target, Time.deltaTime * transitionSpeed);
        ApplyProgress(currentT);
    }

    public void ToggleExplode()
    {
        isExploded = !isExploded;
    }

    public void SetExplodeState(bool exploded)
    {
        isExploded = exploded;
    }

    private void ApplyProgress(float t)
    {
        float smooth = t * t * (3f - 2f * t); // smoothstep easing
        bool internalsClickable = smooth >= 0.45f;

        foreach (ExplodePart p in parts)
        {
            if (p.partTransform == null) continue;

            // Skip moving an object currently hidden by InspectManager
            bool beingInspected = InspectManager.Instance != null && InspectManager.Instance.IsInspecting && !p.partTransform.gameObject.activeSelf && smooth >= 0.05f;
            if (beingInspected) continue;

            if (p.hideWhenAssembled)
            {
                bool shouldShow = smooth > 0.03f;
                if (p.partTransform.gameObject.activeSelf != shouldShow)
                    p.partTransform.gameObject.SetActive(shouldShow);
            }

            p.partTransform.localPosition = Vector3.Lerp(p.assembledLocalPos, p.explodedLocalPos, smooth);

            if (p.inspectable != null && p.inspectable.requiresExplodedView)
                p.inspectable.SetInteractionAllowed(internalsClickable);
        }
    }
}
