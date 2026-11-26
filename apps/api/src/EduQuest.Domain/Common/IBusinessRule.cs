namespace EduQuest.Domain.Common;

public interface IBusinessRule
{
    string Code { get; }
    string Message { get; }
    bool IsBroken();
}
