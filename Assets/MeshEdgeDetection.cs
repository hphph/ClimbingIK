using System.Collections.Generic;
using UnityEngine;

public class MeshEdgeDetection : MonoBehaviour
{
    public float angleThreshold;
    Mesh mesh;

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        var edgeToTrianglesMap = GetEdgeToTriangleMap();
        foreach(var edge in edgeToTrianglesMap)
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

            Vector3 faceNormal1 = Vector3.Cross(t1v1*1000f - t1v0*1000f, t1v2*1000f - t1v0*1000f).normalized;
            Vector3 faceNormal2 = Vector3.Cross(t2v1 * 1000f - t2v0 * 1000f, t2v2 * 1000f - t2v0 * 1000f).normalized;

            float normalDot = Vector3.Dot(faceNormal1, faceNormal2); // dot == |a||b|cos(alpha) => if normalized vectors dot == cos(alpha)
            if (normalDot < Mathf.Cos(angleThreshold * Mathf.Deg2Rad)) 
            {
                Debug.DrawLine(transform.TransformPoint(v0), transform.TransformPoint(v1), Color.blue, 100f);
            }

            // Debug.DrawLine(transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3), transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3) + faceNormal1 * 0.1f, Color.red, 100f);
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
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
}
