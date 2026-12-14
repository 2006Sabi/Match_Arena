namespace MatchArenaApp.Services;

public enum BrowseEntity { Player, MatchmakingQueue, Matche, MatchParticipant, MatchResult, LeaderboardEntry }
public enum IdSelectionKind { EnqueuePlayer, WaitingQueueEntry, MatchWithoutResult, PlayerForRating, CompletedMatchForPlayer, BannablePlayer, BannedPlayer }

public sealed record DataRow(string Key, IReadOnlyDictionary<string, string> Values, bool ViewOnly);
public sealed record DataPage(IReadOnlyList<DataRow> Rows, int TotalCount, int Page, int PageSize);

public static class SelectableRecords
{
    public static IReadOnlyList<DataRow> Get(IMatchArenaService service, IdSelectionKind kind, int? relatedPlayerId = null)
    {
        static List<DataRow> All(IMatchArenaService s, BrowseEntity e)
        {
            var rows = new List<DataRow>();
            DataPage first = s.Browse(e, 1, 500);
            rows.AddRange(first.Rows);
            int pages = (first.TotalCount + 499) / 500;
            for (int p = 2; p <= pages; p++) rows.AddRange(s.Browse(e, p, 500).Rows);
            return rows;
        }

        List<DataRow> players = [];
        List<DataRow> queues = [];
        List<DataRow> matches = [];
        List<DataRow> results = [];
        List<DataRow> participants = [];
        List<DataRow> Read(BrowseEntity e) => All(service, e);
        string Value(DataRow r, string key) => r.Values.GetValueOrDefault(key, "");
        switch (kind)
        {
            case IdSelectionKind.EnqueuePlayer:
                players = Read(BrowseEntity.Player);
                queues = Read(BrowseEntity.MatchmakingQueue);
                var queuedPlayers = queues.Where(r => Value(r, "Status") == "Waiting").Select(r => Value(r, "PlayerId")).ToHashSet();
                return players.Where(r => Value(r, "Status") == "Active" && !queuedPlayers.Contains(r.Key)).ToArray();
            case IdSelectionKind.WaitingQueueEntry:
                return Read(BrowseEntity.MatchmakingQueue).Where(r => Value(r, "Status") == "Waiting").ToArray();
            case IdSelectionKind.BannablePlayer:
                return Read(BrowseEntity.Player).Where(r => Value(r, "Status") != "Banned").ToArray();
            case IdSelectionKind.BannedPlayer:
                return Read(BrowseEntity.Player).Where(r => Value(r, "Status") == "Banned").ToArray();
            case IdSelectionKind.PlayerForRating:
                players = Read(BrowseEntity.Player);
                participants = Read(BrowseEntity.MatchParticipant);
                results = Read(BrowseEntity.MatchResult);
                var ratedMatches = results.Select(r => Value(r, "MatchId")).ToHashSet();
                var eligiblePlayers = participants.Where(r => ratedMatches.Contains(Value(r, "MatchId"))).Select(r => Value(r, "PlayerId")).ToHashSet();
                return players.Where(r => eligiblePlayers.Contains(r.Key)).ToArray();
            case IdSelectionKind.MatchWithoutResult:
                matches = Read(BrowseEntity.Matche);
                results = Read(BrowseEntity.MatchResult);
                var completed = results.Select(r => Value(r, "MatchId")).ToHashSet();
                return matches.Where(r => !completed.Contains(r.Key)).ToArray();
            case IdSelectionKind.CompletedMatchForPlayer:
                if (relatedPlayerId is null) throw new ArgumentException("A player ID is required to list rating matches.", nameof(relatedPlayerId));
                matches = Read(BrowseEntity.Matche);
                results = Read(BrowseEntity.MatchResult);
                participants = Read(BrowseEntity.MatchParticipant);
                var relevant = participants.Where(r => Value(r, "PlayerId") == relatedPlayerId.Value.ToString()).Select(r => Value(r, "MatchId")).ToHashSet();
                var rated = results.Select(r => Value(r, "MatchId")).ToHashSet();
                return matches.Where(r => relevant.Contains(r.Key) && rated.Contains(r.Key)).ToArray();
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
