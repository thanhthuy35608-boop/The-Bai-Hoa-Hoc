using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed record CombatOutcome(
    CardInstance Attacker,
    CardInstance? Defender,
    bool IsDirectAttack,
    int AttackerEffectiveAtk,
    int DefenderEffectiveStat,
    int DamageToAttackerLp,
    int DamageToDefenderLp,
    bool AttackerDestroyed,
    bool DefenderDestroyed,
    string SummaryVi);

/// <summary>
/// Thuật toán cốt lõi #2 (TV1): CombatResolver O(S + M).
/// Luật chiến đấu thống nhất (khớp Excel V2.2 & GAME_RULES.md):
/// - Cấm tấn công Lượt 1; mỗi lượt tối đa 1 lần tấn công.
/// - Lá thế Thủ úp được lật ngửa khi bị tấn công trước khi tính chỉ số & hiệu ứng ngữ cảnh.
/// - ATK vs ATK: bên cao hơn phá hủy bên thấp và trừ chênh lệch LP; bằng nhau phá hủy cả hai, 0 LP.
/// - ATK vs DEF:
///   + ATK > DEF: phá hủy lá Thủ, trừ (ATK - DEF) LP chủ lá Thủ.
///   + ATK < DEF: không hủy lá nào, phản (DEF - ATK) LP cho người tấn công.
///   + ATK == DEF: không hủy lá nào, 0 sát thương LP.
/// </summary>
public sealed class CombatResolver
{
    public CombatOutcome ResolveAttack(
        PlayerMatchState attackerOwner,
        PlayerMatchState defenderOwner,
        Guid attackerInstanceId,
        Guid? defenderInstanceId,
        int turnNumber,
        GameRulesConfig rules)
    {
        if (turnNumber == 1 && !rules.AllowFirstTurnAttack)
            throw new MatchRuleViolationException("Không thể tấn công ở Lượt 1 (quy tắc cân bằng đi trước).");
        if (attackerOwner.AttacksUsedThisTurn >= rules.MaxAttacksPerTurn)
            throw new MatchRuleViolationException($"Mỗi lượt chỉ được tấn công tối đa {rules.MaxAttacksPerTurn} lần.");

        var attacker = attackerOwner.Board.FindMonster(attackerInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá tấn công trên sân của bạn.");

        if (!attacker.Definition.CanParticipateInCombat())
            throw new MatchRuleViolationException("Lá bài này không thể tấn công.");
        if (attacker.Position != BattlePosition.Attack)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đang ở thế Thủ — hãy đổi sang thế Công trước khi tấn công.");
        if (attacker.HasAttackedThisTurn)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đã thực hiện tấn công trong lượt này.");
        if (attacker.CannotAttackNextTurn)
            throw new MatchRuleViolationException($"Lá '{attacker.Definition.Name}' đang bị khóa tấn công do hiệu ứng Kết tủa.");

        var opponentMonsters = defenderOwner.Board.GetOccupiedMonsters();
        var isSodium = attacker.Definition.SourceCardId == 4; // Natri (Na)
        var opponentOnlyHasWater = opponentMonsters.Count > 0 && opponentMonsters.All(m => m.Definition.SourceCardId == 26 && !m.IsFaceDown);

        // Trường hợp 1: Tấn công trực tiếp
        if (!defenderInstanceId.HasValue)
        {
            if (opponentMonsters.Count > 0 && !(isSodium && opponentOnlyHasWater))
                throw new MatchRuleViolationException("Đối thủ vẫn còn lá Nguyên tố/Hợp chất trên sân — phải chọn mục tiêu tấn công.");

            var bonus = isSodium ? rules.SodiumDirectAttackBonusLp : 0;
            var totalDmg = attacker.GetEffectiveAtk() + bonus;
            var actualDmg = defenderOwner.LifePoints.ApplyDamage(totalDmg);
            attacker.HasAttackedThisTurn = true;
            attackerOwner.AttacksUsedThisTurn++;

            var note = bonus > 0 ? $" (gồm +{bonus} LP hiệu ứng Natri)" : "";
            return new CombatOutcome(
                attacker,
                null,
                IsDirectAttack: true,
                AttackerEffectiveAtk: attacker.GetEffectiveAtk(),
                DefenderEffectiveStat: 0,
                DamageToAttackerLp: 0,
                DamageToDefenderLp: actualDmg,
                AttackerDestroyed: false,
                DefenderDestroyed: false,
                SummaryVi: $"{attackerOwner.DisplayName} dùng {attacker.Definition.Name} tấn công trực tiếp, {defenderOwner.DisplayName} mất {actualDmg} LP{note}.");
        }

        // Trường hợp 2: Tấn công vào 1 lá mục tiêu trên sân đối thủ
        var defender = defenderOwner.Board.FindMonster(defenderInstanceId.Value)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá mục tiêu trên sân đối thủ.");

        // Ngoại lệ Natri (STT 4): cấm chọn H₂O đang ngửa làm mục tiêu tấn công
        if (isSodium && !defender.IsFaceDown && defender.Definition.SourceCardId == 26)
            throw new MatchRuleViolationException("Hiệu ứng Natri (Na): không được chọn Nước (H₂O) của đối thủ làm mục tiêu tấn công.");

        // Nếu lá phòng thủ đang úp -> lật ngửa để lộ danh tính & tính đúng hiệu ứng/chỉ số
        var revealedNote = "";
        if (defender.IsFaceDown)
        {
            defender.IsFaceDown = false;
            revealedNote = $" (lật ngửa {defender.Definition.Name})";
        }

        // Tính thưởng ATK theo ngữ cảnh trận chiến (từ dữ liệu chính thức Excel)
        var battleAtkBonus = 0;
        // HCl (STT 31): +200 ATK khi tấn công kim loại đứng trước H (Mg, Al, Zn, Fe)
        if (attacker.Definition.SourceCardId == 31 && defender.Definition is ElementCard targetEl && targetEl.IsValidDiluteAcidTarget)
            battleAtkBonus += rules.HclMetalAtkBonus;
        // Flo (STT 96): +100 ATK khi tấn công lá Nguyên tố/đơn chất ở thế Thủ
        if (attacker.Definition.SourceCardId == 96 && defender.Definition is ElementCard && defender.Position == BattlePosition.Defense)
            battleAtkBonus += 100;

        var atkStat = attacker.GetEffectiveAtk(battleAtkBonus);
        var damageToAttacker = 0;
        var damageToDefender = 0;
        var attackerDestroyed = false;
        var defenderDestroyed = false;
        int defenderStat;
        string summary;

        if (defender.Position == BattlePosition.Attack)
        {
            defenderStat = defender.GetEffectiveAtk();
            if (atkStat > defenderStat)
            {
                defenderDestroyed = true;
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) hạ gục {defender.Definition.Name} (ATK {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                attackerDestroyed = true;
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);
                attackerOwner.SendToGraveyard(attacker);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) bị {defender.Definition.Name} (ATK {defenderStat}) phản công, {attackerOwner.DisplayName} mất {damageToAttacker} LP.";
            }
            else
            {
                attackerDestroyed = true;
                defenderDestroyed = true;
                attackerOwner.SendToGraveyard(attacker);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} hòa chỉ số với {defender.Definition.Name} (ATK {atkStat}): cả hai vào Mộ, 0 sát thương LP.";
            }
        }
        else
        {
            // ATK vs DEF (đã tính đủ hiệu ứng DEF ngữ cảnh trên sân: Fe+O+H2O, CaCO3, Cr, ZnO, Mn+Fe, PbCl2...)
            var ctxDefBonus = defenderOwner.GetContextualDefBonus(defender, attackerOwner, rules);
            defenderStat = defender.GetEffectiveDef(ctxDefBonus);

            if (atkStat > defenderStat)
            {
                defenderDestroyed = true;
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) phá vỡ thế Thủ của {defender.Definition.Name}{revealedNote} (DEF {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) không vượt được thế Thủ {defender.Definition.Name}{revealedNote} (DEF {defenderStat}), {attackerOwner.DisplayName} chịu phản đòn {damageToAttacker} LP.";
            }
            else
            {
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) bằng DEF của {defender.Definition.Name}{revealedNote} ({defenderStat}): không lá nào bị phá hủy, 0 sát thương LP.";
            }
        }

        if (!attackerDestroyed)
            attacker.HasAttackedThisTurn = true;
        attackerOwner.AttacksUsedThisTurn++;

        return new CombatOutcome(
            attacker,
            defender,
            IsDirectAttack: false,
            AttackerEffectiveAtk: atkStat,
            DefenderEffectiveStat: defenderStat,
            DamageToAttackerLp: damageToAttacker,
            DamageToDefenderLp: damageToDefender,
            AttackerDestroyed: attackerDestroyed,
            DefenderDestroyed: defenderDestroyed,
            SummaryVi: summary);
    }
}
