# Nguồn âm thanh

**Toàn bộ âm thanh trong game (hiệu ứng `Sfx/` và nhạc nền `Music/`) đều được tạo bằng AI.**

Mọi file trong `Sfx/` đã được chuẩn hoá trước khi đưa vào: gộp về mono, cắt đoạn im lặng ở cuối, chỉnh độ to
(nhóm chạm khoảng -20 dB, nhóm phản hồi -19 dB, khoảnh khắc lớn -16 dB, đỉnh không quá -1 dBFS).
Import settings do `Scripts/Editor/AudioImportRules.cs` đặt tự động.

| File | Sfx | Nguồn gốc |
|---|---|---|
| click.wav | Click | Tạo bằng AI |
| chip_pick.wav | Chip | Tạo bằng AI |
| tool_switch.wav | Tool | Tạo bằng AI |
| mark_pencil_1..4.wav | Mark | Tạo bằng AI, cắt 4 nét 0,24–0,30 s |
| unmark.wav | Unmark | Tạo bằng AI |
| character_place.wav | Place | Tạo bằng AI |
| mark_wrong.wav | Wrong | Tạo bằng AI |
| use_hint.wav | Hint | Tạo bằng AI |
| board_enter.wav | Board | Tạo bằng AI |
| case_open.wav | CaseOpen | Tạo bằng AI |
| hard_case.wav | HardCase | Tạo bằng AI |
| win_1.wav, win_2.wav | Win | Tạo bằng AI |
| fail.wav | Fail | Tạo bằng AI |
| popup_open.wav | PopupOpen | Tạo bằng AI |
| popup_close.wav | PopupClose | Tạo bằng AI |
| reward.wav | Reward | Tạo bằng AI |
| reward_land.wav | RewardLand | Tạo bằng AI |
| gift_open.wav | Gift | Tạo bằng AI |
| purchase.wav | Purchase | Tạo bằng AI |
| unlock.wav | Unlock | Tạo bằng AI |
| new_chapter.wav | NewChapter | Tạo bằng AI |
| streak_up.wav | Streak | Tạo bằng AI |
| Music/bgm_placeholder.ogg | nhạc nền | Tạo bằng AI (giữ chỗ) |
