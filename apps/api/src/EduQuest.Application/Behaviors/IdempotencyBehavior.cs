using System.Security.Cryptography;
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
                Error.Validation("IDEMPOTENCY_KEY_REQUIRED", "An Idempotency-Key header is required for state-changing operations."));
        }

        var actorScope = NormalizeScope(actorContext.ActorId, "anonymous");
        var normalizedKey = NormalizeScope(command.IdempotencyKey, string.Empty);
        var payloadHash = ComputeDeterministicHash(command);

        var begin = await idempotencyStore.TryBeginAsync(
            actorScope, normalizedKey, command.CommandName, payloadHash, DefaultLeaseDuration, ct);

        switch (begin.Status)
        {
            case IdempotencyBeginStatus.PayloadMismatch:
                return Result<TResponse>.Failure(
                    Error.Conflict("IDEMPOTENCY_PAYLOAD_MISMATCH", "This Idempotency-Key was already used with a different request payload."));
            case IdempotencyBeginStatus.InProgressConflict:
                return Result<TResponse>.Failure(
                    Error.Conflict("IDEMPOTENCY_CONCURRENT_REQUEST", "A request with this Idempotency-Key is currently being processed. Please retry shortly."));
            case IdempotencyBeginStatus.CompletedReplay:
                if (string.IsNullOrWhiteSpace(begin.CachedResponseJson))
                {
                    return Result<TResponse>.Failure(
                        Error.Unexpected("IDEMPOTENCY_REPLAY_CORRUPTED", "The recorded idempotent response could not be replayed."));
                }
                try
                {
                    var replayed = JsonSerializer.Deserialize<TResponse>(begin.CachedResponseJson, SerializerOptions);
                    return replayed is not null
                        ? Result<TResponse>.Success(replayed)
                        : Result<TResponse>.Failure(
                            Error.Unexpected("IDEMPOTENCY_REPLAY_DESERIALIZATION_FAILED", "Failed to reconstruct the previously completed response."));
                }
                catch (JsonException)
                {
                    return Result<TResponse>.Failure(
                        Error.Unexpected("IDEMPOTENCY_REPLAY_CORRUPTED", "The recorded idempotent response could not be replayed."));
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
                await idempotencyStore.MarkCompletedAsync(actorScope, normalizedKey, command.CommandName, serialized, CancellationToken.None);
            }
            else
            {
                await idempotencyStore.ReleaseAsync(actorScope, normalizedKey, command.CommandName, CancellationToken.None);
            }
            return result;
        }
        catch
        {
            if (!commandSucceeded)
            {
                try { await idempotencyStore.ReleaseAsync(actorScope, normalizedKey, command.CommandName, CancellationToken.None); }
                catch { /* Never mask original command exception */ }
            }
            throw;
        }
    }

    private static string NormalizeScope(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        var clean = value.Trim().ToLowerInvariant();
        return clean.Length > 128 ? clean[..128] : clean;
    }

    private static string ComputeDeterministicHash(TCommand command)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(command, command.GetType(), SerializerOptions);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
