using System.Collections.Generic;
using UnityEngine;

public class MeshEdgeDetection : MonoBehaviour
{
    public float angleThreshold;
    public Texture2D normalMask;
    Mesh mesh;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        Vector2[] uv = mesh.uv;
        SharpEdges(vertices, triangles);
        PointSampleWithNormalMask();
    }

    private void SharpEdges(Vector3[] vertices, int[] triangles)
    {
        var edgeToTrianglesMap = GetEdgeToTriangleMap();
        foreach (var edge in edgeToTrianglesMap)
        {
            if (edge.Value.Count == 1)
            {
                // Debug.DrawLine(transform.TransformPoint(vertices[edge.Key.Item1]), transform.TransformPoint(vertices[edge.Key.Item2]), Color.blue, 100f);
                continue;
            }
            // Debug.DrawLine(transform.TransformPoint(vertices[edge.Key.Item1]), transform.TransformPoint(vertices[edge.Key.Item2]), Color.green, 100f);

            int t1idx = edge.Value[0];
            int t2idx = edge.Value[1];

            int v0idx = edge.Key.Item1;
            int v1idx = edge.Key.Item2;

            Vector3 v0 = vertices[v0idx];
            Vector3 v1 = vertices[v1idx];

            Vector3 t1v0 = vertices[triangles[t1idx * 3 + 0]];
            Vector3 t1v1 = vertices[triangles[t1idx * 3 + 1]];
            Vector3 t1v2 = vertices[triangles[t1idx * 3 + 2]];
            Vector3 t2v0 = vertices[triangles[t2idx * 3 + 0]];
            Vector3 t2v1 = vertices[triangles[t2idx * 3 + 1]];
            Vector3 t2v2 = vertices[triangles[t2idx * 3 + 2]];

            Vector3 faceNormal1 = Vector3.Cross(t1v1 * 1000f - t1v0 * 1000f, t1v2 * 1000f - t1v0 * 1000f).normalized;
            Vector3 faceNormal2 = Vector3.Cross(t2v1 * 1000f - t2v0 * 1000f, t2v2 * 1000f - t2v0 * 1000f).normalized;

            float normalDot = Vector3.Dot(faceNormal1, faceNormal2); // dot == |a||b|cos(alpha) => if normalized vectors dot == cos(alpha)
            if (normalDot < Mathf.Cos(angleThreshold * Mathf.Deg2Rad))
            {
                Debug.DrawLine(transform.TransformPoint(v0), transform.TransformPoint(v1), Color.blue, 100f);
            }

            // Debug.DrawLine(transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3), transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3) + faceNormal1 * 0.1f, Color.red, 100f);
        }
    }

    Dictionary<(int, int), List<int>> GetEdgeToTriangleMap()
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        Dictionary<(int, int), List<int>> edgeToTrianglesMap = new Dictionary<(int, int), List<int>>();

        for (int i = 0; i < triangles.Length / 3; i += 1)
        {
            int index0 = triangles[i * 3 + 0];
            int index1 = triangles[i * 3 + 1];
            int index2 = triangles[i * 3 + 2];

            Vector3 v0 = vertices[index0];
            Vector3 v1 = vertices[index1];
            Vector3 v2 = vertices[index2];

            edgeToTrianglesMap.TryAdd((Mathf.Min(index0, index1), Mathf.Max(index0, index1)), new List<int>());
            edgeToTrianglesMap.TryAdd((Mathf.Min(index1, index2), Mathf.Max(index1, index2)), new List<int>());
            edgeToTrianglesMap.TryAdd((Mathf.Min(index2, index0), Mathf.Max(index2, index0)), new List<int>());

            edgeToTrianglesMap[(Mathf.Min(index0, index1), Mathf.Max(index0, index1))].Add(i);
            edgeToTrianglesMap[(Mathf.Min(index1, index2), Mathf.Max(index1, index2))].Add(i);
            edgeToTrianglesMap[(Mathf.Min(index2, index0), Mathf.Max(index2, index0))].Add(i);
        }

        return edgeToTrianglesMap;
    }

    private List<Vector3> UVToWorld(Vector2 uvPos, Vector2[] uv, Vector3[] vertices, int[] triangles)
    {
        List<Vector3> worldPos = new List<Vector3>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector2 uv0 = uv[triangles[i + 0]];
            Vector2 uv1 = uv[triangles[i + 1]];
            Vector2 uv2 = uv[triangles[i + 2]];

            Vector3 barycentric = UVToBarycentricCoordinates(uvPos, uv0, uv1, uv2);
            if (barycentric.x >= 0 && barycentric.y >= 0 && barycentric.z >= 0)
            {
                Vector3 v0 = vertices[triangles[i + 0]];
                Vector3 v1 = vertices[triangles[i + 1]];
                Vector3 v2 = vertices[triangles[i + 2]];

                Vector3 worldPoint = barycentric.x * v0 + barycentric.y * v1 + barycentric.z * v2;
                worldPos.Add(transform.TransformPoint(worldPoint));
            }

        }
        return worldPos;
    }

    Vector3 UVToBarycentricCoordinates(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        Vector2 v0 = b - a;
        Vector2 v1 = c - a;
        Vector2 v2 = p - a;

        float areaABC = Vector3.Cross(new Vector3(v0.x, v0.y, 0), new Vector3(v1.x, v1.y, 0)).magnitude;
        float areaPBC = Vector3.Cross(new Vector3(v1.x, v1.y, 0), new Vector3(v2.x, v2.y, 0)).magnitude;
        float areaPCA = Vector3.Cross(new Vector3(v2.x, v2.y, 0), new Vector3(v0.x, v0.y, 0)).magnitude;

        float u = areaPBC / areaABC;
        float v = areaPCA / areaABC;
        float w = 1 - u - v;
        return new Vector3(u, v, w);
    }

    Vector2 BarycentricToUV(Vector3 barycentric, Vector2 uv0, Vector2 uv1, Vector2 uv2)
    {
        return barycentric.x * uv0 + barycentric.y * uv1 + barycentric.z * uv2;
    }

    void PointSample()
    {
        int sizeU = 20;
        int sizeV = 20;
        for (int u = 0; u < sizeU; u++)
        {
            for (int v = 0; v < sizeV; v++)
            {
                Vector2 uvPos = new Vector2((float)u / sizeU, (float)v / sizeV);
                var listPoint = UVToWorld(uvPos, mesh.uv, mesh.vertices, mesh.triangles);
                foreach (var point in listPoint)
                {
                    Debug.DrawLine(point, point + Vector3.up * 0.1f, Color.cyan, 100f);
                }
            }
        }
    }

    void PointSampleWithNormalMask()
    {
        int sizeU = normalMask.width;
        int sizeV = normalMask.height;
        for (int u = 0; u < sizeU; u+=50)
        {
            for (int v = 0; v < sizeV; v+=50)
            {
                Vector2 uvPos = new Vector2((u + 0.5f) / sizeU, (v + 0.5f) / sizeV);
                Color normalColor = normalMask.GetPixel(u, v);
                Vector3 normal = DecodeNormal(normalColor);
                var listPoint = UVToWorld(uvPos, mesh.uv, mesh.vertices, mesh.triangles);
                foreach (var point in listPoint)
                {
                    Debug.DrawLine(point, point + normal * 0.1f, Color.magenta, 100f);
                }
            }
        }
    }
    
    Vector3 DecodeNormal(Color c)
    {
        return new Vector3(c.r * 2f - 1f, c.b * 2f - 1f, c.g * 2f - 1f);
    }

}
