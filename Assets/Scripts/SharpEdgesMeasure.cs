using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SharpEdgesMeasure : MonoBehaviour
{
    public float angleThresholdStart = 0f;
    public float angleThresholdEnd = 60f;
    public float thresholdStep = 0.5f;
    [Space]
    public float maxEdgeLength = 1f;
    public GameObject edgeHoldPrefab;
    
    Mesh mesh;
    List<Vector3> generatedEdgePositions = new List<Vector3>();

    void Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        var edgeToTrianglesMap = GetEdgeToTriangleMap();

        List<int> edgeCounts = new List<int>();
        for(float angleThreshold = angleThresholdStart; angleThreshold <= angleThresholdEnd; angleThreshold += thresholdStep)
        {
            int edgeCount = SharpEdges(mesh.vertices, mesh.triangles, angleThreshold, edgeToTrianglesMap);
            edgeCounts.Add(edgeCount);
        }
        Debug.Log($"Edge counts: {string.Join(", ", edgeCounts)}");
    }

    private int SharpEdges(Vector3[] vertices, int[] triangles, float angleThreshold, Dictionary<(int, int), List<int>> edgeToTrianglesMap)
    {
        int processedEdges = 0;
        int spawnedEdges = 0;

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

            if(transform.TransformPoint(v0).y < 0 || transform.TransformPoint(v1).y < 0) continue;

            Vector3 t1v0 = vertices[triangles[t1idx * 3 + 0]];
            Vector3 t1v1 = vertices[triangles[t1idx * 3 + 1]];
            Vector3 t1v2 = vertices[triangles[t1idx * 3 + 2]];
            Vector3 t2v0 = vertices[triangles[t2idx * 3 + 0]];
            Vector3 t2v1 = vertices[triangles[t2idx * 3 + 1]];
            Vector3 t2v2 = vertices[triangles[t2idx * 3 + 2]];

            Vector3 faceNormal1 = Vector3.Cross(t1v1 * 1000f - t1v0 * 1000f, t1v2 * 1000f - t1v0 * 1000f).normalized;
            Vector3 faceNormal2 = Vector3.Cross(t2v1 * 1000f - t2v0 * 1000f, t2v2 * 1000f - t2v0 * 1000f).normalized;

            float normalDot = Vector3.Dot(faceNormal1, faceNormal2); // dot == |a||b|cos(alpha) => if normalized vectors dot == cos(alpha)
            Vector3 normalSum = faceNormal1 + faceNormal2;

            if (normalDot < Mathf.Cos(angleThreshold * Mathf.Deg2Rad))
            {
                // Debug.DrawLine(transform.TransformPoint(v0), transform.TransformPoint(v1), Color.blue, 100f);
                // SpawnDividedEdges(transform.TransformPoint(v0), transform.TransformPoint(v1));
                spawnedEdges++;
            }
            processedEdges++;
            // Debug.DrawLine(transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3), transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3) + faceNormal1 * 0.1f, Color.red, 100f);
        }

        return spawnedEdges;
    }

    private void SpawnDividedEdges(Vector3 v0, Vector3 v1)
    {
        Vector3 edgeVec = v1 - v0;
        Quaternion rot = Quaternion.LookRotation(edgeVec) * Quaternion.Euler(90f, 0f, 0f);
        int divisions = Mathf.CeilToInt(edgeVec.magnitude / maxEdgeLength);
        Vector3 currentV0 = v0;
        for(int i = 0; i < divisions; i++)
        {
            Vector3 currentV1 = Vector3.Lerp(v0, v1, (float) (i + 1) / divisions);
            GameObject edgeHold = Instantiate(edgeHoldPrefab, transform);
            edgeVec = currentV0 - currentV1;
            edgeHold.transform.position = (currentV0 + currentV1) * 0.5f;
            edgeHold.transform.localRotation = rot;
            edgeHold.transform.localScale = new Vector3(edgeHold.transform.localScale.x, edgeVec.magnitude * 0.5f, edgeHold.transform.localScale.z);
            generatedEdgePositions.Add(edgeHold.transform.localPosition);
            currentV0 = currentV1;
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

}
