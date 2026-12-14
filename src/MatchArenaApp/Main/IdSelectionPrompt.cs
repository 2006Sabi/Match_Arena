using MatchArenaApp.Dao;
using MatchArenaApp.Services;

namespace MatchArenaApp.Main;

/// <summary>Reusable, testable picker for IDs that are valid for a specific operation.</summary>
public sealed class IdSelectionPrompt(TextReader input, TextWriter output, int pageSize = 20)
{
    public string? Select(IMatchArenaService service, IdSelectionKind kind, string prompt, int? relatedPlayerId = null)
    {
        IReadOnlyList<DataRow> records = service.GetSelectableRecords(kind, relatedPlayerId);
        return SelectRecords(records, prompt);
    }

    public string? SelectRecords(IReadOnlyList<DataRow> records, string prompt)
    {
        if (records.Count == 0)
        {
            output.WriteLine("No valid records are available for this operation.");
            return null;
        }

        string? search = null;
        int page = 1;
        while (true)
        {
            IReadOnlyList<DataRow> filtered = string.IsNullOrWhiteSpace(search) ? records : records.Where(row =>
                row.Key.Contains(search, StringComparison.OrdinalIgnoreCase) || row.Values.Values.Any(value => value.Contains(search, StringComparison.OrdinalIgnoreCase))).ToArray();
            int pages = Math.Max(1, (filtered.Count + pageSize - 1) / pageSize);
            page = Math.Clamp(page, 1, pages);
            output.WriteLine("Available records:");
            foreach (DataRow row in filtered.Skip((page - 1) * pageSize).Take(pageSize))
                output.WriteLine($"{row.Key}: {string.Join(", ", row.Values.Where(pair => pair.Key != "PlayerId" && pair.Key != "QueueEntryId" && pair.Key != "MatchId").Select(pair => $"{pair.Key}={pair.Value}"))}");
            if (filtered.Count == 0) output.WriteLine("No matching records.");
            output.WriteLine($"Page {page} of {pages}. N = next, P = previous, S = search, 0 = cancel");
            output.Write($"{prompt} (0 to cancel): ");
            string? response = input.ReadLine()?.Trim();
            if (response == "0") return null;
            if (string.Equals(response, "N", StringComparison.OrdinalIgnoreCase)) { if (page < pages) page++; continue; }
            if (string.Equals(response, "P", StringComparison.OrdinalIgnoreCase)) { if (page > 1) page--; continue; }
            if (string.Equals(response, "S", StringComparison.OrdinalIgnoreCase))
            {
                output.Write("Search (blank clears): ");
                search = input.ReadLine()?.Trim();
                page = 1;
                continue;
            }
            if (filtered.Any(row => row.Key == response)) return response;
            output.WriteLine("That ID is not in the displayed list. Choose a listed ID or use N, P, S, or 0.");
        }
    }
}
