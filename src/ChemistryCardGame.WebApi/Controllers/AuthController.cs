using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

public sealed record RegisterRequest(
    string Username,
    string Password,
    string DisplayName,
    string? AvatarKey = null,
    PlayerRole Role = PlayerRole.Student,
    string? SchoolName = null,
    string? ClassName = null,
    int? BirthYear = null);

public sealed record LoginRequest(string Username, string Password);

public sealed record UpdateProfileRequest(
    string DisplayName,
    string? AvatarKey = null,
    PlayerRole? Role = null,
    string? SchoolName = null,
    string? ClassName = null,
    int? BirthYear = null);

[ApiController]
[Route("api")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthAndProfileService _auth;

    public AuthController(AuthAndProfileService auth) => _auth = auth;

    [HttpPost("auth/register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterRequest req, CancellationToken ct) =>
        Ok(await _auth.RegisterAsync(
            req.Username, req.Password, req.DisplayName, req.AvatarKey,
            req.Role, req.SchoolName, req.ClassName, req.BirthYear, ct));

    [HttpPost("auth/login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequest req, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(req.Username, req.Password, ct));

    [Authorize]
    [HttpGet("profile/me")]
    public async Task<ActionResult<PlayerProfileDto>> GetMe(CancellationToken ct) =>
        Ok(await _auth.GetProfileAsync(GetPlayerId(), ct));

    [Authorize]
    [HttpPut("profile/me")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateMe([FromBody] UpdateProfileRequest req, CancellationToken ct) =>
        Ok(await _auth.UpdateProfileAsync(
            GetPlayerId(),
            req.DisplayName,
            req.AvatarKey,
            req.Role,
            req.SchoolName,
            req.ClassName,
            req.BirthYear,
            updateExtendedFields: true,
            ct));

    [Authorize]
    [HttpPut("profile/audio")]
    public async Task<ActionResult<PlayerProfileDto>> UpdateAudio([FromBody] AudioSettingsDto req, CancellationToken ct) =>
        Ok(await _auth.UpdateAudioSettingsAsync(GetPlayerId(), req, ct));

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryDto>>> GetLeaderboard(
        [FromQuery] int limit = 50,
        [FromQuery] string? search = null,
        [FromQuery] string? tierGroup = null,
        CancellationToken ct = default) =>
        Ok(await _auth.GetLeaderboardAsync(limit, search, tierGroup, ct));

    private Guid GetPlayerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Phiên đăng nhập không hợp lệ.");
        return id;
    }
}
