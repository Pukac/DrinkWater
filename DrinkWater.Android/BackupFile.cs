using System.Text;
using System.Text.Json;

namespace DrinkWater.Android;

public static class BackupFile
{
    public const int MaxBytes = 4 * 1024 * 1024;

    public static WaterBackup Read(Stream stream, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = stream.Read(chunk, 0, chunk.Length);
            if (read == 0) break;
            if (buffer.Length + read > MaxBytes)
                throw new InvalidDataException("Zaloha je prilis velka (max. 4 MiB).");
            buffer.Write(chunk, 0, read);
        }
        buffer.Position = 0;
        using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        using var document = JsonDocument.Parse(reader.ReadToEnd());
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty(nameof(WaterBackup.Format), out _) ||
            !root.TryGetProperty(nameof(WaterBackup.Version), out var version) ||
            version.ValueKind != JsonValueKind.Number ||
            !version.TryGetInt32(out var fileVersion) || fileVersion is < 1 or > 2 ||
            !root.TryGetProperty(nameof(WaterBackup.History), out _) ||
            (fileVersion == 2 && !root.TryGetProperty(nameof(WaterBackup.CustomReminders), out _)))
            throw new InvalidDataException("Zalohe chybaju povinne polia alebo ma neplatnu verziu.");

        var backup = root.Deserialize<WaterBackup>()
            ?? throw new InvalidDataException("Prazdna zaloha.");
        backup.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        return backup;
    }

    public static string Serialize(WaterBackup backup)
    {
        backup.Validate();
        var text = JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true });
        // The file writer emits a UTF-8 BOM. Use exactly the importer's byte budget.
        if (Encoding.UTF8.GetByteCount(text) + new UTF8Encoding(true).GetPreamble().Length > MaxBytes)
            throw new InvalidDataException("Zaloha je prilis velka (max. 4 MiB). CSV export historie zostava dostupny.");
        return text;
    }
}
