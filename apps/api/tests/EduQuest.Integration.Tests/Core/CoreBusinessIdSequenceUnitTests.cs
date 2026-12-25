using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Repositories;
using Xunit;

namespace EduQuest.Integration.Tests.Core;

public sealed class CoreBusinessIdSequenceUnitTests
{
    [Fact]
    public void FromSequence_GeneratesZeroPaddedFiveDigitBusinessIds()
    {
        Assert.Equal("DEPT-00001", DepartmentBusinessId.FromSequence(1).Value);
        Assert.Equal("DEPT-00042", DepartmentBusinessId.FromSequence(42).Value);
        Assert.Equal("EMP-00001", EmployeeBusinessId.FromSequence(1).Value);
        Assert.Equal("EMP-12345", EmployeeBusinessId.FromSequence(12345).Value);
        Assert.Equal("USR-00001", UserBusinessId.FromSequence(1).Value);
        Assert.Equal("PAY-00001", PaymentBusinessId.FromSequence(1).Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromSequence_RejectsNonPositiveValues(long invalidSequence)
    {
        Assert.Throws<DomainException>(() => DepartmentBusinessId.FromSequence(invalidSequence));
        Assert.Throws<DomainException>(() => EmployeeBusinessId.FromSequence(invalidSequence));
        Assert.Throws<DomainException>(() => UserBusinessId.FromSequence(invalidSequence));
        Assert.Throws<DomainException>(() => PaymentBusinessId.FromSequence(invalidSequence));
    }

    [Fact]
    public void KeysetCursorCodec_RoundTripsStringKeysContainingPipeCharacters()
    {
        var id = Guid.CreateVersion7();
        const string nameWithPipes = "IT | Cloud & Ops | APAC";

        var cursor = KeysetCursorCodec.EncodeStringKey(nameWithPipes, id);

        Assert.True(KeysetCursorCodec.TryDecodeStringKey(cursor, out var decodedKey, out var decodedId));
        Assert.Equal(nameWithPipes, decodedKey);
        Assert.Equal(id, decodedId);
    }

    [Fact]
    public void KeysetCursorCodec_RoundTripsDateKeysAndRejectsMalformedCursors()
    {
        var id = Guid.CreateVersion7();
        var date = new DateOnly(2026, 12, 24);

        var cursor = KeysetCursorCodec.EncodeDateKey(date, id);

        Assert.True(KeysetCursorCodec.TryDecodeDateKey(cursor, out var decodedDate, out var decodedId));
        Assert.Equal(date, decodedDate);
        Assert.Equal(id, decodedId);

        Assert.False(KeysetCursorCodec.TryDecodeStringKey("!!!not-base64!!!", out _, out _));
        Assert.False(KeysetCursorCodec.TryDecodeDateKey(null, out _, out _));
    }
}
