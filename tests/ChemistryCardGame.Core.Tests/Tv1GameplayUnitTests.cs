using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Events;
using ChemistryCardGame.Core.Gameplay;
using Xunit;

namespace ChemistryCardGame.Core.Tests;

/// <summary>
/// Fake TV2 IDeckProvider dùng cho Unit Test độc lập phân hệ TV1 (chuẩn 40 lá: 32 Nguyên tố + 5 Phép/CB-∞ + 3 Bẫy).
/// </summary>
public sealed class FakeDeckProvider : IDeckProvider
{
    private readonly Dictionary<string, CardDefinition> _cards = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuestionDefinition> _questions = new(StringComparer.OrdinalIgnoreCase);
    private readonly DeckDefinition _standardDeck;

    public FakeDeckProvider()
    {
        var factory = new CardFactory();
        void Add(RawCardRecord r) => _cards[r.CardCode] = factory.Create(r);

        // 32 lá Nguyên tố chuẩn
        Add(El(1, "Hiđro", "H", 300, 300, 3, 4));
        Add(El(2, "Oxi", "O", 700, 500, 3, 4));
        Add(El(3, "Cacbon", "C", 500, 700, 2, 3));
        Add(El(4, "Natri", "Na", 800, 300, 2, 3));
        Add(El(5, "Clo", "Cl", 700, 500, 2, 3));
        Add(El(6, "Magiê", "Mg", 700, 500, 2, 3));
        Add(El(7, "Nhôm", "Al", 700, 700, 2, 3));
        Add(El(8, "Kẽm", "Zn", 700, 500, 2, 3));
        Add(El(9, "Sắt", "Fe", 700, 700, 2, 3));
        Add(El(10, "Đồng", "Cu", 500, 900, 2, 3));
        Add(El(11, "Bạc", "Ag", 500, 900, 2, 2));
        Add(El(12, "Vàng", "Au", 500, 1000, 1, 2));
        Add(El(13, "Lưu huỳnh", "S", 500, 400, 2, 3));
        Add(El(14, "Canxi", "Ca", 800, 400, 2, 3));
        Add(El(15, "Nitơ", "N", 400, 700, 2, 3));
        Add(El(16, "Crom", "Cr", 700, 800, 1, 2)); // Tổng = 32 Nguyên tố

        // 5 lá Bài Phép (gồm CB-∞)
        Add(Sp(17, "Đun nóng", "t°", 1, 2));
        Add(Sp(18, "Axit loãng", "HCl loãng", 1, 2));
        Add(Sp(19, "Điện phân", "Điện phân", 1, 2));
        Add(Sp(20, "Quỳ tím", "Chỉ thị", 0, 2));
        Add(Sp(21, "Sơn bảo vệ", "Sơn", 0, 1));
        Add(new RawCardRecord("HC22-036", 36, "MainDeck", "Balance", "Cân bằng nguyên tử", "Cân Bằng nguyên tử", "CB-∞", 0, 0, 2, true, "III", "Bù nguyên tử", "Kiến thức", "Cân bằng", "", null, null, "", "Cân bằng nguyên tử", 3));

        // 3 lá Bài Bẫy
        Add(Tr(22, "Trung hòa", "Axit + Bazơ", 1, 2));
        Add(Tr(23, "Ngăn gỉ", "O₂ / H₂O", 1, 2));
        Add(Tr(24, "Kết tủa", "↓", 1, 2));
        Add(Tr(25, "Bảo toàn nguyên tử", "Định luật", 0, 2));

        // 1 lá Thử Thách cố định (dùng 5 lần/trận, không nằm trong 40 lá Main Deck)
        Add(Ch(37, "Thử Thách Hóa Học", null, 0));

        // Hợp chất cốt lõi + FeO, Fe2O3 (trực tiếp), Fe3O4 (cần CB-∞) + mở rộng
        Add(Cp(26, "Nước", "H₂O", 900, 1200, 1, new() { ["H"] = 2, ["O"] = 1 }, false, false, "Oxit trung tính"));
        Add(Cp(27, "Muối ăn", "NaCl", 1000, 1000, 1, new() { ["Na"] = 1, ["Cl"] = 1 }, false, false, "Muối"));
        Add(Cp(28, "Khí cacbonic", "CO₂", 800, 1100, 1, new() { ["C"] = 1, ["O"] = 2 }, false, false, "Oxit axit"));
        Add(Cp(29, "Magiê oxit", "MgO", 1000, 1000, 1, new() { ["Mg"] = 1, ["O"] = 1 }, true, false, "Oxit bazơ"));
        Add(Cp(30, "Sắt(III) oxit", "Fe₂O₃", 1000, 1300, 1, new() { ["Fe"] = 2, ["O"] = 3 }, false, true, "Oxit bazơ"));
        Add(Cp(31, "Axit clohiđric", "HCl", 1200, 700, 1, new() { ["H"] = 1, ["Cl"] = 1 }, false, false, "Axit"));
        Add(Cp(32, "Natri hiđroxit", "NaOH", 1100, 900, 1, new() { ["Na"] = 1, ["O"] = 1, ["H"] = 1 }, false, false, "Bazơ"));
        Add(Cp(33, "Canxi cacbonat", "CaCO₃", 900, 1300, 1, new() { ["Ca"] = 1, ["C"] = 1, ["O"] = 3 }, false, false, "Muối"));
        Add(Cp(34, "Đồng(II) sunfat", "CuSO₄", 1000, 1000, 1, new() { ["Cu"] = 1, ["S"] = 1, ["O"] = 4 }, false, false, "Muối"));
        Add(Cp(35, "Canxi hiđroxit", "Ca(OH)₂", 1000, 1100, 1, new() { ["Ca"] = 1, ["O"] = 2, ["H"] = 2 }, false, false, "Bazơ"));
        Add(Cp(42, "Sắt(II) oxit", "FeO", 900, 1100, 1, new() { ["Fe"] = 1, ["O"] = 1 }, false, false, "Oxit bazơ"));
        Add(Cp(43, "Oxit sắt từ", "Fe₃O₄", 1200, 1400, 1, new() { ["Fe"] = 3, ["O"] = 4 }, false, false, "Oxit bazơ"));

        for (var i = 1; i <= 100; i++)
        {
            var code = $"Q-{i:000}";
            _questions[code] = new QuestionDefinition(
                code, i, $"Thử thách #{i}", $"Câu hỏi thử thách #{i}?",
                new Dictionary<string, string> { ["A"] = "Đáp án đúng", ["B"] = "Sai 1", ["C"] = "Sai 2", ["D"] = "Sai 3" },
                "A", "Giải thích chuẩn THCS.", 20, 300, true, "HC22-037");
        }

        var mainEntries = _cards.Values.Where(c => c.DeckSection == DeckSection.MainDeck && c.StandardQuantity > 0)
            .Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        var extraEntries = _cards.Values.Where(c => c.DeckSection == DeckSection.ExtraDeck && c.StandardQuantity > 0)
            .Select(c => new DeckEntry(c, c.StandardQuantity)).ToList();
        _standardDeck = new DeckDefinition("StandardDeckV2_2", "Bộ chuẩn 40 lá", true, mainEntries, extraEntries);
    }

    public DeckDefinition GetStandardDeckV22() => _standardDeck;
    public IReadOnlyList<DeckDefinition> GetPresetDecks() => [_standardDeck];
    public CardDefinition GetCardByCode(string cardCode) => _cards[cardCode];
    public IReadOnlyList<CardDefinition> GetAllCards() => _cards.Values.ToList();
    public QuestionDefinition GetQuestionByCode(string questionCode) => _questions[questionCode];
    public IReadOnlyList<QuestionDefinition> GetAllQuestions() => _questions.Values.ToList();

    private static RawCardRecord El(int id, string name, string sym, int atk, int def, int qty, int maxCopies = 3) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Element", "Nguyên tố / đơn chất", name, sym, atk, def, qty, qty > 0, "I", "Hiệu ứng", "Kiến thức", "Nguyên tố", "", null, null, "", "Kim loại", maxCopies);
    private static RawCardRecord Sp(int id, string name, string sym, int qty, int maxCopies = 2) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Spell", "Bài phép", name, sym, 0, 0, qty, qty > 0, "II", "Hiệu ứng phép", "Kiến thức", "Phép", "", null, null, "", "Bài phép", maxCopies);
    private static RawCardRecord Tr(int id, string name, string sym, int qty, int maxCopies = 2) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Trap", "Bài bẫy", name, sym, 0, 0, qty, qty > 0, "II", "Hiệu ứng bẫy", "Kiến thức", "Bẫy", "", null, null, "", "Bài bẫy", maxCopies);
    private static RawCardRecord Ch(int id, string name, string? qCode, int qty) =>
        new($"HC22-{id:D3}", id, "MainDeck", "Challenge", "Bài phép – Thử Thách", name, "ABCD", 0, 0, qty, qty > 0, "II", "Câu hỏi 20s", "Kiến thức", "Thử thách", "", qCode, null, "", "Thử thách hóa học", 1);
    private static RawCardRecord Cp(int id, string name, string formula, int atk, int def, int qty, Dictionary<string, int> counts, bool heat, bool allowDirect = false, string chemClass = "Hợp chất") =>
        new($"HC22-{id:D3}", id, "ExtraDeck", "Compound", chemClass, name, formula, atk, def, qty, qty > 0, "II", "Hiệu ứng hợp chất", "Kiến thức", chemClass, "", null, new RawSynthesisData(formula, counts, heat, allowDirect), "", chemClass, 1);
}

public sealed class SpyMatchObserver : IMatchObserver
{
    public List<IGameEvent> Events { get; } = new();
    public void OnGameEvent(IGameEvent gameEvent) => Events.Add(gameEvent);
}

public sealed class CustomDemoOcpEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-001";
    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        ctx.SourceCard.AddModifier(new StatModifier("OCP_TEST", "+100 ATK (OCP)", 100, 0, 1));
        return new EffectExecutionResult(true, "Custom OCP Handler đã chạy thành công.");
    }
}

public sealed class Tv1GameplayUnitTests
{
    private readonly FakeDeckProvider _deck = new();
    private readonly GameRulesConfig _rules = GameRulesConfig.DefaultV22();
    private readonly ManualClockProvider _clock = new(new DateTime(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc));

    private (RuleEngine Engine, MatchSession Session, SpyMatchObserver Spy, Guid P1, Guid P2) CreateTestMatch(
        int seed = 42,
        MatchMode mode = MatchMode.PrivateRoom,
        GameRulesConfig? customRules = null)
    {
        var publisher = new MatchEventPublisher();
        var spy = new SpyMatchObserver();
        publisher.Subscribe(spy);
        var engine = new RuleEngine(
            _deck, new DeckValidator(), new DeckShuffler(),
            new SynthesisResolver(), new CombatResolver(), new EffectResolver(),
            new QuestionResolver(), new SeededRandomProvider(seed), publisher);

        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var session = engine.StartStandardMatch(
            Guid.NewGuid(), null, mode,
            (p1, "Người chơi 1", "avatar-player", "Đồng III", 1000, false),
            (p2, "Người chơi 2", "avatar-opponent", "Đồng III", 1000, false),
            customRules ?? _rules, _clock.UtcNow, forcedFirstPlayerId: p1);
        return (engine, session, spy, p1, p2);
    }

    private CardInstance GiveHandCard(MatchSession s, Guid playerId, string cardCode)
    {
        var inst = new CardInstance(Guid.NewGuid(), playerId, _deck.GetCardByCode(cardCode), CardZone.Hand);
        s.GetPlayer(playerId).AddCardToHand(inst);
        return inst;
    }

    private CardInstance PutOnField(MatchSession s, Guid playerId, string cardCode, BattlePosition pos = BattlePosition.Attack)
    {
        var inst = new CardInstance(Guid.NewGuid(), playerId, _deck.GetCardByCode(cardCode), CardZone.FieldMonster);
        s.GetPlayer(playerId).Board.PlaceMonster(inst, pos);
        return inst;
    }

    private void TrimHandTo(MatchSession s, Guid playerId, int targetCount)
    {
        var p = s.GetPlayer(playerId);
        while (p.Hand.Count > targetCount) p.Hand.RemoveAt(p.Hand.Count - 1);
    }

    private void AdvanceTurnClean(RuleEngine engine, MatchSession session, Guid currentPlayerId)
    {
        var cur = session.GetPlayer(currentPlayerId);
        while (cur.Hand.Count > session.Rules.MaxHandSize)
            cur.Hand.RemoveAt(cur.Hand.Count - 1);
        if (session.Turn.CurrentState.Phase == TurnPhase.DiscardPending)
            session.Turn.TransitionTo(TurnPhase.Action);

        var nextPlayer = session.GetOpponent(currentPlayerId);
        if (nextPlayer.MainDeck.Count > 1 && nextPlayer.MainDeck[0].Definition is ChallengeCard)
        {
            var nonChallengeIdx = nextPlayer.MainDeck.FindIndex(c => c.Definition is not ChallengeCard);
            if (nonChallengeIdx > 0)
            {
                (nextPlayer.MainDeck[0], nextPlayer.MainDeck[nonChallengeIdx]) =
                    (nextPlayer.MainDeck[nonChallengeIdx], nextPlayer.MainDeck[0]);
            }
        }
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), currentPlayerId), _clock.UtcNow);
        if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved)
        {
            var wrongKey = session.ActiveChallenge.CorrectDisplayKey == "A" ? "B" : "A";
            engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), session.ActiveChallenge.PlayerId, wrongKey), _clock.UtcNow);
        }
        // Nếu người mới nhận lượt có tay vượt mức trần 6 lá -> bỏ bớt để test các cơ chế khác gọn
        while (session.Turn.CurrentState.Phase == TurnPhase.DiscardPending)
        {
            var active = session.GetPlayer(session.Turn.ActivePlayerId);
            engine.ExecuteCommand(session, new DiscardCardCommand(Guid.NewGuid(), active.PlayerId, active.Hand[0].InstanceId), _clock.UtcNow);
        }
    }

    [Fact]
    public void UT_TV1_01_ParseChemicalFormula_HandlesParenthesesAndClassifiesSimpleVsComplex()
    {
        var water = SynthesisResolver.ParseChemicalFormula("H₂O");
        var caoh2 = SynthesisResolver.ParseChemicalFormula("Ca(OH)₂");
        var al2so43 = SynthesisResolver.ParseChemicalFormula("Al₂(SO₄)₃");

        Assert.Equal(2, water["H"]);
        Assert.Equal(1, water["O"]);
        Assert.False(SynthesisResolver.IsComplexFormula(water));

        Assert.Equal(1, caoh2["Ca"]);
        Assert.Equal(2, caoh2["O"]);
        Assert.Equal(2, caoh2["H"]);
        Assert.True(SynthesisResolver.IsComplexFormula(caoh2));

        Assert.Equal(2, al2so43["Al"]);
        Assert.Equal(3, al2so43["S"]);
        Assert.Equal(12, al2so43["O"]);
        Assert.True(SynthesisResolver.IsComplexFormula(al2so43));
    }

    [Fact]
    public void UT_TV1_02_SimpleSynthesis_H2O_SucceedsWithoutBalance_AndRejectsBalanceCard()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var h = GiveHandCard(session, p1, "HC22-001");
        var o = GiveHandCard(session, p1, "HC22-002");
        var cb = GiveHandCard(session, p1, "HC22-036");

        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], cb.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        Assert.Contains(h, session.Player1.Hand);
        Assert.Contains(o, session.Player1.Hand);
        Assert.Contains(cb, session.Player1.Hand);

        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], null, BattlePosition.Defense, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(26));
        Assert.Contains(h, session.Player1.Graveyard);
        Assert.Contains(o, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_03_ComplexSynthesis_Fe3O4_RequiresBalance_While_FePlusO_OffersBothFeOAndFe2O3()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var fe = GiveHandCard(session, p1, "HC22-009");
        var o = GiveHandCard(session, p1, "HC22-002");
        var cb = GiveHandCard(session, p1, "HC22-036");

        // Kiểm tra chọn nguyên liệu Fe + O (không CB-∞) -> trả về cả FeO và Fe2O3 hợp lệ, Fe3O4 bị chặn do thiếu CB-∞!
        var checkDirect = engine.SynthesisResolver.EvaluateMaterials(session.Player1, [fe.InstanceId, o.InstanceId], null, _rules);
        Assert.True(checkDirect.CanSynthesize);
        Assert.Contains(checkDirect.ValidMatches, m => m.Formula == "FeO");
        Assert.Contains(checkDirect.ValidMatches, m => m.Formula == "Fe₂O₃");
        Assert.Contains(checkDirect.BlockedMatches, m => m.Formula == "Fe₃O₄");

        // Fe3O4 thiếu CB-∞ -> lỗi, không mất bài
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-043", [fe.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow));

        // CB-∞ không thay thế nguyên tố O vắng mặt!
        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-043", [fe.InstanceId], cb.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        // Đủ Fe + O + CB-∞ -> tổng hợp Fe3O4 thành công
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-043", [fe.InstanceId, o.InstanceId], cb.InstanceId, BattlePosition.Defense, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(43));
        Assert.Contains(cb, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_04_MgOSynthesis_RequiresHeatingSpellActiveInCurrentTurn()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var mg = GiveHandCard(session, p1, "HC22-006");
        var o = GiveHandCard(session, p1, "HC22-002");
        var heat = GiveHandCard(session, p1, "HC22-017");

        Assert.Throws<InsufficientSynthesisMaterialsException>(() =>
            engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-029", [mg.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow));

        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, heat.InstanceId, null), _clock.UtcNow);
        Assert.True(session.Player1.HeatingActiveThisTurn);

        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-029", [mg.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow);
        Assert.True(session.Player1.Board.HasMonsterWithSourceId(29));
        Assert.False(session.Player1.HeatingActiveThisTurn);
    }

    [Fact]
    public void UT_TV1_05_CombatResolver_AtkVsAtk_AttackerStaysAndDefenderDisappears()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1);
        // ATK > ATK: đối thủ mất 500 LP, lá bị tấn công biến mất, lá tấn công KHÔNG bị hủy
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack); // 800 ATK
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Attack);  // 300 ATK

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(3500, session.Player1.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2Na.InstanceId));
        Assert.True(p2Na.HasAttackedThisTurn);
        Assert.Null(session.Player1.Board.FindMonster(p1H.InstanceId));
        Assert.Contains(p1H, session.Player1.Graveyard);
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
        Assert.True(session.LastCombatClash!.DefenderDestroyed);

        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // ATK < ATK: người tấn công mất 500 LP, lá bị tấn công biến mất, lá tấn công KHÔNG bị hủy
        var p2H = PutOnField(session, p2, "HC22-001", BattlePosition.Attack);  // 300 ATK
        var p1Na = PutOnField(session, p1, "HC22-004", BattlePosition.Attack); // 800 ATK
        var lp2BeforeLose = session.Player2.LifePoints.CurrentLp;
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2H.InstanceId, p1Na.InstanceId), _clock.UtcNow);
        Assert.Equal(lp2BeforeLose - 500, session.Player2.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2H.InstanceId));
        Assert.Null(session.Player1.Board.FindMonster(p1Na.InstanceId));
        Assert.Contains(p1Na, session.Player1.Graveyard);
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
        Assert.True(session.LastCombatClash!.DefenderDestroyed);

        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // ATK == ATK: 0 LP, lá bị tấn công biến mất, lá tấn công KHÔNG bị hủy
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        var p1Al = PutOnField(session, p1, "HC22-007", BattlePosition.Attack);
        var lp1Before = session.Player1.LifePoints.CurrentLp;
        var lp2Before = session.Player2.LifePoints.CurrentLp;

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, p1Al.InstanceId), _clock.UtcNow);
        Assert.Equal(lp1Before, session.Player1.LifePoints.CurrentLp);
        Assert.Equal(lp2Before, session.Player2.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2Fe.InstanceId));
        Assert.Contains(p1Al, session.Player1.Graveyard);
        Assert.Equal("HÒA CHỈ SỐ!", session.LastCombatClash!.HeadlineVi);
    }

    [Fact]
    public void UT_TV1_06_CombatResolver_AtkVsDef_AttackerNeverDestroyed_AndDefenseSurvivesOnlyFirstHitWhenDefGreaterThanAtk()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1);

        // 1. ATK 800 > DEF 300 -> trừ 500 LP đối thủ, lá thủ biến mất, lá tấn công KHÔNG bị hủy (và clash vẫn báo StatLabel = "DEF")
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Defense);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(3500, session.Player1.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2Na.InstanceId));
        Assert.Contains(p1H, session.Player1.Graveyard);
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
        Assert.True(session.LastCombatClash!.DefenderDestroyed);
        Assert.Equal("DEF", session.LastCombatClash!.DefenderCard.StatLabel);

        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // 2. Lần đầu bị tấn công với DEF 900 > ATK 300 -> phản 600 LP, lá tấn công KHÔNG bị hủy, lá thủ HIỆN LÁ BÀI và giữ lại sân (DefenseHitsTaken == 1)
        var p2H = PutOnField(session, p2, "HC22-001", BattlePosition.Attack);
        var p1Cu = PutOnField(session, p1, "HC22-010", BattlePosition.Defense);
        Assert.True(p1Cu.IsFaceDown);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2H.InstanceId, p1Cu.InstanceId), _clock.UtcNow);
        Assert.Equal(3400, session.Player2.LifePoints.CurrentLp);
        Assert.False(p1Cu.IsFaceDown);
        Assert.Equal(1, p1Cu.DefenseHitsTaken);
        Assert.NotNull(session.Player2.Board.FindMonster(p2H.InstanceId));
        Assert.NotNull(session.Player1.Board.FindMonster(p1Cu.InstanceId));
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
        Assert.False(session.LastCombatClash!.DefenderDestroyed);

        // Đối thủ (P2) nhìn thấy lá Cu đã lật hiện kèm DefenseHitsTaken == 1
        var snapForP2 = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        var cuView = snapForP2.Opponent.MonsterSlots.First(s => s.Card?.InstanceId == p1Cu.InstanceId).Card!;
        Assert.False(cuView.IsFaceDown);
        Assert.Equal("HC22-010", cuView.CardCode);
        Assert.Equal(1, cuView.DefenseHitsTaken);

        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // 3. Lần bị tấn công thứ 2 vào chính lá thủ p1Cu bằng lại chính p2H (dù DEF 900 vẫn > ATK 300) -> phản 600 LP, lá tấn công KHÔNG bị hủy, LÁ THỦ BIẾN MẤT!
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2H.InstanceId, p1Cu.InstanceId), _clock.UtcNow);
        Assert.Equal(2800, session.Player2.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2H.InstanceId));
        Assert.Null(session.Player1.Board.FindMonster(p1Cu.InstanceId));
        Assert.Contains(p1Cu, session.Player1.Graveyard);
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
        Assert.True(session.LastCombatClash!.DefenderDestroyed);

        AdvanceTurnClean(engine, session, p2);
        AdvanceTurnClean(engine, session, p1);

        // 4. ATK 700 == DEF 700 -> DEF không lớn hơn ATK nên 0 sát thương, lá thủ biến mất, lá tấn công KHÔNG bị hủy
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        var p1Al = PutOnField(session, p1, "HC22-007", BattlePosition.Defense);
        var lp1 = session.Player1.LifePoints.CurrentLp;
        var lp2 = session.Player2.LifePoints.CurrentLp;
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, p1Al.InstanceId), _clock.UtcNow);
        Assert.Equal(lp1, session.Player1.LifePoints.CurrentLp);
        Assert.Equal(lp2, session.Player2.LifePoints.CurrentLp);
        Assert.NotNull(session.Player2.Board.FindMonster(p2Fe.InstanceId));
        Assert.Null(session.Player1.Board.FindMonster(p1Al.InstanceId));
        Assert.Contains(p1Al, session.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_07_SodiumRule_CannotTargetWater_AndGets300BonusOnDirectAttack_AttackerStays()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1);
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);
        var p1Water = PutOnField(session, p1, "HC22-026", BattlePosition.Defense);
        p1Water.IsFaceDown = false; // H2O đang lộ diện trên sân

        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1Water.InstanceId), _clock.UtcNow));

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, null), _clock.UtcNow);
        Assert.Equal(2900, session.Player1.LifePoints.CurrentLp);
        // Luật mới: thẻ tấn công trực tiếp KHÔNG bị hủy
        Assert.NotNull(session.Player2.Board.FindMonster(p2Na.InstanceId));
        Assert.True(p2Na.HasAttackedThisTurn);
        Assert.False(session.LastCombatClash!.AttackerDestroyed);
    }

    [Fact]
    public void UT_TV1_08_DiluteAcid_AluminumReduction_ZincReflect_NobleRejected_NeutralizeTrapBlocks()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        TrimHandTo(session, p2, 0);
        var p2Cu = PutOnField(session, p2, "HC22-010");
        var p2Al = PutOnField(session, p2, "HC22-007");
        var p2Zn = PutOnField(session, p2, "HC22-008");
        var acid1 = GiveHandCard(session, p1, "HC22-018");

        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid1.InstanceId, p2Cu.InstanceId), _clock.UtcNow));

        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid1.InstanceId, p2Al.InstanceId), _clock.UtcNow);
        Assert.Equal(3900, session.Player2.LifePoints.CurrentLp);

        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        TrimHandTo(session, p1, 4);
        var acid2 = GiveHandCard(session, p1, "HC22-018");
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid2.InstanceId, p2Zn.InstanceId), _clock.UtcNow);
        Assert.Equal(3600, session.Player2.LifePoints.CurrentLp);
        Assert.Equal(3800, session.Player1.LifePoints.CurrentLp);

        AdvanceTurnClean(engine, session, p1);
        session.Player2.Board.RemoveMonster(p2Cu.InstanceId);
        PutOnField(session, p2, "HC22-032");
        TrimHandTo(session, p2, 4);
        var trap = GiveHandCard(session, p2, "HC22-022");
        engine.ExecuteCommand(session, new SetTrapCommand(Guid.NewGuid(), p2, trap.InstanceId), _clock.UtcNow);
        AdvanceTurnClean(engine, session, p2);

        TrimHandTo(session, p1, 4);
        var acid3 = GiveHandCard(session, p1, "HC22-018");
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, acid3.InstanceId, p2Zn.InstanceId), _clock.UtcNow);
        Assert.Equal(3600, session.Player2.LifePoints.CurrentLp);
        Assert.Empty(session.Player2.Board.GetOccupiedSpellTraps());
    }

    [Fact]
    public void UT_TV1_09_Electrolysis_ReturnsCompoundToExtraAndExactMaterialsToHand()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var h = GiveHandCard(session, p1, "HC22-001");
        var o = GiveHandCard(session, p1, "HC22-002");
        var elec = GiveHandCard(session, p1, "HC22-019");

        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(Guid.NewGuid(), p1, "HC22-026", [h.InstanceId, o.InstanceId], null, BattlePosition.Attack, null), _clock.UtcNow);
        var water = session.Player1.Board.GetOccupiedMonsters().Single(c => c.Definition.SourceCardId == 26);

        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, elec.InstanceId, water.InstanceId), _clock.UtcNow);
        Assert.Null(session.Player1.Board.FindMonster(water.InstanceId));
        Assert.Contains(water, session.Player1.ExtraDeck);
        Assert.Contains(h, session.Player1.Hand);
        Assert.Contains(o, session.Player1.Hand);
    }

    [Fact]
    public void UT_TV1_10_ChallengeQuestion_ShufflesAndHidesAnswer_Caps5000Lp_Enforces20sAndLimits()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        session.Player1.LifePoints.Restore(4850);
        var ch1 = GiveHandCard(session, p1, "HC22-037");

        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch1.InstanceId), _clock.UtcNow);
        Assert.Equal(TurnPhase.ChallengePending, session.Turn.CurrentState.Phase);
        var snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        Assert.NotNull(snap.ActiveChallenge);
        Assert.Equal(4, snap.ActiveChallenge!.ShuffledOptions.Count);

        var el = GiveHandCard(session, p1, "HC22-001");
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new PlayElementCommand(Guid.NewGuid(), p1, el.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        var correctKey = session.ActiveChallenge!.CorrectDisplayKey;
        engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, correctKey), _clock.UtcNow);
        Assert.Equal(5000, session.Player1.LifePoints.CurrentLp);
        Assert.Equal(TurnPhase.Action, session.Turn.CurrentState.Phase);

        var ch2 = GiveHandCard(session, p1, "HC22-037");
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch2.InstanceId), _clock.UtcNow));

        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, ch2.InstanceId), _clock.UtcNow);
        _clock.Advance(TimeSpan.FromSeconds(21));
        engine.ProcessTimeouts(session, _clock.UtcNow);
        Assert.Null(session.ActiveChallenge);
        Assert.True(session.LastChallengeOutcome!.TimedOut);
        Assert.Equal(5000, session.Player1.LifePoints.CurrentLp);
    }

    [Fact]
    public void UT_TV1_15_MaxOneAttackPerTurn_RejectsSecondAttackAndPopulatesCombatClash()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1);
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        var p1H = PutOnField(session, p1, "HC22-001", BattlePosition.Attack);

        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1H.InstanceId), _clock.UtcNow);
        Assert.Equal(1, session.Player2.AttacksUsedThisTurn);
        Assert.NotNull(session.LastCombatClash);
        Assert.Equal(500, session.LastCombatClash!.DamageToDefenderLp);

        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, null), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_16_DefenseFaceDownRules_NewDefenseFaceDown_AtkToDefStaysFaceUp_DefToAtkFlipsFaceUp()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var cu = GiveHandCard(session, p1, "HC22-010");
        engine.ExecuteCommand(session, new PlayElementCommand(Guid.NewGuid(), p1, cu.InstanceId, BattlePosition.Defense, 0), _clock.UtcNow);

        // Đặt mới ở Thế Thủ -> úp bài
        Assert.True(cu.IsFaceDown);
        var oppSnap = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal("HIDDEN", oppSnap.Opponent.MonsterSlots[0].Card!.CardCode);

        // Đổi Thủ (úp) -> Công -> lật ngửa
        engine.ExecuteCommand(session, new ChangePositionCommand(Guid.NewGuid(), p1, cu.InstanceId), _clock.UtcNow);
        Assert.False(cu.IsFaceDown);
        Assert.Equal(BattlePosition.Attack, cu.Position);

        // Lượt sau đổi Công -> Thủ -> giữ NGỬA (không úp lại!)
        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        engine.ExecuteCommand(session, new ChangePositionCommand(Guid.NewGuid(), p1, cu.InstanceId), _clock.UtcNow);
        Assert.Equal(BattlePosition.Defense, cu.Position);
        Assert.False(cu.IsFaceDown);
    }

    [Fact]
    public void UT_TV1_17_Board5x2Slots_Allows5MonstersAnd2SpellTrapsAndRejectsOverflow()
    {
        var (engine, session, _, p1, _) = CreateTestMatch();
        Assert.Equal(5, session.Player1.Board.MaxMonsterSlots);
        Assert.Equal(2, session.Player1.Board.MaxSpellTrapSlots);

        for (var i = 0; i < 5; i++)
            PutOnField(session, p1, "HC22-001", BattlePosition.Attack);
        Assert.False(session.Player1.Board.HasFreeMonsterSlot);

        var sixthMonster = GiveHandCard(session, p1, "HC22-002");
        Assert.Throws<MatchRuleViolationException>(() =>
            session.Player1.Board.PlaceMonster(sixthMonster, BattlePosition.Attack));

        for (var i = 0; i < 2; i++)
        {
            var trap = GiveHandCard(session, p1, "HC22-022");
            session.Player1.Board.PlaceSpellTrap(trap, faceDown: true, i);
        }
        Assert.False(session.Player1.Board.HasFreeSpellTrapSlot);
        var thirdTrap = GiveHandCard(session, p1, "HC22-023");
        Assert.Throws<MatchRuleViolationException>(() => session.Player1.Board.PlaceSpellTrap(thirdTrap, faceDown: true));
    }

    [Fact]
    public void UT_TV1_18_DedicatedChallengeCard_AlwaysAvailableFor5UsesPerMatchAndRewardsLp()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        for (var use = 1; use <= 5; use++)
        {
            session.Player1.LifePoints.Restore(4000);
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow);
            var correctKey = session.ActiveChallenge!.CorrectDisplayKey;
            engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, correctKey), _clock.UtcNow);
            Assert.Equal(4300, session.Player1.LifePoints.CurrentLp);
            Assert.Equal(use, session.Player1.ChallengesUsedThisMatch);
            if (use < 5)
            {
                AdvanceTurnClean(engine, session, p1);
                AdvanceTurnClean(engine, session, p2);
            }
        }
        AdvanceTurnClean(engine, session, p1);
        AdvanceTurnClean(engine, session, p2);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_11_TurnPhaseGuards_BlockTurn1Attack_AndPostAttackPositionChange()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        var na = PutOnField(session, p1, "HC22-004", BattlePosition.Attack);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p1, na.InstanceId, null), _clock.UtcNow));

        AdvanceTurnClean(engine, session, p1);
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, na.InstanceId), _clock.UtcNow);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new ChangePositionCommand(Guid.NewGuid(), p2, p2Fe.InstanceId), _clock.UtcNow));
    }

    [Fact]
    public void UT_TV1_12_WinConditions_ConfiguredTimeLimitAndDeckOut()
    {
        var timedRules = GameRulesConfig.DefaultV22().WithTimeConfig(1800, 60);
        var (engine, session, _, p1, p2) = CreateTestMatch(customRules: timedRules);
        PutOnField(session, p1, "HC22-004", BattlePosition.Attack);
        PutOnField(session, p2, "HC22-001", BattlePosition.Attack);
        _clock.Advance(TimeSpan.FromMinutes(30));

        Assert.True(engine.ProcessTimeouts(session, _clock.UtcNow));
        Assert.Equal(MatchStatus.Finished, session.Status);
        Assert.Equal(MatchEndReason.MatchTimeLimit, session.EndReason);
        Assert.Equal(p1, session.WinnerPlayerId);

        var (e2, s2, _, a, _) = CreateTestMatch();
        TrimHandTo(s2, a, 4); // Cần rút bù 1 lá về đủ 5 lá khi kết lượt
        s2.Player1.MainDeck.Clear();
        s2.Player2.LifePoints.ApplyDamage(500);
        // P1 kết thúc lượt -> cần rút bù về đủ 5 lá nhưng hết MainDeck -> DeckOut, P1 vẫn thắng nhờ LP cao hơn (4000 vs 3500)
        e2.ExecuteCommand(s2, new EndTurnCommand(Guid.NewGuid(), a), _clock.UtcNow);
        Assert.Equal(MatchStatus.Finished, s2.Status);
        Assert.Equal(MatchEndReason.DeckOut, s2.EndReason);
        Assert.Equal(a, s2.WinnerPlayerId);
    }

    [Fact]
    public void UT_TV1_13_OpenClosedPrinciple_RegisteringNewEffectHandlerRequiresZeroEngineEdits()
    {
        var resolver = new EffectResolver([new CustomDemoOcpEffectHandler()]);
        var (_, session, _, p1, _) = CreateTestMatch();
        var h = PutOnField(session, p1, "HC22-001");
        var res = resolver.ExecuteActiveEffect(new EffectExecutionContext(session, session.Player1, session.Player2, h, null, _rules, _clock.UtcNow));
        Assert.True(res.Succeeded);
        Assert.Equal(400, h.GetEffectiveAtk());
    }

    [Fact]
    public void UT_TV1_14_CommandIdempotencyAndObserverEvents_FireCleanlyWithoutDuplicates()
    {
        var (engine, session, spy, p1, _) = CreateTestMatch();
        TrimHandTo(session, p1, 0);
        var card = GiveHandCard(session, p1, "HC22-001");
        var actionId = Guid.NewGuid();
        var cmd = new PlayElementCommand(actionId, p1, card.InstanceId, BattlePosition.Attack, 0);

        Assert.True(engine.ExecuteCommand(session, cmd, _clock.UtcNow));
        var versionAfterFirst = session.Version;
        Assert.False(engine.ExecuteCommand(session, cmd, _clock.UtcNow));
        Assert.Equal(versionAfterFirst, session.Version);
        Assert.Contains(spy.Events, e => e is MatchStartedEvent);
        Assert.Contains(spy.Events, e => e is CardPlayedEvent);
    }

    [Fact]
    public void UT_TV1_19_ChallengeOutcomeScopedToOwner_AndCombatSummaryUsesPlayerNames()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        engine.ExecuteCommand(session, new ActivateChallengeCommand(Guid.NewGuid(), p1, Guid.Empty), _clock.UtcNow);
        var wrongKey = session.ActiveChallenge!.ShuffledOptions.First(o => o.DisplayKey != session.ActiveChallenge.CorrectDisplayKey).DisplayKey;
        engine.ExecuteCommand(session, new AnswerChallengeCommand(Guid.NewGuid(), p1, wrongKey), _clock.UtcNow);

        Assert.NotNull(session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).LastChallengeOutcome);
        Assert.Null(session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver).LastChallengeOutcome);

        AdvanceTurnClean(engine, session, p1);
        var p1Au = PutOnField(session, p1, "HC22-012", BattlePosition.Defense);
        var p2Na = PutOnField(session, p2, "HC22-004", BattlePosition.Attack);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Na.InstanceId, p1Au.InstanceId), _clock.UtcNow);
        Assert.Equal(200, session.LastCombatClash!.DamageToAttackerLp);
        Assert.Contains(session.Player2.DisplayName, session.LastCombatClash.SummaryVi);
    }

    [Fact]
    public void UT_TV1_20_SixCardHandCap_Allows6Cards_TriggersDiscardPendingAbove6_ForcesDiscardTo6_AndAutoDiscardsOldestOnTimeout()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        Assert.Equal(5, session.Rules.StartingHandSize);
        Assert.Equal(6, session.Rules.MaxHandSize);
        Assert.Equal(5, session.Player1.Hand.Count);

        // Nhận thêm 1 lá lên đúng 6 lá -> hợp lệ trong mức trần Max = 6, KHÔNG kích hoạt DiscardPending
        GiveHandCard(session, p1, "HC22-001"); // 6 lá
        Assert.Equal(6, session.Player1.Hand.Count);
        var snapAtSix = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal(TurnPhase.Action, snapAtSix.CurrentPhase);
        Assert.Equal(6, snapAtSix.HandLimit);
        Assert.Equal(0, snapAtSix.ExcessHandCount);
        Assert.Null(snapAtSix.SuggestedDiscardCardInstanceId);

        // Nhận thêm 2 lá từ kỹ năng/hiệu ứng/phần thưởng lên 8 lá (> 6 lá) -> kích hoạt DiscardPending!
        GiveHandCard(session, p1, "HC22-002"); // 7 lá
        GiveHandCard(session, p1, "HC22-003"); // 8 lá
        Assert.Equal(8, session.Player1.Hand.Count);

        // Chặn kết thúc lượt hoặc đặt bài khi tay > 6 lá và tự chuyển sang DiscardPending
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow));
        Assert.Equal(TurnPhase.DiscardPending, session.Turn.CurrentState.Phase);

        var snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal(6, snap.HandLimit);
        Assert.Equal(2, snap.ExcessHandCount);
        Assert.Equal(session.Player1.Hand[0].InstanceId, snap.SuggestedDiscardCardInstanceId);

        // Bỏ lá thứ 1 (8 -> 7): vẫn > 6 nên tiếp tục khóa ở pha DiscardPending
        var firstDiscard = session.Player1.Hand[0];
        engine.ExecuteCommand(session, new DiscardCardCommand(Guid.NewGuid(), p1, firstDiscard.InstanceId), _clock.UtcNow);
        Assert.Equal(7, session.Player1.Hand.Count);
        Assert.Equal(TurnPhase.DiscardPending, session.Turn.CurrentState.Phase);
        Assert.Contains(firstDiscard, session.Player1.Graveyard);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow));

        // Bỏ lá thứ 2 (7 -> 6): về đúng mức trần 6 lá -> thoát DiscardPending về Action phase
        var secondDiscard = session.Player1.Hand[0];
        engine.ExecuteCommand(session, new DiscardCardCommand(Guid.NewGuid(), p1, secondDiscard.InstanceId), _clock.UtcNow);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(TurnPhase.Action, session.Turn.CurrentState.Phase);
        Assert.Contains(secondDiscard, session.Player1.Graveyard);

        // Kiểm tra hết giờ lượt khi đang ở DiscardPending (7 lá) -> tự bỏ lá cũ nhất (7->6), giữ đúng 6 lá & chuyển lượt sạch sẽ
        GiveHandCard(session, p1, "HC22-004"); // 7 lá
        session.Turn.TransitionTo(TurnPhase.DiscardPending);
        var oldestBeforeTimeout = session.Player1.Hand[0];
        _clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True(engine.ProcessTimeouts(session, _clock.UtcNow));
        Assert.Contains(oldestBeforeTimeout, session.Player1.Graveyard);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(p2, session.Turn.ActivePlayerId);
    }

    [Fact]
    public void UT_TV1_21_SynthesisHintsModeDifferentiation_EasyAiShowsHints_HardAndOnlineHideHints()
    {
        var (eEasy, sEasy, _, pEasy, _) = CreateTestMatch(mode: MatchMode.PracticeAiEasy);
        var snapEasy = sEasy.ToSnapshotFor(pEasy, _clock.UtcNow, eEasy.SynthesisResolver);
        Assert.True(snapEasy.AllowSynthesisHints);
        Assert.NotEmpty(snapEasy.AvailableSyntheses);

        var (eHard, sHard, _, pHard, _) = CreateTestMatch(mode: MatchMode.PracticeAiHard);
        var snapHard = sHard.ToSnapshotFor(pHard, _clock.UtcNow, eHard.SynthesisResolver);
        Assert.False(snapHard.AllowSynthesisHints);
        Assert.Empty(snapHard.AvailableSyntheses);

        var (eOnline, sOnline, _, pOnline, _) = CreateTestMatch(mode: MatchMode.QuickMatch);
        var snapOnline = sOnline.ToSnapshotFor(pOnline, _clock.UtcNow, eOnline.SynthesisResolver);
        Assert.False(snapOnline.AllowSynthesisHints);
        Assert.Empty(snapOnline.AvailableSyntheses);
    }

    [Fact]
    public void UT_TV1_22_DefenseHitsTaken_PersistsAcrossSaveAndLoad_AndDisappearsOnSecondHit()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        AdvanceTurnClean(engine, session, p1);

        var p1Cu = PutOnField(session, p1, "HC22-010", BattlePosition.Defense); // DEF 900
        var p2H1 = PutOnField(session, p2, "HC22-001", BattlePosition.Attack);  // ATK 300
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2H1.InstanceId, p1Cu.InstanceId), _clock.UtcNow);
        Assert.Equal(1, p1Cu.DefenseHitsTaken);
        Assert.False(p1Cu.IsFaceDown);

        var saved = session.ExportSaveState(Guid.NewGuid(), p1, "DefenseHitSave", _clock.UtcNow);
        var restored = MatchSession.RestoreFromSaveState(saved, _deck, _rules);
        var restoredCu = restored.Player1.Board.FindMonster(p1Cu.InstanceId);
        Assert.NotNull(restoredCu);
        Assert.Equal(1, restoredCu!.DefenseHitsTaken);
        Assert.False(restoredCu.IsFaceDown);

        AdvanceTurnClean(engine, restored, p2);
        AdvanceTurnClean(engine, restored, p1);
        var restoredP2H = restored.Player2.Board.FindMonster(p2H1.InstanceId);
        Assert.NotNull(restoredP2H);
        engine.ExecuteCommand(restored, new AttackCommand(Guid.NewGuid(), p2, restoredP2H!.InstanceId, restoredCu.InstanceId), _clock.UtcNow);
        Assert.NotNull(restored.Player2.Board.FindMonster(p2H1.InstanceId));
        Assert.Null(restored.Player1.Board.FindMonster(restoredCu.InstanceId));
        Assert.Contains(restoredCu, restored.Player1.Graveyard);
    }

    [Fact]
    public void UT_TV1_23_SurrenderAndDisconnectEndReasonVi_ReflectsViewerPerspective()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        engine.ExecuteCommand(session, new SurrenderCommand(Guid.NewGuid(), p1), _clock.UtcNow);

        var p1Snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        var p2Snap = session.ToSnapshotFor(p2, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal(p2, p1Snap.WinnerPlayerId);
        Assert.Equal("Bạn đã đầu hàng đối thủ", p1Snap.EndReasonVi);
        Assert.Equal("Đối thủ đã đầu hàng", p2Snap.EndReasonVi);

        var (engine2, session2, _, a, b) = CreateTestMatch();
        engine2.ForceDisconnectForfeit(session2, a, _clock.UtcNow);
        Assert.Equal("Bạn mất kết nối quá thời gian cho phép", session2.ToSnapshotFor(a, _clock.UtcNow, engine2.SynthesisResolver).EndReasonVi);
        Assert.Equal("Đối thủ mất kết nối quá thời gian cho phép", session2.ToSnapshotFor(b, _clock.UtcNow, engine2.SynthesisResolver).EndReasonVi);
    }

    [Fact]
    public void UT_TV1_24_AlwaysFiveCardsInHand_RefillsImmediatelyAfterPlaySpellTrapSynthesizeAndDoesNotOverdraw()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        Assert.Equal(5, session.Player1.Hand.Count);
        Assert.Equal(5, session.Player2.Hand.Count);
        var p1DeckStart = session.Player1.MainDeck.Count;
        var p2DeckStart = session.Player2.MainDeck.Count;

        // 1. Đặt 1 lá Nguyên tố trong lượt -> rút bù TỨC THÌ ngay trong lượt để tay vẫn đúng 5 lá
        TrimHandTo(session, p1, 4);
        var el = GiveHandCard(session, p1, "HC22-001"); // H (5 lá)
        Assert.Equal(5, session.Player1.Hand.Count);
        engine.ExecuteCommand(session, new PlayElementCommand(Guid.NewGuid(), p1, el.InstanceId, BattlePosition.Attack, 0), _clock.UtcNow);
        Assert.Equal(5, session.Player1.Hand.Count);
        Assert.Equal(p1DeckStart - 1, session.Player1.MainDeck.Count);

        // 2. Úp 1 lá Bài Bẫy trong lượt -> rút bù TỨC THÌ ngay trong lượt về đúng 5 lá
        TrimHandTo(session, p1, 4);
        var trap = GiveHandCard(session, p1, "HC22-022"); // Trung hòa (5 lá)
        engine.ExecuteCommand(session, new SetTrapCommand(Guid.NewGuid(), p1, trap.InstanceId, 0), _clock.UtcNow);
        Assert.Equal(5, session.Player1.Hand.Count);
        Assert.Equal(p1DeckStart - 2, session.Player1.MainDeck.Count);

        // 3. Tổng hợp Hợp chất H2O dùng 2 lá Nguyên tố từ tay -> rút bù TỨC THÌ +2 lá để tay luôn đúng 5 lá
        TrimHandTo(session, p1, 3);
        var hMat = GiveHandCard(session, p1, "HC22-001");
        var oMat = GiveHandCard(session, p1, "HC22-002");
        Assert.Equal(5, session.Player1.Hand.Count);
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(
            Guid.NewGuid(), p1, "HC22-026", [hMat.InstanceId, oMat.InstanceId], null, BattlePosition.Attack, 1), _clock.UtcNow);
        Assert.Equal(5, session.Player1.Hand.Count);
        Assert.Equal(p1DeckStart - 4, session.Player1.MainDeck.Count);

        // 4. Kết lượt khi tay đang có 5 lá -> phát thêm +1 lá cuối lượt thành 6 lá (<= mức trần 6), chuyển lượt ngay sang P2
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(p1DeckStart - 5, session.Player1.MainDeck.Count);
        Assert.Equal(p2, session.Turn.ActivePlayerId);

        // 5. P2 kích hoạt 1 lá Phép (Đun nóng) -> rút bù TỨC THÌ +1 lá về đúng 5 lá
        TrimHandTo(session, p2, 4);
        var heat = GiveHandCard(session, p2, "HC22-017");
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p2, heat.InstanceId, null), _clock.UtcNow);
        Assert.Equal(5, session.Player2.Hand.Count);
        Assert.Equal(p2DeckStart - 1, session.Player2.MainDeck.Count);

        // 6. Nếu tay P2 bị thiếu (3 lá) trước khi kết lượt -> rút bù +2 về 5 lá VÀ phát thêm +1 lá cuối lượt = 6 lá
        TrimHandTo(session, p2, 3);
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p2), _clock.UtcNow);
        Assert.Equal(6, session.Player2.Hand.Count);
        Assert.Equal(p2DeckStart - 4, session.Player2.MainDeck.Count);
    }

    [Fact]
    public void UT_TV1_25_SixCardCap_NaClDrawsTo6_ElectrolysisExceeds6TriggersDiscard_AndPreservesBattleReturnPhase()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();

        // 1. Tổng hợp NaCl từ tay (5 lá -> hiến tế 2 lá -> rút bù về 5 -> hiệu ứng NaCl rút +1 = 6 lá) -> hợp lệ dưới mức trần 6 lá!
        TrimHandTo(session, p1, 3);
        var na = GiveHandCard(session, p1, "HC22-004");
        var cl = GiveHandCard(session, p1, "HC22-005");
        Assert.Equal(5, session.Player1.Hand.Count);
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(
            Guid.NewGuid(), p1, "HC22-027", [na.InstanceId, cl.InstanceId], null, BattlePosition.Attack, 0), _clock.UtcNow);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(TurnPhase.Action, session.Turn.CurrentState.Phase);

        // 2. Tổng hợp NaOH (3 nguyên tố Na + O + H trên sân + CB-∞ từ tay) rồi dùng Điện phân khi đang có 5 lá trên tay
        //    -> Điện phân (-1 lá) trả 3 nguyên liệu (+3 lá) = 7 lá (> 6) -> tự động kích hoạt pha Bỏ bài thừa (DiscardPending)!
        var fNa = PutOnField(session, p1, "HC22-004", BattlePosition.Attack);
        var fO = PutOnField(session, p1, "HC22-002", BattlePosition.Attack);
        var fH = PutOnField(session, p1, "HC22-001", BattlePosition.Attack);
        TrimHandTo(session, p1, 4);
        var cb = GiveHandCard(session, p1, "HC22-036");
        engine.ExecuteCommand(session, new SynthesizeCompoundCommand(
            Guid.NewGuid(), p1, "HC22-032", [fNa.InstanceId, fO.InstanceId, fH.InstanceId], cb.InstanceId, BattlePosition.Attack, 1), _clock.UtcNow);
        var naoh = session.Player1.Board.GetOccupiedMonsters().Single(c => c.Definition.SourceCardId == 32);

        TrimHandTo(session, p1, 4);
        var elec = GiveHandCard(session, p1, "HC22-019"); // 5 lá trên tay
        engine.ExecuteCommand(session, new ActivateSpellCommand(Guid.NewGuid(), p1, elec.InstanceId, naoh.InstanceId), _clock.UtcNow);
        Assert.Equal(7, session.Player1.Hand.Count);
        Assert.Equal(TurnPhase.DiscardPending, session.Turn.CurrentState.Phase);
        Assert.Equal(1, session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).ExcessHandCount);

        // Bắt buộc bỏ 1 lá về 6 lá mới được tiếp tục
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow));
        engine.ExecuteCommand(session, new DiscardCardCommand(Guid.NewGuid(), p1, session.Player1.Hand[0].InstanceId), _clock.UtcNow);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(TurnPhase.Action, session.Turn.CurrentState.Phase);

        // 3. Hiệu ứng Công – Thủ / Chiến đấu trong Battle Phase khiến tay > 6 -> sau khi bỏ về 6 phải quay lại đúng Battle Phase (bảo toàn cả qua Save/Load)
        var p1Nacl = session.Player1.Board.GetOccupiedMonsters().Single(c => c.Definition.SourceCardId == 27);
        AdvanceTurnClean(engine, session, p1); // Lượt 2: lượt của P2
        var p2Fe = PutOnField(session, p2, "HC22-009", BattlePosition.Attack);
        engine.ExecuteCommand(session, new AttackCommand(Guid.NewGuid(), p2, p2Fe.InstanceId, p1Nacl.InstanceId), _clock.UtcNow);
        Assert.Equal(TurnPhase.Battle, session.Turn.CurrentState.Phase);

        // Giả lập hiệu ứng Công – Thủ cộng thêm bài cho P2 vượt 6 lá (5 -> 7 lá)
        GiveHandCard(session, p2, "HC22-001");
        GiveHandCard(session, p2, "HC22-002");
        Assert.Equal(7, session.Player2.Hand.Count);
        session.Turn.TransitionTo(TurnPhase.DiscardPending);
        Assert.Equal(TurnPhase.Battle, session.Turn.ReturnPhaseAfterDiscard);

        // Kiểm tra lưu & nạp lại trận bảo toàn ReturnPhaseAfterDiscard == Battle
        var saved = session.ExportSaveState(Guid.NewGuid(), p2, "BattleDiscardSave", _clock.UtcNow);
        var restored = MatchSession.RestoreFromSaveState(saved, _deck, _rules);
        Assert.Equal(TurnPhase.DiscardPending, restored.Turn.CurrentState.Phase);
        Assert.Equal(TurnPhase.Battle, restored.Turn.ReturnPhaseAfterDiscard);

        engine.ExecuteCommand(restored, new DiscardCardCommand(Guid.NewGuid(), p2, restored.Player2.Hand[0].InstanceId), _clock.UtcNow);
        Assert.Equal(6, restored.Player2.Hand.Count);
        Assert.Equal(TurnPhase.Battle, restored.Turn.CurrentState.Phase);
        // Vì đang ở Battle Phase, không cho phép đặt thêm Nguyên tố (HC22-002 vừa thêm đang nằm trong 6 lá trên tay)
        var elInHand = restored.Player2.Hand.First(c => c.Definition is ElementCard);
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(restored, new PlayElementCommand(Guid.NewGuid(), p2, elInHand.InstanceId, BattlePosition.Attack, null), _clock.UtcNow));

        // 4. Nếu P1 nhận thêm bài vượt 6 lá trong lượt của P2 -> ngay khi P2 kết lượt (và bỏ xong bài thừa cuối lượt của P2 nếu có), P1 vào ngay DiscardPending!
        GiveHandCard(restored, p1, "HC22-001"); // P1 từ 6 -> 7 lá
        Assert.Equal(7, restored.Player1.Hand.Count);
        engine.ExecuteCommand(restored, new EndTurnCommand(Guid.NewGuid(), p2), _clock.UtcNow);
        // P2 đang 6 lá nhận +1 lá cuối lượt -> 7 lá -> P2 bỏ 1 lá về 6 để hoàn tất chuyển lượt sang P1
        Assert.Equal(p2, restored.Turn.ActivePlayerId);
        Assert.Equal(TurnPhase.DiscardPending, restored.Turn.CurrentState.Phase);
        engine.ExecuteCommand(restored, new DiscardCardCommand(Guid.NewGuid(), p2, restored.Player2.Hand[0].InstanceId), _clock.UtcNow);
        Assert.Equal(6, restored.Player2.Hand.Count);

        Assert.Equal(p1, restored.Turn.ActivePlayerId);
        Assert.Equal(TurnPhase.DiscardPending, restored.Turn.CurrentState.Phase);
        Assert.Equal(1, restored.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).ExcessHandCount);
    }

    [Fact]
    public void UT_TV1_26_EndOfTurnPlusOneCard_TriggersImmediateDiscardPhaseAbove6_SuggestsOldest_AndAdvancesOnConfirmOrTimeout()
    {
        var (engine, session, _, p1, p2) = CreateTestMatch();
        var p1DeckStart = session.Player1.MainDeck.Count;

        // 1. P1 đang có 5 lá -> kết lượt -> phát +1 lá thành 6 lá (<= 6) -> chuyển lượt ngay sang P2
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow);
        Assert.Equal(6, session.Player1.Hand.Count);
        Assert.Equal(p1DeckStart - 1, session.Player1.MainDeck.Count);
        Assert.Equal(p2, session.Turn.ActivePlayerId);
        Assert.Equal(2, session.Turn.TurnNumber);

        // P2 kết lượt với 5 lá -> nhận +1 lá thành 6 lá -> chuyển lượt về P1 (Lượt 3, P1 đang có 6 lá)
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p2), _clock.UtcNow);
        Assert.Equal(6, session.Player2.Hand.Count);
        Assert.Equal(p1, session.Turn.ActivePlayerId);
        Assert.Equal(3, session.Turn.TurnNumber);

        // 2. P1 kết lượt khi đang có 6 lá -> phát +1 lá thành 7 lá (> 6) -> kích hoạt NGAY pha Bỏ bài thừa trước khi chuyển lượt!
        var p1DeckBeforeEnd = session.Player1.MainDeck.Count;
        var oldestP1Card = session.Player1.GetOldestHandCard()!;
        engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow);

        Assert.Equal(p1, session.Turn.ActivePlayerId); // Chưa chuyển lượt sang P2
        Assert.Equal(3, session.Turn.TurnNumber);
        Assert.Equal(7, session.Player1.Hand.Count);
        Assert.Equal(p1DeckBeforeEnd - 1, session.Player1.MainDeck.Count);
        Assert.Equal(TurnPhase.DiscardPending, session.Turn.CurrentState.Phase);
        Assert.Equal(TurnPhase.End, session.Turn.ReturnPhaseAfterDiscard);

        var snap = session.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver);
        Assert.Equal(6, snap.HandLimit);
        Assert.Equal(1, snap.ExcessHandCount);
        Assert.True(snap.PendingEndTurnAfterDiscard);
        Assert.Equal(oldestP1Card.InstanceId, snap.SuggestedDiscardCardInstanceId);

        // Chặn mọi lệnh khác (như kết lượt lại hoặc đặt bài) khi chưa xác nhận bỏ bài thừa
        Assert.Throws<MatchRuleViolationException>(() =>
            engine.ExecuteCommand(session, new EndTurnCommand(Guid.NewGuid(), p1), _clock.UtcNow));

        // 3. Lưu & nạp lại trong pha Bỏ bài thừa cuối lượt -> bảo toàn PendingEndTurnAfterDiscard
        var saved = session.ExportSaveState(Guid.NewGuid(), p1, "EndTurnDiscardSave", _clock.UtcNow);
        var restored = MatchSession.RestoreFromSaveState(saved, _deck, _rules);
        Assert.Equal(TurnPhase.DiscardPending, restored.Turn.CurrentState.Phase);
        Assert.Equal(TurnPhase.End, restored.Turn.ReturnPhaseAfterDiscard);
        Assert.True(restored.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).PendingEndTurnAfterDiscard);

        // 4. P1 xác nhận bỏ lá cũ nhất được hệ thống đề xuất -> vào Mộ, tay còn 6 lá, TỰ ĐỘNG chuyển lượt sang P2 (KHÔNG rút thêm lá thứ 2!)
        var restoredDeckCount = restored.Player1.MainDeck.Count;
        var suggestedId = restored.ToSnapshotFor(p1, _clock.UtcNow, engine.SynthesisResolver).SuggestedDiscardCardInstanceId!.Value;
        engine.ExecuteCommand(restored, new DiscardCardCommand(Guid.NewGuid(), p1, suggestedId), _clock.UtcNow);

        Assert.Equal(6, restored.Player1.Hand.Count);
        Assert.Equal(restoredDeckCount, restored.Player1.MainDeck.Count); // Không phát thêm lá thứ 2
        Assert.Contains(restored.Player1.Graveyard, c => c.InstanceId == suggestedId);
        Assert.Equal(p2, restored.Turn.ActivePlayerId);
        Assert.Equal(4, restored.Turn.TurnNumber);
        Assert.Equal(TurnPhase.Action, restored.Turn.CurrentState.Phase);

        // 5. P2 đang có 6 lá -> bấm Kết lượt vào DiscardPending cuối lượt (7 lá) rồi HẾT GIỜ LƯỢT -> tự bỏ lá cũ nhất về 6 & chuyển lượt không phát trùng
        var p2DeckBefore = restored.Player2.MainDeck.Count;
        var p2Oldest = restored.Player2.GetOldestHandCard()!;
        engine.ExecuteCommand(restored, new EndTurnCommand(Guid.NewGuid(), p2), _clock.UtcNow);
        Assert.Equal(7, restored.Player2.Hand.Count);
        Assert.Equal(p2DeckBefore - 1, restored.Player2.MainDeck.Count);
        Assert.Equal(TurnPhase.DiscardPending, restored.Turn.CurrentState.Phase);

        _clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True(engine.ProcessTimeouts(restored, _clock.UtcNow));
        Assert.Equal(6, restored.Player2.Hand.Count);
        Assert.Equal(p2DeckBefore - 1, restored.Player2.MainDeck.Count); // Không phát trùng khi timeout
        Assert.Contains(p2Oldest, restored.Player2.Graveyard);
        Assert.Equal(p1, restored.Turn.ActivePlayerId);
        Assert.Equal(5, restored.Turn.TurnNumber);
    }
}
