using System.Text;
using System.Text.Json;

namespace DrinkWater.Android;

public static class BackupFile
{
    public const int MaxBytes = 4 * 1024 * 1024;

    public static WaterBackup Read(Stream stream)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
                throw new InvalidDataException("Zaloha je prilis velka (max. 4 MiB).");
            buffer.Write(chunk, 0, read);
        }
        buffer.Position = 0;
        using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var backup = JsonSerializer.Deserialize<WaterBackup>(reader.ReadToEnd())
            ?? throw new InvalidDataException("Prazdna zaloha.");
        backup.Validate();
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
