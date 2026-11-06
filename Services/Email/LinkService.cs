namespace CoWorkingHub.Services.Email;

public class LinkService(LinkGenerator linkGenerator, IHttpContextAccessor httpContextAccessor) : ILinkService
{
    public string Action(string action, string controller, object? values = null)
    {
        var http = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("There is no active HTTP request.");

        // area = "" so a link made from a panel page doesn't point into the panel
        var routeValues = new RouteValueDictionary(values) { ["area"] = "" };
        return linkGenerator.GetUriByAction(http, action, controller, routeValues)
            ?? throw new InvalidOperationException($"No route for {controller}/{action}.");
    }
}
