using System.Text.Json.Serialization;

namespace Scoring.Api;

public sealed record Participant(long CounterpartyId);
public sealed record CompletedScoring(long Id, DateOnly CompletedOn);

[JsonConverter(typeof(JsonStringEnumConverter<StartOutcome>))]
public enum StartOutcome { Created, ReusedResult, ReusedActive }

public sealed record ScoringResponse(long ScoringId, StartOutcome Outcome);

public interface IScoringReader
{
    Task<Participant?> FindParticipantAsync(long requestId, long participantId, CancellationToken ct);
    Task<CompletedScoring?> FindLatestResultAsync(long counterpartyId, DateOnly today, CancellationToken ct);
    Task<long?> FindActiveAsync(long counterpartyId, CancellationToken ct);
}

public interface IScoringWriter
{
    Task LockCounterpartyAsync(long counterpartyId, CancellationToken ct);
    Task<long> CreateAsync(long counterpartyId, DateTimeOffset now, CancellationToken ct);
    Task<bool> LinkParticipantAsync(long participantId, long scoringId, DateTimeOffset now, CancellationToken ct);
    Task RecordAuditAsync(long scoringId, long participantId, StartOutcome outcome, DateTimeOffset now, CancellationToken ct);
}

public interface IScoringStore
{
    Task<ScoringResponse?> InTransactionAsync(
        Func<IScoringReader, IScoringWriter, CancellationToken, Task<ScoringResponse?>> operation,
        CancellationToken ct);
}
