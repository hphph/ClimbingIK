using UnityEngine;
using System.Collections.Generic;

public class GridAStar 
{
    private readonly Grid grid;
    private readonly Vector3Int[] neighborOffsets;
    private readonly List<Vector3Int> cells;
    private readonly Dictionary<Vector3Int, Vector3> positions = new();
    private readonly Dictionary<Vector3Int, List<Vector3Int>> neighbors = new();

    public int PositionsCount => positions.Count;

    public GridAStar(Grid grid)
    {
        if(grid == null)
        {
            this.grid = new Grid();
        }
        else
        {
            this.grid = grid;
        }
        neighborOffsets = BuildNeighborOffsets();
        cells = this.grid.GetCells();

        foreach (Vector3Int cell in cells)
        {
            if (this.grid.TryGetPosition(cell, out Vector3 position))
            {
                positions[cell] = position;
            }
        }

        foreach (Vector3Int cell in cells)
        {
            var cellNeighbors = new List<Vector3Int>();

            foreach (Vector3Int offset in neighborOffsets)
            {
                Vector3Int neighbor = cell + offset;
                if (positions.ContainsKey(neighbor))
                {
                    cellNeighbors.Add(neighbor);
                }
            }

            neighbors[cell] = cellNeighbors;
        }
    }

    public Grid FindPath(Vector3 start, Vector3 goal)
    {
        if (!TryFindClosestCell(start, out Vector3Int startCell) ||
            !TryFindClosestCell(goal, out Vector3Int goalCell))
        {
            return new Grid(grid.CellSize);
        }

        if (startCell == goalCell)
        {
            return ReconstructPath(new Dictionary<Vector3Int, Vector3Int>(), startCell);
        }

        var openSet = new List<Vector3Int> { startCell };
        var openSetLookup = new HashSet<Vector3Int> { startCell };
        var closedSet = new HashSet<Vector3Int>();
        var cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        var gScore = new Dictionary<Vector3Int, float> { [startCell] = 0f };
        var fScore = new Dictionary<Vector3Int, float> { [startCell] = Heuristic(startCell, goalCell) };

        while (openSet.Count > 0)
        {
            Vector3Int current = GetLowestFScore(openSet, fScore);

            if (current == goalCell)
            {
                return ReconstructPath(cameFrom, current);
            }

            openSet.Remove(current);
            openSetLookup.Remove(current);
            closedSet.Add(current);

            foreach (Vector3Int neighbor in GetNeighbors(current))
            {
                if (closedSet.Contains(neighbor))
                    continue;

                float tentativeGScore = GetScore(gScore, current) + DistanceBetween(current, neighbor);
                if (tentativeGScore >= GetScore(gScore, neighbor))
                    continue;

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeGScore;
                fScore[neighbor] = tentativeGScore + Heuristic(neighbor, goalCell);

                if (openSetLookup.Add(neighbor))
                {
                    openSet.Add(neighbor);
                }
            }
        }

        return new Grid(grid.CellSize);
    }

    private Vector3Int[] BuildNeighborOffsets()
    {
        var offsets = new List<Vector3Int>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && y == 0 && z == 0)
                        continue;

                    offsets.Add(new Vector3Int(x, y, z));
                }
            }
        }

        return offsets.ToArray();
    }

    private bool TryFindClosestCell(Vector3 position, out Vector3Int closestCell)
    {
        closestCell = Vector3Int.zero;
        float closestDistance = float.PositiveInfinity;
        bool foundCell = false;

        foreach (Vector3Int cell in cells)
        {
            if (!positions.TryGetValue(cell, out Vector3 gridPosition))
                continue;

            float distance = (gridPosition - position).sqrMagnitude;
            if (!foundCell || distance < closestDistance)
            {
                closestCell = cell;
                closestDistance = distance;
                foundCell = true;
            }
        }

        return foundCell;
    }

    private Vector3Int GetLowestFScore(List<Vector3Int> openSet, Dictionary<Vector3Int, float> fScore)
    {
        Vector3Int best = openSet[0];
        float bestScore = GetScore(fScore, best);

        for (int i = 1; i < openSet.Count; i++)
        {
            Vector3Int candidate = openSet[i];
            float candidateScore = GetScore(fScore, candidate);

            if (candidateScore < bestScore)
            {
                best = candidate;
                bestScore = candidateScore;
            }
        }

        return best;
    }

    private IEnumerable<Vector3Int> GetNeighbors(Vector3Int cell)
    {
        if (!neighbors.TryGetValue(cell, out List<Vector3Int> cellNeighbors))
            yield break;

        foreach (Vector3Int neighbor in cellNeighbors)
            yield return neighbor;
    }

    private float Heuristic(Vector3Int cell, Vector3Int goalCell)
    {
        return DistanceBetween(cell, goalCell);
    }

    private float DistanceBetween(Vector3Int from, Vector3Int to)
    {
        if (positions.TryGetValue(from, out Vector3 fromPosition) &&
            positions.TryGetValue(to, out Vector3 toPosition))
        {
            return Vector3.Distance(fromPosition, toPosition);
        }

        Vector3Int delta = to - from;
        return Mathf.Sqrt(delta.x * delta.x + delta.y * delta.y + delta.z * delta.z) * grid.CellSize;
    }

    private float GetScore(Dictionary<Vector3Int, float> scores, Vector3Int cell)
    {
        return scores.TryGetValue(cell, out float score) ? score : float.PositiveInfinity;
    }

    private Grid ReconstructPath(Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int current)
    {
        var pathCells = new List<Vector3Int> { current };

        while (cameFrom.TryGetValue(current, out Vector3Int previous))
        {
            current = previous;
            pathCells.Add(current);
        }

        pathCells.Reverse();

        var pathPositions = new List<Vector3>(pathCells.Count);
        foreach (Vector3Int cell in pathCells)
        {
            if (positions.TryGetValue(cell, out Vector3 position))
            {
                pathPositions.Add(position);
            }
        }

        return new Grid(pathPositions, grid.CellSize);
    }

    public int GetEdgeCount()
    {
        int edgeCount = 0;
        foreach (var cellNeighbors in neighbors.Values)
        {
            edgeCount += cellNeighbors.Count;
        }

        return edgeCount / 2;
    }
}
