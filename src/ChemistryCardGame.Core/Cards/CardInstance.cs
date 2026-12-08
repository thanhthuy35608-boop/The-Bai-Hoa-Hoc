using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Cards;

public sealed class StatModifier
{
    public string SourceKey { get; }
    public string LabelVi { get; }
    public int AtkDelta { get; }
    public int DefDelta { get; }
    public int RemainingTurns { get; private set; }
    public bool AllowStacking { get; }

    public StatModifier(string sourceKey, string labelVi, int atkDelta, int defDelta, int remainingTurns, bool allowStacking = false)
    {
        SourceKey = sourceKey;
        LabelVi = labelVi;
        AtkDelta = atkDelta;
        DefDelta = defDelta;
        RemainingTurns = remainingTurns;
        AllowStacking = allowStacking;
    }

    public bool TickTurn()
    {
        RemainingTurns--;
        return RemainingTurns <= 0;
    }
}

/// <summary>
/// Bản sao thực thể của 1 lá bài trong trận đấu (Association tới CardDefinition).
/// </summary>
public sealed class CardInstance
{
    private readonly List<StatModifier> _modifiers = new();
    private readonly List<Guid> _synthesizedFromInstanceIds = new();

    public Guid InstanceId { get; }
    public Guid OwnerPlayerId { get; }
    public CardDefinition Definition { get; }
    public CardZone Zone { get; set; }
    public BattlePosition Position { get; set; } = BattlePosition.Attack;
    public bool IsFaceDown { get; set; }
    public bool HasAttackedThisTurn { get; set; }
    public bool HasChangedPositionThisTurn { get; set; }
    public bool CannotAttackNextTurn { get; set; }
    public int HeatProtectionTurns { get; set; }
    public int AcidProtectionTurns { get; set; }
    public int CorrosionProtectionTurns { get; set; }
    public bool UsedOncePerTurnEffect { get; set; }
    /// <summary>Số lần lá bài ở thế Thủ đã bị tấn công trên sân (chịu tối đa 1 lần nếu DEF > ATK, biến mất ở lần thứ 2).</summary>
    public int DefenseHitsTaken { get; set; }
    /// <summary>Thứ tự thời điểm lá bài vào tay (dùng để đề xuất lá cũ nhất khi vượt quá 6 lá trên tay).</summary>
    public long AddedToHandOrder { get; set; }

    public IReadOnlyList<StatModifier> Modifiers => _modifiers;
    public IReadOnlyList<Guid> SynthesizedFromInstanceIds => _synthesizedFromInstanceIds;

    public CardInstance(Guid instanceId, Guid ownerPlayerId, CardDefinition definition, CardZone initialZone)
    {
        InstanceId = instanceId == Guid.Empty ? Guid.NewGuid() : instanceId;
        OwnerPlayerId = ownerPlayerId;
        Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        Zone = initialZone;
    }

    public int GetEffectiveAtk(int contextualBonus = 0)
    {
        var total = Definition.BaseAtk + _modifiers.Sum(m => m.AtkDelta) + contextualBonus;
        return Math.Max(0, total);
    }

    public int GetEffectiveDef(int contextualBonus = 0)
    {
        var total = Definition.BaseDef + _modifiers.Sum(m => m.DefDelta) + contextualBonus;
        return Math.Max(0, total);
    }

    public bool AddModifier(StatModifier modifier)
    {
        if (!modifier.AllowStacking && _modifiers.Any(m => m.SourceKey.Equals(modifier.SourceKey, StringComparison.OrdinalIgnoreCase)))
            return false;
        _modifiers.Add(modifier);
        return true;
    }

    public void RemoveModifiersBySource(string sourceKey)
    {
        _modifiers.RemoveAll(m => m.SourceKey.Equals(sourceKey, StringComparison.OrdinalIgnoreCase));
    }

    public void TickEndOfTurnEffects()
    {
        _modifiers.RemoveAll(m => m.TickTurn());
        if (HeatProtectionTurns > 0) HeatProtectionTurns--;
        if (AcidProtectionTurns > 0) AcidProtectionTurns--;
        if (CorrosionProtectionTurns > 0) CorrosionProtectionTurns--;
    }

    public void ResetTurnActionFlags()
    {
        HasAttackedThisTurn = false;
        HasChangedPositionThisTurn = false;
        UsedOncePerTurnEffect = false;
    }

    public void RecordSynthesisMaterials(IEnumerable<Guid> materialInstanceIds)
    {
        _synthesizedFromInstanceIds.Clear();
        _synthesizedFromInstanceIds.AddRange(materialInstanceIds);
    }

    public void ClearRuntimeBoardState()
    {
        _modifiers.Clear();
        HasAttackedThisTurn = false;
        HasChangedPositionThisTurn = false;
        CannotAttackNextTurn = false;
        HeatProtectionTurns = 0;
        AcidProtectionTurns = 0;
        CorrosionProtectionTurns = 0;
        UsedOncePerTurnEffect = false;
        DefenseHitsTaken = 0;
        Position = BattlePosition.Attack;
        IsFaceDown = false;
    }

    public CardInstanceViewDto ToViewDto(bool hideSecret = false, int contextualAtkBonus = 0, int contextualDefBonus = 0)
    {
        if (hideSecret)
        {
            var isDefenseField = Zone == CardZone.FieldMonster;
            return new CardInstanceViewDto(
                InstanceId,
                "HIDDEN",
                0,
                isDefenseField ? "Bài phòng thủ úp" : "Bài úp",
                "?",
                isDefenseField ? CardCategory.Element : CardCategory.Trap,
                CardGraphicTier.Silver,
                0,
                0,
                0,
                0,
                Position,
                IsFaceDown: true,
                HasAttackedThisTurn: false,
                HasChangedPositionThisTurn: false,
                CannotAttackNextTurn: false,
                IsProtectedFromHeat: false,
                IsProtectedFromAcid: false,
                IsProtectedFromCorrosion: false,
                ArtworkPath: "",
                ActiveModifiers: Array.Empty<string>(),
                ChemicalClass: "",
                CategoryLabelVi: "",
                DefenseHitsTaken: 0);
        }

        var labels = _modifiers.Select(m => m.LabelVi).ToList();
        if (contextualAtkBonus != 0)
            labels.Add(contextualAtkBonus > 0 ? $"+{contextualAtkBonus} ATK (điều kiện sân)" : $"{contextualAtkBonus} ATK");
        if (contextualDefBonus != 0)
            labels.Add(contextualDefBonus > 0 ? $"+{contextualDefBonus} DEF (điều kiện sân)" : $"{contextualDefBonus} DEF");
        if (HeatProtectionTurns > 0) labels.Add($"Bảo vệ nhiệt ({HeatProtectionTurns})");
        if (AcidProtectionTurns > 0) labels.Add($"Chống Axit ({AcidProtectionTurns})");
        if (CorrosionProtectionTurns > 0) labels.Add($"Chống ăn mòn ({CorrosionProtectionTurns})");
        if (CannotAttackNextTurn) labels.Add("Khóa tấn công (Kết tủa)");
        if (DefenseHitsTaken > 0) labels.Add($"Đã chịu {DefenseHitsTaken} đòn thủ (biến mất ở đòn sau)");

        return new CardInstanceViewDto(
            InstanceId,
            Definition.CardCode,
            Definition.SourceCardId,
            Definition.Name,
            Definition.Formula,
            Definition.Category,
            Definition.GraphicTier,
            Definition.BaseAtk,
            Definition.BaseDef,
            GetEffectiveAtk(contextualAtkBonus),
            GetEffectiveDef(contextualDefBonus),
            Position,
            IsFaceDown,
            HasAttackedThisTurn,
            HasChangedPositionThisTurn,
            CannotAttackNextTurn,
            HeatProtectionTurns > 0,
            AcidProtectionTurns > 0,
            CorrosionProtectionTurns > 0,
            Definition.ArtworkPath,
            labels,
            Definition.ChemicalClass,
            Definition.CategoryLabelVi,
            DefenseHitsTaken);
    }
}
