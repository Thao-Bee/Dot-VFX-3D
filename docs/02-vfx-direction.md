# Ngữ pháp hình ảnh — VFX Bible v0.1

Mục tiêu: đại cảnh tu tiên có quy mô, công pháp đều đọc được hướng/tầm/nhịp ngay cả khi nhiều người cùng ra chiêu. Không mượn skin, silhouette nhân vật, HUD, animation hoặc effect cụ thể của game khác. Đẹp từ silhouette và nhịp, không từ cường độ flash.

**Ba lớp:** (1) vùng nguy hiểm mặt đất/cửa đánh (ít họa tiết, dễ đọc, luôn ưu tiên); (2) hình chính gắn nguồn và mục tiêu, lõi có điểm sáng rõ, ít diện tích che; (3) secondary (vệt, tia, bụi) giảm theo LOD độc lập. Nền sân: đá lam xám, ánh sáng trung tính hơi ấm, sương ở xa; sắc phép được bão hòa theo bảng, đủ tương phản nhưng không làm mất diễn viên. Không bắt buộc bloom: lõi và mép tách được khi tắt bloom.

| Hệ | Màu chính + lõi | Hình học/nhịp | Không được biến thành |
|---|---|---|---|
| Kim | vàng lạnh, bạch kim, mép đồng | mặt cắt, dải lưỡi cong sắc, tia mảnh theo đường kiếm, dừng gọn | lửa cam bùng khắp màn |
| Mộc | ngọc xanh, nâu gỗ, hổ phách | sinh trưởng có hướng, nhánh móc, lá xoắn, rễ bám mặt đất | sét xanh đổi màu |
| Thủy | lam ngọc, xanh sâu, bạc | đường chảy liên tục, sóng có khối/đuôi, tụ rồi vỡ | khói xanh không hướng |
| Hỏa | san hô/vỏ đỏ thẫm, vàng ấm | sức ép nén, trụ/nón và dòng khí nóng đi lên, tàn than đi chậm | mảng trắng che người |
| Thổ | đất vàng, than đá, cát | mảng đá có trọng lượng, nứt lan, bật bụi thấp, rơi có gia tốc | phép lôi vàng |
| Lôi | tím chàm, xanh tím, trắng lõi | đường gãy, phân nhánh, đập nhanh/đuôi ngắn, điện bám | chỉ flash toàn màn |
| Phong/Băng (sau) | trắng lục lạnh / xanh bạc | luồng cong kéo giãn / hình lăng trụ, tinh thể | đổi palette nguyên cả effect |
| Phàm thể thuật | đá ấm, bạc mờ | bụi thấp, nén thân, vòng xung lực vật lý; **không** aura nguyên tố | tiên khí |

## Lát thử 1 — 4 pháp, 12 mức

Tên là gốc đề xuất, không lấy tên nhân vật/chiêu từ tác phẩm thương mại. Các mốc chính xác do `LabCatalog.json` giữ; điều chỉnh ở đó, không rải số giữa animation và damage.

### Thiết Bộ Chấn (TBC, không yêu cầu linh căn)
Thể thuật trụ tấn, dùng nguyên khí kể cả Phàm nhân. Nắm đấm nén thân và đạp đất, bụi/mảnh đá thấp, xung lực nặng thay vì hào quang. Sơ: một đòn bước tấn; Bán: nối thúc vai; Đại: kết bằng giậm chấn rộng hơn, hồi dài hơn. Mỗi đòn đi theo nhịp gồng nhanh - chạm rõ - nghỉ. Đây là chuẩn so sánh độ hoành tráng của Linh lực: cái yếu vẫn có trọng lượng.

### Thiên Cang Liên Trảm (TCL, Kim, Luyện Khí)
Nén linh lực dọc cổ tay/lưỡi. Đường chém có lưỡi hẹp sáng và quầng vàng lạnh mỏng; tia đi xiên cùng hướng. Sơ: một nhát chéo. Bán: nhát đảo chiều tạo chữ X theo thời gian, không hai vệt giả cùng lúc. Đại: có nhát dứt nặng mở vành cắt đến khoảng đã báo, cam kết recovery. Puppet đổi tấn/điểm chém rõ theo từng hit. Vòng báo tầm chính xác là giao ước gameplay của lab, không dùng quầng mờ để ăn sát thương ngoài vùng.

### Xích Viêm Trụ (XVT, Hỏa, Luyện Khí)
Tụ lực dưới điểm ngắm, vòng đất nhỏ có va đập đầu rồi khí xoáy thành trụ. Vỏ đỏ, lõi cam/vàng, tàn ember đi lên chậm và nguội. Sơ: một phát. Bán: nhịp dồn nén thứ hai ở điểm khóa cố định. Đại: thêm bùng trụ lớn ở cuối sau khi hiện vòng mở rộng. Phần tail không gây thêm damage. VFX không giả thành cột laser trắng.

### Lôi Ấn Trảm Không (LATK, Lôi, Luyện Khí)
Khắc ấn bằng những nhánh điện ngắn tại tay và vùng đất, đường sét từ cao đi xuống một hit tick: góc gãy không trơn như thủy. Sơ: một nhát; Bán: hai điểm kiềm chế lệch nhau có báo riêng; Đại: đòn thứ ba siết về giữa. Đuôi điện nhỏ; không strobe toàn màn, không nhiễu nhấp nháy nhanh. Lõi trắng tím rất ngắn, kéo nhánh tắt dần; mỗi strike phải thấy hướng, nơi chạm và kết thúc.

## Những gì source v0 thực hiện / chưa làm
- Procedural mesh: vòng cảnh báo, dải cung cắt vuốt nhọn, segment dạng bolt, helix hỏa, spark/ember placeholder, chấn động thấp. Tối đa 3 dynamic mesh lô độc lập; mesh không phải từng GameObject mỗi hạt.
- Camera nhìn chéo, nền sân theo mét, rối có thân/đầu/chi/kiếm hình khối, dummy HP và hiển thị hồi/rục. Panel Unity Editor: play/hold, kéo thời gian, từng tick, tốc độ, số lượt FX, tier và vị trí dummy.
- Chưa có VFX Graph GPU, textures/shader distortion, particles collision, animation mocap, âm thanh/nhạc, post-processing tinh chỉnh, decal địa hình hay art nhân vật. Không triển khai chúng trước khi pipeline lab chạy, đo và soi được. GPU particles/mesh gộp theo tile là bước nâng cấp nếu profiler chứng minh cần.
