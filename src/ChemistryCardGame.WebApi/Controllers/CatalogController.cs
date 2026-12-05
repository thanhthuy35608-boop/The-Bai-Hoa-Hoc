using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ChemistryCardGame.WebApi.Controllers;

[ApiController]
[Route("api/catalog")]
public sealed class CatalogController : ControllerBase
{
    private readonly IGameDataCatalog _catalog;

    public CatalogController(IGameDataCatalog catalog) => _catalog = catalog;

    [HttpGet("cards")]
    public ActionResult<IReadOnlyList<CardDefinitionDto>> GetCards(
        [FromQuery] string? category = null,
        [FromQuery] bool? standardOnly = null,
        [FromQuery] string? search = null)
    {
        IEnumerable<CardDefinitionDto> query = _catalog.GetAllCards().Select(c => c.ToDto());

        if (!string.IsNullOrWhiteSpace(category) && Enum.TryParse<CardCategory>(category, true, out var cat))
            query = query.Where(c => c.Category == cat);

        if (standardOnly == true)
            query = query.Where(c => c.IsInStandardDeck);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Formula.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Topic.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.CardCode.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return Ok(query.ToList());
    }

    [HttpGet("standard-deck")]
    public ActionResult<StandardDeckDto> GetStandardDeck() => Ok(_catalog.StandardDeckDto);

    [HttpGet("knowledge")]
    public ActionResult<IReadOnlyList<KnowledgeTopicDto>> GetKnowledge() => Ok(_catalog.KnowledgeTopics);

    [HttpGet("rules")]
    public ActionResult<object> GetRules() => Ok(new
    {
        rules = _catalog.Rules,
        balance = _catalog.Balance,
        questionBankCount = _catalog.GetAllQuestions().Count
    });
}
