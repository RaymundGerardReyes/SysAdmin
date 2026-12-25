namespace EduQuest.Application.Abstractions.Messaging;

public interface IQuery<TResponse>
{
    string QueryName { get; }
    string? TargetEntityType => null;
    string? TargetEntityId => null;
}
