using UnityEngine;

[DisallowMultipleComponent]
public sealed class PodiumSteps : MonoBehaviour
{
    private const int Segments = 64;
    private Mesh stepMesh;

    private void Awake()
    {
        Vector2[] profile =
        {
            new Vector2(2.20f, -0.02f),
            new Vector2(2.20f, 0.14f),
            new Vector2(1.90f, 0.14f),
            new Vector2(1.90f, 0.28f),
            new Vector2(1.44f, 0.28f),
            new Vector2(1.44f, -0.02f)
        };
        var vertices = new Vector3[profile.Length * Segments * 2];
        var treads = new int[2 * Segments * 6];
        var edges = new int[(profile.Length - 2) * Segments * 6];
        int treadIndex = 0;
        int edgeIndex = 0;

        for (int face = 0; face < profile.Length; face++)
        {
            Vector2 from = profile[face];
            Vector2 to = profile[(face + 1) % profile.Length];
            int start = face * Segments * 2;
            bool isTread = face == 1 || face == 3;
            int[] triangles = isTread ? treads : edges;
            int index = isTread ? treadIndex : edgeIndex;

            for (int segment = 0; segment < Segments; segment++)
            {
                float angle = segment * (2f * Mathf.PI / Segments);
                float x = Mathf.Cos(angle);
                float z = Mathf.Sin(angle);
                int a = start + segment * 2;
                int next = start + ((segment + 1) % Segments) * 2;
                vertices[a] = new Vector3(x * from.x, from.y, z * from.x);
                vertices[a + 1] = new Vector3(x * to.x, to.y, z * to.x);
                triangles[index++] = a;
                triangles[index++] = a + 1;
                triangles[index++] = next;
                triangles[index++] = next;
                triangles[index++] = a + 1;
                triangles[index++] = next + 1;
            }

            if (isTread) treadIndex = index;
            else edgeIndex = index;
        }

        stepMesh = new Mesh { name = "Podium Steps", vertices = vertices, subMeshCount = 2 };
        stepMesh.SetTriangles(treads, 0);
        stepMesh.SetTriangles(edges, 1);
        stepMesh.RecalculateNormals();

        var steps = new GameObject("Podium Steps");
        steps.transform.SetParent(transform, false);
        steps.AddComponent<MeshFilter>().sharedMesh = stepMesh;
        steps.AddComponent<MeshRenderer>().sharedMaterials = new[]
        {
            transform.Find("OrbBase_Core").GetComponent<Renderer>().sharedMaterial,
            transform.Find("OrbBase_Outer").GetComponent<Renderer>().sharedMaterial
        };
        steps.AddComponent<MeshCollider>().sharedMesh = stepMesh;
    }

    private void OnDestroy()
    {
        Destroy(stepMesh);
    }
}
