using System.Diagnostics;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Catalog;
using CoWorkingHub.ViewModels.Home;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Home, about, contact and error page.
public class HomeController(ICatalogService catalogService) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new HomeIndexViewModel { Cities = await catalogService.GetCitiesAsync() });
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
