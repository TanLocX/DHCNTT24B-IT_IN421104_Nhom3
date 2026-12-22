using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReMarket.Application.Auth;

namespace ReMarket.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    LoginCommandHandler login,
    RefreshCommandHandler refresh,
    IAccountRepository accounts) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        var result = await accounts.CreateStudentAsync(req.Email, req.Password, req.DisplayName, req.StudentCode, ct);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors });
        return Created("/api/auth/me", new { id = result.UserId, email = req.Email.Trim().ToLowerInvariant() });
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct) =>
        Ok(await login.HandleAsync(new LoginCommand(req.Email, req.Password), ct));

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req, CancellationToken ct) =>
        Ok(await refresh.HandleAsync(new RefreshCommand(req.RefreshToken), ct));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest req, CancellationToken ct)
    {
        await refresh.LogoutAsync(new RefreshCommand(req.RefreshToken), ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirst("sub")?.Value,
        email = User.FindFirst("email")?.Value,
        roles = User.FindAll("role").Select(c => c.Value)
    });
}

public record RegisterRequest(string Email, string Password, string DisplayName, string StudentCode = "");
public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);
