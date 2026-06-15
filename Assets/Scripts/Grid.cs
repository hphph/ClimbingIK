using System.Collections.Generic;
using UnityEngine;

public class Grid
{
    private readonly float cellSize = 1.0f;
    private readonly Dictionary<Vector3Int, Vector3> grid = new();
    private readonly List<Vector3Int> cells = new();

    public float CellSize => cellSize;

    public Grid() {}

    public Grid(float cellSize)
    {
        this.cellSize = cellSize;
    }

    // Adds only the first point in each cell to the grid
    public Grid(IEnumerable<Vector3> points, float cellSize)
    {
        this.cellSize = cellSize;

        foreach (Vector3 p in points)
        {
            AddPosition(p);
        }
    }


    public List<Vector3> GetPositions()
    {
        var positions = new List<Vector3>(cells.Count);

        foreach (Vector3Int cell in cells)
        {
            positions.Add(grid[cell]);
        }

        return positions;
    }

    public List<Vector3Int> GetCells()
    {
        return new List<Vector3Int>(cells);
    }

    public bool ContainsCell(Vector3Int cell)
    {
        return grid.ContainsKey(cell);
    }

    public bool TryGetPosition(Vector3Int cell, out Vector3 position)
    {
        return grid.TryGetValue(cell, out position);
    }

    public Vector3Int WorldToCell(Vector3 p)
    {
        return new Vector3Int(
            Mathf.FloorToInt(p.x / cellSize),
            Mathf.FloorToInt(p.y / cellSize),
            Mathf.FloorToInt(p.z / cellSize)
        );
    }

    private void AddPosition(Vector3 position)
    {
        Vector3Int cell = WorldToCell(position);
        if (grid.ContainsKey(cell))
            return;

        grid[cell] = position;
        cells.Add(cell);
    }
}
