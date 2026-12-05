using EduQuest.Application.Abstractions.Persistence;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class PostgresIdempotencyStore(
    NpgsqlDataSource dataSource,
    TimeProvider timeProvider)
    : IIdempotencyStore
{
    public async Task<IdempotencyBeginResult> TryBeginAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        string requestHash,
        TimeSpan leaseDuration,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var leaseExpiresAtUtc = utcNow.Add(leaseDuration);

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);

        const string insertSql = """
            INSERT INTO outbox.idempotency_records
                (id, actor_id, idempotency_key, command_name, request_hash, status, created_at_utc, lease_expires_at_utc)
            VALUES
                (@id, @actorId, @key, @command, @hash, @status, @createdAt, @leaseExpiresAt)
            ON CONFLICT (actor_id, idempotency_key, command_name) DO NOTHING;
            """;

        await using (var insertCmd = new NpgsqlCommand(insertSql, connection, tx))
        {
            insertCmd.Parameters.AddWithValue("id", Guid.CreateVersion7());
            insertCmd.Parameters.AddWithValue("actorId", actorId);
            insertCmd.Parameters.AddWithValue("key", idempotencyKey);
            insertCmd.Parameters.AddWithValue("command", commandName);
            insertCmd.Parameters.AddWithValue("hash", requestHash);
            insertCmd.Parameters.AddWithValue("status", (int)IdempotencyRecordStatus.InProgress);
            insertCmd.Parameters.AddWithValue("createdAt", utcNow);
            insertCmd.Parameters.AddWithValue("leaseExpiresAt", leaseExpiresAtUtc);

            if (await insertCmd.ExecuteNonQueryAsync(ct) == 1)
            {
                await tx.CommitAsync(ct);
                return new IdempotencyBeginResult(IdempotencyBeginStatus.Acquired);
            }
        }

        const string selectSql = """
            SELECT request_hash, status, response_json, lease_expires_at_utc
            FROM outbox.idempotency_records
            WHERE actor_id = @actorId AND idempotency_key = @key AND command_name = @command
            FOR UPDATE;
            """;

        string existingHash;
        IdempotencyRecordStatus existingStatus;
        string? cachedResponseJson;
        DateTimeOffset existingLeaseExpiry;

        await using (var selectCmd = new NpgsqlCommand(selectSql, connection, tx))
        {
            selectCmd.Parameters.AddWithValue("actorId", actorId);
            selectCmd.Parameters.AddWithValue("key", idempotencyKey);
            selectCmd.Parameters.AddWithValue("command", commandName);

            await using var reader = await selectCmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                await tx.RollbackAsync(ct);
                return new IdempotencyBeginResult(IdempotencyBeginStatus.InProgressConflict);
            }

            existingHash = reader.GetString(0);
            existingStatus = (IdempotencyRecordStatus)reader.GetInt32(1);
            cachedResponseJson = reader.IsDBNull(2) ? null : reader.GetString(2);
            existingLeaseExpiry = reader.GetFieldValue<DateTimeOffset>(3);
        }

        if (!string.Equals(existingHash, requestHash, StringComparison.Ordinal))
        {
            await tx.CommitAsync(ct);
            return new IdempotencyBeginResult(IdempotencyBeginStatus.PayloadMismatch);
        }

        if (existingStatus == IdempotencyRecordStatus.Completed)
        {
            await tx.CommitAsync(ct);
            return new IdempotencyBeginResult(IdempotencyBeginStatus.CompletedReplay, cachedResponseJson);
        }

        if (existingLeaseExpiry <= utcNow)
        {
            const string renewSql = """
                UPDATE outbox.idempotency_records
                SET lease_expires_at_utc = @newExpiry
                WHERE actor_id = @actorId AND idempotency_key = @key AND command_name = @command AND status = @inProgress;
                """;

            await using var renewCmd = new NpgsqlCommand(renewSql, connection, tx);
            renewCmd.Parameters.AddWithValue("newExpiry", leaseExpiresAtUtc);
            renewCmd.Parameters.AddWithValue("actorId", actorId);
            renewCmd.Parameters.AddWithValue("key", idempotencyKey);
            renewCmd.Parameters.AddWithValue("command", commandName);
            renewCmd.Parameters.AddWithValue("inProgress", (int)IdempotencyRecordStatus.InProgress);
            await renewCmd.ExecuteNonQueryAsync(ct);

            await tx.CommitAsync(ct);
            return new IdempotencyBeginResult(IdempotencyBeginStatus.Acquired);
        }

        await tx.CommitAsync(ct);
        return new IdempotencyBeginResult(IdempotencyBeginStatus.InProgressConflict);
    }

    public async Task MarkCompletedAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        string responseJson,
        CancellationToken ct)
    {
        const string sql = """
            UPDATE outbox.idempotency_records
            SET status = @completed,
                response_json = CAST(@responseJson AS jsonb),
                completed_at_utc = @completedAt
            WHERE actor_id = @actorId AND idempotency_key = @key AND command_name = @command;
            """;

        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("completed", (int)IdempotencyRecordStatus.Completed);
        cmd.Parameters.AddWithValue("responseJson", responseJson);
        cmd.Parameters.AddWithValue("completedAt", timeProvider.GetUtcNow());
        cmd.Parameters.AddWithValue("actorId", actorId);
        cmd.Parameters.AddWithValue("key", idempotencyKey);
        cmd.Parameters.AddWithValue("command", commandName);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ReleaseAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        CancellationToken ct)
    {
        const string sql = """
            DELETE FROM outbox.idempotency_records
            WHERE actor_id = @actorId
              AND idempotency_key = @key
              AND command_name = @command
              AND status = @inProgress;
            """;

        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("actorId", actorId);
        cmd.Parameters.AddWithValue("key", idempotencyKey);
        cmd.Parameters.AddWithValue("command", commandName);
        cmd.Parameters.AddWithValue("inProgress", (int)IdempotencyRecordStatus.InProgress);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}
