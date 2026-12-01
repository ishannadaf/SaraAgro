
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaraAgro.Api.DTOs.Authentication;
using SaraAgro.Api.Interfaces.Authentication;

namespace SaraAgro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthenticationController(
        IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    // =========================================================
    // LOGIN
    // POST: api/Authentication/login
    // =========================================================

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.MobileNumber) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                success = false,
                message = "Mobile number and password are required."
            });
        }

        var response = await _authenticationService.LoginAsync(
            request,
            cancellationToken);

        return Ok(response);
    }

    // =========================================================
    // REGISTER
    // POST: api/Authentication/register
    // =========================================================

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.RegisterAsync(
            request,
            cancellationToken);

        return Ok(response);
    }

    // =========================================================
    // REFRESH
    // POST: api/Authentication/refresh
    // =========================================================

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new
            {
                success = false,
                message = "Refresh token is required."
            });
        }

        var response = await _authenticationService.RefreshAsync(
            request.RefreshToken,
            cancellationToken);

        return Ok(response);
    }

    // =========================================================
    // LOGOUT
    // POST: api/Authentication/logout
    // =========================================================

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new
            {
                success = false,
                message = "Refresh token is required."
            });
        }

        await _authenticationService.LogoutAsync(
            request.RefreshToken,
            cancellationToken);

        return Ok(new
        {
            success = true,
            message = "Logged out successfully."
        });
    }
}

// =============================================================
// REFRESH / LOGOUT REQUEST
// =============================================================

public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
