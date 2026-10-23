namespace CoWorkingHub.Services.Locations;

// Cities and districts of Türkiye.
public interface ILocationService
{
    IReadOnlyList<City> GetCities();

    // Empty if the city is unknown.
    IReadOnlyList<string> GetDistricts(string? cityName);

    bool IsValid(string? cityName, string? district);
}
