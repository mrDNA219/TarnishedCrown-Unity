using System.Collections.Generic;
using UnityEngine;

public static class Pathfinder
{
    static readonly Vector2Int[] Directions =
    {
        Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
    };

    //Dijkstra...returns all valid landing positions within moveRange movement points mapped to their minimum movement cost. Use .Keys for iteration, .ContainsKey for validation.
    public static Dictionary<Vector2Int, int> GetReachableTiles(MapGrid grid, Vector2Int start, int moveRange, UnitType unitType, TileStatusEffectDatabase statusEffects = null)
    {
        var reachable = new Dictionary<Vector2Int, int>();
        var settled = new HashSet<Vector2Int>();
        var costSoFar = new Dictionary<Vector2Int, int> { [start] = 0 };
        var heap = new MinHeap<Vector2Int>();
        heap.Enqueue(start, 0);

        while (heap.Count > 0)
        {
            Vector2Int current = heap.Dequeue();
            if (!settled.Add(current)) continue;

            foreach (Vector2Int dir in Directions)
            {
                Vector2Int next = current + dir;
                Tile tile = grid.GetTile(next);
                if (tile == null || !tile.isWalkable) continue;

                int newCost = costSoFar[current] + MoveCost(tile, unitType, statusEffects);
                if (newCost > moveRange) continue;

                if (!costSoFar.TryGetValue(next, out int best) || newCost < best)
                {
                    costSoFar[next] = newCost;
                    heap.Enqueue(next, newCost);
                    if (tile.occupant == null)
                        reachable[next] = newCost;
                }
            }
        }

        return reachable;
    }

    //A* with Manhattan distance heuristic. Returns path from start to end (inclusive) or null if no path exists.
    public static List<Vector2Int> FindPath(MapGrid grid, Vector2Int start, Vector2Int end, UnitType unitType, TileStatusEffectDatabase statusEffects = null)
    {
        var closed = new HashSet<Vector2Int>();
        var score = new Dictionary<Vector2Int, int> { [start] = 0 };
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var heap = new MinHeap<Vector2Int>();
        heap.Enqueue(start, Heuristic(start, end));

        while (heap.Count > 0)
        {
            Vector2Int current = heap.Dequeue();
            if (!closed.Add(current)) continue;

            if (current == end)
                return ReconstructPath(cameFrom, start, end);

            foreach (Vector2Int dir in Directions)
            {
                Vector2Int next = current + dir;
                Tile tile = grid.GetTile(next);
                if (tile == null || !tile.isWalkable) continue;

                int newScore = score[current] + MoveCost(tile, unitType, statusEffects);
                if (!score.TryGetValue(next, out int bestG) || newScore < bestG)
                {
                    score[next] = newScore;
                    cameFrom[next] = current;
                    heap.Enqueue(next, newScore + Heuristic(next, end));
                }
            }
        }

        return null;
    }

    static int Heuristic(Vector2Int a, Vector2Int b) =>
        Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    static int MoveCost(Tile tile, UnitType unitType, TileStatusEffectDatabase statusEffects)
    {
        int cost = BaseMoveCost(tile.type);

        TileStatusEffectData effect = statusEffects?.GetByStatus(tile.status);
        if (effect != null && effect.AppliesTo(unitType))
            cost += effect.terrainMoveCost;

        return Mathf.Max(1, cost);
    }

    static int BaseMoveCost(TileType type) => type switch
    {
        TileType.Grass => 1,
        TileType.TallGrass => 1,
        TileType.Water => 2,
        _ => 1
    };

    static List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int start, Vector2Int end)
    {
        var path = new List<Vector2Int>();
        Vector2Int current = end;
        while (current != start)
        {
            path.Add(current);
            current = cameFrom[current];
        }
        path.Add(start);
        path.Reverse();
        return path;
    }

    class MinHeap<T>
    {
        readonly List<(int p, T v)> _data = new();
        public int Count => _data.Count;

        public void Enqueue(T item, int priority)
        {
            _data.Add((priority, item));
            BubbleUp(_data.Count - 1);
        }

        public T Dequeue()
        {
            T result = _data[0].v;
            _data[0] = _data[^1];
            _data.RemoveAt(_data.Count - 1);
            if (_data.Count > 0) BubbleDown(0);
            return result;
        }

        void BubbleUp(int i)
        {
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_data[parent].p <= _data[i].p) break;
                (_data[parent], _data[i]) = (_data[i], _data[parent]);
                i = parent;
            }
        }

        void BubbleDown(int i)
        {
            while (true)
            {
                int left = 2 * i + 1, right = 2 * i + 2, smallest = i;
                if (left < _data.Count && _data[left].p < _data[smallest].p)
                {
                    smallest = left;
                }
                if (right < _data.Count && _data[right].p < _data[smallest].p)
                {
                    smallest = right;
                }
                if (smallest == i) break;
                (_data[smallest], _data[i]) = (_data[i], _data[smallest]);
                i = smallest;
            }
        }
    }
}
