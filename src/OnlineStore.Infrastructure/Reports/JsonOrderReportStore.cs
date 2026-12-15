using System.Text.Json;
using OnlineStore.Application.Reports;

namespace OnlineStore.Infrastructure.Reports;

public sealed class JsonOrderReportStore : IOrderReportStore
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options;

    public string FilePath => _filePath;

    public JsonOrderReportStore(string filePath, bool writeIndented = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        _filePath = filePath;
        _options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = writeIndented };
    }

    public async Task SaveAsync(IReadOnlyCollection<OrderReport> reports, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reports);

        var directory = Path.GetDirectoryName(_filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(reports, _options);
        await File.WriteAllTextAsync(_filePath, json, cancellationToken);
    }

    public async Task<IReadOnlyList<OrderReport>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            throw new FileNotFoundException($"Report file {_filePath} was not found.", _filePath);
        }

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken);

        return JsonSerializer.Deserialize<List<OrderReport>>(json, _options)
            ?? throw new JsonException($"File {_filePath} does not contain an order report.");
    }
}
