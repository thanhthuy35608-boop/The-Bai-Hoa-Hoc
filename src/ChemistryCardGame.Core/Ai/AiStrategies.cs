using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Ai;

/// <summary>
/// GoF Strategy Pattern (TV2): AI chỉ nhận MatchSnapshotDto công khai dành cho mình
/// (tuyệt đối KHÔNG đọc bài tay, bài úp đối thủ hay đáp án đúng câu hỏi).
/// Tuân thủ 100% cùng luật rút bù luôn đủ 5 lá và mức trần tối đa 6 lá trên tay (DiscardPending khi > 6 lá), 5 ô quái, 2 ô Phép/Bẫy và tổng hợp 188 hợp chất.
/// </summary>
public interface IAiStrategy
{
    string StrategyKey { get; }
    string DisplayNameVi { get; }
    CommandRequestDto DecideNextAction(MatchSnapshotDto view, IRandomProvider random);
}

public sealed class EasyAiStrategy : IAiStrategy
{
    public string StrategyKey => "Easy";
    public string DisplayNameVi => "AI Cơ bản (Easy)";

    public CommandRequestDto DecideNextAction(MatchSnapshotDto view, IRandomProvider random)
    {
        // 0. Tuân thủ mức trần tối đa 6 lá trên tay: chọn bỏ bài thừa khi ở pha DiscardPending cho đến khi còn 6 lá
        if (view.CurrentPhase == TurnPhase.DiscardPending && view.Viewer.Hand.Count > view.HandLimit)
        {
            var discardId = view.SuggestedDiscardCardInstanceId ?? view.Viewer.Hand[0].InstanceId;
            return new CommandRequestDto
            {
                CommandType = GameCommandType.DiscardCard,
                CardInstanceId = discardId
            };
        }

        // 1. Nếu đang mở câu hỏi Thử Thách -> chọn ngẫu nhiên A/B/C/D (không gian lận)
        if (view.CurrentPhase == TurnPhase.ChallengePending && view.ActiveChallenge is not null)
        {
            var idx = random.NextInt(0, view.ActiveChallenge.ShuffledOptions.Count);
            return new CommandRequestDto
            {
                CommandType = GameCommandType.AnswerChallenge,
                SelectedOptionKey = view.ActiveChallenge.ShuffledOptions[idx].DisplayKey
            };
        }

        var me = view.Viewer;
        var opp = view.Opponent;

        if (view.CurrentPhase == TurnPhase.Action)
        {
            // 2. Đặt 1 lá Nguyên tố cân đối
            if (!me.ElementPlayedThisTurn && me.MonsterSlots.Any(s => s.Card is null))
            {
                var elements = me.Hand.Where(c => c.Category == CardCategory.Element).OrderByDescending(c => Math.Max(c.BaseAtk, c.BaseDef)).ToList();
                if (elements.Count > 0)
                {
                    var chosen = random.NextInt(0, 100) < 35 ? elements[0] : elements[random.NextInt(0, elements.Count)];
                    var preferAtk = chosen.BaseAtk >= chosen.BaseDef;
                    var pos = random.NextInt(0, 100) < 62
                        ? (preferAtk ? BattlePosition.Attack : BattlePosition.Defense)
                        : BattlePosition.Defense;
                    return new CommandRequestDto
                    {
                        CommandType = GameCommandType.PlayElement,
                        CardInstanceId = chosen.InstanceId,
                        PreferredPosition = pos
                    };
                }
            }

            // 3. Tổng hợp hợp chất đơn giản ở mức vừa phải (~35% cơ hội, tối đa 1 lần/lượt để tránh rút cạn bài vì rút bù tức thì)
            var aiSynthsThisTurn = view.RecentLogs.Count(l => l.TurnNumber == view.TurnNumber && l.ActorPlayerId == me.PlayerId && l.ActionType == "Synthesize");
            var synth = aiSynthsThisTurn < 1 ? view.AvailableSyntheses.FirstOrDefault(s => s.CanSynthesizeNow && !s.IsComplex) : null;
            if (synth is not null && random.NextInt(0, 100) < 35)
            {
                var cmd = BuildSynthesisCommand(me, synth);
                if (cmd is not null) return cmd;
            }

            // 4. Đôi khi dùng lá Thử Thách cố định (~28% cơ hội khi LP <= 4200)
            if (me.ChallengesUsedThisTurn == 0 && me.ChallengesRemaining > 0 && me.LifePoints <= 4200 && random.NextInt(0, 100) < 28)
            {
                return new CommandRequestDto
                {
                    CommandType = GameCommandType.ActivateChallenge,
                    CardInstanceId = me.DedicatedChallengeCard?.InstanceId
                };
            }
        }

        // 5. Chiến đấu nhẹ nhàng (từ lượt 2 trở đi, tối đa 1 lần / lượt)
        if (view.TurnNumber >= 2 && me.AttacksUsedThisTurn < 1)
        {
            var attackCmd = PickEasyAttack(me, opp, random);
            if (attackCmd is not null)
                return attackCmd;
        }

        return new CommandRequestDto { CommandType = GameCommandType.EndTurn };
    }

    public static CommandRequestDto? BuildSynthesisCommand(PlayerMatchViewDto me, SynthesisCandidateDto recipe)
    {
        var fieldEls = me.MonsterSlots.Where(s => s.Card is not null && s.Card.Category == CardCategory.Element).Select(s => s.Card!).ToList();
        var handEls = me.Hand.Where(c => c.Category == CardCategory.Element).ToList();
        var fieldFull = me.MonsterSlots.All(s => s.Card is not null);

        var chosenIds = new List<Guid>();
        var usedField = false;

        foreach (var reqEl in recipe.RequiredElements)
        {
            CardInstanceViewDto? match = null;
            if (fieldFull && !usedField)
            {
                match = fieldEls.FirstOrDefault(c => c.Formula.Equals(reqEl, StringComparison.OrdinalIgnoreCase) && !chosenIds.Contains(c.InstanceId));
                if (match is not null) usedField = true;
            }
            match ??= handEls.FirstOrDefault(c => c.Formula.Equals(reqEl, StringComparison.OrdinalIgnoreCase) && !chosenIds.Contains(c.InstanceId))
                   ?? fieldEls.FirstOrDefault(c => c.Formula.Equals(reqEl, StringComparison.OrdinalIgnoreCase) && !chosenIds.Contains(c.InstanceId));
            if (match is null)
                return null;
            chosenIds.Add(match.InstanceId);
        }

        Guid? balanceId = null;
        if (recipe.RequiresBalanceCard)
        {
            balanceId = me.Hand.FirstOrDefault(c => c.Category == CardCategory.Balance)?.InstanceId;
            if (!balanceId.HasValue) return null;
        }

        return new CommandRequestDto
        {
            CommandType = GameCommandType.SynthesizeCompound,
            RecipeCardCode = recipe.RecipeCardCode,
            MaterialInstanceIds = chosenIds,
            BalanceCardInstanceId = balanceId,
            PreferredPosition = recipe.BaseAtk >= recipe.BaseDef ? BattlePosition.Attack : BattlePosition.Defense
        };
    }

    private static CommandRequestDto? PickEasyAttack(PlayerMatchViewDto me, PlayerMatchViewDto opp, IRandomProvider random)
    {
        var attackers = me.MonsterSlots
            .Where(s => s.Card is not null && s.Card.Position == BattlePosition.Attack && !s.Card.HasAttackedThisTurn && !s.Card.CannotAttackNextTurn)
            .Select(s => s.Card!)
            .ToList();

        if (attackers.Count == 0) return null;
        if (random.NextInt(0, 100) < 16) return null;

        var oppMonsters = opp.MonsterSlots.Where(s => s.Card is not null).Select(s => s.Card!).ToList();
        foreach (var atk in attackers)
        {
            var isSodium = atk.SourceCardId == 4;
            if (oppMonsters.Count == 0 || (isSodium && oppMonsters.All(m => !m.IsFaceDown && m.SourceCardId == 26)))
                return new CommandRequestDto { CommandType = GameCommandType.Attack, CardInstanceId = atk.InstanceId };

            var validTargets = oppMonsters.Where(m => !(isSodium && !m.IsFaceDown && m.SourceCardId == 26)).ToList();
            var target = validTargets.OrderBy(t => t.IsFaceDown ? 600 : (t.Position == BattlePosition.Attack ? t.EffectiveAtk : t.EffectiveDef)).FirstOrDefault();
            if (target is not null)
            {
                var targetStat = target.IsFaceDown ? 600 : (target.Position == BattlePosition.Attack ? target.EffectiveAtk : target.EffectiveDef);
                if (atk.EffectiveAtk >= targetStat)
                {
                    return new CommandRequestDto
                    {
                        CommandType = GameCommandType.Attack,
                        CardInstanceId = atk.InstanceId,
                        TargetCardInstanceId = target.InstanceId
                    };
                }
            }
        }

        return null;
    }
}

public sealed class HardAiStrategy : IAiStrategy
{
    public string StrategyKey => "Hard";
    public string DisplayNameVi => "AI Thử thách (Hard)";

    public CommandRequestDto DecideNextAction(MatchSnapshotDto view, IRandomProvider random)
    {
        // 0. Tuân thủ mức trần tối đa 6 lá trên tay: AI Thử thách bỏ lá dư ít giá trị nhất (giữ CB-∞ và nguyên tố chủ lực) cho đến khi còn 6 lá
        if (view.CurrentPhase == TurnPhase.DiscardPending && view.Viewer.Hand.Count > view.HandLimit)
        {
            var leastUseful = view.Viewer.Hand
                .OrderBy(c => c.Category == CardCategory.Balance ? 1000 : (c.Category == CardCategory.Spell ? 700 : Math.Max(c.BaseAtk, c.BaseDef)))
                .First();
            return new CommandRequestDto
            {
                CommandType = GameCommandType.DiscardCard,
                CardInstanceId = leastUseful.InstanceId
            };
        }

        // 1. Trả lời Thử Thách công khai (không gian lận xem đáp án)
        if (view.CurrentPhase == TurnPhase.ChallengePending && view.ActiveChallenge is not null)
        {
            var idx = random.NextInt(0, view.ActiveChallenge.ShuffledOptions.Count);
            return new CommandRequestDto
            {
                CommandType = GameCommandType.AnswerChallenge,
                SelectedOptionKey = view.ActiveChallenge.ShuffledOptions[idx].DisplayKey
            };
        }

        var me = view.Viewer;
        var opp = view.Opponent;
        var oppMonsters = opp.MonsterSlots.Where(s => s.Card is not null).Select(s => s.Card!).ToList();

        if (view.CurrentPhase == TurnPhase.Action)
        {
            // 2. Tận dụng lá Thử Thách Hóa Học cố định khi LP <= 4700
            if (me.LifePoints <= 4700 && me.ChallengesUsedThisTurn == 0 && me.ChallengesRemaining > 0)
            {
                return new CommandRequestDto
                {
                    CommandType = GameCommandType.ActivateChallenge,
                    CardInstanceId = me.DedicatedChallengeCard?.InstanceId
                };
            }

            // 3. Nếu có NaOH trên sân và đối thủ có HCl ngửa -> kích hoạt Trung hòa
            var naoh = me.MonsterSlots.FirstOrDefault(s => s.Card?.SourceCardId == 32 && !s.Card.HasAttackedThisTurn)?.Card;
            if (naoh is not null && oppMonsters.Any(m => !m.IsFaceDown && m.SourceCardId == 31))
                return new CommandRequestDto { CommandType = GameCommandType.ActivateCardEffect, CardInstanceId = naoh.InstanceId };

            // 4. Kích hoạt Đun nóng nếu có hợp chất cần t°
            if (!me.SpellOrTrapPlayedThisTurn && !me.HeatingActiveThisTurn)
            {
                var heat = me.Hand.FirstOrDefault(c => c.SourceCardId == 17);
                var heatCandidate = view.AvailableSyntheses.FirstOrDefault(s => s.RequiresHeating && s.UnavailableReason?.Contains("Đun nóng") == true);
                if (heat is not null && heatCandidate is not null)
                    return new CommandRequestDto { CommandType = GameCommandType.ActivateSpell, CardInstanceId = heat.InstanceId };
            }

            // 5. Tổng hợp Hợp chất điểm heuristic cao nhất trên toàn bộ danh mục 188 hợp chất (tối đa 2 lần/lượt do rút bù tức thì)
            var aiSynthsThisTurn = view.RecentLogs.Count(l => l.TurnNumber == view.TurnNumber && l.ActorPlayerId == me.PlayerId && l.ActionType == "Synthesize");
            var bestRecipe = aiSynthsThisTurn < 2
                ? view.AvailableSyntheses
                    .Where(s => s.CanSynthesizeNow)
                    .OrderByDescending(s =>
                        s.BaseAtk * 1.45 + s.BaseDef * 0.65
                        + (s.RecipeCardCode == "HC22-027" ? 320 : 0)
                        + (s.RecipeCardCode == "HC22-031" ? 240 : 0))
                    .FirstOrDefault()
                : null;
            if (bestRecipe is not null)
            {
                var synthCmd = EasyAiStrategy.BuildSynthesisCommand(me, bestRecipe);
                if (synthCmd is not null) return synthCmd;
            }

            // 6. Kích hoạt Axit loãng lên kim loại trước H đang ngửa
            if (!me.SpellOrTrapPlayedThisTurn)
            {
                var acid = me.Hand.FirstOrDefault(c => c.SourceCardId == 18);
                if (acid is not null)
                {
                    var acidTarget = oppMonsters
                        .Where(m => !m.IsFaceDown && m.Formula is "Mg" or "Fe" or "Al" or "Zn")
                        .OrderBy(m => m.Formula == "Zn" ? 3 : m.Formula == "Al" ? 2 : 1)
                        .FirstOrDefault();
                    if (acidTarget is not null)
                    {
                        return new CommandRequestDto
                        {
                            CommandType = GameCommandType.ActivateSpell,
                            CardInstanceId = acid.InstanceId,
                            TargetCardInstanceId = acidTarget.InstanceId
                        };
                    }
                }
            }

            // 7. Đặt Nguyên tố tối ưu (5 ô sân)
            if (!me.ElementPlayedThisTurn && me.MonsterSlots.Any(s => s.Card is null))
            {
                var maxOppAtk = oppMonsters.Where(m => !m.IsFaceDown).Select(m => m.EffectiveAtk).DefaultIfEmpty(0).Max();
                var elements = me.Hand.Where(c => c.Category == CardCategory.Element).ToList();
                if (elements.Count > 0)
                {
                    var bestEl = elements
                        .OrderByDescending(e =>
                            (e.BaseAtk >= maxOppAtk ? e.BaseAtk * 1.25 : Math.Max(e.BaseAtk, e.BaseDef))
                            + (e.SourceCardId == 2 ? 180 : 0)
                            + (e.SourceCardId == 4 && oppMonsters.Count == 0 ? 260 : 0))
                        .First();
                    var pos = (bestEl.BaseAtk >= maxOppAtk && bestEl.BaseAtk >= 500) || bestEl.BaseAtk > bestEl.BaseDef
                        ? BattlePosition.Attack
                        : BattlePosition.Defense;
                    return new CommandRequestDto
                    {
                        CommandType = GameCommandType.PlayElement,
                        CardInstanceId = bestEl.InstanceId,
                        PreferredPosition = pos
                    };
                }
            }

            // 8. Kích hoạt Oxi (+200 ATK)
            var oxygen = me.MonsterSlots.FirstOrDefault(s => s.Card?.SourceCardId == 2)?.Card;
            if (oxygen is not null)
            {
                var buffTarget = me.MonsterSlots
                    .Where(s => s.Card is not null && s.Card.Category == CardCategory.Element && s.Card.Position == BattlePosition.Attack
                                && !s.Card.ActiveModifiers.Any(m => m.Contains("Oxi")))
                    .Select(s => s.Card!)
                    .OrderByDescending(c => c.EffectiveAtk)
                    .FirstOrDefault();
                if (buffTarget is not null)
                {
                    var alreadyBoostedAny = me.MonsterSlots.Any(s => s.Card?.ActiveModifiers.Any(m => m.Contains("(Oxi)")) == true);
                    if (!alreadyBoostedAny)
                    {
                        return new CommandRequestDto
                        {
                            CommandType = GameCommandType.ActivateCardEffect,
                            CardInstanceId = oxygen.InstanceId,
                            TargetCardInstanceId = buffTarget.InstanceId
                        };
                    }
                }
            }

            // 9. Úp bài bẫy phòng thủ nếu còn trống trong 2 ô Phép/Bẫy
            if (!me.SpellOrTrapPlayedThisTurn && me.SpellTrapSlots.Any(s => s.Card is null))
            {
                var trap = me.Hand.FirstOrDefault(c => c.Category == CardCategory.Trap && c.SourceCardId is 22 or 24 or 23 or 25);
                if (trap is not null)
                {
                    return new CommandRequestDto
                    {
                        CommandType = GameCommandType.SetTrap,
                        CardInstanceId = trap.InstanceId
                    };
                }
            }

            // 10. Đổi thế lá đang Thủ lên Công nếu đủ lực đánh có lợi ở lượt >= 2
            if (view.TurnNumber >= 2)
            {
                var minOppStat = oppMonsters.Select(m => m.IsFaceDown ? 550 : (m.Position == BattlePosition.Attack ? m.EffectiveAtk : m.EffectiveDef)).DefaultIfEmpty(0).Min();
                var flipCard = me.MonsterSlots
                    .Where(s => s.Card is not null && s.Card.Position == BattlePosition.Defense && !s.Card.HasChangedPositionThisTurn && s.Card.EffectiveAtk > minOppStat)
                    .Select(s => s.Card!)
                    .FirstOrDefault();
                if (flipCard is not null)
                    return new CommandRequestDto { CommandType = GameCommandType.ChangePosition, CardInstanceId = flipCard.InstanceId };
            }
        }

        // 11. Chiến đấu heuristic tối ưu hóa sát thương (tối đa 1 lần / lượt)
        if (view.TurnNumber >= 2 && me.AttacksUsedThisTurn < 1)
        {
            var attackers = me.MonsterSlots
                .Where(s => s.Card is not null && s.Card.Position == BattlePosition.Attack && !s.Card.HasAttackedThisTurn && !s.Card.CannotAttackNextTurn)
                .Select(s => s.Card!)
                .OrderByDescending(c => c.EffectiveAtk + (c.SourceCardId == 4 && oppMonsters.Count == 0 ? 300 : 0))
                .ToList();

            foreach (var atk in attackers)
            {
                var isSodium = atk.SourceCardId == 4;
                if (oppMonsters.Count == 0 || (isSodium && oppMonsters.All(m => !m.IsFaceDown && m.SourceCardId == 26)))
                    return new CommandRequestDto { CommandType = GameCommandType.Attack, CardInstanceId = atk.InstanceId };

                var validTargets = oppMonsters.Where(m => !(isSodium && !m.IsFaceDown && m.SourceCardId == 26)).ToList();
                CardInstanceViewDto? bestTarget = null;
                var bestScore = int.MinValue;

                foreach (var target in validTargets)
                {
                    var bonus = (!target.IsFaceDown && atk.SourceCardId == 31 && target.Formula is "Mg" or "Al" or "Zn" or "Fe") ? 200
                        : (!target.IsFaceDown && atk.SourceCardId == 96 && target.Category == CardCategory.Element && target.Position == BattlePosition.Defense) ? 100
                        : 0;
                    var myAtk = atk.EffectiveAtk + bonus;
                    var tStat = target.IsFaceDown ? 500 : (target.Position == BattlePosition.Attack ? target.EffectiveAtk : target.EffectiveDef);
                    var isSecondHitDefense = !target.IsFaceDown && target.Position == BattlePosition.Defense && target.DefenseHitsTaken >= 1;
                    // Luật mới: thẻ tấn công KHÔNG bị hủy sau giao chiến; ATK >= tStat sẽ xóa mục tiêu, lá thủ chịu 1 đòn sẽ biến mất ở đòn thứ 2
                    if (myAtk >= tStat)
                    {
                        var score = (myAtk - tStat) * 2
                            + (target.IsFaceDown ? 350 : Math.Max(target.BaseAtk, target.BaseDef))
                            + (isSecondHitDefense ? 260 : 0);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestTarget = target;
                        }
                    }
                }

                if (bestTarget is not null)
                {
                    return new CommandRequestDto
                    {
                        CommandType = GameCommandType.Attack,
                        CardInstanceId = atk.InstanceId,
                        TargetCardInstanceId = bestTarget.InstanceId
                    };
                }
            }
        }

        return new CommandRequestDto { CommandType = GameCommandType.EndTurn };
    }
}
