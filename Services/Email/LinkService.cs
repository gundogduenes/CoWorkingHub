namespace CoWorkingHub.Services.Email;

public class LinkService(LinkGenerator linkGenerator, IHttpContextAccessor httpContextAccessor, IConfiguration configuration) : ILinkService
{
    public string Action(string action, string controller, object? values = null)
    {
        // area = "" (unless given) so a link made from a panel page doesn't point into the panel
        var routeValues = new RouteValueDictionary(values);
        routeValues.TryAdd("area", "");

        var http = httpContextAccessor.HttpContext;
        if (http is not null)
        {
            return linkGenerator.GetUriByAction(http, action, controller, routeValues)
                ?? throw new InvalidOperationException($"No route for {controller}/{action}.");
        }

        // Background workers have no request, so the site address comes from appsettings (App:BaseUrl)
        var baseUrl = configuration["App:BaseUrl"]
            ?? throw new InvalidOperationException("App:BaseUrl is missing in appsettings.");
        var path = linkGenerator.GetPathByAction(action, controller, routeValues)
            ?? throw new InvalidOperationException($"No route for {controller}/{action}.");
        return baseUrl.TrimEnd('/') + path;
    }
}
