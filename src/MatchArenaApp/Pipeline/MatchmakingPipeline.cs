using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using MatchArenaApp.Entity;
using MatchArenaApp.Services;

namespace MatchArenaApp.Pipeline;

public sealed record SimulationResult(
    int PlayersProduced,
    int PlayersNotifiedOfMatch,
    int MatchesFormed,
    TimeSpan TotalElapsed,
    TimeSpan MaximumMatchLatency);

public sealed class MatchmakingPipeline
{
    private static readonly string[] Regions =
    {
        "NA-East",
        "NA-West",
        "EU-West",
        "Asia",
        "SA"
    };

    private readonly InMemoryMatchArenaService _service;
    private readonly Func<int, MatchFormation, Task> _notifyPlayer;

    public MatchmakingPipeline(
        InMemoryMatchArenaService service,
        Func<int, MatchFormation, Task>? notifyPlayer = null)
    {
        _service = service ??
            throw new ArgumentNullException(nameof(service));

        _notifyPlayer = notifyPlayer ??
            ((_, _) => Task.CompletedTask);
    }

    public async Task<SimulationResult> RunSimulationAsync(
        int playerCount = 2000,
        int producerCount = 4,
        int consumerCount = 8,
        CancellationToken cancellationToken = default)
    {
        if (playerCount < 4)
        {
            throw new ArgumentOutOfRangeException(
                nameof(playerCount),
                "At least four players are required.");
        }

        if (producerCount < 1 || consumerCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                "Producer and consumer counts must be positive.");
        }

        long startedAt = Stopwatch.GetTimestamp();
        var state = new RunState();

        var channel = Channel.CreateBounded<JoinRequest>(
            new BoundedChannelOptions(512)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            });

        var strategy = new RankedStrategy();

        using var sweepCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        Task sweepTask = RunSweepAsync(
            strategy,
            state,
            sweepCancellation.Token);

        Task[] consumers = Enumerable
            .Range(0, consumerCount)
            .Select(_ => ConsumeAsync(
                channel.Reader,
                strategy,
                state,
                cancellationToken))
            .ToArray();

        int nextPlayerId = 0;

        Task[] producers = Enumerable
            .Range(0, producerCount)
            .Select(_ => ProduceAsync(
                playerCount,
                () => Interlocked.Increment(ref nextPlayerId),
                channel.Writer,
                state,
                cancellationToken))
            .ToArray();

        Exception? failure = null;

        try
        {
            await Task.WhenAll(producers).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        channel.Writer.TryComplete(failure);

        try
        {
            await Task.WhenAll(consumers).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        sweepCancellation.Cancel();

        try
        {
            await sweepTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
            when (sweepCancellation.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        try
        {
            await Task.WhenAll(state.NotificationTasks.ToArray())
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        if (failure is not null)
        {
            throw new InvalidOperationException(
                "The simulation did not complete successfully.",
                failure);
        }

        long maximumTicks =
            Interlocked.Read(ref state.MaximumLatencyTicks);

        TimeSpan maximumLatency = maximumTicks <= 0
            ? TimeSpan.Zero
            : TimeSpan.FromSeconds(
                (double)maximumTicks / Stopwatch.Frequency);

        return new SimulationResult(
            playerCount,
            Volatile.Read(ref state.NotificationsDelivered),
            Volatile.Read(ref state.MatchesFormed),
            Stopwatch.GetElapsedTime(startedAt),
            maximumLatency);
    }

    private async Task ProduceAsync(
        int playerCount,
        Func<int> nextPlayerId,
        ChannelWriter<JoinRequest> writer,
        RunState state,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int playerId = nextPlayerId();

            if (playerId > playerCount)
            {
                return;
            }

            string region = Regions[(playerId - 1) % Regions.Length];
            int regionPlayerNumber = (playerId - 1) / Regions.Length;
            int rating = 900 + (regionPlayerNumber % 5) * 20;

            _service.AddPlayer(
                new Player(
                    playerId,
                    $"SimPlayer{playerId:D5}",
                    region,
                    rating,
                    "Active",
                    DateTime.UtcNow));

            state.EnqueueTimestamps[playerId] = Stopwatch.GetTimestamp();

            await writer.WriteAsync(
                new JoinRequest(playerId, region),
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ConsumeAsync(
        ChannelReader<JoinRequest> reader,
        MatchmakingStrategy strategy,
        RunState state,
        CancellationToken cancellationToken)
    {
        await foreach (JoinRequest request in
                       reader.ReadAllAsync(cancellationToken))
        {
            _service.EnqueuePlayer(request.PlayerId, request.Region);
            FormAvailableMatches(request.Region, strategy, state);
        }
    }

    private void FormAvailableMatches(
        string region,
        MatchmakingStrategy strategy,
        RunState state)
    {
        while (true)
        {
            MatchFormation? formation =
                _service.FormMatch(region, strategy);

            if (formation is null)
            {
                return;
            }

            Interlocked.Increment(ref state.MatchesFormed);

            foreach (MatchParticipant participant in formation.Participants)
            {
                int playerId = participant.PlayerId;

                Task notification = Task.Run(async () =>
                {
                    await _notifyPlayer(playerId, formation)
                        .ConfigureAwait(false);

                    long notifiedAt = Stopwatch.GetTimestamp();

                    if (state.EnqueueTimestamps.TryGetValue(
                            playerId,
                            out long enqueuedAt))
                    {
                        UpdateMaximum(
                            ref state.MaximumLatencyTicks,
                            notifiedAt - enqueuedAt);
                    }

                    Interlocked.Increment(
                        ref state.NotificationsDelivered);
                });

                state.NotificationTasks.Add(notification);
            }
        }
    }

    private async Task RunSweepAsync(
        MatchmakingStrategy strategy,
        RunState state,
        CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken)
                       .ConfigureAwait(false))
            {
                _ = _service.GetQueueAnalytics();

                Task[] regionalSweeps = Regions
                    .Select(region => Task.Run(
                        () => FormAvailableMatches(
                            region,
                            strategy,
                            state),
                        cancellationToken))
                    .ToArray();

                await Task.WhenAll(regionalSweeps).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private static void UpdateMaximum(ref long location, long value)
    {
        long current;

        do
        {
            current = Interlocked.Read(ref location);

            if (value <= current)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(
                   ref location,
                   value,
                   current) != current);
    }

    private sealed record JoinRequest(int PlayerId, string Region);

    private sealed class RunState
    {
        public ConcurrentDictionary<int, long> EnqueueTimestamps { get; } = new();

        public ConcurrentBag<Task> NotificationTasks { get; } = new();

        public int MatchesFormed;

        public int NotificationsDelivered;

        public long MaximumLatencyTicks;
    }
}
