# Thiết Kế Game 2D Hero Vượt Màn (*Viêm Đế Chuyển Sinh — Flame Knight Chronicles*)

Game hành động đi cảnh 2D (Action Platformer) xây dựng bằng **Unity 6 (`6000.3.22f1` — URP 2D)** và **100% C# (`MonoBehaviour`)**.

## Yêu cầu mở project & test
- **Unity Version**: `6000.3.22f1` (URP 2D + New Input System `1.20.0`).
- Mở thư mục gốc repo bằng Unity Hub / Unity Editor.
- Mở scene `Assets/Scenes/00_Home.unity` và nhấn **Play** (hoặc dùng Build Profiles / Build Settings gồm đủ 4 scene `00_Home` → `03_Stage3_BoneCitadel`).
- *Lưu ý nếu máy bạn không cài công cụ CLI `com.unity.pipeline`*: nếu Package Manager báo thiếu `com.unity.pipeline` khi mở lần đầu, bạn có thể xóa dòng `"com.unity.pipeline": "1.0.1"` trong `Packages/manifest.json` — game không phụ thuộc gói này lúc chạy.

## Hệ thống Scene
1. `Assets/Scenes/00_Home.unity` — Màn hình chính, Cốt truyện & Điều khiển, New Game / Continue / Quit.
2. `Assets/Scenes/01_Stage1_RebirthForest.unity` — Rừng Phục Sinh (Mushroom, Goblin, LaunchPad, 3 Fire Runes).
3. `Assets/Scenes/02_Stage2_AbyssalCavern.unity` — Hang Động Vực Sâu (Goblin, FlyingEye, vực sâu).
4. `Assets/Scenes/03_Stage3_BoneCitadel.unity` — Thành Xương Cốt & Đấu trường Boss Malakor (2 pha, Shield Breaker).

## Điều khiển trong game
- **Di chuyển**: `A` / `D` hoặc mũi tên Trái / Phải
- **Nhảy đôi (Double Jump)**: `W` / `Space` / mũi tên Lên
- **Tam Liên Kiếm & Chém trên không**: `J` hoặc Chuột trái
- **Lướt né bất tử (Roll / Dash)**: `K` hoặc `Left Shift`
- **Tuyệt kỹ Viêm Đế Phần Thiên (tốn 50 Fire Mana, phá khiên Boss)**: `U` hoặc Chuột phải
- **Tạm dừng**: `ESC`
- **Phím tắt test nhanh màn chơi** *(giữ `Left Shift`)*: `Shift + F1` (Stage 1), `Shift + F2` (Stage 2), `Shift + F3` (Stage 3 / dịch chuyển vào phòng Boss khi đang ở Stage 3).

## Cấu trúc 9 C# Scripts (`Assets/Scripts/`)
- `Core/`: `GameSession.cs`, `StagePortal.cs`, `CameraFollow2D.cs`
- `Player/`: `FireKnightController.cs`, `WeaponHitbox.cs`, `CharacterAudioEvents.cs`
- `Enemies/`: `MonsterAI.cs`, `Projectile2D.cs`
- `UI/`: `UIManager.cs`
