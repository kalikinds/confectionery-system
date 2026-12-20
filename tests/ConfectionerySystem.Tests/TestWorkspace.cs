using System.Globalization;
using System.Runtime.CompilerServices;
using ConfectionerySystem.Services;

namespace ConfectionerySystem.Tests;

internal static class TestCulture
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var culture = CultureInfo.GetCultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }
}

/// <summary>
/// Изолированная временная папка для одного теста. Каждый тест получает собственный
/// JSON-файл, поэтому тесты не зависят друг от друга и от пользовательских данных.
/// </summary>
public sealed class TestWorkspace : IDisposable
{
    private readonly string _directory;

    public TestWorkspace()
    {
        _directory = Path.Combine(Path.GetTempPath(), "ConfectioneryTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    public DataService NewService(string name) => new(PathFor(name + ".json"));

    public string PathFor(string fileName) => Path.Combine(_directory, fileName);

    public static Dictionary<int, decimal> StockSnapshot(DataService data)
        => data.Data.Ingredients.ToDictionary(i => i.Id, i => i.StockQuantity);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch
        {
            // Временная папка не является частью результата тестирования.
        }
    }
}
