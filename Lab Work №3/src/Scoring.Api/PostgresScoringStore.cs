using System.Data;
using Npgsql;

namespace Scoring.Api;

public sealed class PostgresScoringStore(NpgsqlDataSource dataSource) : IScoringStore
{
    public async Task<ScoringResponse?> InTransactionAsync(
        Func<IScoringReader, IScoringWriter, CancellationToken, Task<ScoringResponse?>> operation,
        CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var session = new Session(connection, transaction);
        var result = await operation(session, session, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    private sealed class Session(NpgsqlConnection connection, NpgsqlTransaction transaction)
        : IScoringReader, IScoringWriter
    {
        public async Task<Participant?> FindParticipantAsync(long requestId, long participantId, CancellationToken ct)
        {
            const string sql = """
                SELECT counterparty_id FROM request_participant WHERE request_id = @request AND id = @participant
                FOR SHARE
                """;
            await using var command = Command(sql, ("request", requestId), ("participant", participantId));
            var value = await command.ExecuteScalarAsync(ct);
            return value is long id ? new Participant(id) : null;
        }

        public async Task LockCounterpartyAsync(long counterpartyId, CancellationToken ct)
        {
            // Uses a transaction-scoped row lock. All supported launches lock the same counterparty.
            const string sql = "SELECT id FROM counterparty WHERE id = @id FOR NO KEY UPDATE";
            await using var command = Command(sql, ("id", counterpartyId));
            await command.ExecuteScalarAsync(ct);
        }

        public async Task<CompletedScoring?> FindLatestResultAsync(long counterpartyId, DateOnly today, CancellationToken ct)
        {
            const string sql = """
                SELECT s.id, r.completed_on
                FROM scoring_card s
                JOIN scoring_result r ON r.scoring_id = s.id
                WHERE s.counterparty_id = @counterparty AND s.status = 'Completed' AND r.completed_on <= @today
                ORDER BY r.completed_on DESC, s.id DESC
                LIMIT 1
                """;
            await using var command = Command(sql, ("counterparty", counterpartyId), ("today", today));
            await using var row = await command.ExecuteReaderAsync(ct);
            return await row.ReadAsync(ct) ? new CompletedScoring(row.GetInt64(0), row.GetFieldValue<DateOnly>(1)) : null;
        }

        public async Task<long?> FindActiveAsync(long counterpartyId, CancellationToken ct)
        {
            const string sql = """
                SELECT id FROM scoring_card WHERE counterparty_id = @counterparty AND status = 'InProgress'
                """;
            await using var command = Command(sql, ("counterparty", counterpartyId));
            return (long?)await command.ExecuteScalarAsync(ct);
        }

        public async Task<long> CreateAsync(long counterpartyId, DateTimeOffset now, CancellationToken ct)
        {
            const string sql = """
                WITH new_card AS (
                    INSERT INTO scoring_card(counterparty_id, status, created_at)
                    VALUES (@counterparty, 'InProgress', @now) RETURNING id
                )
                INSERT INTO document_collection_task(scoring_id, assignee, status, created_at)
                SELECT id, 'demo-initiator', 'Open', @now FROM new_card RETURNING scoring_id
                """;
            await using var command = Command(sql, ("counterparty", counterpartyId), ("now", now));
            return (long)(await command.ExecuteScalarAsync(ct))!;
        }

        public async Task<bool> LinkParticipantAsync(long participantId, long scoringId, DateTimeOffset now, CancellationToken ct)
        {
            const string sql = """
                INSERT INTO participant_scoring(participant_id, scoring_id, linked_at)
                VALUES (@participant, @scoring, @now) ON CONFLICT (participant_id, scoring_id) DO NOTHING
                """;
            await using var command = Command(sql, ("participant", participantId), ("scoring", scoringId), ("now", now));
            return await command.ExecuteNonQueryAsync(ct) == 1;
        }

        public async Task RecordAuditAsync(
            long scoringId, long participantId, StartOutcome outcome, DateTimeOffset now, CancellationToken ct)
        {
            const string sql = """
                INSERT INTO scoring_audit(participant_id, scoring_id, action, actor, occurred_at)
                VALUES (@participant, @scoring, @action, 'demo-initiator', @now)
                """;
            await using var command = Command(sql, ("participant", participantId), ("scoring", scoringId),
                ("action", outcome.ToString()), ("now", now));
            await command.ExecuteNonQueryAsync(ct);
        }

        private NpgsqlCommand Command(string sql, params (string Name, object Value)[] parameters)
        {
            var command = new NpgsqlCommand(sql, connection, transaction);
            foreach (var (name, value) in parameters)
                command.Parameters.AddWithValue(name, value);
            return command;
        }
    }
}
