# TuTien-VFX-3D — Điện luyện quyền (v002)

Đây là một **thư mục dự án Unity source độc lập** (Assets, Packages, ProjectSettings, scene/build settings), dành cho thử VFX và chuyển động phàm nhân. Không phải module import thủ công của v001, cũng chưa phải sản phẩm game hoàn chỉnh. Owner chốt không cài Editor/đăng nhập trên cloud; đây **chưa được mở/compile/chạy trong Unity**.

## Mở dự án
- Dùng Unity Hub mở thư mục `TuTien-VFX-3D` bằng Unity 6.3 LTS (source ghi 6000.3.0f1; dùng patch tương thích của owner). Source manifest khai báo URP 17.3, uGUI 2.0, Input System 1.14.2; UPM sẽ resolve ở máy owner. Không có package binaries hoặc Library/. Các file settings mà Unity tạo khi mở lần đầu phải được giữ cùng dự án sau review.
- Sau import kiểm Console. Trình setup Editor chỉ hoạt động trong dự án riêng có marker, tạo Renderer/URP Asset và vật liệu template nếu chưa tồn tại và chưa có pipeline được gán; dùng API Unity, không chỉnh pipeline project lạ/không ghi đè. Nếu auto setup chưa chạy, chọn **Tools > TuTien VFX > Set up dedicated project**. Menu **Open Training Arena** mở scene đã có. Nếu scene import có lỗi, menu **Create Additional Arena Scene** tạo scene mới bằng Editor API, không ghi đè; báo lỗi scene cũ để sửa, không coi fallback là pass của scene đó.
- Mở `Assets/Scenes/TrainingArena.unity` và bấm Play. Runtime dựng sân, 4 mục tiêu, rig và UI từ source; scene chứa 1 host. Dùng Game view. Không cần thêm asset hoặc model người.

## Sử dụng
| Điều khiển | Chức năng |
|---|---|
| SINGLES / COMBOS, Q/E | 20 đòn đơn / 8 combo |
| TAB | chọn rối/bù nhìn/bao cát |
| Z SNAP | đặt dummy trước cast tại điểm contact mẫu cho nhiều beat nhất; không kéo dummy trong đòn |
| NEAR/FAR, ← MISS/MISS → | nudge dummy giữ hướng cast để thử trượt/biên |
| WASD khi idle | di chuyển rối, hướng theo mục tiêu |
| Space, R | play/pause, reset |
| Timeline slider, ←/→ | scrub kể cả ngược, step ±1 tick |
| C, H | camera side/rear/high/wide, ẩn/hiện UI để review |
| Quality, layer, damage, seed | chi tiết Low/Mid/High, all/motion/contact/dust/off, số dame, seed mới |
| Export frame take | tạo thư mục Captures/ tên riêng, tối đa 240 frame game-view, fixed camera/tick (Esc hủy). Không upload tự động. |

Damage số nguyên 100–1000 mỗi event/target trúng. Replay cùng seed/tick cho lại số cũ. Đổi seed sinh lượt khác. Dummy đứng yên logic, chỉ có pose flinch; chưa có HP chết/AI/mạng/cân bằng game. Target hit test dùng swept segment từ limb effector và capsule. Vệt chuyển động khi trượt vẫn có; contact flash/damage chỉ khi trúng. Camera lock cố ý trong cast. 1× source timeline = 60t/s, FPS render độc lập. Capture sạch không có HUD/damage; bật HUD khi test số.

## Dùng lại
MartialCatalog.json đóng gói keypose và combo; PoseSolver dùng hai đoạn chi giữ chiều dài. MartialFx tạo ba batch tái sử dụng (motion 3D, contact, dust) + shader và DustMaskAtlas.png 16 frame/4×4/512px kênh alpha, gutter8px, row-major top-left; importer linear/Clamp/no mip. Điểm mạnh: CPU test nhỏ, low/med/high detail. Đây chưa là backend VFX Graph MMO. Sau khi import và nghiệm thu, tách API gameplay và pooled renderer theo tile. Không bao gồm music/SFX/art nhân vật/cuộc đấu thực tế hoặc vũ khí; chỉ motion + hiệu ứng.

Workflow và reviewer offline: [skill tu tiên](../skills/tutien-vfx-3d/SKILL.md), [viewer](../skills/tutien-vfx-3d/scripts/review.html), [quy trình owner](../docs/v002/01-video-workflow.md).

[Biên nhận kiểm chứng và cổng nghiệm thu](../docs/v002/03-receipt.md).
