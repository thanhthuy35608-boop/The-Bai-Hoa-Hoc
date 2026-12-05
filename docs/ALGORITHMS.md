# THIẾT KẾ 4 THUẬT TOÁN CỐT LÕI & CHIẾN LƯỢC AI (`docs/ALGORITHMS.md`)

Tài liệu mô tả giả mã, độ phức tạp `O(·)`, trường hợp biên và ánh xạ **1–1 tới thân hàm thực tế & Unit Test ID** (đạt chuẩn mục `3.3` Checklist Nhóm 2 người: ≥ 2 thuật toán/TV).

---

## Thuật toán #1 (TV1): `SynthesisResolver` — Phân tích Công thức & Tổng hợp Nguyên tử
- **Lớp / Phương thức:** `ChemistryCardGame.Core.Gameplay.SynthesisResolver` → `ParseChemicalFormula`, `IsComplexFormula`, `ValidateAndPlan`, `ExecuteAtomic`.
- **Độ phức tạp:** Thời gian `O(|F| + |M|)` (`|F|` độ dài công thức, `|M|` số lá nguyên liệu ≤ 4); Bộ nhớ `O(|E|)` (số nguyên tố phân biệt + chiều sâu ngoặc).
- **Giả mã chuẩn:**
  ```text
  FUNCTION ParseChemicalFormula(formula):
      norm ← convert Unicode subscripts ₀..₉ to ASCII 0..9
      tokens ← regex([A-Z][a-z]? | "(" | ")" | \d+)
      stack ← [ empty map ]
      FOR each token in tokens:
          IF token == "(": push empty map
          ELSE IF token == ")":
              group ← pop stack; mult ← optional following int (default 1)
              merge group * mult into stack.top
          ELSE IF token is ElementSymbol:
              cnt ← optional following int (default 1)
              stack.top[token] += cnt
      RETURN stack.pop()

  FUNCTION ValidateAndPlan(actor, recipeCode, materialIds, balanceId, rules):
      1. Tìm bản sao compound trong actor.ExtraDeck (lỗi nếu hết bản sao)
      2. Nếu recipe.RequiresHeating == true và !actor.HeatingActiveThisTurn → THROW
      3. Kiểm tra materialIds không trùng, thuộc sân/tay actor, đều là ElementCard
      4. Kiểm tra mỗi nguyên tố trong recipe.RequiredElements xuất hiện đúng 1 lần (thiếu hẳn 1 nguyên tố → THROW, CB-∞ không bù được)
      5. Nếu recipe.IsComplex (distinct >= 3 OR maxSubscript >= 3):
             bắt buộc có đúng 1 BalanceCard (CB-∞) trên tay
         Ngược lại (Đơn giản): CẤM truyền BalanceCard
      6. Kiểm tra có ít nhất 1 ô sân trống (hoặc 1 nguyên liệu hiến tế đến từ sân để giải phóng ô)
      7. CHỈ sau khi 1..6 PASS 100% mới chạy ExecuteAtomic() chuyển nguyên liệu + CB-∞ vào Mộ & đặt Hợp chất lên sân.
  ```
- **Kiểm thử biên:** `UT_TV1_01` (`Ca(OH)₂`, `Al₂(SO₄)₃`), `UT_TV1_02` (H₂O cấm dùng CB-∞ + rollback), `UT_TV1_03` (`Fe₂O₃` thiếu nguyên tố dù có CB-∞), `UT_TV1_04` (`MgO` cần Đun nóng).

---

## Thuật toán #2 (TV1): `CombatResolver` — Giải quyết Chiến đấu & Hiệu ứng Ngữ cảnh
- **Lớp / Phương thức:** `ChemistryCardGame.Core.Gameplay.CombatResolver.ResolveAttack`.
- **Độ phức tạp:** Thời gian `O(S + M)` (`S ≤ 6` ô sân, `M` số modifier đang hoạt động trên lá); Bộ nhớ `O(1)`.
- **Giả mã chuẩn:**
  ```text
  FUNCTION ResolveAttack(attackerOwner, defenderOwner, attackerId, defenderId, turn, rules):
      1. Guard: turn == 1 && !rules.AllowFirstTurnAttack → THROW
      2. Guard: attacker thuộc sân, Position == Attack, !HasAttackedThisTurn, !CannotAttackNextTurn
      3. Nếu defenderId == null (Tấn công trực tiếp):
             Chỉ cho phép khi opponentMonsters == 0 HOẶC (attacker là Natri && đối thủ CHỈ có H₂O)
             totalDmg ← attacker.EffectiveAtk + (isSodium ? 300 : 0)
             defenderOwner.LP.ApplyDamage(totalDmg)
      4. Ngược lại (Tấn công mục tiêu):
             Nếu isSodium && defender == H₂O → THROW (ngoại lệ Natri)
             battleAtk ← attacker.EffectiveAtk + (attacker == HCl && defender ∈ {Mg,Al,Zn,Fe} ? 200 : 0)
             Nếu defender ở thế Công:
                 so battleAtk vs defender.EffectiveAtk (thắng trừ chênh lệch + hủy thua; hòa hủy cả 2, 0 LP)
             Nếu defender ở thế Thủ:
                 defStat ← defender.EffectiveDef(contextualBonus: Fe/CaCO3/Cr)
                 battleAtk > defStat → hủy defender & trừ (battleAtk - defStat) LP đối thủ
                 battleAtk < defStat → trừ (defStat - battleAtk) LP người tấn công (không hủy)
                 battleAtk == defStat → 0 LP, không hủy
      5. Đánh dấu attacker.HasAttackedThisTurn = true (nếu còn sống) → RuleEngine kiểm tra LP <= 0 thắng ngay.
  ```
- **Kiểm thử biên:** `UT_TV1_05`, `UT_TV1_06`, `UT_TV1_07`, `UT_TV1_11`, `UT_TV1_12`.

---

## Thuật toán #3 (TV2): `DeckShuffler` — Xáo bài Fisher–Yates độc lập phía Server
- **Lớp / Phương thức:** `ChemistryCardGame.Core.Decks.DeckShuffler.Shuffle`.
- **Độ phức tạp:** Thời gian `O(N)` (`N = 40` lá Main Deck), Bộ nhớ phụ `O(1)` trên mảng bản sao.
- **Giả mã chuẩn:**
  ```text
  FUNCTION Shuffle(sourceCards, randomProvider):
      result ← copy(sourceCards)
      FOR i FROM result.Count - 1 DOWNTO 1:
          j ← randomProvider.NextInt(0, i + 1)
          SWAP(result[i], result[j])
      ASSERT result.Count == sourceCards.Count
      RETURN result
  ```
- **Đặc điểm bảo mật & kiểm thử:** Trong vận hành thực tiêm `SecureRandomProvider` (`RandomNumberGenerator`); trong Unit Test tiêm `SeededRandomProvider` để kiểm định tất định 100% (`UT_TV2_03`).

---

## Thuật toán #4 (TV2): `MatchmakingEngine` — Ghép trận ưu tiên Rating mở rộng biên theo thời gian
- **Lớp / Phương thức:** `ChemistryCardGame.Core.Rooms.MatchmakingEngine.TryMatchPairs`.
- **Độ phức tạp:** Thời gian `O(Q log Q)` theo số lượng người chờ `Q` (sắp xếp theo Rating + cắt sớm khi `diff > MaxRange`); Bộ nhớ `O(Q)`.
- **Công thức mở rộng biên độ:**
  `AllowedRange(t) = min(MaxRange, BaseRange + ExpandStep * floor((now - enqueuedAt) / ExpandInterval))`
  (Mặc định: `BaseRange = 100`, `+50 MMR` mỗi `10s`, tối đa `600 MMR`).
- **Kiểm thử biên:** `UT_TV2_07` (trùng ticket, hội tụ biên sau 30s), `UT_TV2_08` (hủy tìm không bị race condition ghép nhầm).

---

## Chiến lược AI không gian lận (TV2 — GoF Strategy): `EasyAiStrategy` & `HardAiStrategy`
- Đầu vào duy nhất: `MatchSnapshotDto` đã lọc riêng cho AI (`Opponent.Hand` toàn bộ là `"HIDDEN"`, bài úp ẩn, không có `CorrectOption`).
- `HardAiStrategy` chấm điểm heuristic có chặn vòng lặp tối đa `16 micro-steps` và thời gian phản hồi thực đo **`< 5ms`** (xa dưới ngưỡng `50ms`, kiểm chứng bởi `UT_TV2_11`).
