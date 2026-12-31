namespace EduQuest.Application.Abstractions.Billing;

/// <summary>Whether purchase requests are being sent at all. Off until Zoho is connected.</summary>
public interface IPurchaseRequestAutomation
{
    bool IsEnabled { get; }
}
