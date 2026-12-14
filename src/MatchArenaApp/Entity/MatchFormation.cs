using System;
using System.Collections.Generic;
using System.Linq;

namespace MatchArenaApp.Entity;

public sealed class MatchFormation
{
    public int MatchId { get; private set; }

    public string Region { get; private set; } = string.Empty;

    public DateTime FormedAt { get; private set; }

    public IReadOnlyList<MatchParticipant> Participants { get; private set; }

    public IReadOnlyList<MatchParticipant> Team1 { get; private set; }

    public IReadOnlyList<MatchParticipant> Team2 { get; private set; }

    // Placeholder constructor. Use the parameterized constructor for a real match formation.
    public MatchFormation()
    {
        MatchId = 0;
        Region = "NA-East";
        FormedAt = DateTime.UtcNow;
        Participants = Array.Empty<MatchParticipant>();
        Team1 = Array.Empty<MatchParticipant>();
        Team2 = Array.Empty<MatchParticipant>();
    }

    public MatchFormation(
        int matchId,
        string region,
        DateTime formedAt,
        IEnumerable<MatchParticipant> participants)
    {
        MatchId = EntityValidation.PositiveId(
            matchId,
            nameof(matchId));

        Region = EntityValidation.Region(
            region,
            nameof(region));

        FormedAt = EntityValidation.Timestamp(
            formedAt,
            nameof(formedAt));

        ArgumentNullException.ThrowIfNull(participants);

        MatchParticipant[] allParticipants = participants.ToArray();

        if (allParticipants.Length < 2)
        {
            throw new ArgumentException(
                "A match must have at least two participants.",
                nameof(participants));
        }

        var playerIds = new HashSet<int>();

        foreach (MatchParticipant participant in allParticipants)
        {
            if (participant is null)
            {
                throw new ArgumentException(
                    "A participant cannot be null.",
                    nameof(participants));
            }

            if (participant.MatchId != MatchId)
            {
                throw new ArgumentException(
                    "Every participant must belong to this match.",
                    nameof(participants));
            }

            if (!playerIds.Add(participant.PlayerId))
            {
                throw new ArgumentException(
                    "A player cannot appear more than once in a match.",
                    nameof(participants));
            }
        }

        MatchParticipant[] team1 = allParticipants
            .Where(participant => participant.TeamNumber == 1)
            .ToArray();

        MatchParticipant[] team2 = allParticipants
            .Where(participant => participant.TeamNumber == 2)
            .ToArray();

        if (team1.Length == 0 || team1.Length != team2.Length)
        {
            throw new ArgumentException(
                "A match must have two non-empty teams of equal size.",
                nameof(participants));
        }

        Participants = Array.AsReadOnly(allParticipants);
        Team1 = Array.AsReadOnly(team1);
        Team2 = Array.AsReadOnly(team2);
    }
}