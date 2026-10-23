using System.Globalization;
using System.Text.Json;

namespace CoWorkingHub.Services.Locations;

// Reads the turkey-neighbourhoods JSON files once at startup.
public class LocationService : ILocationService
{
    private readonly IReadOnlyList<City> cities;
    private readonly Dictionary<string, IReadOnlyList<string>> districtsByCityName;

    public LocationService(IWebHostEnvironment environment)
    {
        var folder = Path.Combine(environment.WebRootPath, "lib", "turkey-neighbourhoods");
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var cityList = JsonSerializer.Deserialize<List<City>>(
            File.ReadAllText(Path.Combine(folder, "cityList.json")), jsonOptions) ?? [];
        var districtsByCityCode = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(
            File.ReadAllText(Path.Combine(folder, "districtsByCityCode.json")), jsonOptions) ?? [];

        // Turkish alphabetical order
        var turkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: false);

        cities = cityList.OrderBy(c => c.Name, turkishOrder).ToList();
        districtsByCityName = cityList.ToDictionary(
            c => c.Name,
            c => (IReadOnlyList<string>)districtsByCityCode.GetValueOrDefault(c.Code, []).Order(turkishOrder).ToList());
    }

    public IReadOnlyList<City> GetCities() => cities;

    public IReadOnlyList<string> GetDistricts(string? cityName) =>
        cityName is not null && districtsByCityName.TryGetValue(cityName, out var districts) ? districts : [];

    public bool IsValid(string? cityName, string? district) =>
        district is not null && GetDistricts(cityName).Contains(district);
}
