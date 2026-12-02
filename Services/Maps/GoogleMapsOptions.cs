namespace CoWorkingHub.Services.Maps;

// "GoogleMaps" section of appsettings; the key comes from User Secrets or .env
public class GoogleMapsOptions
{
    public string? ApiKey { get; set; }
    public string? MapId { get; set; }
}
