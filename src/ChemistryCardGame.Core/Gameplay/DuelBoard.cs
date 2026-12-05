using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class FieldSlot
{
    public int SlotIndex { get; }
    public CardInstance? Occupant { get; private set; }
    public bool IsOccupied => Occupant is not null;

    internal FieldSlot(int slotIndex)
    {
        SlotIndex = slotIndex;
    }

    internal void Place(CardInstance card, CardZone zone = CardZone.FieldMonster)
    {
        if (IsOccupied)
            throw new MatchRuleViolationException($"Ô sân số {SlotIndex + 1} đã có lá bài.");
        Occupant = card;
        card.Zone = zone;
    }

    internal CardInstance? Clear()
    {
        var removed = Occupant;
        Occupant = null;
        return removed;
    }
}

/// <summary>
/// Sân đấu của 1 người chơi (Composition: sở hữu 5 ô Nguyên tố/Hợp chất + 2 ô Bài phép/Bẫy dùng chung).
/// </summary>
public sealed class DuelBoard
{
    private readonly List<FieldSlot> _monsterSlots;
    private readonly List<FieldSlot> _spellTrapSlots;

    public int MaxMonsterSlots { get; }
    public int MaxSpellTrapSlots { get; }
    public IReadOnlyList<FieldSlot> MonsterSlots => _monsterSlots;
    public IReadOnlyList<FieldSlot> SpellTrapSlots => _spellTrapSlots;
    public CardInstance? SpellTrapSlot => _spellTrapSlots.FirstOrDefault(s => s.IsOccupied)?.Occupant;

    public DuelBoard(int maxMonsterSlots = 5, int maxSpellTrapSlots = 2)
    {
        MaxMonsterSlots = Math.Max(1, maxMonsterSlots);
        MaxSpellTrapSlots = Math.Max(1, maxSpellTrapSlots);
        _monsterSlots = Enumerable.Range(0, MaxMonsterSlots).Select(i => new FieldSlot(i)).ToList();
        _spellTrapSlots = Enumerable.Range(0, MaxSpellTrapSlots).Select(i => new FieldSlot(i)).ToList();
    }

    public IReadOnlyList<CardInstance> GetOccupiedMonsters() =>
        _monsterSlots.Where(s => s.Occupant is not null).Select(s => s.Occupant!).ToList();

    public IReadOnlyList<CardInstance> GetOccupiedSpellTraps() =>
        _spellTrapSlots.Where(s => s.Occupant is not null).Select(s => s.Occupant!).ToList();

    public int OccupiedMonsterCount => _monsterSlots.Count(s => s.IsOccupied);
    public int OccupiedSpellTrapCount => _spellTrapSlots.Count(s => s.IsOccupied);
    public bool HasFreeMonsterSlot => _monsterSlots.Any(s => !s.IsOccupied);
    public bool HasFreeSpellTrapSlot => _spellTrapSlots.Any(s => !s.IsOccupied);

    public int PlaceMonster(CardInstance card, BattlePosition position, int? preferredSlotIndex = null)
    {
        if (!card.Definition.CanOccupyMonsterSlot())
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không thể đặt vào ô Nguyên tố/Hợp chất.");

        FieldSlot? target;
        if (preferredSlotIndex.HasValue)
        {
            var idx = preferredSlotIndex.Value;
            if (idx < 0 || idx >= _monsterSlots.Count)
                throw new MatchRuleViolationException($"Chỉ số ô sân không hợp lệ: {idx + 1} (chỉ có {MaxMonsterSlots} ô).");
            if (_monsterSlots[idx].IsOccupied)
                throw new MatchRuleViolationException($"Ô sân số {idx + 1} đã có lá bài — vui lòng chọn ô trống khác.");
            target = _monsterSlots[idx];
        }
        else
        {
            target = _monsterSlots.FirstOrDefault(s => !s.IsOccupied)
                ?? throw new MatchRuleViolationException($"Không còn ô đặt bài trống trên sân (đã đầy {MaxMonsterSlots}/{MaxMonsterSlots} ô Nguyên tố/Hợp chất).");
        }

        card.Position = position;
        // Quy tắc phòng thủ úp: khi đặt mới ở thế Thủ, lá bài được úp để ẩn thông tin với đối phương cho đến khi bị tấn công hoặc lật sang thế Công
        card.IsFaceDown = position == BattlePosition.Defense;
        target.Place(card, CardZone.FieldMonster);
        return target.SlotIndex;
    }

    public CardInstance? RemoveMonster(Guid instanceId)
    {
        var slot = _monsterSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId);
        return slot?.Clear();
    }

    public CardInstance? FindMonster(Guid instanceId) =>
        _monsterSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId)?.Occupant;

    public int FindMonsterSlotIndex(Guid instanceId) =>
        _monsterSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId)?.SlotIndex ?? -1;

    public int PlaceSpellTrap(CardInstance card, bool faceDown, int? preferredSlotIndex = null)
    {
        if (!card.Definition.CanOccupySpellTrapSlot())
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không thể đặt vào ô Bài phép/Bẫy.");

        FieldSlot? target;
        if (preferredSlotIndex.HasValue)
        {
            var idx = preferredSlotIndex.Value;
            if (idx < 0 || idx >= _spellTrapSlots.Count)
                throw new MatchRuleViolationException($"Chỉ số ô Bài phép/Bẫy không hợp lệ: {idx + 1} (chỉ có {MaxSpellTrapSlots} ô).");
            if (_spellTrapSlots[idx].IsOccupied)
                throw new MatchRuleViolationException($"Ô Bài phép/Bẫy số {idx + 1} đã có lá bài.");
            target = _spellTrapSlots[idx];
        }
        else
        {
            target = _spellTrapSlots.FirstOrDefault(s => !s.IsOccupied)
                ?? throw new MatchRuleViolationException($"Không còn ô Bài phép/Bẫy trống (đã đầy {MaxSpellTrapSlots}/{MaxSpellTrapSlots} ô).");
        }

        card.IsFaceDown = faceDown;
        target.Place(card, CardZone.FieldSpellTrap);
        return target.SlotIndex;
    }

    public CardInstance? RemoveSpellTrap(Guid instanceId)
    {
        var slot = _spellTrapSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId);
        return slot?.Clear();
    }

    public CardInstance? FindSpellTrap(Guid instanceId) =>
        _spellTrapSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId)?.Occupant;

    public int FindSpellTrapSlotIndex(Guid instanceId) =>
        _spellTrapSlots.FirstOrDefault(s => s.Occupant?.InstanceId == instanceId)?.SlotIndex ?? -1;

    public CardInstance? FindSpellTrapBySourceId(int sourceCardId) =>
        _spellTrapSlots.FirstOrDefault(s => s.Occupant?.Definition.SourceCardId == sourceCardId)?.Occupant;

    public CardInstance? ClearSpellTrap()
    {
        var slot = _spellTrapSlots.FirstOrDefault(s => s.IsOccupied);
        return slot?.Clear();
    }

    public bool HasMonsterWithSourceId(int sourceCardId) =>
        _monsterSlots.Any(s => s.Occupant?.Definition.SourceCardId == sourceCardId);

    public bool HasMonsterWithFormula(string formula) =>
        _monsterSlots.Any(s => s.Occupant is not null && s.Occupant.Definition.Formula.Equals(formula, StringComparison.OrdinalIgnoreCase));

    public void RestoreSlot(int slotIndex, CardInstance card)
    {
        if (slotIndex < 0 || slotIndex >= _monsterSlots.Count)
            throw new SaveCorruptedException($"Chỉ số ô sân không hợp lệ trong tệp lưu: {slotIndex}.");
        _monsterSlots[slotIndex].Place(card, CardZone.FieldMonster);
    }

    public void RestoreSpellTrapSlot(int slotIndex, CardInstance card)
    {
        if (slotIndex < 0 || slotIndex >= _spellTrapSlots.Count)
            throw new SaveCorruptedException($"Chỉ số ô Bài phép/Bẫy không hợp lệ trong tệp lưu: {slotIndex}.");
        _spellTrapSlots[slotIndex].Place(card, CardZone.FieldSpellTrap);
    }

    public void RestoreSpellTrap(CardInstance card)
    {
        var free = _spellTrapSlots.FirstOrDefault(s => !s.IsOccupied) ?? _spellTrapSlots[0];
        free.Place(card, CardZone.FieldSpellTrap);
    }
}
