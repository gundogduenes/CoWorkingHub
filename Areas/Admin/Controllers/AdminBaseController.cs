using CoWorkingHub.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Base of every Admin area controller: only admins can open these pages
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public abstract class AdminBaseController : Controller
{
}
