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
    string SummaryVi,
    BattlePosition? DefenderPosition = null,
    int DefenderDefenseHitsTaken = 0);

/// <summary>
/// Thuật toán cốt lõi #2 (TV1): CombatResolver O(S + M).
/// Luật chiến đấu cập nhật:
/// - Cấm tấn công Lượt 1; mỗi lượt tối đa 1 lần tấn công.
/// - Các thẻ bài sau khi được sử dụng để tấn công KHÔNG bị hủy (giữ lại trên sân và đánh dấu đã tấn công trong lượt).
/// - Các thẻ bài ở Thế Công sau khi bị tấn công sẽ biến mất khỏi sân (vào Mộ); bên có ATK thấp hơn chịu sát thương LP bằng chênh lệch.
/// - Đối với lá ở Thế Thủ:
///   + Lần đầu bị tấn công: nếu DEF > ATK của đối thủ thì lật hiện lá bài, giữ lại trên sân (đánh dấu đã chịu 1 đòn thủ) và phản (DEF - ATK) LP;
///     nếu ATK >= DEF thì lá thủ biến mất (ATK > DEF trừ thêm (ATK - DEF) LP chủ lá thủ).
///   + Lần bị tấn công thứ 2: lá thủ luôn biến mất khỏi sân sau giao chiến (vẫn tính chênh lệch LP bình thường).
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

        // Trường hợp 1: Tấn công trực tiếp — thẻ tấn công KHÔNG bị hủy sau khi tấn công
        if (!defenderInstanceId.HasValue)
        {
            if (opponentMonsters.Count > 0 && !(isSodium && opponentOnlyHasWater))
                throw new MatchRuleViolationException("Đối thủ vẫn còn lá Nguyên tố/Hợp chất trên sân — phải chọn mục tiêu tấn công.");

            var bonus = isSodium ? rules.SodiumDirectAttackBonusLp : 0;
            var directAtkStat = attacker.GetEffectiveAtk();
            var totalDmg = directAtkStat + bonus;
            var actualDmg = defenderOwner.LifePoints.ApplyDamage(totalDmg);
            attacker.HasAttackedThisTurn = true;
            attackerOwner.AttacksUsedThisTurn++;

            var note = bonus > 0 ? $" (gồm +{bonus} LP hiệu ứng Natri)" : "";
            return new CombatOutcome(
                attacker,
                null,
                IsDirectAttack: true,
                AttackerEffectiveAtk: directAtkStat,
                DefenderEffectiveStat: 0,
                DamageToAttackerLp: 0,
                DamageToDefenderLp: actualDmg,
                AttackerDestroyed: false,
                DefenderDestroyed: false,
                SummaryVi: $"{attackerOwner.DisplayName} dùng {attacker.Definition.Name} tấn công trực tiếp, {defenderOwner.DisplayName} mất {actualDmg} LP{note}.",
                DefenderPosition: null,
                DefenderDefenseHitsTaken: 0);
        }

        // Trường hợp 2: Tấn công vào 1 lá mục tiêu trên sân đối thủ
        var defender = defenderOwner.Board.FindMonster(defenderInstanceId.Value)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá mục tiêu trên sân đối thủ.");

        // Ngoại lệ Natri (STT 4): cấm chọn H₂O đang ngửa làm mục tiêu tấn công
        if (isSodium && !defender.IsFaceDown && defender.Definition.SourceCardId == 26)
            throw new MatchRuleViolationException("Hiệu ứng Natri (Na): không được chọn Nước (H₂O) của đối thủ làm mục tiêu tấn công.");

        var defenderPosition = defender.Position;

        // Nếu lá phòng thủ đang úp -> lật ngửa để lộ danh tính & tính đúng hiệu ứng/chỉ số
        var revealedNote = "";
        if (defender.IsFaceDown)
        {
            defender.IsFaceDown = false;
            revealedNote = $" (hiện lá bài {defender.Definition.Name})";
        }

        // Tính thưởng ATK theo ngữ cảnh trận chiến (từ dữ liệu chính thức Excel)
        var battleAtkBonus = 0;
        // HCl (STT 31): +200 ATK khi tấn công kim loại đứng trước H (Mg, Al, Zn, Fe)
        if (attacker.Definition.SourceCardId == 31 && defender.Definition is ElementCard targetEl && targetEl.IsValidDiluteAcidTarget)
            battleAtkBonus += rules.HclMetalAtkBonus;
        // Flo (STT 96): +100 ATK khi tấn công lá Nguyên tố/đơn chất ở thế Thủ
        if (attacker.Definition.SourceCardId == 96 && defender.Definition is ElementCard && defenderPosition == BattlePosition.Defense)
            battleAtkBonus += 100;

        var atkStat = attacker.GetEffectiveAtk(battleAtkBonus);
        var damageToAttacker = 0;
        var damageToDefender = 0;
        // Luật mới: thẻ được sử dụng để tấn công KHÔNG bị hủy
        var attackerDestroyed = false;
        var defenderDestroyed = false;
        var defenderHitNumber = defender.DefenseHitsTaken;
        int defenderStat;
        string summary;

        if (defenderPosition == BattlePosition.Attack)
        {
            defenderStat = defender.GetEffectiveAtk();
            // Lá thế Công sau khi bị tấn công sẽ biến mất khỏi sân
            defenderDestroyed = true;

            if (atkStat > defenderStat)
            {
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) hạ gục {defender.Definition.Name} (ATK {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) đánh vào {defender.Definition.Name} (ATK {defenderStat}): {attackerOwner.DisplayName} chịu phản công {damageToAttacker} LP, {defender.Definition.Name} rời sân.";
            }
            else
            {
                summary = $"{attacker.Definition.Name} hòa chỉ số với {defender.Definition.Name} (ATK {atkStat}): 0 sát thương LP, {defender.Definition.Name} rời sân.";
            }

            defenderOwner.SendToGraveyard(defender);
        }
        else
        {
            // ATK vs DEF (đã tính đủ hiệu ứng DEF ngữ cảnh trên sân: Fe+O+H2O, CaCO3, Cr, ZnO, Mn+Fe, PbCl2...)
            var ctxDefBonus = defenderOwner.GetContextualDefBonus(defender, attackerOwner, rules);
            defenderStat = defender.GetEffectiveDef(ctxDefBonus);
            defender.DefenseHitsTaken++;
            defenderHitNumber = defender.DefenseHitsTaken;

            if (atkStat > defenderStat)
            {
                defenderDestroyed = true;
                damageToDefender = defenderOwner.LifePoints.ApplyDamage(atkStat - defenderStat);
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) phá vỡ lá thủ {defender.Definition.Name}{revealedNote} (DEF {defenderStat}), {defenderOwner.DisplayName} mất {damageToDefender} LP.";
            }
            else if (atkStat < defenderStat)
            {
                damageToAttacker = attackerOwner.LifePoints.ApplyDamage(defenderStat - atkStat);

                if (defenderHitNumber == 1)
                {
                    // Lần đầu bị tấn công với DEF > ATK: hiện lá bài trên sân, chỉ biến mất ở lần bị tấn công thứ 2
                    defender.IsFaceDown = false;
                    defenderDestroyed = false;
                    summary = $"{attacker.Definition.Name} (ATK {atkStat}) không vượt được lá thủ {defender.Definition.Name}{revealedNote} (DEF {defenderStat}): {attackerOwner.DisplayName} chịu phản đòn {damageToAttacker} LP; {defender.Definition.Name} hiện lá bài và sẽ biến mất ở lần bị tấn công thứ 2.";
                }
                else
                {
                    // Lần bị tấn công thứ 2: lá thủ biến mất khỏi sân
                    defenderDestroyed = true;
                    defenderOwner.SendToGraveyard(defender);
                    summary = $"{attacker.Definition.Name} (ATK {atkStat}) đánh vào lá thủ {defender.Definition.Name} (DEF {defenderStat}) lần thứ {defenderHitNumber}: {attackerOwner.DisplayName} chịu phản đòn {damageToAttacker} LP, {defender.Definition.Name} biến mất khỏi sân.";
                }
            }
            else
            {
                // ATK == DEF: DEF không lớn hơn ATK nên lá thủ biến mất, 0 sát thương LP
                defenderDestroyed = true;
                defenderOwner.SendToGraveyard(defender);
                summary = $"{attacker.Definition.Name} (ATK {atkStat}) bằng DEF của {defender.Definition.Name}{revealedNote} ({defenderStat}): 0 sát thương LP, {defender.Definition.Name} rời sân.";
            }
        }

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
            SummaryVi: summary,
            DefenderPosition: defenderPosition,
            DefenderDefenseHitsTaken: defenderHitNumber);
    }
}
