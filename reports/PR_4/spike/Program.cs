// Запуск: dotnet run -c Release -- <папка для результатов>
using System.Diagnostics;
using System.Text;

const int Size = 256;        // 256 x 256 клеток, при клетке 2 м это 512 x 512 м
const int Seeds = 200;       // число уровней на каждую долю препятствий
float[] blockedShares = { 0.2f, 0.3f, 0.4f, 0.5f };

string output = args.Length > 0 ? args[0] : "results";
Directory.CreateDirectory(output);

// Прогрев, чтобы JIT-компиляция не попала в измерения.
for (int seed = 0; seed < 10; seed++) PathTools.CarvePaths(LevelGenerator.Generate(Size, -1 - seed, 0.4f));

var csv = new StringBuilder("blocked_share,seed,finish_ok,all_ok,ms_noise,all_ok_carved,ms_carved,carved_share\n");
Console.WriteLine("Препятствия | финиш достижим | всё достижимо | А, мс (ср./95%) | после троп | Б, мс (ср./95%) | прорезано клеток");
foreach (float share in blockedShares)
{
    int finishOk = 0, allOk = 0, carvedOk = 0;
    double carvedSum = 0;
    var timeA = new List<double>();
    var timeB = new List<double>();
    for (int seed = 1; seed <= Seeds; seed++)
    {
        long t0 = Stopwatch.GetTimestamp();
        var level = LevelGenerator.Generate(Size, seed, share);
        bool all = PathTools.EverythingReachable(level);
        double msA = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        bool finish = PathTools.FinishReachable(level);

        // Вариант Б: та же местность, затем прокладка троп и повторная проверка.
        long t1 = Stopwatch.GetTimestamp();
        PathTools.CarvePaths(level);
        bool allCarved = PathTools.EverythingReachable(level);
        double msB = msA + Stopwatch.GetElapsedTime(t1).TotalMilliseconds;

        double carved = level.CarvedCells / (double)level.Cells.Length;
        if (finish) finishOk++;
        if (all) allOk++;
        if (allCarved) carvedOk++;
        carvedSum += carved;
        timeA.Add(msA);
        timeB.Add(msB);
        csv.AppendLine($"{share:0.0},{seed},{(finish ? 1 : 0)},{(all ? 1 : 0)},{msA:0.00},{(allCarved ? 1 : 0)},{msB:0.00},{carved:0.00000}");
    }
    Console.WriteLine($"{share:P0} | {finishOk / (double)Seeds:P1} | {allOk / (double)Seeds:P1} | {timeA.Average():0.0}/{P95(timeA):0.0} | " +
                      $"{carvedOk / (double)Seeds:P1} | {timeB.Average():0.0}/{P95(timeB):0.0} | {carvedSum / Seeds:P2}");
}
File.WriteAllText(Path.Combine(output, "results.csv"), csv.ToString());

// Пример для рисунка: первый уровень, который без троп непроходим.
for (int seed = 1; seed <= Seeds; seed++)
{
    var level = LevelGenerator.Generate(Size, seed, 0.4f);
    if (PathTools.EverythingReachable(level)) continue;
    SaveMap(level, Path.Combine(output, "map_before.txt"));
    PathTools.CarvePaths(level);
    SaveMap(level, Path.Combine(output, "map_after.txt"));
    Console.WriteLine($"Пример для рисунка: номер генерации {seed}");
    break;
}

static double P95(List<double> values)
{
    var sorted = values.Order().ToArray();
    return sorted[(int)Math.Ceiling(sorted.Length * 0.95) - 1];
}

static void SaveMap(Level level, string path)
{
    var text = new StringBuilder();
    text.AppendLine($"{level.Size} {level.Start} {level.Finish} {string.Join(' ', level.Points)}");
    for (int y = 0; y < level.Size; y++)
    {
        for (int x = 0; x < level.Size; x++) text.Append((int)level.Cells[y * level.Size + x]);
        text.AppendLine();
    }
    File.WriteAllText(path, text.ToString());
}
