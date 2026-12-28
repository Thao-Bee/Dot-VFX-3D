# Phàm nhân 001 — Điện luyện quyền

## Art bible
- Sân đấu anime 3D trung tính kiểu võ đường tu tiên, sàn đá xanh tro, viền gỗ, các cột gọn để kiểm bóng/độ occlusion; không phải bản đồ thế giới thật.
- Floor #425355; stone #263840; grid #617474; timber #92694A; puppet #C5D1C7; target #8B5445; accent #E8CB85; dust #AE9573; ink #34302B; impact #FFF2D8.
- Key nắng ấm chéo 45°, ambient xanh mát và bóng ấm sẫm; effect giữ graphic cuts và đọc được khi tắt Bloom. Người rối trắng/sage, bù nhìn màu rơm/đỏ nâu, có thước sân và bục luyện.

Không sử dụng ImageGen, texture thương mại, vũ khí, phép, chớp toàn màn hay gore. Phiên bản phàm chưa có mana/linh căn; damage 100–1000 là feedback thử, không là cân bằng. Chỉ làm động tác hoạt hình hư cấu cho game, không hướng dẫn chiến đấu ngoài đời.

## Thiết kế chuyển động lớp đầu
20 đòn gốc theo họ: thẳng, móc, hất lên, chưởng đơn/đôi, vẩy, phách, cùi chỏ, quét chân, co gối, đá thẳng/ngang/vòng/thấp/cao/xoay/nhảy/gót, giậm; 8 combo sample có 2–4 beat, mỗi beat gồng → point contact → hoàn tấn. Giá trị nhịp và tư thế trong `Assets/TuTienLab/Resources/TuTien/MartialCatalog.json` là thông số **hoạt hình**. Primitive rig có IK hai đoạn để hợp chiều dài, cùng pose idle giữa nhịp, no-weapon. Pose điểm contact được dùng để tính hiệu ứng/hit, không đặt FX tùy tiện tại bù nhìn. Một nhịp có thể trúng/trượt; bộ test có snap dummy vào vị trí mẫu để xem hit có kiểm soát, dịch ra ngoài để thử miss.

Lớp effect: (1) motion stroke từ các điểm thực trên tay/chân trong thời gian active, gồm lõi và cut mực tách độ sáng; tiết chế. (2) contact local vài tick, hướng theo động tác, không có nếu trượt. (3) dust non-loop atlas 16 frame, cắt lỗ/chia lobe theo tuổi, mỗi puff độc lập, trôi thấp theo ground. (4) vài fragment ngắn, chất liệu gỗ/bụi/áp lực, không ma pháp. Nguyên liệu zero external art; atlas do code tự dựng, có padding. Quality hạ phần phụ thôi. Cường độ không ảnh hưởng collision.

## Review v0
Sân có rối diễn viên, rối đích, bù nhìn và bao cát; chọn move/sequence và mục tiêu; WASD định vị lúc idle, Play/Pause, step ±tick, kéo timeline, reset, seed mới, camera side/rear/high/close, tắt FX và clean view. Tất cả dummy đứng trong yard để kiểm độ đọc khi nhiều mục tiêu. Mỗi hit tại một tick cho damage number 100–1000 deterministic seed, không sinh lần hai do FPS. Mẫu này chỉ nhằm nghiệm thu VFX/motion, chưa phải AI đấu đối kháng, ragdoll, network, game save hay nhân vật thành phẩm.

Mục tiêu phải xác minh khi có Unity: cách đặt bàn chân/thăng bằng, đường contact từ nhiều góc, joint clamp, số frame đúng, chuyển pose không giật ở liên đòn, dust tách và chậm hơn air stroke, số damage có khi hit/không khi miss, overlay sạch, package/scene/shader import, player build. Không công bố đã pass chỉ vì model tĩnh.
