// Проверка достижимости и прокладка троп через непроходимые клетки.

public static class PathTools
{
    const float BlockedCost = 25f;

    public static bool[] Reachable(Level level)
    {
        var seen = new bool[level.Cells.Length];
        var queue = new Queue<int>();
        seen[level.Start] = true;
        queue.Enqueue(level.Start);
        Span<int> near = stackalloc int[4];
        while (queue.Count > 0)
        {
            int count = Neighbours(queue.Dequeue(), level.Size, near);
            for (int i = 0; i < count; i++)
            {
                int next = near[i];
                if (seen[next] || !level.IsPassable(next)) continue;
                seen[next] = true;
                queue.Enqueue(next);
            }
        }
        return seen;
    }

    public static bool FinishReachable(Level level) => Reachable(level)[level.Finish];

    public static bool EverythingReachable(Level level)
    {
        var seen = Reachable(level);
        return seen[level.Finish] && level.Points.TrueForAll(p => seen[p]);
    }

    /// <summary>Соединяет старт с финишем и всеми точками интереса, прорезая препятствия тропой.</summary>
    public static void CarvePaths(Level level)
    {
        var targets = new List<int> { level.Finish };
        targets.AddRange(level.Points);
        foreach (int target in targets)
        {
            var seen = Reachable(level);
            if (!seen[target]) CarveTo(level, seen, target);
        }
    }

    // Дейкстра от недостижимой цели до ближайшей (по цене) уже достижимой клетки.
    static void CarveTo(Level level, bool[] reachable, int target)
    {
        var cost = new float[level.Cells.Length];
        var previous = new int[level.Cells.Length];
        Array.Fill(cost, float.MaxValue);
        var queue = new PriorityQueue<int, float>();
        cost[target] = 0f;
        previous[target] = -1;
        queue.Enqueue(target, 0f);
        Span<int> near = stackalloc int[4];
        while (queue.TryDequeue(out int cell, out float priority))
        {
            if (priority > cost[cell]) continue;
            if (reachable[cell])
            {
                for (int c = cell; c != -1; c = previous[c]) CarveCell(level, c);
                return;
            }
            int count = Neighbours(cell, level.Size, near);
            for (int i = 0; i < count; i++)
            {
                float next = priority + StepCost(level, near[i]);
                if (next >= cost[near[i]]) continue;
                cost[near[i]] = next;
                previous[near[i]] = cell;
                queue.Enqueue(near[i], next);
            }
        }
    }

    static float StepCost(Level level, int cell) => level.Cells[cell] switch
    {
        Biome.Rock or Biome.Water => BlockedCost,
        Biome.Swamp => 4f,
        Biome.Forest => 2f,
        _ => 1f
    };

    static void CarveCell(Level level, int cell)
    {
        // Тропа шириной три клетки, чтобы по ней проходил и игрок, и противник.
        int size = level.Size, x = cell % size, y = cell / size;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                int index = ny * size + nx;
                if (level.IsPassable(index)) continue;
                level.Cells[index] = Biome.Path;
                level.CarvedCells++;
            }
    }

    static int Neighbours(int cell, int size, Span<int> result)
    {
        int x = cell % size, y = cell / size, count = 0;
        if (x > 0) result[count++] = cell - 1;
        if (x < size - 1) result[count++] = cell + 1;
        if (y > 0) result[count++] = cell - size;
        if (y < size - 1) result[count++] = cell + size;
        return count;
    }
}
