using BooksApi.Auth;
using BooksApi.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace BooksApi.Controllers;

[ApiController]
[Route("v1/auth/token")]
public class TokenController(DemoUser demoUser, JwtTokenService tokens) : ControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true)] // A token is a secret, so nothing on the way may keep a copy.
    public ActionResult<TokenResponse> Create(LoginRequest request)
    {
        if (!demoUser.Matches(request.Username!, request.Password!))
        {
            // Does not say which one was wrong, so nobody can discover valid usernames.
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Wrong username or password.");
        }

        return new TokenResponse(
            tokens.CreateToken(demoUser.Username), "Bearer", (int)JwtTokenService.Lifetime.TotalSeconds);
    }
}
