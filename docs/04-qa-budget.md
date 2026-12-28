# Hợp đồng đo và nghiệm thu (target, tuyệt đối chưa phải số đo)

## Mục tiêu máy / rendering
Cloud Dot 28/12: 9 vCPU, RAM 9.7 GiB, workspace 20 GB (~15 GiB còn khi kiểm), không có Unity CLI/Editor hay dotnet/csc. Đây không phải cấu hình tối thiểu khách hàng; kết quả phần mềm render cloud không đại diện FPS GPU máy game. Chốt PC trước, URP 3D; chọn LTS cùng phiên bản owner khi có Editor. Không cài Editor, license, đăng nhập, Unity Cloud hay xuất bản qua Unity Play khi chưa có phép.

Mốc đề nghị trên máy GPU tham chiếu 1080p/60Hz (chọn cụ thể với owner):
- Frame 16.67 ms; ngân sách FX mục tiêu CPU submission + mesh sample p95 <= 1.5 ms, GPU FX delta p95 <= 2.5 ms ở 4 nhân vật + 12 lượt đối phương; đỉnh transient không làm tụt liên tiếp nhiều frame. 30fps low quality khi cần, không xóa telegraph.
- Không cấp phát heap liên tục theo projectile/particle sau warm-up (đo Profiler, bỏ qua GUI Editor khi benchmark player). Giới hạn pool, không Instantiate/Destroy trong mỗi cast. Không light real-time trên mỗi hạt, không shadow từng VFX; bloom là hỗ trợ, không thay silhouette.
- Source lab: 1 mesh alpha cho warning, 1 additive core và 1 additive detail; cap mỗi buffer: warning 12,288 vertices, core 24,576, details 6,144/16,384/32,768 theo Low/Medium/High. 16 lượt preview song song là trần lab. UI báo vertex/count/drop. Nếu warning/core thiếu budget thì **FAIL** không silently drop gameplay. Render theo nhóm spatial/instancing/GPU particles là hướng scale về sau, không khẳng định batch CPU này là kiến trúc MMO cuối.
- Các đòn địch gần người phải còn warning hình/direction ở Low. Chỉ giảm hạt phụ, không thay radius/duration/hit/damage. Độ sáng tránh trắng cả màn; hỗ trợ tắt shake/flash khi bổ sung chúng.

## Checklist visual, xem từng khung (đợi Unity thật)
1. Cùng 1 camera seed/mastery, chụp lúc trước hit (-1t), đúng hit (0t), +1t, +4t, +12t, recovery, kết thúc; xem chuỗi với step một tick, không chỉ nhìn tấm đỉnh.
2. So hit/miss: di dummy khỏi vòng báo 0.1m; logic không trúng khi thấy vệt dư ngoài vòng. Kiểm cả vị trí ngay biên, ±x, ±z của target. Dùng radius data làm đường viền chuẩn.
3. Kiểm đúng số hit: 1/2/3 theo mastery; kéo slider ngược/tiến, chạy 0.25/1/2×, playback repeat, kết quả HP/hit phải giống hệt ở cùng tick/seed; đổi quality không đổi damage. Không hit lại do FPS.
4. So camera gần/xa, cả chiến trường có 1/4/8/16 lượt. Warning còn đọc được; không vượt cap/biến mất core. So Sơ/Bán/Đại riêng.
5. So bật/tắt HDR, Bloom, 720p/1080p, camera nhìn từ nhiều góc; không material hồng. Chụp Game view/người rối thực, không dùng ảnh minh họa để tuyên bố đã chạy.
6. 0 Console errors, không warning bất ngờ; ghi log shader compiler. Import đúng namespace, .meta, không thay pipeline project hiện có. Test Play + standalone build, xác nhận input.
7. Profiler: đo baseline sân rỗng (FX off) sau warm 5s, rồi mỗi 1/4/8/16 casts và từng tier 30s, cùng seed, camera, target resolution và chất lượng. Lưu p50/p95/p99 CPU/GPU ms, batches, draw/triangles, GC/frame, memory trước/sau 5 phút. Đối chiếu delta FX. Quan sát overdraw Scene View/Frame Debugger. Không chốt pass nếu thiếu GPU thật.

## Bảng ghi receipt
| Unity version / URP / GPU | test | seed | mastery / quality | tick range | p95 CPU/GPU | warning drops/core drops | hit/HP expected→actual | ảnh/phim | pass/fail |
|---|---|---|---|---|---|---|---|---|---|
| Chưa có Editor | Chưa chạy | — | — | — | — | — | — | — | **NOT RUN** |

Kiểm tra cục bộ `python tools/check_catalog.py` chỉ xác thực rubric dữ liệu (schema, timeline, số hit, resource, boundary, phép tính replay và tier độc lập), không thay compile/runtime. Sau khi cấp Editor: chạy menu tạo arena, xem Console, Play Mode, đo thực và đưa receipt mới. Không bịa FPS/ảnh/visual score.
