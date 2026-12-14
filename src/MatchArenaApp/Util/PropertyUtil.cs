using System.Data.Common;
using System.Globalization;

namespace MatchArenaApp.Util;

public static class PropertyUtil
{
    public static string? GetPropertyString(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string? env = key.Equals("ConnectionStrings:MatchArena", StringComparison.OrdinalIgnoreCase)
            ? Environment.GetEnvironmentVariable("MATCHARENA_CONNECTION_STRING")
            : Environment.GetEnvironmentVariable(key.Replace(':', '_').ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(env)) return env;
        string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path)) path = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
        if (!File.Exists(path)) return null;
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        System.Text.Json.JsonElement current = doc.RootElement;
        foreach (string part in key.Split(':'))
            if (!current.TryGetProperty(part, out current)) return null;
        return current.ValueKind == System.Text.Json.JsonValueKind.String ? current.GetString() : current.ToString();
    }

    public static T ReadRequired<T>(
        DbDataReader reader,
        string columnName)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentException.ThrowIfNullOrWhiteSpace(columnName);

        int ordinal = reader.GetOrdinal(columnName);

        if (reader.IsDBNull(ordinal))
        {
            throw new InvalidOperationException(
                $"Database column '{columnName}' unexpectedly contained NULL.");
        }

        object value = reader.GetValue(ordinal);

        if (value is T typedValue)
        {
            return typedValue;
        }

        Type targetType =
            Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        try
        {
            object converted = Convert.ChangeType(
                value,
                targetType,
                CultureInfo.InvariantCulture);

            return (T)converted;
        }
        catch (Exception exception)
        {
            throw new InvalidCastException(
                $"Could not convert column '{columnName}' to {targetType.Name}.",
                exception);
        }
    }

    public static T? ReadNullable<T>(
        DbDataReader reader,
        string columnName)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentException.ThrowIfNullOrWhiteSpace(columnName);

        int ordinal = reader.GetOrdinal(columnName);

        if (reader.IsDBNull(ordinal))
        {
            return null;
        }

        return ReadRequired<T>(reader, columnName);
    }
}
