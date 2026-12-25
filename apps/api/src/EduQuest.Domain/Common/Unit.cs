namespace EduQuest.Domain.Common;

/// <summary>
/// Represents an empty successful command payload so void commands participate uniformly in IControlledCommand&lt;TResponse&gt;.
/// </summary>
public readonly record struct Unit
{
    public static readonly Unit Value = new();
}
