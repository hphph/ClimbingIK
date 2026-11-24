using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ClimbingPathFinder : MonoBehaviour
{
    public ClimbingHoldsData holds;
    public float radius;
    public Transform startPoint, endPoint;

    
    SpatialGrid grid, pathGrid;
    HashSet<Vector3> path = new HashSet<Vector3>();
    Grid avgCellsGrid, shortestPath;
    GridAStar aStar;
    MeshEdgeDetection meshEdgeDetection;

    Vector3Int lastStartPoint, lastEndPoint;
    System.Diagnostics.Stopwatch pathFindingTime;

    public MeshEdgeDetection MeshEdgeDetection => meshEdgeDetection;

    void Awake()
    {
        meshEdgeDetection = GetComponent<MeshEdgeDetection>();
    }
    
    void Start()
    {
        System.Diagnostics.Stopwatch graphGenerationTime = new System.Diagnostics.Stopwatch();
        pathFindingTime = new System.Diagnostics.Stopwatch();
        graphGenerationTime.Start();
        var holdsWorldSpace = holds.holdPositions.Select(p => transform.TransformPoint(p)).ToList();
        // holdsWorldSpace.AddRange(holds.edgePositions.Select(p => transform.TransformPoint(p)));
        grid = new SpatialGrid(holdsWorldSpace, radius);

        foreach (Vector3 hold in holdsWorldSpace)
        {
            List<Vector3> nearbyHolds = grid.QuerySphere(hold, 2*radius);

            if (nearbyHolds.Count < 4) continue;
            foreach (var combination in Combinations(nearbyHolds, 4))
            {
                if(!IsValidCombination(combination)) continue;
                path.Add((combination[0] + combination[1] + combination[2] + combination[3])/4);
            }
        }
        Debug.Log($"Found {path.Count} valid combinations");

        pathGrid = new SpatialGrid(path, 0.5f * radius);
        avgCellsGrid = pathGrid.AvgCellPointsGrid();
        lastStartPoint = avgCellsGrid.WorldToCell(startPoint.position);
        lastEndPoint = avgCellsGrid.WorldToCell(endPoint.position);

        aStar = new GridAStar(avgCellsGrid);

        Debug.Log($"Graph has {aStar.PositionsCount} nodes");
        Debug.Log($"Graph has {aStar.GetEdgeCount()} edges");

        graphGenerationTime.Stop();
        Debug.Log($"Graph generation time: {graphGenerationTime.ElapsedMilliseconds} ms");

        pathFindingTime.Start();
        shortestPath = aStar.FindPath(startPoint.position, endPoint.position);
        Debug.Log($"Found shortest path with {shortestPath.GetPositions().Count} nodes");
        pathFindingTime.Stop();
        Debug.Log($"Path finding time: {pathFindingTime.ElapsedMilliseconds} ms");
    }

    void Update()
    {
        Vector3Int currentStartPoint = avgCellsGrid.WorldToCell(startPoint.position);
        Vector3Int currentEndPoint = avgCellsGrid.WorldToCell(endPoint.position);
        if(currentStartPoint != lastStartPoint ||
            currentEndPoint != lastEndPoint)
        {
            lastStartPoint = currentStartPoint;
            lastEndPoint = currentEndPoint;
            pathFindingTime.Reset();
            pathFindingTime.Start();
            shortestPath = aStar.FindPath(startPoint.position, endPoint.position);
            pathFindingTime.Stop();
            Debug.Log($"Path finding time: {pathFindingTime.ElapsedMilliseconds} ms");
        }
    }

    private bool IsValidCombination(IReadOnlyList<Vector3> combination)
    {
        Vector3 center = (combination[0] + combination[1] + combination[2] + combination[3])/4;
        foreach (Vector3 hold in combination)
        {
            if ((hold - center).magnitude > radius)
                return false;
        }
        return true;
    }

    public static IEnumerable<IReadOnlyList<T>> Combinations<T>(IEnumerable<T> items, int count)
    {
        if (count == 0)
        {
            yield return new List<T>();
            yield break;
        }

        for(int i = 0; i < items.Count(); i++)
        {
            var remainingItems = new List<T>(items);
            remainingItems.RemoveRange(0, i+1);

            foreach (var combination in Combinations(remainingItems, count - 1))
            {
                var result = new List<T> { items.ElementAt(i) };
                result.AddRange(combination);
                yield return result;
            }
        }
    }

    public Grid GetShortestPath(Vector3 start, Vector3 end)
    {
        return aStar.FindPath(start, end);
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if(grid == null) return;
        foreach (Vector3 p in avgCellsGrid.GetPositions())
        {
            Gizmos.DrawSphere(p, 0.1f);
        }

        Gizmos.color = Color.green;
        if(shortestPath == null) return;
        foreach (Vector3 p in shortestPath.GetPositions())
        {
            Gizmos.DrawSphere(p, 0.1f);
        }
    }

}
