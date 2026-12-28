using System.Security.Claims;
using BooksApi.Auth;
using BooksApi.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace BooksApi.Controllers;

[ApiController]
[Route("v1/auth/session")]
public class SessionController(DemoUser demoUser) : ControllerBase
{
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!demoUser.Matches(request.Username!, request.Password!))
        {
            // Does not say which one was wrong, so nobody can discover valid usernames.
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Wrong username or password.");
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, demoUser.Username)], Scheme);
        await HttpContext.SignInAsync(Scheme, new ClaimsPrincipal(identity));
        return NoContent();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(Scheme);
        return NoContent();
    }
}
