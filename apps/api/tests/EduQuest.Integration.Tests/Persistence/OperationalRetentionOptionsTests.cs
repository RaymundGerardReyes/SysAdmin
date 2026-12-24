using EduQuest.Infrastructure.BackgroundWorkers;
using Xunit;

namespace EduQuest.Integration.Tests.Persistence;

public sealed class OperationalRetentionOptionsTests
{
    [Fact]
    public void Defaults_UseSafeNonZeroRetentionWindows()
    {
        var opts = new OperationalRetentionOptions();

        Assert.True(opts.IsEnabled);
        Assert.Equal(TimeSpan.FromHours(6), opts.EffectiveSweepInterval);
        Assert.Equal(30, opts.EffectiveSessionRetentionDays);
        Assert.Equal(14, opts.EffectiveIdempotencyRetentionDays);
        Assert.Equal(30, opts.EffectiveProcessedOutboxRetentionDays);
    }

    [Fact]
    public void EffectiveBounds_ClampZeroOrNegativeOverrides()
    {
        var opts = new OperationalRetentionOptions
        {
            SweepIntervalMinutes = 0,
            SessionRetentionDays = -5,
            IdempotencyRetentionDays = 0,
            ProcessedOutboxRetentionDays = -1
        };

        Assert.Equal(TimeSpan.FromMinutes(5), opts.EffectiveSweepInterval);
        Assert.Equal(1, opts.EffectiveSessionRetentionDays);
        Assert.Equal(1, opts.EffectiveIdempotencyRetentionDays);
        Assert.Equal(1, opts.EffectiveProcessedOutboxRetentionDays);
    }
}
