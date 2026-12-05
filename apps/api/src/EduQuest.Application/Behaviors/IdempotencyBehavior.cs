using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Behaviors;

public sealed class IdempotencyBehavior<TCommand, TResponse>(
    IIdempotencyStore idempotencyStore,
    ICurrentActorContext actorContext)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    private static readonly TimeSpan DefaultLeaseDuration = TimeSpan.FromMinutes(2);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            return Result<TResponse>.Failure(
                Error.Validation(
                    "IDEMPOTENCY_KEY_REQUIRED",
                    "An Idempotency-Key header is required for state-changing operations."));
        }

        var scopedKey = ComputeScopedKey(actorContext.ActorId, command.IdempotencyKey);
        var payloadHash = ComputeDeterministicHash(command);

        var begin = await idempotencyStore.TryBeginAsync(
            scopedKey,
            command.CommandName,
            payloadHash,
            DefaultLeaseDuration,
            ct);

        switch (begin.Status)
        {
            case IdempotencyBeginStatus.PayloadMismatch:
                return Result<TResponse>.Failure(
                    Error.Conflict(
                        "IDEMPOTENCY_PAYLOAD_MISMATCH",
                        "This Idempotency-Key was already used with a different request payload."));

            case IdempotencyBeginStatus.InProgressConflict:
                return Result<TResponse>.Failure(
                    Error.Conflict(
                        "IDEMPOTENCY_CONCURRENT_REQUEST",
                        "A request with this Idempotency-Key is currently being processed. Please retry shortly."));

            case IdempotencyBeginStatus.CompletedReplay:
                if (string.IsNullOrWhiteSpace(begin.CachedResponseJson))
                {
                    return Result<TResponse>.Failure(
                        Error.Unexpected(
                            "IDEMPOTENCY_REPLAY_CORRUPTED",
                            "The recorded idempotent response could not be replayed."));
                }

                try
                {
                    var replayed = JsonSerializer.Deserialize<TResponse>(begin.CachedResponseJson, SerializerOptions);
                    return replayed is not null
                        ? Result<TResponse>.Success(replayed)
                        : Result<TResponse>.Failure(
                            Error.Unexpected(
                                "IDEMPOTENCY_REPLAY_DESERIALIZATION_FAILED",
                                "Failed to reconstruct the previously completed response."));
                }
                catch (JsonException)
                {
                    return Result<TResponse>.Failure(
                        Error.Unexpected(
                            "IDEMPOTENCY_REPLAY_CORRUPTED",
                            "The recorded idempotent response could not be replayed."));
                }

            case IdempotencyBeginStatus.Acquired:
                break;

            default:
                throw new InvalidOperationException($"Unsupported IdempotencyBeginStatus: {begin.Status}");
        }

        var commandSucceeded = false;

        try
        {
            var result = await next();

            if (result.IsSuccess)
            {
                commandSucceeded = true;
                var serialized = JsonSerializer.Serialize(result.Value, SerializerOptions);
                await idempotencyStore.MarkCompletedAsync(
                    scopedKey,
                    command.CommandName,
                    serialized,
                    CancellationToken.None);
            }
            else
            {
                // Release lease on business/concurrency failure so callers can resolve and retry cleanly.
                await idempotencyStore.ReleaseAsync(
                    scopedKey,
                    command.CommandName,
                    CancellationToken.None);
            }

            return result;
        }
        catch
        {
            // Never release the lease if the inner transaction already succeeded and committed;
            // keeping the InProgress lease prevents immediate duplicate execution on client retry.
            if (!commandSucceeded)
            {
                try
                {
                    await idempotencyStore.ReleaseAsync(
                        scopedKey,
                        command.CommandName,
                        CancellationToken.None);
                }
                catch
                {
                    // Never mask the original command exception if lease release fails.
                }
            }

            throw;
        }
    }

    private static string ComputeScopedKey(string? actorId, string idempotencyKey)
    {
        var scope = string.IsNullOrWhiteSpace(actorId) ? "anonymous" : actorId.Trim().ToLowerInvariant();
        var bytes = Encoding.UTF8.GetBytes($"{scope}\0{idempotencyKey.Trim()}");
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static string ComputeDeterministicHash(TCommand command)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(command, command.GetType(), SerializerOptions);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
