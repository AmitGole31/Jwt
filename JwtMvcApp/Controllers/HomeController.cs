using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JwtMvcApp.Controllers;

public class HomeController : Controller
{
    // Public landing page.
    public IActionResult Index() => View();

    // Protected page — reachable only with a valid JWT.
    // Unauthenticated visitors are redirected to /Account/Login
    // (see the JwtBearer OnChallenge handler in Program.cs).
    [Authorize]
    public IActionResult Dashboard() => View();

    // Generic error page used by the production exception handler
    // (wired up in Program.cs via app.UseExceptionHandler).
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
