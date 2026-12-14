using System;
using System.Collections.Generic;
using UnityEngine;

public static class FacilitySectorChecks
{
    public static void Run()
    {
        if (FacilitySector.Count != 8) throw new InvalidOperationException("Expected eight sectors");
        for (int index = 0; index < FacilitySector.Count; index++)
        {
            var sector = FacilitySector.Create(index);
            int width = sector.Tiles.GetLength(0), height = sector.Tiles.GetLength(1);
            if (width < 16 || height < 12 || sector.Panels.Length == 0)
                throw new InvalidOperationException("Missing playable facility area");
            var reachable = new HashSet<Vector2Int> { sector.Entry };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(sector.Entry);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var step in new[] {Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
                {
                    var next = cell + step;
                    if (sector.Walkable(next) && reachable.Add(next)) queue.Enqueue(next);
                }
            }
            foreach (var target in sector.Panels)
                if (!reachable.Contains(target.Cell)) throw new InvalidOperationException("Unreachable panel");
            foreach (var cell in sector.Sockets)
                if (!reachable.Contains(cell)) throw new InvalidOperationException("Unreachable socket");
            if (!reachable.Contains(sector.Exit)) throw new InvalidOperationException("Unreachable exit");
        }
    }
}
