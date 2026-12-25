using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Services;

public sealed class Service : AggregateRoot<Guid>
{
    private Service(
        Guid id,
        ServiceBusinessId businessId,
        string name,
        string category,
        string? providerVendor,
        string? portalUrl,
        ServiceStatus status,
        string? notes)
        : base(id)
    {
        BusinessId = businessId;
        Name = name;
        Category = category;
        ProviderVendor = providerVendor;
        PortalUrl = portalUrl;
        Status = status;
        Notes = notes;
    }

    private Service()
    {
        BusinessId = default!;
        Name = string.Empty;
        Category = string.Empty;
    }

    public ServiceBusinessId BusinessId { get; private set; }
    public string Name { get; private set; }
    public string Category { get; private set; }
    public string? ProviderVendor { get; private set; }
    public string? PortalUrl { get; private set; }
    public ServiceStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public static Service Create(
        ServiceBusinessId businessId,
        string name,
        string category,
        string? providerVendor,
        string? portalUrl,
        string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("SERVICE_NAME_REQUIRED", "Service name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("SERVICE_CATEGORY_REQUIRED", "Service category is required.");
        }

        return new Service(
            Guid.CreateVersion7(),
            businessId,
            name.Trim(),
            category.Trim(),
            string.IsNullOrWhiteSpace(providerVendor) ? null : providerVendor.Trim(),
            string.IsNullOrWhiteSpace(portalUrl) ? null : portalUrl.Trim(),
            ServiceStatus.Active,
            string.IsNullOrWhiteSpace(notes) ? null : notes.Trim());
    }

    public void UpdateDetails(
        string name,
        string category,
        string? providerVendor,
        string? portalUrl,
        ServiceStatus status,
        string? notes)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("SERVICE_NAME_REQUIRED", "Service name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("SERVICE_CATEGORY_REQUIRED", "Service category is required.");
        }

        Name = name.Trim();
        Category = category.Trim();
        ProviderVendor = string.IsNullOrWhiteSpace(providerVendor) ? null : providerVendor.Trim();
        PortalUrl = string.IsNullOrWhiteSpace(portalUrl) ? null : portalUrl.Trim();
        Status = status;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void EnsureActiveForProvisioning(string operation)
    {
        if (Status != ServiceStatus.Active)
        {
            throw new DomainException(
                "SERVICE_NOT_ACTIVE",
                $"Service '{BusinessId.Value}' is '{Status}' and cannot accept operation '{operation}'.");
        }
    }
}
