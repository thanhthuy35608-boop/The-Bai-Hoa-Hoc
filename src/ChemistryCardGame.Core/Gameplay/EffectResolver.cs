using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class EffectExecutionContext
{
    public MatchSession Session { get; }
    public PlayerMatchState Actor { get; }
    public PlayerMatchState Opponent { get; }
    public CardInstance SourceCard { get; }
    public Guid? TargetCardInstanceId { get; }
    public GameRulesConfig Rules { get; }
    public DateTime UtcNow { get; }

    public EffectExecutionContext(
        MatchSession session,
        PlayerMatchState actor,
        PlayerMatchState opponent,
        CardInstance sourceCard,
        Guid? targetCardInstanceId,
        GameRulesConfig rules,
        DateTime utcNow)
    {
        Session = session;
        Actor = actor;
        Opponent = opponent;
        SourceCard = sourceCard;
        TargetCardInstanceId = targetCardInstanceId;
        Rules = rules;
        UtcNow = utcNow;
    }
}

public sealed record EffectExecutionResult(
    bool Succeeded,
    string SummaryVi,
    bool ConsumedByTrap = false,
    string EffectKind = "Spell",
    Guid? TargetPlayerId = null,
    int? SourceSlotIndex = null,
    int? TargetSlotIndex = null,
    string? StatDeltaText = null,
    string? HeadlineVi = null);

/// <summary>
/// GoF Strategy Pattern (TV1 — mở rộng hiệu ứng theo OCP không cần sửa RuleEngine).
/// </summary>
public interface ICardEffectHandler
{
    string CardCode { get; }
    EffectExecutionResult Execute(EffectExecutionContext ctx);
}

public sealed class OxygenBoostEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-002";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.Actor.OxygenBoostDisabledThisTurn)
            throw new MatchRuleViolationException("Hiệu ứng tăng ATK của Oxi đang bị vô hiệu hóa trong lượt này do Khí cacbonic (CO₂).");
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("Lá Oxi (O) phải đang ở trên sân để kích hoạt hiệu ứng.");
        if (ctx.SourceCard.UsedOncePerTurnEffect)
            throw new MatchRuleViolationException("Lá Oxi này đã dùng hiệu ứng trong lượt.");

        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is ElementCard && m.Position == BattlePosition.Attack);

        if (target is null || target.Definition is not ElementCard || target.Position != BattlePosition.Attack)
            throw new MatchRuleViolationException("Cần chọn 1 lá Nguyên tố/đơn chất đang ở thế Công trên sân của bạn.");

        var added = target.AddModifier(new StatModifier("OXI_BOOST", $"+{ctx.Rules.OxygenAtkBonus} ATK (Oxi)", ctx.Rules.OxygenAtkBonus, 0, remainingTurns: 1, allowStacking: false));
        if (!added)
            throw new MatchRuleViolationException("Hiệu ứng Oxi không cộng dồn trên cùng một lá bài.");

        ctx.SourceCard.UsedOncePerTurnEffect = true;
        var srcSlot = ctx.Actor.Board.FindMonsterSlotIndex(ctx.SourceCard.InstanceId);
        var tgtSlot = ctx.Actor.Board.FindMonsterSlotIndex(target.InstanceId);
        return new EffectExecutionResult(
            true,
            $"Oxi hỗ trợ sự cháy: {target.Definition.Name} nhận +{ctx.Rules.OxygenAtkBonus} ATK đến hết lượt.",
            EffectKind: "Buff",
            TargetPlayerId: ctx.Actor.PlayerId,
            SourceSlotIndex: srcSlot >= 0 ? srcSlot : null,
            TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
            StatDeltaText: $"+{ctx.Rules.OxygenAtkBonus} ATK",
            HeadlineVi: "OXI HỖ TRỢ SỰ CHÁY");
    }
}

public sealed class SulfurBoostIronEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-013";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("Lá Lưu huỳnh (S) phải ở trên sân để kích hoạt.");
        if (ctx.SourceCard.UsedOncePerTurnEffect)
            throw new MatchRuleViolationException("Lá Lưu huỳnh này đã dùng hiệu ứng trong lượt.");

        var iron = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition.SourceCardId == 9);

        if (iron is null || iron.Definition.SourceCardId != 9)
            throw new MatchRuleViolationException("Cần có lá Sắt (Fe) trên sân của bạn để kích hoạt hiệu ứng Lưu huỳnh.");

        var added = iron.AddModifier(new StatModifier("SULFUR_FE_BOOST", $"+{ctx.Rules.SulfurIronAtkBonus} ATK (Lưu huỳnh)", ctx.Rules.SulfurIronAtkBonus, 0, remainingTurns: 1, allowStacking: false));
        if (!added)
            throw new MatchRuleViolationException("Lá Sắt này đã nhận hiệu ứng Lưu huỳnh trong lượt này.");

        ctx.SourceCard.UsedOncePerTurnEffect = true;
        var srcSlot = ctx.Actor.Board.FindMonsterSlotIndex(ctx.SourceCard.InstanceId);
        var tgtSlot = ctx.Actor.Board.FindMonsterSlotIndex(iron.InstanceId);
        return new EffectExecutionResult(
            true,
            $"Lưu huỳnh phối hợp Sắt: {iron.Definition.Name} nhận +{ctx.Rules.SulfurIronAtkBonus} ATK đến hết lượt.",
            EffectKind: "Buff",
            TargetPlayerId: ctx.Actor.PlayerId,
            SourceSlotIndex: srcSlot >= 0 ? srcSlot : null,
            TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
            StatDeltaText: $"+{ctx.Rules.SulfurIronAtkBonus} ATK",
            HeadlineVi: "LƯU HUỲNH + SẮT");
    }
}

public sealed class HeatingSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-017";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.Actor.HeatingActiveThisTurn)
            throw new MatchRuleViolationException("Điều kiện Đun nóng (t°) đã được mở khóa trong lượt này.");

        ctx.Actor.HeatingActiveThisTurn = true;
        return new EffectExecutionResult(
            true,
            "Đã kích hoạt Đun nóng (t°): mở khóa điều kiện nhiệt độ cho lần tổng hợp trong lượt này (MgO, thưởng Fe₃O₄/FeS).",
            EffectKind: "Heat",
            TargetPlayerId: ctx.Actor.PlayerId,
            StatDeltaText: "🔥 t° ĐANG BẬT",
            HeadlineVi: "KÍCH HOẠT ĐUN NÓNG (t°)");
    }
}

public sealed class DiluteAcidSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-018";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Opponent.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => !m.IsFaceDown && m.Definition is ElementCard el && el.IsValidDiluteAcidTarget);

        if (target is null)
            throw new MatchRuleViolationException("Cần chọn 1 lá kim loại đứng trước H đang ngửa trên sân đối thủ (Mg, Al, Zn hoặc Fe).");

        if (target.IsFaceDown)
            throw new MatchRuleViolationException("Không thể nhắm Axit loãng vào lá bài đang úp chưa lộ danh tính.");

        if (target.Definition.SourceCardId == 12) // Vàng (Au): miễn nhiễm hoàn toàn
            throw new MatchRuleViolationException("Vàng (Au) đứng sau H và miễn nhiễm hoàn toàn hiệu ứng Axit loãng.");

        if (target.Definition is not ElementCard elCard || !elCard.IsValidDiluteAcidTarget)
            throw new MatchRuleViolationException("Axit loãng chỉ tác dụng với kim loại đứng trước H (Mg, Al, Zn, Fe); không áp dụng cho Cu, Hg, Ag, Au hoặc phi kim.");

        var tgtSlot = ctx.Opponent.Board.FindMonsterSlotIndex(target.InstanceId);

        // 1. Kiểm tra bảo vệ từ NaOH Trung hòa hoặc Sơn bảo vệ
        if (ctx.Opponent.NeutralizeProtectionThisTurn || target.AcidProtectionTurns > 0 || target.CorrosionProtectionTurns > 0)
        {
            return new EffectExecutionResult(
                true,
                $"Hiệu ứng Axit loãng bị vô hiệu hóa nhờ lớp bảo vệ trên sân {ctx.Opponent.DisplayName}.",
                ConsumedByTrap: true,
                EffectKind: "Shield",
                TargetPlayerId: ctx.Opponent.PlayerId,
                TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
                StatDeltaText: "🛡️ MIỄN NHIỄM",
                HeadlineVi: "HÓA GIẢI AXIT LOÃNG");
        }

        // 2. Bẫy Ngăn gỉ (HC22-023) bảo vệ lá Sắt (Fe, STT 9)
        if (target.Definition.SourceCardId == 9)
        {
            var rustTrap = ctx.Opponent.Board.FindSpellTrapBySourceId(23);
            if (rustTrap is not null)
            {
                var trapSlot = ctx.Opponent.Board.FindSpellTrapSlotIndex(rustTrap.InstanceId);
                ctx.Opponent.SendToGraveyard(rustTrap);
                return new EffectExecutionResult(
                    true,
                    $"Bẫy Ngăn gỉ của {ctx.Opponent.DisplayName} tự động lật mở, bảo vệ lá Sắt (Fe) khỏi ăn mòn Axit loãng!",
                    ConsumedByTrap: true,
                    EffectKind: "TrapTrigger",
                    TargetPlayerId: ctx.Opponent.PlayerId,
                    SourceSlotIndex: trapSlot >= 0 ? trapSlot : null,
                    TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
                    StatDeltaText: "🛡️ BẪY NGĂN GỈ",
                    HeadlineVi: "BẪY NGĂN GỈ KÍCH HOẠT!");
            }
        }

        // 3. Bẫy Trung hòa (HC22-022) + có Bazơ (NaOH 32, Ca(OH)2 35, hoặc bất kỳ Bazơ nào trên sân)
        var oppTrap = ctx.Opponent.Board.FindSpellTrapBySourceId(22);
        var hasBaseOnField = ctx.Opponent.Board.HasMonsterWithSourceId(32)
            || ctx.Opponent.Board.HasMonsterWithSourceId(35)
            || ctx.Opponent.Board.GetOccupiedMonsters().Any(m => !m.IsFaceDown && m.Definition.ChemicalClass.Contains("Bazơ", StringComparison.OrdinalIgnoreCase));
        if (oppTrap is not null && hasBaseOnField)
        {
            var trapSlot = ctx.Opponent.Board.FindSpellTrapSlotIndex(oppTrap.InstanceId);
            ctx.Opponent.SendToGraveyard(oppTrap);
            return new EffectExecutionResult(
                true,
                $"Bẫy Trung hòa của {ctx.Opponent.DisplayName} tự động kích hoạt (có Bazơ trên sân), hóa giải hoàn toàn Axit loãng!",
                ConsumedByTrap: true,
                EffectKind: "TrapTrigger",
                TargetPlayerId: ctx.Opponent.PlayerId,
                SourceSlotIndex: trapSlot >= 0 ? trapSlot : null,
                TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
                StatDeltaText: "🛡️ TRUNG HÒA",
                HeadlineVi: "BẪY TRUNG HÒA KÍCH HOẠT!");
        }

        // 4. Áp dụng chế độ V2.2 (gây 300 LP) hoặc V2.1 (-300 ATK)
        if (ctx.Rules.DiluteAcidMode.Equals("ReduceAtk", StringComparison.OrdinalIgnoreCase))
        {
            target.AddModifier(new StatModifier("DILUTE_ACID", "-300 ATK (Axit loãng)", -300, 0, remainingTurns: 1, allowStacking: false));
            return new EffectExecutionResult(
                true,
                $"Axit loãng tác dụng lên {target.Definition.Name}: giảm 300 ATK đến hết lượt.",
                EffectKind: "Debuff",
                TargetPlayerId: ctx.Opponent.PlayerId,
                TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
                StatDeltaText: "-300 ATK",
                HeadlineVi: "AXIT LOÃNG ĂN MÒN");
        }

        var damage = ctx.Rules.DiluteAcidDamageLp;
        var extraNotes = new List<string>();

        // Nhôm (Al, STT 7): 1 lần trong lượt đối thủ giảm 200 sát thương LP từ Axit loãng
        if (target.Definition.SourceCardId == 7 && !ctx.Opponent.AluminumAcidReductionUsedThisTurn)
        {
            damage = Math.Max(0, damage - ctx.Rules.AluminumAcidDamageReduction);
            ctx.Opponent.AluminumAcidReductionUsedThisTurn = true;
            extraNotes.Add($"Nhôm (Al) giảm {ctx.Rules.AluminumAcidDamageReduction} sát thương LP");
        }

        // Nếu đối thủ có Al2O3 (STT 40) đang ngửa trên sân -> giảm thêm 200 sát thương từ Axit (1 lần/lượt)
        if (damage > 0 && ctx.Opponent.Board.GetOccupiedMonsters().Any(m => !m.IsFaceDown && m.Definition.SourceCardId == 40) && !ctx.Opponent.AluminumAcidReductionUsedThisTurn)
        {
            damage = Math.Max(0, damage - 200);
            ctx.Opponent.AluminumAcidReductionUsedThisTurn = true;
            extraNotes.Add("Lớp màng Al₂O₃ giảm 200 sát thương");
        }

        var dealt = ctx.Opponent.LifePoints.ApplyDamage(damage);

        // Kẽm (Zn, STT 8): phản hồi 200 sát thương LP 1 lần mỗi lượt
        var reflected = 0;
        if (target.Definition.SourceCardId == 8 && !ctx.Opponent.ZincAcidReflectUsedThisTurn)
        {
            reflected = ctx.Actor.LifePoints.ApplyDamage(ctx.Rules.ZincAcidReflectLp);
            ctx.Opponent.ZincAcidReflectUsedThisTurn = true;
            extraNotes.Add($"Kẽm (Zn) phản hồi {reflected} sát thương LP");
        }

        var suffix = extraNotes.Count > 0 ? $" ({string.Join("; ", extraNotes)})" : "";
        var deltaText = reflected > 0 ? $"-{dealt} LP · PHẢN -{reflected}" : $"-{dealt} LP";
        return new EffectExecutionResult(
            true,
            $"Axit loãng tác dụng lên {target.Definition.Name}: gây {dealt} sát thương LP cho {ctx.Opponent.DisplayName}{suffix}.",
            EffectKind: reflected > 0 ? "Counter" : "Damage",
            TargetPlayerId: ctx.Opponent.PlayerId,
            TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
            StatDeltaText: deltaText,
            HeadlineVi: "AXIT LOÃNG TÁC DỤNG");
    }
}

public sealed class ElectrolysisSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-019";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var compound = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is CompoundCard && m.SynthesizedFromInstanceIds.Count > 0);

        if (compound is null || compound.Definition is not CompoundCard || compound.SynthesizedFromInstanceIds.Count == 0)
            throw new MatchRuleViolationException("Cần chọn 1 Hợp chất của bạn trên sân đã được tổng hợp hợp lệ để Điện phân.");

        var slotIdx = ctx.Actor.Board.FindMonsterSlotIndex(compound.InstanceId);
        var materialIds = compound.SynthesizedFromInstanceIds.ToList();
        ctx.Actor.Board.RemoveMonster(compound.InstanceId);
        compound.ClearRuntimeBoardState();
        compound.Zone = CardZone.ExtraDeck;
        ctx.Actor.ExtraDeck.Add(compound);

        var returnedNames = new List<string>();
        foreach (var matId in materialIds)
        {
            var matInGrave = ctx.Actor.Graveyard.FirstOrDefault(g => g.InstanceId == matId);
            if (matInGrave is not null)
            {
                ctx.Actor.Graveyard.Remove(matInGrave);
                ctx.Actor.AddCardToHand(matInGrave);
                returnedNames.Add(matInGrave.Definition.Formula);
            }
        }

        return new EffectExecutionResult(
            true,
            $"Điện phân {compound.Definition.Name}: tách hợp chất và hoàn trả [{string.Join(", ", returnedNames)}] về tay.",
            EffectKind: "Electrolysis",
            TargetPlayerId: ctx.Actor.PlayerId,
            TargetSlotIndex: slotIdx >= 0 ? slotIdx : null,
            StatDeltaText: $"⚡ +{returnedNames.Count} NGUYÊN LIỆU",
            HeadlineVi: "ĐIỆN PHÂN TÁCH CHẤT");
    }
}

public sealed class LitmusIndicatorSpellEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-020";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var oppSpellTrap = ctx.TargetCardInstanceId.HasValue
            ? ctx.Opponent.Board.FindSpellTrap(ctx.TargetCardInstanceId.Value)
            : ctx.Opponent.Board.GetOccupiedSpellTraps().FirstOrDefault(c => c.IsFaceDown)
              ?? ctx.Opponent.Board.GetOccupiedSpellTraps().FirstOrDefault();

        if (oppSpellTrap is null)
            throw new MatchRuleViolationException("Đối thủ hiện không có lá Phép/Bẫy nào đang đặt trên ô Phép/Bẫy.");

        var stSlot = ctx.Opponent.Board.FindSpellTrapSlotIndex(oppSpellTrap.InstanceId);
        var isAcidOrBase = oppSpellTrap.Definition.SourceCardId is 18 or 22
            || oppSpellTrap.Definition.Topic.Contains("Axit", StringComparison.OrdinalIgnoreCase);

        if (isAcidOrBase)
        {
            oppSpellTrap.IsFaceDown = false;
            return new EffectExecutionResult(
                true,
                $"Quỳ tím đổi màu! Lật ngửa lá úp của đối thủ: {oppSpellTrap.Definition.Name} ({oppSpellTrap.Definition.Formula}).",
                EffectKind: "Reveal",
                TargetPlayerId: ctx.Opponent.PlayerId,
                TargetSlotIndex: stSlot >= 0 ? stSlot : null,
                StatDeltaText: "🔍 LẬT NGỬA",
                HeadlineVi: "QUỲ TÍM ĐỔI MÀU!");
        }

        return new EffectExecutionResult(
            true,
            $"Quỳ tím kiểm tra lá úp của đối thủ ({oppSpellTrap.Definition.Name}): không phải Axit/Bazơ nên giữ nguyên úp.",
            EffectKind: "Reveal",
            TargetPlayerId: ctx.Opponent.PlayerId,
            TargetSlotIndex: stSlot >= 0 ? stSlot : null,
            StatDeltaText: "🔍 TRUNG TÍNH",
            HeadlineVi: "QUỲ TÍM KIỂM TRA");
    }
}

public sealed class NaohNeutralizeEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-032";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        if (ctx.SourceCard.Zone != CardZone.FieldMonster)
            throw new MatchRuleViolationException("NaOH phải đang ở trên sân để kích hoạt Trung hòa.");
        if (ctx.Actor.NaohNeutralizeUsedThisTurn)
            throw new MatchRuleViolationException("Hiệu ứng Trung hòa của NaOH chỉ dùng một lần mỗi lượt.");

        var targetHcl = ctx.Opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => !m.IsFaceDown && m.Definition.SourceCardId == 31);
        if (targetHcl is null)
            throw new MatchRuleViolationException("Cần có lá Axit clohiđric (HCl) đang ngửa trên sân đối thủ để kích hoạt Trung hòa của NaOH.");

        var srcSlot = ctx.Actor.Board.FindMonsterSlotIndex(ctx.SourceCard.InstanceId);
        var tgtSlot = ctx.Opponent.Board.FindMonsterSlotIndex(targetHcl.InstanceId);
        ctx.Opponent.SendToGraveyard(targetHcl);
        ctx.Actor.NeutralizeProtectionThisTurn = true;
        ctx.Actor.NaohNeutralizeUsedThisTurn = true;
        ctx.SourceCard.UsedOncePerTurnEffect = true;

        return new EffectExecutionResult(
            true,
            "NaOH kích hoạt Trung hòa: đưa HCl của đối thủ vào Mộ và bảo vệ sân bạn khỏi Axit loãng trong lượt này.",
            EffectKind: "Destroy",
            TargetPlayerId: ctx.Opponent.PlayerId,
            SourceSlotIndex: srcSlot >= 0 ? srcSlot : null,
            TargetSlotIndex: tgtSlot >= 0 ? tgtSlot : null,
            StatDeltaText: "💥 HỦY HCl · 🛡️ BẢO VỆ",
            HeadlineVi: "PHẢN ỨNG TRUNG HÒA!");
    }
}

public sealed class ProtectivePaintEffectHandler : ICardEffectHandler
{
    public string CardCode => "HC22-021";

    public EffectExecutionResult Execute(EffectExecutionContext ctx)
    {
        var target = ctx.TargetCardInstanceId.HasValue
            ? ctx.Actor.Board.FindMonster(ctx.TargetCardInstanceId.Value)
            : ctx.Actor.Board.GetOccupiedMonsters().FirstOrDefault(m => m.Definition is ElementCard);

        if (target is null)
            throw new MatchRuleViolationException("Cần chọn 1 lá kim loại của bạn trên sân để phủ Sơn bảo vệ.");

        var slotIdx = ctx.Actor.Board.FindMonsterSlotIndex(target.InstanceId);
        target.CorrosionProtectionTurns = 2;
        return new EffectExecutionResult(
            true,
            $"Sơn bảo vệ: {target.Definition.Name} miễn nhiễm hiệu ứng Ăn mòn & Axit loãng trong 2 lượt đối thủ.",
            EffectKind: "Shield",
            TargetPlayerId: ctx.Actor.PlayerId,
            TargetSlotIndex: slotIdx >= 0 ? slotIdx : null,
            StatDeltaText: "🛡️ CHỐNG ĂN MÒN (2T)",
            HeadlineVi: "PHỦ SƠN BẢO VỆ");
    }
}

/// <summary>
/// Registry + Resolver trung tâm điều phối Strategy ICardEffectHandler (TV1).
/// Hỗ trợ đăng ký handler mới qua Register() theo đúng Open/Closed Principle (Live OCP).
/// </summary>
public sealed class EffectResolver
{
    private readonly Dictionary<string, ICardEffectHandler> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public EffectResolver(IEnumerable<ICardEffectHandler>? customHandlers = null)
    {
        Register(new OxygenBoostEffectHandler());
        Register(new SulfurBoostIronEffectHandler());
        Register(new HeatingSpellEffectHandler());
        Register(new DiluteAcidSpellEffectHandler());
        Register(new ElectrolysisSpellEffectHandler());
        Register(new LitmusIndicatorSpellEffectHandler());
        Register(new NaohNeutralizeEffectHandler());
        Register(new ProtectivePaintEffectHandler());

        if (customHandlers is not null)
        {
            foreach (var h in customHandlers)
                Register(h);
        }
    }

    public void Register(ICardEffectHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers[handler.CardCode] = handler;
    }

    public bool HasHandler(string cardCode) => _handlers.ContainsKey(cardCode);

    public EffectExecutionResult ExecuteActiveEffect(EffectExecutionContext ctx)
    {
        if (!_handlers.TryGetValue(ctx.SourceCard.Definition.CardCode, out var handler))
            throw new MatchRuleViolationException($"Lá '{ctx.SourceCard.Definition.Name}' không có hiệu ứng chủ động để kích hoạt.");

        return handler.Execute(ctx);
    }

    /// <summary>
    /// Xử lý các hiệu ứng tự kích hoạt khi đặt lá Nguyên tố (vd: Iot +100 LP).
    /// </summary>
    public List<string> ApplyOnElementPlayTriggers(PlayerMatchState actor, CardInstance played)
    {
        var notes = new List<string>();
        // Iot (STT 97): Khi được triệu hồi, hồi +100 LP cho bản thân (LP <= 5000)
        if (played.Definition.SourceCardId == 97 && played.Position == BattlePosition.Attack)
        {
            var healed = actor.LifePoints.Heal(100);
            if (healed > 0)
                notes.Add($"Iot (I) kích hoạt: hồi +{healed} LP.");
        }
        return notes;
    }

    /// <summary>
    /// Xử lý các hiệu ứng tự kích hoạt ngay khi tổng hợp thành công Hợp chất (và bẫy Kết tủa của đối thủ).
    /// </summary>
    public (List<string> Notes, CardInstance? DrawnCard, bool PrecipitateTrapTriggered) ApplyOnSynthesisTriggers(
        PlayerMatchState actor,
        PlayerMatchState opponent,
        CardInstance summonedCompound,
        bool hadHeatingActive,
        GameRulesConfig rules)
    {
        var notes = new List<string>();
        CardInstance? drawnCard = null;
        var precipitateTriggered = false;
        var srcId = summonedCompound.Definition.SourceCardId;

        switch (srcId)
        {
            case 26: // Nước (H2O)
                summonedCompound.HeatProtectionTurns = 2;
                notes.Add("Nước (H₂O) tạo lớp bảo vệ khỏi hiệu ứng Đun nóng đến hết lượt đối thủ kế tiếp.");
                break;

            case 27: // Muối ăn (NaCl)
                drawnCard = actor.DrawTopCard();
                if (drawnCard is not null)
                    notes.Add($"Muối ăn (NaCl) kích hoạt: rút thêm 1 lá Main Deck ({drawnCard.Definition.Name}).");
                break;

            case 28: // Khí cacbonic (CO2)
                opponent.OxygenBoostDisabledThisTurn = true;
                foreach (var m in opponent.Board.GetOccupiedMonsters())
                    m.RemoveModifiersBySource("OXI_BOOST");
                notes.Add("Khí cacbonic (CO₂) vô hiệu hóa hiệu ứng tăng ATK của Oxi trên sân đối thủ đến hết lượt.");
                break;

            case 29: // Magiê oxit (MgO)
                if (summonedCompound.AddModifier(new StatModifier("MGO_DEF", $"+{rules.CompoundDefBonus} DEF (MgO)", 0, rules.CompoundDefBonus, remainingTurns: 2, allowStacking: false)))
                    notes.Add($"Magiê oxit (MgO) nhận +{rules.CompoundDefBonus} DEF đến hết lượt đối thủ kế tiếp.");
                break;

            case 30: // Sắt(III) oxit (Fe2O3)
                if (actor.Board.HasMonsterWithSourceId(9))
                {
                    summonedCompound.AddModifier(new StatModifier("FE2O3_DEF", $"+{rules.CompoundDefBonus} DEF (có Fe)", 0, rules.CompoundDefBonus, remainingTurns: 2, allowStacking: false));
                    notes.Add($"Sắt(III) oxit (Fe₂O₃) có Fe hỗ trợ: nhận +{rules.CompoundDefBonus} DEF đến hết lượt đối thủ kế tiếp.");
                }
                break;

            case 34: // Đồng(II) sunfat (CuSO4)
                var oppIron = opponent.Board.GetOccupiedMonsters().FirstOrDefault(m => !m.IsFaceDown && m.Definition.SourceCardId == 9);
                if (oppIron is not null)
                {
                    var rustTrap = opponent.Board.FindSpellTrapBySourceId(23);
                    if (rustTrap is not null)
                    {
                        opponent.SendToGraveyard(rustTrap);
                        notes.Add($"Bẫy Ngăn gỉ của {opponent.DisplayName} hóa giải hiệu ứng CuSO₄ lên Sắt (Fe)!");
                    }
                    else
                    {
                        oppIron.AddModifier(new StatModifier("CUSO4_FE_DEBUFF", $"-{rules.Cuso4IronDefPenalty} DEF (CuSO₄)", 0, -rules.Cuso4IronDefPenalty, remainingTurns: 1, allowStacking: false));
                        notes.Add($"CuSO₄ tương tác phản ứng thế: Sắt (Fe) của đối thủ bị -{rules.Cuso4IronDefPenalty} DEF đến hết lượt.");
                    }
                }
                break;

            case 38: // Na2O
            case 39: // CaO
                if (actor.Board.HasMonsterWithSourceId(26) || opponent.Board.HasMonsterWithSourceId(26))
                {
                    summonedCompound.AddModifier(new StatModifier("OXIDE_WATER_ATK", "+200 ATK (có H₂O)", 200, 0, remainingTurns: 1, allowStacking: false));
                    notes.Add($"{summonedCompound.Definition.Name} phản ứng tỏa nhiệt với H₂O: nhận +200 ATK trong lượt này.");
                }
                break;

            case 41: // ZnO
                summonedCompound.AddModifier(new StatModifier("ZNO_DEF", "+200 DEF (ZnO)", 0, 200, remainingTurns: 2, allowStacking: false));
                notes.Add("Kẽm oxit (ZnO) nhận +200 DEF đến hết lượt đối thủ kế tiếp.");
                break;

            case 42: // FeO
                if (actor.Board.HasMonsterWithSourceId(2) || opponent.Board.HasMonsterWithSourceId(2))
                {
                    summonedCompound.AddModifier(new StatModifier("FEO_OXI", "+100 ATK/+100 DEF (có O)", 100, 100, remainingTurns: 1, allowStacking: false));
                    notes.Add("Sắt(II) oxit (FeO) có Oxi trên sân: nhận +100 ATK và +100 DEF đến hết lượt.");
                }
                break;

            case 43: // Fe3O4
            case 89: // FeS
                if (hadHeatingActive)
                {
                    summonedCompound.AddModifier(new StatModifier("HEAT_SYNTH_ATK", "+200 ATK (Đun nóng)", 200, 0, remainingTurns: 1, allowStacking: false));
                    notes.Add($"{summonedCompound.Definition.Name} nhận thưởng nhiệt độ Đun nóng: +200 ATK trong lượt này!");
                }
                break;

            case 92: // CH4
                if (hadHeatingActive && (actor.Board.HasMonsterWithSourceId(2) || opponent.Board.HasMonsterWithSourceId(2)))
                {
                    summonedCompound.AddModifier(new StatModifier("CH4_BURN", "+200 ATK (Cháy trong O₂)", 200, 0, remainingTurns: 1, allowStacking: false));
                    notes.Add("Khí mêtan (CH₄) cháy trong Oxi với Đun nóng: nhận +200 ATK trong lượt này!");
                }
                break;
        }

        // Bẫy Kết tủa (HC22-024): kiểm tra trên 2 ô Phép/Bẫy của đối thủ khi tổng hợp CaCO3 (33), CuSO4 (34) hoặc các muối kết tủa phổ biến (AgCl, BaSO4, BaCO3, CaSO4)
        var oppTrap = opponent.Board.FindSpellTrapBySourceId(24);
        var isPrecipitateTarget = srcId is 33 or 34 || summonedCompound.Definition.Formula is "AgCl" or "BaSO₄" or "BaCO₃" or "CaSO₄";
        if (oppTrap is not null && isPrecipitateTarget)
        {
            summonedCompound.CannotAttackNextTurn = true;
            opponent.SendToGraveyard(oppTrap);
            precipitateTriggered = true;
            notes.Add($"Bẫy Kết tủa của {opponent.DisplayName} kích hoạt! {summonedCompound.Definition.Name} bị khóa tấn công trong lượt kế tiếp.");
        }

        return (notes, drawnCard, precipitateTriggered);
    }
}
