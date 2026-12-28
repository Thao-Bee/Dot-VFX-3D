# Hợp đồng thiết kế combat — v0.1 đề xuất

## 1. Phạm vi và thứ tự làm

Tân Thủ sẽ dạy bằng hành động, không phải bằng 15 thanh menu. Vòng học: di chuyển/né → đánh thường và phản hồi trúng → chiêu tốn tài nguyên → phản ứng trước dấu cảnh báo → đổi nhân vật → bí cảnh nhập môn → mở tế đàn. Người chơi bắt đầu một nhân vật, nhận ba nhân vật khác qua khóa huấn luyện. Đội bốn là lựa chọn tạm để thử; không áp đặt đội hoặc cơ chế đổi giống trò khác.

Game hoàn chỉnh: đại lục nhiều vùng, hang động và bí cảnh có luật riêng, cấm địa công khai cho nhiều tu sĩ cùng khám phá/tranh cơ duyên, tế đàn để kích hoạt và hồi sinh, nhiệm vụ luyện công và pháp bảo. Tân Thủ là vùng riêng cho một người. Không đưa kiến trúc mạng, gacha, đối tượng thế giới hoặc UI thành phẩm vào lab. Trước hết phải có một chiêu đẹp và nhất quán, một chuỗi đòn có nhịp, bốn loại chiêu có silhoutte khác nhau và số liệu CPU/GPU.

## 2. Không nhầm nguyên khí, linh khí, tiên khí

Đây là quy ước lore **đề xuất riêng của dự án**, không tuyên bố tất cả tiểu thuyết tu tiên dùng từ giống nhau. Nghĩa nguyên khí trong văn hóa/Đạo gia rộng hơn một thanh thể lực trong game; quy ước được chọn để mô hình game dễ đo và nhất quán.

| Khái niệm | Bản chất trong lore | Tác dụng trong game | Quy tắc hình ảnh |
|---|---|---|---|
| Nguyên khí 元氣 | nền sinh mệnh, thân thể và khí tức nội sinh | phàm võ, hành động tiêu hao sức, rèn thân; suy kiệt thì hụt hơi. Không là một loại linh căn. | hơi khí sát cơ thể, bụi, xung lực vật lý; không triệu lửa/sét từ hư không |
| Linh khí 靈氣 | tinh hoa có thể hấp thu của môi trường; phân bố, nồng độ, tạp chất khác nhau | mật độ vùng quyết định môi trường tu luyện; đi vào kinh mạch, luyện hóa → **linh lực** khả dụng của tu sĩ | nguyên liệu ngoài thân hội tụ theo dòng; khi đã luyện hóa mới xuất chiêu theo linh căn/công pháp |
| Linh lực 靈力 | linh khí đã được luyện hóa thành sức dùng được | thanh chi tiêu niệm pháp, giữ trận, điều khiển pháp bảo. Không trừ trực tiếp linh khí của trời đất khi dùng chiêu đã tích đủ linh lực. | lõi khí tinh luyện, sắc/hình theo hệ, nhịp xuất phát từ vật chủ |
| Tiên khí 仙氣 | khí cấp tiên, tinh thuần/chất biến sau cửa ải tiên giới | tầng tài nguyên khác, **không** tự xuất hiện vì lên Luyện Khí/Kết Đan; tiên bảo có thể phong ấn, không cho phàm nhân spam sức tiên | độ tinh khiết, tầng không gian, đường khí ổn định; không chỉ tăng bloom |
| Tiên khí 仙器 | vật phẩm cấp tiên (đồng âm Việt với 仙氣) | loại trang bị, không phải thanh mana | tên UI nên ghi "Tiên bảo (仙器)" để tránh nhầm với "Tiên khí (仙氣)" |

Nguyên khí không phải HP, HP không phải linh lực. Nội lực phàm võ có thể dựa trên nguyên khí nhưng không mặc định là phép tiên. Hồi sinh tại tế đàn đã mở gần nhất theo luật từng bí cảnh, không xóa tiến độ đã lưu hợp lệ; chi phí/phạt chết do owner quyết sau. Nguồn tiên khí và mở khóa cảnh giới không được vẽ thành hạt phát sáng vô điều kiện. Một cảnh giới có thể mở kỹ thuật mới mà vẫn dùng linh lực.

## 3. Ba trục sức mạnh độc lập

- **Linh căn:** Kim/Mộc/Thủy/Hỏa/Thổ; Lôi (Sấm) là linh căn dị biến; Phong/Băng và những căn hiếm có thể đề xuất sau. Một nhân vật có một căn chính. Căn quyết định khả năng tương thích, cách tạo hình và hành vi. Không dùng hệ màu như duy nhất dấu hiệu nhận dạng.
- **Cảnh giới nhân vật (cổng):** Phàm nhân → Luyện Khí tầng 1…15 → Trúc Cơ → Kết Đan → Nguyên Anh → Hóa Thần → Luyện Hư → Hợp Thể → Đại Thừa → Độ Kiếp → Phi Thăng. Từ Trúc Cơ tạm phân sơ/trung/hậu/viên mãn nếu owner duyệt. Mỗi bậc mở một năng lực cơ chế chứ không chỉ nhân sát thương. Lab v0 dùng phàm nhân và Luyện Khí, chưa unlock căn hiếm hoặc tiên lực bằng cảnh giới giả.
- **Công pháp (thông thạo):** Sơ thành → Bán thành → Đại thành. Cảnh giới quyết học được hay không. Linh căn quyết tương thích. Thông thạo thay đổi cách chiêu vận hành (cửa combo, thêm phân đoạn hợp lệ, độ bao quát, tiết chế chi phí, điều khiển), không chỉ số hạt/vạch sáng. Một nhân vật cảnh giới cao học công pháp mới vẫn Sơ thành.

| Mốc | Ví dụ năng lực mới (chưa chốt) |
|---|---|
| Phàm | thể thuật, gồng/né, học nhịp, dùng nguyên khí |
| LK 1–5 / 6–10 / 11–15 | dẫn khí vào thân / ổn định điều khiển hệ / nối kỹ pháp có chủ đích |
| Trúc Cơ | duy trì thủ đoạn nhiều nhịp |
| Kết Đan | thuật tích tụ/giải phóng có cam kết lâu hơn |
| Nguyên Anh | hình thái phân thân/lĩnh vực có luật, không thay gameplay cơ bản |

**Cấp công pháp/trang bị không phải cảnh giới và không phải độ hiếm gacha.** Gợi ý công pháp: Nhập môn, Hoàng, Huyền, Địa, Thiên, Vương, Thánh, Đế, Chí Tôn, Tiên Điển. Vũ khí: Phàm Binh, Linh Binh, Huyền Khí, Địa Bảo, Thiên Bảo, Vương Binh, Thánh Bảo, Đế Khí, Chí Tôn Bảo, Tiên Bảo. Cấp hàng và cơ duyên sở hữu không vượt điều kiện vận dụng; tùy lore có phong ấn hoặc hiệu quả giới hạn, không cho tân thủ mở toàn bộ sức mạnh chỉ vì roll trúng vật. Gacha/kinh tế/chính sách thật không nằm trong nhiệm vụ này.

## 4. Hợp đồng ra đòn / đồng bộ

Đơn vị lab: mét, tick logic 60 Hz. Tất cả trạng thái chiêu được khôi phục tại tick bất kỳ, không dựa vào FPS hay các hạt ngẫu nhiên trước đó.

1. **Input/commit:** điều kiện cảnh giới + linh căn + năng lượng; chụp hướng/điểm ngắm/seed lúc cast.
2. **Anticipation:** tay/chân/khí quy tụ, báo vùng nguy hiểm đúng collider dự kiến; đối thủ đọc được và có cửa xử lý.
3. **Active hit:** tick trúng, shape, damage, trạng thái do gameplay quyết. Event VFX bám vào cùng tick/điểm. Không dùng việc hạt chạm mesh để quyết damage.
4. **Recovery/cancel:** hết active, thân và kiếm thu về; cho nối đòn chỉ khi cửa nối mở. Chiêu trọng có cam kết.
5. **Tail:** tia, dư chấn, bụi tắt dần, không còn hitbox ngầm (trừ chiêu có tick damage mới ghi rõ).
6. **Interrupt:** trước commit có thể mất cast/hoàn lực theo luật sau; sau commit tùy superarmor. Hạt tắt được khi entity despawn.

V0 dữ liệu chỉ là nhịp thử đã định sẵn, không phải controller game hoàn chỉnh. Lab tính HP dummy theo hit đã tới tick và dummy nằm trong vòng tâm/radius xz; dịch dummy để chứng minh miss. Không mô phỏng rollback, né i-frame, damage thật server, va chạm vật lý hay chi phí gacha. Khi lên MMO: server quyết điều kiện, target/hit; client dự đoán animation/FX sự kiện có ID, reconcile không double-hit; client được hạ chất lượng mỹ thuật nhưng không được hạ/bỏ telegraph gameplay.
