# Tóm tắt quy trình từ video của owner (16 chương, 11:47)

Đã đọc toàn bộ transcript owner cung cấp (119 dòng, 14.282 byte), và đọc mục `stylized-niagara-vfx` trong [repo tham chiếu](https://github.com/Thao-Bee/yoruskills/tree/main/skills/stylized-niagara-vfx) gồm SKILL.md, hướng dẫn dựng và review, Python viewer, HTML viewer, metadata và thông báo nguồn/license. Chỉ nghiên cứu ý tưởng; không cài, không chạy script của repo tham chiếu, không chép mã/hình/textures của video hay skill đó. Các tệp skill mới là hướng dẫn độc lập cho Unity.

- Làm concept với 3 điểm gồng, đang xuất chiêu, chạm/kết. Chỉ rõ tỷ lệ so người, phối màu và cách đất/bụi phản ứng; có giá trị đậm/sáng và khoảng trống không che hình, ưu tiên hình khối anime cạnh sắc nhưng dust/smoke có hình mềm. Không tự thêm vòng/tia không có nhiệm vụ.
- Dựng đường đi thật từ điểm khởi phát đến đích; xây khối chính rồi mới viền/khối lồng/đường gấp. Xoay camera ngang, từ sau nhân vật, nhìn trên để bắt lỗi hình mỏng như giấy.
- Mỗi texture/mask có chức năng riêng: che/hiện, flipbook biến đổi outline trong thời gian giữ, đầu/cuối, release, mask xói mòn làm lỗ mở và tách mảnh. Kiểm nguồn texture/giấy phép, atlas orientation, số frame, channel, mip/gutter; không cần dùng pack mua nếu hình riêng xây tốt.
- Vết sáng và nhát chạm ngắn, dust xuất phát đúng chân/đường đi/địa hình và lăn lâu hơn; tàn vật có tốc độ/chiều riêng. Thử nhiều hành vi khói/tia với camera khóa; không biến khối đứng yên thành hình động chỉ vì camera xoay.
- So ảnh concept bằng đăng ký cùng anchor và tỷ lệ với frame thật. So 2 hình, blend 50%, wipe cạnh, motion, xem frame trước/sau; nếu ánh sáng che màu tối sửa phạm vi sáng trước khi đổi cả effect. Không dùng overlay concept trong runtime.
- Cho khói/cụm tách bằng thay topology/các khối 3D độc lập; lửa đi lên, bụi ngang sát đất, đá có quỹ đạo. Không bắt tất cả cùng fade/đi chung. Giữ chỗ rỗng của khối tối và khoảng nhìn qua nước/flare. Kiểm trên cao để thấy vùng chạm thật.
- Với Black Flame, nước, băng, gió, aura: phân biệt phần gắn với vật chủ và phần tách; mỗi nguyên tố có chuyển động/vật liệu riêng, không đổi màu một effect. Mốc cực mạnh dùng flash có chủ ý, không mặc định dùng nhấp nháy toàn màn (cần thiết kế tiếp cận an toàn).
- Capture cùng camera, xem nhanh/chậm, đối chiếu trước/sau, lưu cả footage thật và bản review. Thử 48 frame hoặc cả đoạn có contact/recovery; bảo toàn frame native, profile thiết bị mục tiêu. Kết luận dựa vào sửa một điểm cụ thể rồi tái kiểm, không nói "đẹp hơn" chung chung.

## Chuyển đổi cho TuTien
Dùng Unity URP, trục m/tick 60; skill `skills/tutien-vfx-3d/SKILL.md` đóng gói quy trình, viewer offline độc lập và rubric. Mở đầu phàm nhân **không có vũ khí, lửa, lôi hoặc linh lực**. Trọng tâm là motion có điểm chạm rõ, vệt từ đúng tay/chân, pressure/ink hit nhỏ và dust tách theo nhịp. Thực hiện ở dự án sân tập `TuTien-VFX-3D/` để dùng tiếp các hệ khác. Trước khi sản xuất thế giới thật cần test Engine, hình ảnh, hiệu năng chính xác.
