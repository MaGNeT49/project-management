// Пробное решение для ВКР: генерация местности и проверка проходимости.
// Код не зависит от UnityEngine, поэтому его можно перенести в проект Unity без изменений.

public enum Biome : byte { Glade, Forest, Swamp, Water, Rock, Path }

public sealed class Level
{
    public readonly int Size;
    public readonly Biome[] Cells;
    public int Start, Finish;
    public readonly List<int> Points = new();
    public int CarvedCells;

    public Level(int size)
    {
        Size = size;
        Cells = new Biome[size * size];
    }

    public bool IsPassable(int cell) => Cells[cell] != Biome.Water && Cells[cell] != Biome.Rock;
}

public static class LevelGenerator
{
    const int Octaves = 4;
    const float BaseFrequency = 1f / 48f;
    const int PointCount = 8;

    /// <param name="blockedShare">Доля непроходимых клеток (скалы и вода), 0..1.</param>
    public static Level Generate(int size, int seed, float blockedShare)
    {
        var level = new Level(size);
        var height = Fbm(size, seed);
        var moisture = Fbm(size, seed ^ 0x5F3759DF);

        // Пороги берутся по квантилям, чтобы доля препятствий была одинаковой для всех номеров генерации.
        float rock = Quantile(height, 1f - blockedShare * 0.6f);
        var lowland = new List<float>();
        for (int i = 0; i < height.Length; i++)
            if (height[i] <= rock) lowland.Add(moisture[i]);
        var lowlandMoisture = lowland.ToArray();
        float waterShare = blockedShare * 0.4f / (1f - blockedShare * 0.6f);
        float water = Quantile(lowlandMoisture, 1f - waterShare);
        float swamp = Quantile(lowlandMoisture, 1f - waterShare - 0.15f);
        float glade = Quantile(lowlandMoisture, 0.3f);

        for (int i = 0; i < level.Cells.Length; i++)
        {
            level.Cells[i] =
                height[i] > rock ? Biome.Rock :
                moisture[i] > water ? Biome.Water :
                moisture[i] > swamp ? Biome.Swamp :
                moisture[i] < glade ? Biome.Glade : Biome.Forest;
        }

        level.Start = NearestPassable(level, 2, size / 2);
        level.Finish = NearestPassable(level, size - 3, size / 2);
        PlacePoints(level, new Random(seed));
        return level;
    }

    static void PlacePoints(Level level, Random random)
    {
        int size = level.Size, minDistance = size / 8;
        for (int attempt = 0; attempt < 5000 && level.Points.Count < PointCount; attempt++)
        {
            int cell = random.Next(level.Cells.Length);
            if (!level.IsPassable(cell)) continue;
            bool far = Distance(cell, level.Start, size) >= minDistance
                       && Distance(cell, level.Finish, size) >= minDistance;
            foreach (int other in level.Points)
                far &= Distance(cell, other, size) >= minDistance;
            if (far) level.Points.Add(cell);
        }
    }

    static float Distance(int a, int b, int size)
    {
        int dx = a % size - b % size, dy = a / size - b / size;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    static int NearestPassable(Level level, int x, int y)
    {
        int size = level.Size, best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < level.Cells.Length; i++)
        {
            if (!level.IsPassable(i)) continue;
            float d = Distance(i, y * size + x, size);
            if (d < bestDistance) { bestDistance = d; best = i; }
        }
        return best;
    }

    static float Quantile(float[] values, float q)
    {
        var sorted = (float[])values.Clone();
        Array.Sort(sorted);
        return sorted[Math.Clamp((int)(q * sorted.Length), 0, sorted.Length - 1)];
    }

    static float[] Fbm(int size, int seed)
    {
        var result = new float[size * size];
        float frequency = BaseFrequency, amplitude = 1f;
        for (int octave = 0; octave < Octaves; octave++)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    result[y * size + x] += amplitude * ValueNoise(x * frequency, y * frequency, seed + octave * 1013);
            frequency *= 2f;
            amplitude *= 0.5f;
        }
        return result;
    }

    static float ValueNoise(float x, float y, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float tx = Smooth(x - xi), ty = Smooth(y - yi);
        float top = Lerp(Hash(xi, yi, seed), Hash(xi + 1, yi, seed), tx);
        float bottom = Lerp(Hash(xi, yi + 1, seed), Hash(xi + 1, yi + 1, seed), tx);
        return Lerp(top, bottom, ty);
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);
    static float Lerp(float a, float b, float t) => a + (b - a) * t;

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263) ^ (uint)seed * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h / (float)uint.MaxValue;
        }
    }
}
