using JwtMvcApp.Data;
using JwtMvcApp.Helpers;
using JwtMvcApp.Models;
using JwtMvcApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JwtMvcApp.Controllers;

public class AccountController : Controller
{
    public const string AuthCookieName = "jwt";

    private readonly AppDbContext _db;
    private readonly ITokenService _tokenService;

    public AccountController(AppDbContext db, ITokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

 

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool emailTaken = await _db.Users.AnyAsync(u => u.Email == model.Email);
        if (emailTaken)
        {
            ModelState.AddModelError(string.Empty, "An account with this email already exists.");
            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            PasswordHash = PasswordHasher.Hash(model.Password)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

       
        IssueAuthCookie(user, persist: false);
        return RedirectToAction(nameof(HomeController.Dashboard), "Home");
    }

 

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        User? user = await _db.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

        if (user is null || !PasswordHasher.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        IssueAuthCookie(user, model.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(HomeController.Dashboard), "Home");
    }

    

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookieName);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();


    private void IssueAuthCookie(User user, bool persist)
    {
        string token = _tokenService.CreateToken(user);

        var options = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,                    
            SameSite = SameSiteMode.Strict,     
            IsEssential = true,
          .
            Expires = persist ? DateTimeOffset.UtcNow.AddDays(7) : null
        };

        Response.Cookies.Append(AuthCookieName, token, options);
    }
}
