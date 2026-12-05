using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

public sealed record CreateRoomRequest(
    int MatchTimeLimitSeconds = 0,
    int TurnTimeLimitSeconds = 60,
    string? DeckId = null);

public sealed record JoinRoomRequest(string? DeckId = null);
public sealed record UpdateRoomConfigRequest(int MatchTimeLimitSeconds = 0, int TurnTimeLimitSeconds = 60);
public sealed record SelectRoomDeckRequest(string DeckId);
public sealed record SetReadyRequest(bool IsReady);
public sealed record JoinQueueRequest(string? DeckId = null, int MatchTimeLimitSeconds = 0, int TurnTimeLimitSeconds = 60);

[ApiController]
[Authorize]
[Route("api")]
public sealed class RoomsController : ControllerBase
{
    private readonly RoomAndMatchmakingService _rooms;

    public RoomsController(RoomAndMatchmakingService rooms) => _rooms = rooms;

    [HttpPost("rooms")]
    public async Task<ActionResult<RoomSnapshotDto>> CreateRoom([FromBody] CreateRoomRequest? req = null, CancellationToken ct = default) =>
        Ok(await _rooms.CreatePrivateRoomAsync(
            GetPlayerId(),
            req?.MatchTimeLimitSeconds ?? 0,
            req?.TurnTimeLimitSeconds ?? 60,
            req?.DeckId,
            ct));

    [HttpPost("rooms/{code}/join")]
    public async Task<ActionResult<RoomSnapshotDto>> JoinRoom(string code, [FromBody] JoinRoomRequest? req = null, CancellationToken ct = default) =>
        Ok(await _rooms.JoinPrivateRoomAsync(GetPlayerId(), code, req?.DeckId, ct));

    [HttpGet("rooms/{code}")]
    public ActionResult<RoomSnapshotDto> GetRoom(string code) =>
        Ok(_rooms.GetRoom(code));

    [HttpPut("rooms/{code}/config")]
    public async Task<ActionResult<RoomSnapshotDto>> UpdateRoomConfig(string code, [FromBody] UpdateRoomConfigRequest req, CancellationToken ct) =>
        Ok(await _rooms.UpdateRoomTimeConfigAsync(code, GetPlayerId(), req.MatchTimeLimitSeconds, req.TurnTimeLimitSeconds, ct));

    [HttpPut("rooms/{code}/deck")]
    public async Task<ActionResult<RoomSnapshotDto>> SelectRoomDeck(string code, [FromBody] SelectRoomDeckRequest req, CancellationToken ct) =>
        Ok(await _rooms.SelectRoomDeckAsync(code, GetPlayerId(), req.DeckId, ct));

    [HttpPost("rooms/{code}/ready")]
    public async Task<ActionResult<RoomSnapshotDto>> SetReady(string code, [FromBody] SetReadyRequest req, CancellationToken ct) =>
        Ok(await _rooms.SetReadyAsync(code, GetPlayerId(), req.IsReady, ct));

    [HttpPost("rooms/{code}/leave")]
    public async Task<ActionResult<RoomSnapshotDto?>> LeaveRoom(string code, CancellationToken ct) =>
        Ok(await _rooms.LeaveRoomAsync(code, GetPlayerId(), ct));

    [HttpPost("matchmaking/join")]
    public async Task<ActionResult<MatchmakingStatusDto>> JoinQueue([FromBody] JoinQueueRequest? req = null, CancellationToken ct = default) =>
        Ok(await _rooms.JoinQuickMatchQueueAsync(
            GetPlayerId(),
            req?.DeckId,
            req is null ? null : new MatchTimeConfigDto(req.MatchTimeLimitSeconds, req.TurnTimeLimitSeconds),
            ct));

    [HttpPost("matchmaking/cancel")]
    public ActionResult<MatchmakingStatusDto> CancelQueue() =>
        Ok(_rooms.CancelQuickMatchQueue(GetPlayerId()));

    [HttpGet("matchmaking/status")]
    public ActionResult<MatchmakingStatusDto> GetQueueStatus() =>
        Ok(_rooms.GetMatchmakingStatus(GetPlayerId()));

    private Guid GetPlayerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Phiên đăng nhập không hợp lệ.");
        return id;
    }
}
