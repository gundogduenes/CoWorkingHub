using CoWorkingHub.Services.Contact;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: messages from the contact page
public class MessagesController(IContactService contactService) : AdminBaseController
{
    // filter: "unread" (default) or "all"
    [HttpGet]
    public async Task<IActionResult> Index(string? filter, string? query, int page = 1)
    {
        var unreadOnly = filter != "all";
        return View(await contactService.GetAdminListAsync(unreadOnly, query, page));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await contactService.OpenAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkUnread(Guid id)
    {
        var result = await contactService.MarkUnreadAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "The message has been marked as unread.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
