namespace Scoring.Api;

public sealed class RequestScoringService(
    IScoringStore store, IScoringValidityPolicy validityPolicy, TimeProvider clock)
{
    public Task<ScoringResponse?> ExecuteAsync(long requestId, long participantId, CancellationToken ct) =>
        store.InTransactionAsync(async (reader, writer, token) =>
        {
            var participant = await reader.FindParticipantAsync(requestId, participantId, token);
            if (participant is null)
                return null;

            await writer.LockCounterpartyAsync(participant.CounterpartyId, token);
            var now = clock.GetUtcNow();
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            var reusable = await FindReusableAsync(reader, participant.CounterpartyId, today, token);
            var result = reusable ?? new ScoringResponse(
                await writer.CreateAsync(participant.CounterpartyId, now, token), StartOutcome.Created);

            var linked = await writer.LinkParticipantAsync(participantId, result.ScoringId, now, token);
            if (linked)
                await writer.RecordAuditAsync(result.ScoringId, participantId, result.Outcome, now, token);

            return result;
        }, ct);

    private async Task<ScoringResponse?> FindReusableAsync(
        IScoringReader reader, long counterpartyId, DateOnly today, CancellationToken ct)
    {
        var completed = await reader.FindLatestResultAsync(counterpartyId, today, ct);
        if (completed is not null && validityPolicy.IsCurrent(completed.CompletedOn, today))
            return new ScoringResponse(completed.Id, StartOutcome.ReusedResult);

        var activeId = await reader.FindActiveAsync(counterpartyId, ct);
        return activeId is long id ? new ScoringResponse(id, StartOutcome.ReusedActive) : null;
    }
}
