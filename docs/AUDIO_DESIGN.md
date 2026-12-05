# KHẢO SÁT ÂM THANH GAME THẺ BÀI & THIẾT KẾ AUDIO ENGINE (`docs/AUDIO_DESIGN.md`)

## 1. Khảo sát Hệ thống Âm thanh các Game Thẻ bài Chiến thuật Tiêu biểu

| Tựa game tham khảo | Cơ chế âm thanh đặc trưng | Mục tiêu trải nghiệm người chơi (Game Feel) | Ứng dụng vào *Đấu Trí Thẻ Bài Hóa Học* |
|---|---|---|---|
| **Yu-Gi-Oh! Master Duel** | • **Đồng hồ trừ LP (`LP Counter Ticking`):** chuỗi xung số dồn dập giảm cao độ kèm cú chốt.<br>• **Trap Sting:** hợp âm tổng hợp sắc bén khi lật Bẫy.<br>• **Fusion Riser:** âm quét tăng cao độ + bùng nổ khi triệu hồi quái thú đặc biệt.<br>• **Audio Ducking:** hạ nhạc nền khi tung đòn kết liễu. | Tăng kịch tính từng điểm sát thương, làm rõ thời điểm phản đòn và tạo cảm giác uy lực khi tổng hợp hợp chất. | Cài đặt `playLpDrain(damage)` đồng bộ bộ đếm LP chạy mượt + popup `-XXX LP` + rung khung HUD; `trapTrigger` cho `Trung hòa`/`Kết tủa`; `synthesize` kiểu Fusion riser; ducking BGM khi `victory`/`defeat`. |
| **Hearthstone** | • **Tactile Card Illusion:** tiếng sột soạt giấy khi rê/rút bài (`paper rustle`), tiếng đập chắc tay (`wooden/table thud`) khi đặt xuống sân.<br>• **Rope Urgency Tick:** tiếng tích tắc áp lực khi sắp hết giờ lượt. | Tạo cảm giác "cầm nắm vật lý" cho lá bài số và báo hiệu thị giác-thính giác khi sắp hết thời gian. | Cài đặt `cardHover` (bandpass noise 40ms có throttle), `cardSelect`, `cardDraw`, `cardPlace` (sub-bass thud + lab chime), `timerTick` khi còn `<= 10s` lượt / `<= 5s` câu Thử Thách. |
| **Slay the Spire** | • **Sonic Palette theo loại thẻ:** tách bạch âm thanh của Đòn đánh (sắc/trầm), Kỹ năng/Phòng thủ (kim loại/chime), và Hiệu ứng đặc biệt. | Giúp người chơi nhận diện tức thì loại hành động xảy ra (kể cả khi đối thủ/AI ra bài) mà không cần đọc log. | Tách âm thanh riêng theo hóa học & loại thẻ: `acidSizzle` (xèo sủi bọt cho `Axit loãng`), `electrolysisZap` (phóng điện cho `Điện phân`), `spellCast`, `positionChange`, `cardDestroy`. |

---

## 2. Danh mục 22 Hiệu ứng Âm thanh (SFX) & Nhạc nền (`audioService.ts`)

Toàn bộ âm thanh được tổng hợp thời gian thực bằng **Web Audio API** (0 file MP3 ngoài, độ trễ 0ms, lưu bền vững cài đặt BGM/SFX vào `localStorage` & SQLite `PlayerProfile`):

1. **Tương tác thẻ bài:** `cardHover`, `cardSelect`, `cardDraw`, `cardPlace`, `positionChange`.
2. **Phép, Bẫy & Phản ứng hóa học:** `trapSet`, `trapTrigger`, `spellCast`, `acidSizzle` (`Axit loãng`), `electrolysisZap` (`Điện phân`), `synthesize` (Tổng hợp Hợp chất).
3. **Chiến đấu & Điểm gốc LP:** `attack`, `cardDestroy`, `lpDrain` (chạy đồng bộ rolling LP counter & rung HUD), `lpHeal` (hồi LP lấp lánh + popup `+XXX LP`), cảnh báo nhịp tim hình ảnh khi `LP <= 1.000`.
4. **Nhịp độ trận & Thử Thách 20s:** `turnStart`, `timerTick`, `challengeOpen`, `challengeCorrect`, `challengeWrong`, `victory`, `defeat`, cùng **bảng nghe thử SFX trực tiếp** trong `SettingsPauseModal`.
