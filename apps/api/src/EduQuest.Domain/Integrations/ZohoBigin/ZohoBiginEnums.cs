namespace EduQuest.Domain.Integrations.ZohoBigin;

public enum ZohoBiginDataCenter
{
    Us = 1,
    Eu = 2,
    Au = 3,
    In = 4,
    Cn = 5,
    Jp = 6,
    Sa = 7,
    Ca = 8
}

public enum ZohoBiginConnectionStatus
{
    Connected = 1,
    NeedsReauthorization = 2,
    SyncError = 3,
    Disconnected = 4
}

public sealed record ZohoBiginRegionEndpoint(
    ZohoBiginDataCenter DataCenter,
    string Code,
    string DisplayLabel,
    string AccountsBaseUrl,
    string ApiBaseUrl);

public static class ZohoBiginRegionEndpoints
{
    private static readonly IReadOnlyDictionary<ZohoBiginDataCenter, ZohoBiginRegionEndpoint> Map =
        new Dictionary<ZohoBiginDataCenter, ZohoBiginRegionEndpoint>
        {
            [ZohoBiginDataCenter.Us] = new(ZohoBiginDataCenter.Us, "Us", "United States (.com)", "https://accounts.zoho.com", "https://www.zohoapis.com/bigin/v2"),
            [ZohoBiginDataCenter.Eu] = new(ZohoBiginDataCenter.Eu, "Eu", "Europe (.eu)", "https://accounts.zoho.eu", "https://www.zohoapis.eu/bigin/v2"),
            [ZohoBiginDataCenter.Au] = new(ZohoBiginDataCenter.Au, "Au", "Australia (.com.au)", "https://accounts.zoho.com.au", "https://www.zohoapis.com.au/bigin/v2"),
            [ZohoBiginDataCenter.In] = new(ZohoBiginDataCenter.In, "In", "India (.in)", "https://accounts.zoho.in", "https://www.zohoapis.in/bigin/v2"),
            [ZohoBiginDataCenter.Cn] = new(ZohoBiginDataCenter.Cn, "Cn", "China (.com.cn)", "https://accounts.zoho.com.cn", "https://www.zohoapis.com.cn/bigin/v2"),
            [ZohoBiginDataCenter.Jp] = new(ZohoBiginDataCenter.Jp, "Jp", "Japan (.jp)", "https://accounts.zoho.jp", "https://www.zohoapis.jp/bigin/v2"),
            [ZohoBiginDataCenter.Sa] = new(ZohoBiginDataCenter.Sa, "Sa", "Saudi Arabia (.sa)", "https://accounts.zoho.sa", "https://www.zohoapis.sa/bigin/v2"),
            [ZohoBiginDataCenter.Ca] = new(ZohoBiginDataCenter.Ca, "Ca", "Canada (.ca)", "https://accounts.zohocloud.ca", "https://www.zohoapis.ca/bigin/v2")
        };

    public static IReadOnlyList<ZohoBiginRegionEndpoint> All => Map.Values.ToArray();

    public static ZohoBiginRegionEndpoint Resolve(ZohoBiginDataCenter dataCenter) =>
        Map.TryGetValue(dataCenter, out var endpoint) ? endpoint : Map[ZohoBiginDataCenter.Us];

    public static bool TryParse(string? raw, out ZohoBiginDataCenter dataCenter)
    {
        if (!string.IsNullOrWhiteSpace(raw) &&
            Enum.TryParse(raw.Trim(), ignoreCase: true, out dataCenter) &&
            Map.ContainsKey(dataCenter))
        {
            return true;
        }

        dataCenter = ZohoBiginDataCenter.Us;
        return false;
    }
}
