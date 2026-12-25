using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.Search.Queries.ExecuteAuthorizedRankedSearch;

public sealed record ExecuteAuthorizedRankedSearchQuery(
    string QueryText,
    string? DomainCategory = null,
    int Limit = 20)
    : IQuery<RankedSearchResultDto>
{
    public string QueryName => "Reporting.ExecuteAuthorizedRankedSearch";
    public string? TargetEntityType => "RankedSearch";
}

public sealed class ExecuteAuthorizedRankedSearchValidator : AbstractValidator<ExecuteAuthorizedRankedSearchQuery>
{
    public ExecuteAuthorizedRankedSearchValidator()
    {
        RuleFor(x => x.QueryText).NotEmpty().MinimumLength(1).MaximumLength(120);
        RuleFor(x => x.Limit).InclusiveBetween(1, 50);
    }
}
