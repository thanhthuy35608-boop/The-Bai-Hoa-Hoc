using System.Security.Claims;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class DecksCollectionController : ControllerBase
{
    private readonly DeckAndCollectionService _service;

    public DecksCollectionController(DeckAndCollectionService service) => _service = service;

    [HttpGet("decks/mine")]
    public async Task<ActionResult<IReadOnlyList<CustomDeckDto>>> ListMyDecks(CancellationToken ct) =>
        Ok(await _service.ListPlayerDecksAsync(GetPlayerId(), ct));

    [HttpPost("decks/validate")]
    public ActionResult<DeckValidationResultDto> ValidateDeck([FromBody] SaveCustomDeckRequest req) =>
        Ok(_service.ValidateDeckEntries(req.Entries));

    [HttpPost("decks")]
    public async Task<ActionResult<CustomDeckDto>> CreateDeck([FromBody] SaveCustomDeckRequest req, CancellationToken ct) =>
        Ok(await _service.CreateOrUpdateCustomDeckAsync(GetPlayerId(), null, req, ct));

    [HttpPut("decks/{deckId}")]
    public async Task<ActionResult<CustomDeckDto>> UpdateDeck(string deckId, [FromBody] SaveCustomDeckRequest req, CancellationToken ct) =>
        Ok(await _service.CreateOrUpdateCustomDeckAsync(GetPlayerId(), deckId, req, ct));

    [HttpDelete("decks/{deckId}")]
    public async Task<IActionResult> DeleteDeck(string deckId, CancellationToken ct)
    {
        await _service.DeleteCustomDeckAsync(GetPlayerId(), deckId, ct);
        return NoContent();
    }

    [HttpPost("decks/{deckId}/select")]
    public async Task<ActionResult<object>> SelectDeck(string deckId, CancellationToken ct)
    {
        var selected = await _service.SelectActiveDeckAsync(GetPlayerId(), deckId, ct);
        return Ok(new { activeDeckId = selected });
    }

    [HttpGet("collection/compounds")]
    public async Task<ActionResult<CompoundCollectionDto>> GetCompoundCollection(CancellationToken ct) =>
        Ok(await _service.GetCompoundCollectionAsync(GetPlayerId(), ct));

    private Guid GetPlayerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Phiên đăng nhập không hợp lệ.");
        return id;
    }
}
