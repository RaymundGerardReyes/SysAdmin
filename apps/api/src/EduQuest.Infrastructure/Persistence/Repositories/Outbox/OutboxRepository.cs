using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Repositories.Outbox;

public sealed class OutboxRepository(
    NpgsqlDataSource dataSource,
    EduQuestDbContext dbContext) : IOutboxRepository
{
    public async Task<IReadOnlyList<OutboxMessageBatchItem>> ClaimPendingBatchAsync(
        int batchSize,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        const string sql = """
            WITH claimed AS (
                SELECT id
                FROM outbox.outbox_messages
                WHERE processed_at_utc IS NULL
                  AND dead_lettered_at_utc IS NULL
                  AND (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= @utcNow)
                ORDER BY occurred_at_utc ASC
                LIMIT @batchSize
                FOR UPDATE SKIP LOCKED
            )
            UPDATE outbox.outbox_messages m
            SET attempt_count = m.attempt_count + 1,
                next_attempt_at_utc = @leaseUntil
            FROM claimed
            WHERE m.id = claimed.id
            RETURNING m.id, m.event_type, m.payload_json, m.correlation_id, m.attempt_count, m.occurred_at_utc;
            """;

        var items = new List<OutboxMessageBatchItem>(batchSize);
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("utcNow", utcNow);
        cmd.Parameters.AddWithValue("batchSize", batchSize);
        cmd.Parameters.AddWithValue("leaseUntil", utcNow.AddMinutes(5));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            items.Add(new OutboxMessageBatchItem(
                Id: reader.GetGuid(0),
                EventType: reader.GetString(1),
                PayloadJson: reader.GetString(2),
                CorrelationId: reader.GetString(3),
                AttemptCount: reader.GetInt32(4),
                OccurredAtUtc: reader.GetFieldValue<DateTimeOffset>(5)));
        }

        return items;
    }

    public async Task MarkProcessedAsync(
        Guid outboxMessageId,
        DateTimeOffset processedAtUtc,
        CancellationToken ct)
    {
        const string sql = """
            UPDATE outbox.outbox_messages
            SET processed_at_utc = @processedAt,
                last_error = NULL
            WHERE id = @id;
            """;

        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("processedAt", processedAtUtc);
        cmd.Parameters.AddWithValue("id", outboxMessageId);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarkRetryOrDeadLetterAsync(
        Guid outboxMessageId,
        int attemptCount,
        string errorMessage,
        DateTimeOffset? nextAttemptAtUtc,
        DateTimeOffset? deadLetteredAtUtc,
        CancellationToken ct)
    {
        const string sql = """
            UPDATE outbox.outbox_messages
            SET attempt_count = @attemptCount,
                last_error = @lastError,
                next_attempt_at_utc = @nextAttemptAt,
                dead_lettered_at_utc = @deadLetteredAt
            WHERE id = @id;
            """;

        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("attemptCount", attemptCount);
        cmd.Parameters.AddWithValue("lastError", errorMessage.Length > 2000 ? errorMessage[..2000] : errorMessage);
        cmd.Parameters.AddWithValue("nextAttemptAt", (object?)nextAttemptAtUtc ?? DBNull.Value);
        cmd.Parameters.AddWithValue("deadLetteredAt", (object?)deadLetteredAtUtc ?? DBNull.Value);
        cmd.Parameters.AddWithValue("id", outboxMessageId);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<DeadLetterOutboxItemDto>> ListDeadLetteredAsync(
        int limit,
        CancellationToken ct) =>
        await dbContext.OutboxMessages
            .AsNoTracking()
            .Where(m => m.DeadLetteredAtUtc != null && m.ProcessedAtUtc == null)
            .OrderByDescending(m => m.DeadLetteredAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .Select(m => new DeadLetterOutboxItemDto(
                m.Id,
                m.EventType,
                m.PayloadJson,
                m.CorrelationId,
                m.AttemptCount,
                m.LastError,
                m.OccurredAtUtc,
                m.DeadLetteredAtUtc!.Value))
            .ToListAsync(ct);

    public async Task<bool> RequeueDeadLetterAsync(
        Guid outboxMessageId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var affected = await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE outbox.outbox_messages
            SET dead_lettered_at_utc = NULL,
                attempt_count = 0,
                last_error = NULL,
                next_attempt_at_utc = {utcNow}
            WHERE id = {outboxMessageId}
              AND dead_lettered_at_utc IS NOT NULL
              AND processed_at_utc IS NULL;
            """,
            ct);

        return affected > 0;
    }
}
