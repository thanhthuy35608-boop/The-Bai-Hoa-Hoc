using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

public sealed record StartPracticeRequest(
    string Difficulty = "Easy",
    string? DeckId = null,
    int MatchTimeLimitSeconds = 0,
    int TurnTimeLimitSeconds = 60);

public sealed record PauseRequest(bool Paused);
public sealed record SaveMatchRequest(string? SaveName);

[ApiController]
[Authorize]
[Route("api")]
public sealed class MatchesController : ControllerBase
{
    private readonly MatchOrchestratorService _matches;

    public MatchesController(MatchOrchestratorService matches) => _matches = matches;

    [HttpGet("matches/active")]
    public ActionResult<ActiveMatchResumeDto?> GetActiveMatch() =>
        Ok(_matches.GetActiveMatchForPlayer(GetPlayerId()));

    [HttpPost("matches/practice")]
    public async Task<ActionResult<MatchSnapshotDto>> StartPractice([FromBody] StartPracticeRequest req, CancellationToken ct)
    {
        var mode = string.Equals(req.Difficulty, "Hard", StringComparison.OrdinalIgnoreCase)
            ? MatchMode.PracticeAiHard
            : MatchMode.PracticeAiEasy;
        var timeCfg = new MatchTimeConfigDto(req.MatchTimeLimitSeconds, req.TurnTimeLimitSeconds);
        return Ok(await _matches.StartPracticeAiMatchAsync(GetPlayerId(), mode, req.DeckId, timeCfg, ct));
    }

    [HttpGet("matches/{matchId:guid}")]
    public async Task<ActionResult<MatchSnapshotDto>> GetSnapshot(Guid matchId, CancellationToken ct) =>
        Ok(await _matches.GetSnapshotAsync(matchId, GetPlayerId(), ct));

    [HttpPost("matches/{matchId:guid}/synthesis/check")]
    public async Task<ActionResult<SynthesisCheckResponseDto>> CheckSynthesis(
        Guid matchId,
        [FromBody] SynthesisCheckRequestDto req,
        CancellationToken ct) =>
        Ok(await _matches.CheckSynthesisMaterialsAsync(matchId, GetPlayerId(), req, ct));

    [HttpPost("matches/{matchId:guid}/commands")]
    public async Task<ActionResult<MatchSnapshotDto>> SubmitCommand(Guid matchId, [FromBody] CommandRequestDto cmd, CancellationToken ct) =>
        Ok(await _matches.SubmitCommandAsync(matchId, GetPlayerId(), cmd, ct));

    [HttpPost("matches/{matchId:guid}/pause")]
    public async Task<ActionResult<MatchSnapshotDto>> SetPause(Guid matchId, [FromBody] PauseRequest req, CancellationToken ct) =>
        Ok(await _matches.SetPauseAsync(matchId, GetPlayerId(), req.Paused, ct));

    [HttpPost("matches/{matchId:guid}/rematch")]
    public async Task<ActionResult<MatchSnapshotDto>> Rematch(Guid matchId, CancellationToken ct) =>
        Ok(await _matches.RematchAsync(matchId, GetPlayerId(), ct));

    [HttpPost("matches/{matchId:guid}/save")]
    public async Task<ActionResult<SavedMatchSummaryDto>> SaveMatch(Guid matchId, [FromBody] SaveMatchRequest? req, CancellationToken ct) =>
        Ok(await _matches.SaveMatchAsync(matchId, GetPlayerId(), req?.SaveName, ct));

    [HttpGet("saves")]
    public async Task<ActionResult<IReadOnlyList<SavedMatchSummaryDto>>> ListSaves(CancellationToken ct) =>
        Ok(await _matches.ListSavedMatchesAsync(GetPlayerId(), ct));

    [HttpPost("saves/{saveId:guid}/load")]
    public async Task<ActionResult<MatchSnapshotDto>> LoadSave(Guid saveId, CancellationToken ct) =>
        Ok(await _matches.LoadSavedMatchAsync(saveId, GetPlayerId(), ct));

    [HttpDelete("saves/{saveId:guid}")]
    public async Task<IActionResult> DeleteSave(Guid saveId, CancellationToken ct)
    {
        await _matches.DeleteSavedMatchAsync(saveId, GetPlayerId(), ct);
        return NoContent();
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<MatchHistoryEntryDto>>> GetHistory(CancellationToken ct) =>
        Ok(await _matches.GetHistoryAsync(GetPlayerId(), ct));

    [HttpGet("history/{matchId:guid}")]
    public async Task<ActionResult<object>> GetHistoryDetail(Guid matchId, CancellationToken ct)
    {
        var detail = await _matches.GetHistoryDetailAsync(matchId, ct);
        if (detail is null) return NotFound(new { errorCode = "HISTORY_NOT_FOUND", message = "Không tìm thấy lịch sử trận." });
        return Ok(new { entry = detail.Value.Entry, logs = detail.Value.Logs });
    }

    private Guid GetPlayerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Phiên đăng nhập không hợp lệ.");
        return id;
    }
}
