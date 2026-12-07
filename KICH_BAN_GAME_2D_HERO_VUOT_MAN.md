# KẾ HOẠCH SẢN XUẤT & KỊCH BẢN CHI TIẾT — THIẾT KẾ GAME 2D HERO VƯỢT MÀN (BẢN CHUẨN ĐÃ HIỆU ĐÍNH)
*(Đối chiếu 100% bộ 11 Slide học phần Lập trình Game — GVHD: ThS. Đặng Đại Việt — Đã qua kiểm định Ponytail Review — Mục tiêu: Điểm A tuyệt đối)*

---

## 1. HỒ SƠ ĐỊNH DANH DỰ ÁN & QUY CHUẨN NỘP BÀI (`Yêu cầu BTL kết thúc học phần LTG.pdf`)

- **Trưởng nhóm**: **Nguyễn Thanh Triều**
- **Tên đề tài đăng ký chính thức**: **Thiết kế game 2D Hero vượt màn**
- **Tên phụ đề mỹ thuật (Sub-title trên Poster / Artbook)**: *VIÊM ĐẾ CHUYỂN SINH — FLAME KNIGHT CHRONICLES* *(Tiêu đề chính trên bìa Artbook và màn hình `00_Home` vẫn giữ nguyên đầy đủ: `THIẾT KẾ GAME 2D HERO VƯỢT MÀN`)*.
- **Ngôn ngữ & Engine phát triển**: **100% C# (`MonoBehaviour`)** trên **Unity 6 (`6000.3.22f1`)** — kiến trúc tinh gọn 9 Script, Zero-GC trong vòng lặp `Update/FixedUpdate`, ổn định `60/120 FPS (< 8.33ms)`.
- **Quy chuẩn đặt tên chống lỗi nạp UTF-8 trên Windows phòng máy (Fix #1)**:
  - Thư mục nộp gốc ngoài cùng đặt đúng cú pháp giảng viên yêu cầu: `Nguyễn Thanh Triều_Thiết kế game 2D Hero vượt màn`.
  - Riêng file thực thi xuất từ Unity (`Player Settings -> Product Name`) đặt không dấu ASCII: `Thiet ke game 2D Hero vuot man.exe` (đi kèm `Thiet ke game 2D Hero vuot man_Data/`) để `UnityPlayer.dll` nạp an toàn 100% trên mọi máy Windows trường học chưa bật cờ Unicode UTF-8. Bắt buộc kiểm thử nén/giải nén `.zip` trên một máy Windows khác trước ngày bảo vệ.
- **Cấu trúc thư mục nộp bài & đem theo khi bảo vệ**:
  ```text
  Nguyễn Thanh Triều_Thiết kế game 2D Hero vượt màn/
  ├── 1_File_Lap_Trinh/
  │   ├── Game_Hoan_Thien/
  │   │   ├── Thiet ke game 2D Hero vuot man.exe
  │   │   ├── UnityPlayer.dll
  │   │   ├── Thiet ke game 2D Hero vuot man_Data/
  │   │   └── MonoBleedingEdge/
  │   └── Source_Unity_Project/
  │       ├── Assets/
  │       ├── Packages/
  │       └── ProjectSettings/
  └── 2_File_Bao_Cao_Artbook/
      └── Artbook_Thiet_ke_game_2D_Hero_vuot_man.pdf  (8 trang khổ ngang A4 - kèm bản in màu đóng gáy khi bảo vệ)
  ```

---

## 2. DANH MỤC TÀI NGUYÊN (ASSET PACKS) TINH GỌN & CHUẨN THÔNG SỐ IMPORT (Fix #4, #7)

Mỗi màn chơi dùng **đúng 1 gói gạch chủ đạo** để đồng nhất ánh sáng/viền đen và không tốn công cắt ghép thừa; thông số Import được hiệu chỉnh riêng cho Pixel Art và UI vẽ tay HD:

| Hạng mục | Tên bộ Asset | Nguồn tải / Vị trí (100% Free) | Chuẩn Import Unity 6 (`PPU` & `Filter`) | Chi tiết sử dụng trong Game |
| :--- | :--- | :--- | :--- | :--- |
| **Hero (Nhân vật chính)** | **Elementals: Fire Knight** *(chierit)* | https://chierit.itch.io/elementals-fire-knight | `Point (no filter)` \| `Compression: None` \| **`PPU = 32`** | Khung `288x128 px` (nhân vật cao `~44 px`). Dùng các clip cốt lõi: `idle`, `run`, `jump`, `air_atk`, `roll`, `1_atk`, `2_atk`, `3_atk`, `sp_atk` *(dự phòng: nếu gói tải free rút gọn `sp_atk` thì dùng `3_atk` phóng vệt lửa `1.5x`)*, `take_hit`, `death`. |
| **Quái vật (3 chủng tộc)** | **Monsters Creatures Fantasy** *(LuizMelo)* | https://luizmelo.itch.io/monsters-creatures-fantasy | `Point (no filter)` \| `Compression: None` \| **`PPU = 32`** | Cao `~35-39 px` (khớp tỷ lệ 1:1 với Hero): **Mushroom** (bắn bào tử `Projectile_sprite`), **Goblin** (ném bom hẹn giờ `Bomb_sprite` 19 frames), **Flying Eye** (quái bay bắn tia ma nhãn `Projectile_sprite`). |
| **Boss Cuối (Màn 3)** | **Skeleton Sovereign** *(Trích xuất từ bộ Monsters Creatures Fantasy)* | https://luizmelo.itch.io/monsters-creatures-fantasy | `Point (no filter)` \| `Compression: None` \| **`PPU = 32`**, `Scale = 2.0x` | Nhân vật **Skeleton** phóng đại `2.0x` (cao `~78 px`), phủ hiệu ứng Hắc Hỏa Đỏ Tím. Bộ chiêu: chém cự kiếm `Attack1/2`, **dựng khiên bất tử `Shield`**, và **phóng kiếm xoay `Attack3 + Sword_sprite`**. |
| **Map Màn 1 (Rừng Dị Giới)** | **Legacy-Fantasy - High Forest 2.3** | Có sẵn trên máy tại `d:\Workspace\LapTrinhGame\Legacy-Fantasy - High Forest 2.0` | `Point (no filter)` \| `Compression: None` \| **`PPU = 16`** | Sẵn sàng 100% không cần tải thêm: Gạch rừng rêu phong `16x16` (`1 tile = 1 ô Grid`), cây cổ thụ, đá cổ và Parallax nhiều lớp. |
| **Map Màn 2 (Địa Đạo Ngầm)** | **Free Cave Platformer with Parallax** *(MasTho0128)* | https://mastho0128.itch.io/free-cave-platformer-pixel-assets-pack-with-parallax | `Point (no filter)` \| `Compression: None` \| **`PPU = 16`** *(hoặc khớp cỡ ô gạch gốc = 1 unit)* | Hang động thạch nhũ xanh thẫm đồng bộ một tác giả, có sẵn nền Parallax, cầu vực thẳm và bệ đá cao cho Goblin ném bom. |
| **Map Màn 3 (Thành Trì Ma Vương)** | **Free Medieval & Dungeon Asset Bundle** *(PulsarCP)* | https://pulsarcp.itch.io/free-medieval-dungeon-pixel-art-asset-bundle | `Point (no filter)` \| `Compression: None` \| **`PPU = 16`** *(hoặc khớp cỡ ô gạch gốc = 1 unit)* | Lâu đài đá Gothic 16-bit sắc nét (đã loại bỏ gói 8-bit lệch tông), cột đá lớn, đuốc lửa và Đấu Trường Khóa Cổng đánh Boss. |
| **UI / HUD / MenuBoard** | **FREE Fantasy HUD Sampler - RPG UI Pieces** *(Antahonist)* | https://antahonist.itch.io/free-fantasy-hud-sampler-rpg-ui-pieces | **`Filter Mode: Bilinear`** \| `Compression: None` \| `UI Sprite` | UI vẽ tay HD nên giữ `Bilinear` để viền mượt không răng cưa: Khung `Avatar Mask`, Thanh Máu đỏ & Hỏa Nộ cam (`Filled`), bảng `MenuBoard` (`Tiled`) và nút bấm (`Sprite Swap`). |
| **Nhạc nền (BGM Anime)** | **Anime OST Pack 1 (Orchestral)** *(TheCodeGriffin)* + **RPG Audio Pack Free** *(GegX)* | https://thecodegriffin.itch.io/anime-ost-pack-1-orchestral-music-for-games-creators <br> https://geg-x.itch.io/rpg-audio-pack | `Load Type: Streaming` \| `Loop = true` | Giao hưởng Anime hào hùng cho `00_Home`, track phiêu lưu cho Màn 1, track hang ngầm dồn dập cho Màn 2, và Orchestral Boss Battle cho Màn 3. |
| **Hiệu ứng âm thanh (SFX)** | **100 RPG Fantasy SFX (.WAV)** *(Erwin's Studio)* + **RPG Essentials SFX** *(Leohpaz)* | https://erwins-studio.itch.io/100-rpg-fantasy-sound-effect-pack-sfx <br> https://leohpaz.itch.io/rpg-essentials-sfx | `Decompress On Load` (phát tức thì 0 độ trễ) | Tiếng kiếm lửa (`playerAtk`), đại chiêu nổ lửa (`sp_atk`), tiếng kiếm dội khiên sắt Boss, tiếng bom Goblin nổ không gian 3D, bước chân, nhặt Ấn Ký & click UI. |

---

## 3. KỊCH BẢN CỐT TRUYỆN ANIME FANTASY CHUYỂN SINH (ISEKAI STORYLINE)

### 3.1. Mở đầu (Prologue — Khung truyện chữ chạy ngắn gọn khi bắt đầu trò chơi)
Đêm mưa bão cuối kỳ, **Triều** — một sinh viên thức trắng đêm lập trình game — gục xuống bàn phím đúng khoảnh khắc tia sét dị giới giáng xuyên cửa sổ. Khi mở mắt lần nữa, trước mặt cậu là bầu trời hai mặt trăng của lục địa kiếm và ma thuật **Ignisvar**.

Giọng nói của Nữ Thần Lửa vang lên: Lục địa Ignisvar vừa thất thủ trước **Quân Đoàn Hắc Cốt** do Vệ Vương Bất Tử **Malakor** thống lĩnh. Linh hồn cậu đã chuyển sinh vào thân xác **Kael — Hỏa Long Kỵ Sĩ cuối cùng**, nắm giữ thanh **Thánh Kiếm Viêm Đế**. Để khôi phục Phong Ấn Không Gian trở về thế giới thực, Kael buộc phải vượt qua 3 tầng lãnh địa tử thần, thu hồi đủ **9 Mảnh Ấn Ký Viêm Hồn** và trảm sát Malakor!

### 3.2. Kịch bản chi tiết 3 Hồi — 3 Màn Chơi (`Scene 1 -> Scene 3`)

#### HỒI 1 — MÀN 1: KHU RỪNG CHUYỂN SINH (`01_Stage1_RebirthForest`)
- **Không khí & Bối cảnh**: Rừng cổ thụ dị giới lúc bình minh, nắng xuyên qua lớp tán cây tiền cảnh (`Foreground Sorting Layer: 20`), phế tích đá phủ rêu xanh.
- **Nhịp độ & Thử thách**:
  1. *Khu vực Khởi nguyên (0m – 15m)*: Biển chỉ dẫn gỗ trong màn chơi (`World Space UI`) hướng dẫn di chuyển, nhảy đôi vượt khe suối và tung **Tam Liên Hỏa Kiếm (`1_atk -> 2_atk -> 3_atk`)**.
  2. *Thung lũng Bào Tử (15m – 35m)*: Đụng độ đàn **Nấm Độc Dị Giới (`Mushroom`)**. Khi Kael tiến vào khung hình (`OnBecameVisible`), Nấm Độc thức giấc lao tới hoặc bắn đạn bào tử tím (`Instantiate Projectile_sprite`). Người chơi làm quen nhảy chém không trung (`air_atk`) và Lăn Lửa (`roll`) xuyên qua đạn.
  3. *Trạm gác Yêu Tinh (35m – 55m)*: Tận dụng bệ phóng ma pháp bật lên tầng cây cao thu thập đủ **3/3 Ấn Ký Viêm Hồn**, hạ toán **Goblin Trinh Sát** canh cổng để bước vào **Cổng Không Gian Cổ Ngữ (`StagePortal`)**.

#### HỒI 2 — MÀN 2: ĐỊA ĐẠO YÊU TINH & MỎ ĐÁ HẮC ÁM (`02_Stage2_AbyssalCavern`)
- **Không khí & Bối cảnh**: Hang động thạch nhũ sâu dưới lòng đất, ánh tinh thể lam phản chiếu trên vách đá tối và những cây cầu gỗ bắc ngang vực thẳm.
- **Nhịp độ & Thử thách**:
  1. *Hành lang Pháo Kích*: Trên các gờ đá cao, **Goblin Công Binh** liên tục châm ngòi ném **Bom Hắc Hỏa (`Bomb_sprite` 19 frames)** xuống lối đi. Tiếng ngòi xèo xèo và tiếng bom nổ phát qua **`Audio Source 3D` (`Spatial Blend = 1`)** to dần theo khoảng cách, buộc Kael canh nhịp **Lăn Lửa (`roll`)** bất tử để lách qua vụ nổ.
  2. *Vực Thẳm Ma Nhãn*: Giữa chuỗi bệ nhảy trên không, đàn **Ma Nhãn Bay (`Flying Eye`)** lượn tuần tra và bắn tia ma nhãn. Kael dùng `air_atk` chém hạ quái bay ngay giữa cú nhảy đôi.
  3. *Phá Chốt Canh Ngầm*: Khám phá các ngách hang ẩn để gom đủ **3/3 Ấn Ký Viêm Hồn** (có bình **Thánh Dược Hồi Máu `+25 HP`** đặt trước chốt canh cuối) và mở cổng tiến lên tòa tháp Ma Vương.

#### HỒI 3 — MÀN 3: THÀNH TRÌ HẮC CỐT & QUYẾT CHIẾN MA VƯƠNG (`03_Stage3_BoneCitadel`)
- **Không khí & Bối cảnh**: Đại sảnh Lâu đài Gothic dưới ánh trăng máu, cột đá cao vút và đuốc lửa tím cháy bập bùng trên nền nhạc giao hưởng Anime dồn dập.
- **Nhịp độ & Thử thách**:
  1. *Đường dẫn Tiền sảnh*: Chém tan đội Cận vệ Xương nhỏ để tích đầy thanh **Hỏa Nộ (`100 Mana`)** và nhặt bình Thánh Dược hồi đầy máu trước cửa đấu trường.
  2. *Đấu Trường Khóa Cổng — BOSS: HẮC CỐT MA VƯƠNG MALAKOR (`350 HP`)*:
     - Cổng sắt hai đầu khóa chặt, thanh máu Boss (`World Space Canvas`) hiện lên trên đầu Malakor (`Scale 2.0x`).
     - **Giai đoạn 1 — Cốt Khiên Bất Hoại (`100% -> 50% HP`)**: Malakor áp sát bổ cự kiếm (`Attack1`, `Attack2` gây `25 DMG`). Sau mỗi 2 nhịp chém, hắn chuyển sang **Dựng Khiên (`Shield`)** chặn toàn bộ đòn chém thường từ phía trước (`0 DMG` kèm tiếng kim loại dội lại). **Cách phá giải**: Kael dùng `roll` lăn xuyên ra sau lưng Boss chém vào điểm mù, HOẶC tung tuyệt kỹ **Viêm Đế Phần Thiên (`sp_atk`, tốn `50 Hỏa Nộ`)** đập vỡ khiên làm Boss choáng `2.0 giây`!
     - **Giai đoạn 2 — Vạn Kiếm Quy Tông (`Dưới 50% HP`)**: Cơ thể Malakor bốc hỏa khí đỏ rực, tốc độ tăng `1.35x`, tung `Attack3` **`Instantiate` Kiếm Xoay Ma Thuật (`Sword_sprite`)** bay ngang sát mặt sàn (buộc nhảy vượt qua) kết hợp triệu hồi **2 Ma Nhãn (`Flying Eye`)** bắn ép góc.
     - **Kết cục (Ending)**: Đòn kết liễu hạ Malakor kích hoạt quay chậm **Slow-Motion `0.25x` trong `0.8 giây` theo thời gian thực (`WaitForSecondsRealtime`)**, trả `Time.timeScale = 1f`, mở bảng **CHIẾN THẮNG (VICTORY)** và lưu kỷ lục `HighScore`!

---

## 4. CƠ CHẾ CHIẾN ĐẤU TINH GỌN & MA TRẬN KỸ THUẬT C# ĐẠT ĐIỂM A

### 4.1. Bộ điều khiển Hero `Fire Knight` (Tinh gọn 5 hành động cốt lõi, không trùng lặp trạng thái — Fix #8, #9)
| Phím bấm | Hành động | Animation Clip | Chi tiết kỹ thuật & Game Feel |
| :--- | :--- | :--- | :--- |
| `A / D` hoặc `← / →` | Chạy ngang | `run` (`idle` khi dừng) | Đảo `transform.localScale.x` (`1` / `-1`) để cả hình ảnh lẫn vùng chém `AtkRange` tự lật theo mặt nhân vật. |
| `W` hoặc `Space` | Nhảy / Nhảy đôi | `jump` | Hỗ trợ `Coyote Time (0.12s)` chống hụt phím mép vực + 1 lần `Double Jump` trên không. |
| `J` hoặc `Chuột Trái` (Đất / Không) | Tam Liên Hỏa Kiếm / Không Trung Trảm | `1_atk -> 2_atk -> 3_atk` (Đất) \| `air_atk` (Không) | Chuỗi 3 đòn dưới đất (`20 -> 25 -> 40 DMG`) hoặc chém vòng lửa khi đang nhảy (`25 DMG`); mỗi nhát trúng hồi `+15 Hỏa Nộ`. |
| `K` hoặc `Left Shift` | Lăn Lửa Bất Tử | `roll` | Vọt `9 units` trong `0.25s`, bật cờ `isInvulnerable = true` lướt xuyên bom/đạn và lách ra sau lưng khiên của Boss *(đã bỏ phím Đỡ Khiên thừa để sơ đồ FSM mượt tuyệt đối)*. |
| `U` hoặc `Chuột Phải` | **Tuyệt Kỹ: Viêm Đế Phần Thiên** | `sp_atk` | Tốn `50 Hỏa Nộ`: Giáng đại kiếm lửa diện rộng (`75 DMG`), **phá vỡ trạng thái `Shield` của Boss** + rung nhẹ Camera (`TriggerShake`). |
| `ESC` \| `LeftShift + F1/F2/F3` | Tạm dừng \| Phím tắt Bảo vệ an toàn | — | `ESC` bật/tắt `PauseBoard`; giữ `LeftShift` kèm `F1/F2/F3` chống bấm nhầm khi thuyết trình, tự trả `Time.timeScale = 1f` + hồi đầy máu rồi nhảy thẳng tới Màn 1 / Màn 2 / Phòng Boss Màn 3. |

### 4.2. Ánh xạ 100% Slide bài giảng của ThS. Đặng Đại Việt sang C# không lỗ hổng (Fix #2, #3, #5, #6)
1. **Chương 2 (Tilemap & Sorting Layer)**:
   - `Grid` chia 4 lớp: `TM_Background (Order -10)`, `TM_Ground (Order 0)`, `TM_Decor (Order 5)`, `TM_Foreground (Order 20)`.
   - Chỉ `TM_Ground` gắn `TilemapCollider2D` (`MergeByComposite`) + `CompositeCollider2D` + `Rigidbody2D (Static)`.
2. **Chương 3 (Animation & Animator FSM)**:
   - `Player` (Parent vật lý) chứa con `PlayerImage` (`SpriteRenderer` + `Animator`).
   - Đủ **4 kiểu Parameters**: `Bool` (`isRunning`, `isGrounded`), `Float` (`yVelocity`), `Int` (`comboStep`), `Trigger` (`atkTrigger`, `spAtkTrigger`, `rollTrigger`, `hitTrigger`, `dieTrigger`). Tắt `Loop Time` ở `death.anim`.
3. **Chương 4 (Rigidbody2D & 5 Phạm vi Biến trong C#)**:
   - `Graph / Object Scope` -> Biến cục bộ & `[SerializeField]` trong `FireKnightController.cs`.
   - `Scene Scope` -> `StagePortal.Instance.CollectedRunes` (`0/3` Ấn Ký của riêng màn đang chơi + mở cổng qua màn).
   - `App Scope` -> `GameSession.Instance` (`DontDestroyOnLoad` giữ `PlayerHealth`, `PlayerMana`, `CurrentScore` xuyên suốt Màn 1 -> Màn 3).
   - `Saved Scope` -> `PlayerPrefs` tích hợp trực tiếp trong `GameSession.cs` lưu vĩnh viễn `HighScore` và `UnlockedStage`.
4. **Chương 5.1 & 5.2 (Vật lý Quái, `Time.deltaTime`, `OnBecameVisible/Invisible`, `Prefabs & Instantiate`)**:
   - **Đảm bảo `OnBecameVisible()` luôn nổ (Fix #5)**: Quái (`Mushroom`, `Goblin`, `Flying Eye`) và `Boss Malakor` đặt `SpriteRenderer + Animator + Rigidbody2D + Collider2D + Script AI` trên **cùng 1 GameObject duy nhất** (kèm kiểm tra khoảng cách tới `Player < 14f` để Camera cửa sổ Scene View không kích hoạt nhầm).
   - **Phân tách chuyển động chống xuyên tường (Fix #6)**: Dùng `transform.Translate(dir * speed * Time.deltaTime)` cho đạn bay `Projectile2D.cs` và quái bay `Flying Eye`; dùng `rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y)` cho quái đi bộ `Mushroom`, `Goblin` và `Boss Malakor` để chịu lực đẩy lùi `Knockback` mượt mà, không xuyên vách đá đấu trường.
   - Đạn bào tử, Bom Goblin (`19 frames`), Tia ma nhãn và Kiếm xoay Boss đều đóng gói `Prefab`, sinh bằng `Instantiate` và tự hủy qua `OnBecameInvisible()` + `Destroy(gameObject, 4f)`.
5. **Chương 6.1, 6.2 & 6.3 (UI Antahonist, Cô lập Trigger Kiếm, Chống kẹt `PlayerDead` & `Time.timeScale`)**:
   - **Cô lập Trigger Cha - Con (Chương 6.2 trang 13-15)**: Child `AtkRange` (dưới `PlayerImage`, Tag `PlayerWeapon`) gắn `WeaponHitbox.cs` + `BoxCollider2D (IsTrigger = true)` + **`Rigidbody2D (Body Type = Kinematic, Freeze Position X/Y & Freeze Rotation Z)`**. Keyframe trong Animation bật/tắt `BoxCollider2D.enabled` đúng frame lửa bùng.
   - **Chuỗi `PlayerDead` & `Play Again` an toàn tuyệt đối (Fix #2)**: Khi `PlayerHealth <= 0` -> `rb.linearVelocity = Vector2.zero` -> `anim.SetTrigger("dieTrigger")` -> `UIManager.UpdateHealthBar(0)` -> `playerCollider.enabled = false` -> `rb.gravityScale = 0f` -> `this.enabled = false` -> gọi sang **`UIManager.Instance.ShowGameOverDelayed(1.0f)`** (chạy Coroutine trên Canvas nên không bao giờ đứt quãng). Khi bấm `Play Again` hoặc `Home`, `UIManager` luôn gọi **`GameSession.ResetRun()`** hồi `PlayerHealth = 100` trước khi `LoadScene` để không bị chết lặp.
   - **Quản lý `Time.timeScale` không treo game (Fix #3)**: Mọi hàm chuyển Scene luôn đặt `Time.timeScale = 1f` ở dòng đầu tiên; mọi hiệu ứng `Hitstop (0.05s)`, `Slow-Motion kết liễu Boss (0.25x)` và chờ mở bảng `GameOver` đều dùng `WaitForSecondsRealtime`.
   - **Đủ 2 chế độ Canvas**: `Screen Space - Overlay` (`Scale With Screen Size 1920x1080`) cho HUD chính & `MenuBoard` (`Tiled + Layout Group + Sprite Swap`), và `World Space` cho thanh máu trên đầu Boss Malakor.
6. **Chương 7 (Audio 2D, Animation Event & Audio 3D)**:
   - `Background Music`: `AudioSource` (`Spatial Blend = 0 [2D]`, `Loop = true`).
   - `Animation Event`: `CharacterAudioEvents.cs` trên `PlayerImage` bắt Event `OnAnimAttackSFX()` / `OnAnimStepSFX()` gọi `PlayOneShot`.
   - `Audio 3D`: Vụ nổ Bom Goblin và tiếng gầm/chém của Boss Malakor đặt `Spatial Blend = 1 (3D)`, `Min Distance = 2`, `Max Distance = 15`.
7. **Chương 8 (Xuất bản Game `.exe`)**:
   - `Build Profiles` (`Scene List`): `0: 00_Home`, `1: 01_Stage1_RebirthForest`, `2: 02_Stage2_AbyssalCavern`, `3: 03_Stage3_BoneCitadel`.
   - `Player Settings`: `Company Name = Nguyen Thanh Trieu Team`, `Product Name = Thiet ke game 2D Hero vuot man`, `Version = 1.0`, Custom Icon thanh kiếm lửa, Custom Cursor găng sắt RPG, tắt `Development Build`.

### 4.3. Kiến trúc 9 Script C# đồng nhất 100% (Fix #8 — Không file ma, không chia cắt dư thừa)
```text
Assets/Scripts/
├── Core/
│   ├── GameSession.cs           // App Scope (HP, Mana, Score xuyên màn) + Saved Scope (PlayerPrefs) + ResetRun()
│   ├── StagePortal.cs           // Scene Scope (Gắn thẳng lên Cổng Đá: đếm 3/3 Ấn Ký qua màn + LeftShift + F1/F2/F3)
│   └── CameraFollow2D.cs        // SmoothDamp bám Hero + TriggerShake() + Hitstop/SlowMo bằng Realtime
├── Player/
│   ├── FireKnightController.cs  // Hợp nhất Di chuyển, Double Jump, Roll bất tử, Combo 1-2-3, Air_Atk, SP_Atk, PlayerDead
│   ├── WeaponHitbox.cs          // Gắn trên AtkRange (cùng RB2D Kinematic) trừ máu quái + cộng Hỏa Nộ + Knockback
│   └── CharacterAudioEvents.cs  // Gắn trên PlayerImage nhận Animation Event phát PlayOneShot chuẩn frame
├── Enemies/
│   ├── MonsterAI.cs             // Gắn cùng cấp SpriteRenderer cho Mushroom, Goblin, Flying Eye & Boss Malakor (2 Phase)
│   └── Projectile2D.cs          // Đạn bào tử, Bom Goblin 19-frame (Audio 3D), Kiếm xoay Boss (OnBecameInvisible + Destroy 4s)
└── UI/
    └── UIManager.cs             // Filled Bars, ShowGameOverDelayed(1f), Reset Time.timeScale = 1f & LoadScene
```

---

## 5. BỐ CỤC ARTBOOK BÁO CÁO (ĐÚNG 8 TRANG — KHỔ NGANG A4 IN MÀU)
*(Dưới 10 trang, khổ ngang A4 `297 x 210 mm`, đem theo bản in màu đóng gáy khi bảo vệ)*

- **Trang 1 — Bìa Chính (Front Cover Key Art)**: Tranh toàn khung Hỏa Long Kỵ Sĩ Kael bung kiếm lửa đối đầu Hắc Cốt Ma Vương Malakor. Tiêu đề chính: **THIẾT KẾ GAME 2D HERO VƯỢT MÀN** *(Sub-title: Viêm Đế Chuyển Sinh)* — GVHD: ThS. Đặng Đại Việt — Trưởng nhóm: **Nguyễn Thanh Triều**.
- **Trang 2 — Hồ sơ Đội ngũ & Phân công Nhiệm vụ**: Khung thẻ RPG trình bày **Họ và tên, Lớp, Mã SV** của **Nguyễn Thanh Triều** và các thành viên, kèm bảng phân công công việc & tỷ lệ đóng góp.
- **Trang 3 — Thế giới Ignisvar & Kịch bản Chuyển sinh**: Tóm tắt cốt truyện Isekai 3 hồi (Rừng Chuyển Sinh -> Địa Đạo Yêu Tinh -> Thành Trì Hắc Cốt) và sơ đồ vòng lặp Gameplay.
- **Trang 4 — Hồ sơ Anh hùng: Hỏa Long Kỵ Sĩ Kael**: Dải Sprite Sheet của `Elementals: Fire Knight`, bảng màu, sơ đồ điều khiển 5 kỹ năng tốc độ cao và sơ đồ cô lập Hitbox `AtkRange`.
- **Trang 5 — Sách Quái vật & Hắc Cốt Ma Vương Malakor**: Thẻ chỉ số & hành vi của `Mushroom`, `Goblin` (chuỗi 19 frame bom nổ), `Flying Eye` và sơ đồ chiến thuật phá khiên 2 Phase của Boss `Malakor`.
- **Trang 6 — Kiến trúc 3 Màn chơi & 4 Lớp Chiều sâu Tilemap**: Bản đồ ngang 3 màn chơi đồng bộ 3 hệ màu môi trường và mặt cắt kỹ thuật 4 tầng `Sorting Layer`.
- **Trang 7 — Giao diện RPG HUD & Không gian Âm thanh 3D**: Giải phẫu cụm `Avatar Mask + Filled Health/Mana Bar`, bảng `MenuBoard` (`Tiled + Sprite Swap`) từ bộ Antahonist, thanh máu `World Space` của Boss và bán kính `Audio 3D`.
- **Trang 8 — Ấn phẩm Quảng cáo & Bìa Sau**: Poster quảng cáo Anime phát hành game, Mockup trang cửa hàng Steam & màn hình trải nghiệm thực tế cho **Thiết kế game 2D Hero vượt màn**.
