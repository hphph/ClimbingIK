using System.Collections.Generic;
using UnityEngine;

public class SpatialGrid
{
    private readonly float cellSize;
    private readonly Dictionary<Vector3Int, List<Vector3>> grid = new();

    public SpatialGrid(IEnumerable<Vector3> points, float cellSize)
    {
        this.cellSize = cellSize;

        foreach (Vector3 p in points)
        {
            Vector3Int cell = CellOf(p);

            if (!grid.TryGetValue(cell, out var list))
            {
                list = new List<Vector3>();
                grid[cell] = list;
            }

            list.Add(p);
        }
    }

    public List<Vector3> QuerySphere(Vector3 center, float radius)
    {
        var result = new List<Vector3>();
        float r2 = radius * radius;

        Vector3Int min = CellOf(center - Vector3.one * radius);
        Vector3Int max = CellOf(center + Vector3.one * radius);

        for (int x = min.x; x <= max.x; x++)
        {
            for (int y = min.y; y <= max.y; y++)
            {
                for (int z = min.z; z <= max.z; z++)
                {
                    var cell = new Vector3Int(x, y, z);

                    if (!grid.TryGetValue(cell, out var pointsInCell))
                        continue;

                    foreach (Vector3 p in pointsInCell)
                    {
                        if ((p - center).sqrMagnitude <= r2)
                            result.Add(p);
                    }
                }
            }
        }

        return result;
    }

    private Vector3Int CellOf(Vector3 p)
    {
        return new Vector3Int(
            Mathf.FloorToInt(p.x / cellSize),
            Mathf.FloorToInt(p.y / cellSize),
            Mathf.FloorToInt(p.z / cellSize)
        );
    }

    public List<Vector3> SampleCells()
    {
        var result = new List<Vector3>();

        foreach (var kvp in grid)
        {
            Vector3Int cell = kvp.Key;
            Vector3 cellCenter = new Vector3(
                (cell.x + 0.5f) * cellSize,
                (cell.y + 0.5f) * cellSize,
                (cell.z + 0.5f) * cellSize
            );
            result.Add(cellCenter);
        }

        return result;
    }

    public List<Vector3> AvgCellPoints()
    {
        var result = new List<Vector3>();

        foreach (var kvp in grid)
        {
            List<Vector3> pointsInCell = kvp.Value;
            Vector3 avg = Vector3.zero;

            foreach (Vector3 p in pointsInCell)
            {
                avg += p;
            }
            avg /= pointsInCell.Count;

            result.Add(avg);
        }

        return result;
    }

    public Grid AvgCellPointsGrid()
    {
        var avgPoints = AvgCellPoints();
        return new Grid(avgPoints, cellSize);
    }
}