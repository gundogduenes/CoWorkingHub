using System.Diagnostics;
using CoWorkingHub.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// One page for 400, 403, 404 and 500 (Program.cs sends errors here)
[Route("Error")]
public class ErrorController : Controller
{
    [Route("{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index(int code)
    {
        if (code < 400 || code > 599)
        {
            code = 404;
        }

        Response.StatusCode = code;
        return View(new ErrorPageViewModel
        {
            StatusCode = code,
            RequestId = code >= 500 ? Activity.Current?.Id ?? HttpContext.TraceIdentifier : null
        });
    }
}
