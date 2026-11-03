using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class MeshEdgeDetection : MonoBehaviour
{
    public float angleThreshold;
    [Space]
    public float initialHoldDensityRadius;
    public float otherHoldDensityRadius;
    public float holdAngleThreshold;
    public int laticeSize;
    public bool useRadiusInThreshold;
    public bool useAdditionalHelpingPoints;
    public float angleFromUpVectorRemovalThreshold = 30f;
    [Space]
    public float maxEdgeLength;
    [Space]
    public Texture2D normalMask;
    public GameObject holdPrefab;
    public GameObject edgeHoldPrefab;
    [Space]
    public ClimbingHoldsData holdsToLoad;
    public bool saveGeneratedHoldsToAsset;

    Mesh mesh;
    List<Vector3> generatedHoldPositions;
    List<Vector3> generatedEdgePositions;
    List<Quaternion> generatedEdgeRotations;
    List<float> generatedEdgeScales;
    bool holdsGenerated = false;

    public bool HoldsGenerated => holdsGenerated;

    IEnumerator Start()
    {
        mesh = GetComponent<MeshFilter>().mesh;
        generatedHoldPositions = new List<Vector3>();
        generatedEdgePositions = new List<Vector3>();
        generatedEdgeRotations = new List<Quaternion>();
        generatedEdgeScales = new List<float>();

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        Vector2[] uv = mesh.uv;
        System.Diagnostics.Stopwatch edgesGenerationTime = new System.Diagnostics.Stopwatch();
        System.Diagnostics.Stopwatch normalMaskholdsGenerationTime = new System.Diagnostics.Stopwatch();
        edgesGenerationTime.Start();
        yield return StartCoroutine(SharpEdges(vertices, triangles));
        if (holdsToLoad != null)
        {
            yield return StartCoroutine(LoadGeneratedHoldPositionsOverTime());
            holdsGenerated = true;
        }
        else
        {
            edgesGenerationTime.Stop();
            Debug.Log($"Edge generation time: {edgesGenerationTime.ElapsedMilliseconds} ms");
            normalMaskholdsGenerationTime.Start();
            yield return StartCoroutine(PointSampleWithNormalMaskOverTime());
            normalMaskholdsGenerationTime.Stop();
            Debug.Log($"Normal mask holds generation time: {normalMaskholdsGenerationTime.ElapsedMilliseconds} ms");
            holdsGenerated = true;
        }

    }

    void Update()
    {
        if (holdsGenerated && saveGeneratedHoldsToAsset)
        {
            SaveHoldsPositions();
            saveGeneratedHoldsToAsset = false;
        }
    }

    private IEnumerator SharpEdges(Vector3[] vertices, int[] triangles)
    {
        var edgeToTrianglesMap = GetEdgeToTriangleMap();
        int processedEdges = 0;
        int generatedEdges = 0;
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
            Vector3 normalSum = faceNormal1 + faceNormal2;
            if (Vector3.Angle(normalSum, Vector3.up) < angleFromUpVectorRemovalThreshold)
            {
                continue;
            }
            if (normalDot < Mathf.Cos(angleThreshold * Mathf.Deg2Rad))
            {
                // Debug.DrawLine(transform.TransformPoint(v0), transform.TransformPoint(v1), Color.blue, 100f);
                SpawnDividedEdges(transform.TransformPoint(v0), transform.TransformPoint(v1));
                generatedEdges++;
            }
            processedEdges++;
            if (processedEdges % 100 == 0)
            {
                yield return null;
            }
            // Debug.DrawLine(transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3), transform.TransformPoint((t1v0 + t1v1 + t1v2) / 3) + faceNormal1 * 0.1f, Color.red, 100f);
        }
        Debug.Log($"Generated edges count: {generatedEdges}");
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
            generatedEdgeRotations.Add(edgeHold.transform.localRotation);
            generatedEdgeScales.Add(edgeHold.transform.localScale.y);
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

    private List<(Vector3, int)> UVToWorld(Vector2 uvPos, Vector2[] uv, Vector3[] vertices, int[] triangles)
    {
        List<(Vector3, int)> worldPos = new List<(Vector3, int)>();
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
                worldPos.Add((transform.TransformPoint(worldPoint), i));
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
                    Debug.DrawLine(point.Item1, point.Item1 + Vector3.up * 0.1f, Color.cyan, 100f);
                }
            }
        }
    }

    IEnumerator PointSampleWithNormalMaskOverTime()
    {
        int distanceFilterCount = 0;
        int deviatonFromUpVectorCount = 0;
        int sizeU = normalMask.width;
        int sizeV = normalMask.height;
        List<Vector3> createdHoldsPosition = new List<Vector3>();

        // Initial "good spots" for holds determined by the normal map
        for (int u = 0; u < sizeU; u+=laticeSize)
        {
            for (int v = 0; v < sizeV; v+=laticeSize)
            {
                Vector2 uvPos = new Vector2((u + 0.5f) / sizeU, (v + 0.5f) / sizeV);
                Color normalColor = normalMask.GetPixel(u, v);
                Vector3 normal = DecodeNormal(normalColor);
                var listPoint = UVToWorld(uvPos, mesh.uv, mesh.vertices, mesh.triangles);
                foreach (var point in listPoint)
                {
                    var tangent = CalculateTangent(point.Item2);
                    var bitangent = CalculateBitangent(point.Item2);
                    var triangleNormal = CalculateNormal(tangent, bitangent);
                    if(Vector3.Dot(triangleNormal, TangentSpaceToWorldSpace(normal, CalculateNormal(tangent, bitangent), tangent, bitangent)) >= Mathf.Cos(holdAngleThreshold * Mathf.Deg2Rad))
                    {
                        continue;
                    }
                    if (useRadiusInThreshold)
                    {
                        float distanceToOtherPoints = float.MaxValue;
                        foreach (var otherPoint in createdHoldsPosition)
                        {
                            float distance = Vector3.Distance(point.Item1, otherPoint);
                            distanceToOtherPoints = Mathf.Min(distanceToOtherPoints, distance);
                        }
                        if (distanceToOtherPoints < initialHoldDensityRadius)
                        {
                            distanceFilterCount++;
                            continue;
                        }
                    }
                    if (Vector3.Angle(triangleNormal, Vector3.up) < angleFromUpVectorRemovalThreshold)
                    {
                        deviatonFromUpVectorCount++;
                        continue;
                    }
                    createdHoldsPosition.Add(point.Item1);
                    var hold = Instantiate(holdPrefab, point.Item1, Quaternion.identity, transform);
                    generatedHoldPositions.Add(hold.transform.localPosition);
                    Debug.DrawLine(point.Item1, point.Item1 + TangentSpaceToWorldSpace(normal, CalculateNormal(tangent, bitangent), tangent, bitangent) * 0.1f, Color.magenta, 100f);
                    Debug.DrawLine(point.Item1, point.Item1 + triangleNormal * 0.1f, Color.yellow, 100f);
                }
            }

            yield return null;
        }
        Debug.Log($"Distance filter count: {distanceFilterCount}");
        Debug.Log($"Deviation from up vector count: {deviatonFromUpVectorCount}");
        Debug.Log($"Generated normal holds count: {generatedHoldPositions.Count}");
        if (!useAdditionalHelpingPoints)
        {
            yield break;
        }
        // Additional helping points not based on the normal map
        for (int u = 0; u < sizeU; u+=laticeSize)
        {
            for (int v = 0; v < sizeV; v+=laticeSize)
            {
                Vector2 uvPos = new Vector2((u + 0.5f) / sizeU, (v + 0.5f) / sizeV);
                Color normalColor = normalMask.GetPixel(u, v);
                Vector3 normal = DecodeNormal(normalColor);
                var listPoint = UVToWorld(uvPos, mesh.uv, mesh.vertices, mesh.triangles);
                foreach (var point in listPoint)
                {
                    var tangent = CalculateTangent(point.Item2);
                    var bitangent = CalculateBitangent(point.Item2);
                    var triangleNormal = CalculateNormal(tangent, bitangent);
                    float distanceToOtherPoints = float.MaxValue;
                    foreach (var otherPoint in createdHoldsPosition)
                    {
                        float distance = Vector3.Distance(point.Item1, otherPoint);
                        distanceToOtherPoints = Mathf.Min(distanceToOtherPoints, distance);
                    }
                    if (distanceToOtherPoints < otherHoldDensityRadius)
                    {
                        continue;
                    }
                    createdHoldsPosition.Add(point.Item1);
                    var hold = Instantiate(holdPrefab, point.Item1, Quaternion.identity, transform);
                    generatedHoldPositions.Add(hold.transform.localPosition);
                    Debug.DrawLine(point.Item1, point.Item1 + TangentSpaceToWorldSpace(normal, CalculateNormal(tangent, bitangent), tangent, bitangent) * 0.1f, Color.magenta, 100f);
                    Debug.DrawLine(point.Item1, point.Item1 + triangleNormal * 0.1f, Color.yellow, 100f);
                }
            }

            yield return null;
        }
    }
    
    Vector3 DecodeNormal(Color c)
    {
        return new Vector3(c.g * 2f - 1f, c.b * 2f - 1f, c.r * 2f - 1f);
    }

    Vector3 CalculateTangent(int triangleIndex)
    {
        Vector3 v0 = mesh.vertices[mesh.triangles[triangleIndex + 0]];
        Vector3 v1 = mesh.vertices[mesh.triangles[triangleIndex + 1]];
        Vector3 v2 = mesh.vertices[mesh.triangles[triangleIndex + 2]];

        Vector2 uv0 = mesh.uv[mesh.triangles[triangleIndex + 0]];
        Vector2 uv1 = mesh.uv[mesh.triangles[triangleIndex + 1]];
        Vector2 uv2 = mesh.uv[mesh.triangles[triangleIndex + 2]];

        Vector3 deltaPos1 = v1 - v0;
        Vector3 deltaPos2 = v2 - v0;
        Vector2 deltaUV1 = uv1 - uv0;
        Vector2 deltaUV2 = uv2 - uv0;
        float r = 1.0f / (deltaUV1.x * deltaUV2.y - deltaUV1.y * deltaUV2.x);
        Vector3 tangent = (deltaPos1 * deltaUV2.y - deltaPos2 * deltaUV1.y) * r;
        return transform.TransformVector(tangent).normalized;
    }

    Vector3 CalculateBitangent(int triangleIndex)
    {
        Vector3 v0 = mesh.vertices[mesh.triangles[triangleIndex + 0]];
        Vector3 v1 = mesh.vertices[mesh.triangles[triangleIndex + 1]];
        Vector3 v2 = mesh.vertices[mesh.triangles[triangleIndex + 2]];

        Vector2 uv0 = mesh.uv[mesh.triangles[triangleIndex + 0]];
        Vector2 uv1 = mesh.uv[mesh.triangles[triangleIndex + 1]];
        Vector2 uv2 = mesh.uv[mesh.triangles[triangleIndex + 2]];

        Vector3 deltaPos1 = v1 - v0;
        Vector3 deltaPos2 = v2 - v0;
        Vector2 deltaUV1 = uv1 - uv0;
        Vector2 deltaUV2 = uv2 - uv0;
        float r = 1.0f / (deltaUV1.x * deltaUV2.y - deltaUV1.y * deltaUV2.x);
        Vector3 bitangent = (deltaPos2 * deltaUV1.x - deltaPos1 * deltaUV2.x) * r;
        return transform.TransformVector(bitangent).normalized;
    }

    Vector3 CalculateNormal(Vector3 tangent, Vector3 bitangent)
    {
        return Vector3.Cross(bitangent, tangent).normalized;
    }

    Vector3 TangentSpaceToWorldSpace(Vector3 transformPoint, Vector3 normal, Vector3 tangent, Vector3 bitangent)
    {
        float3x3 TBN = new float3x3(tangent.x, bitangent.x, normal.x,
                                    tangent.y, bitangent.y, normal.y,
                                    tangent.z, bitangent.z, normal.z);
        float3 localPos = new float3(transformPoint.x, transformPoint.y, transformPoint.z);
        float3 worldPos = math.mul(TBN, localPos);
        return new Vector3(worldPos.x, worldPos.y, worldPos.z).normalized;
    }

    public void SaveHoldsPositions()
    {
        ClimbingHoldsData climbingHoldsData = ScriptableObject.CreateInstance<ClimbingHoldsData>();
        climbingHoldsData.holdPositions = generatedHoldPositions.ToArray();
        climbingHoldsData.edgePositions = generatedEdgePositions.ToArray();
        climbingHoldsData.edgeRotations = generatedEdgeRotations.ToArray();
        climbingHoldsData.edgeScales = generatedEdgeScales.ToArray();
        #if UNITY_EDITOR
            string fileID = GUID.Generate().ToString();
            UnityEditor.AssetDatabase.CreateAsset(climbingHoldsData, $"Assets/ScriptableObjects/HoldPositions_{fileID}.asset");
            UnityEditor.AssetDatabase.SaveAssets();
        #endif
    }

    public void LoadGeneratedHoldPositions()
    {
        foreach (var position in holdsToLoad.holdPositions)
        {
            Instantiate(holdPrefab, transform.TransformPoint(position), Quaternion.identity, transform);
        }

        for(int i = 0; i < holdsToLoad.edgePositions.Length; i++)
        {
            Vector3 edgePosition = holdsToLoad.edgePositions[i];
            Quaternion edgeRotation = holdsToLoad.edgeRotations[i];
            float edgeScale = holdsToLoad.edgeScales[i];
            GameObject edgeHold = Instantiate(edgeHoldPrefab, transform);
            edgeHold.transform.localPosition = edgePosition;
            edgeHold.transform.localRotation = edgeRotation;
            edgeHold.transform.localScale = new Vector3(edgeHold.transform.localScale.x, edgeScale, edgeHold.transform.localScale.z);
        }
    }

    IEnumerator LoadGeneratedHoldPositionsOverTime()
    {
        int createdHolds = 0;
        foreach (var position in holdsToLoad.holdPositions)
        {
            Instantiate(holdPrefab, transform.TransformPoint(position), Quaternion.identity, transform);
            createdHolds++;
            if (createdHolds % 25 == 0)
            {
                yield return null;
            }
        }

        for (int i = 0; i < holdsToLoad.edgePositions.Length; i++)
        {
            Vector3 edgePosition = holdsToLoad.edgePositions[i];
            Quaternion edgeRotation = holdsToLoad.edgeRotations[i];
            float edgeScale = holdsToLoad.edgeScales[i];
            GameObject edgeHold = Instantiate(edgeHoldPrefab, transform);
            edgeHold.transform.localPosition = edgePosition;
            edgeHold.transform.localRotation = edgeRotation;
            edgeHold.transform.localScale = new Vector3(edgeHold.transform.localScale.x, edgeScale, edgeHold.transform.localScale.z);

            if ((i + 1) % 25 == 0)
            {
                yield return null;
            }
        }
    }
}
