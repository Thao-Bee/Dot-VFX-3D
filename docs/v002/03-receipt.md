# V002 — Biên nhận kỹ thuật & cổng nghiệm thu

**Trạng thái: source hoàn thành, chưa nghiệm thu trong Unity.** Không cài Unity Editor hoặc đăng nhập trên cloud theo quyết định của chủ dự án.

## Phạm vi bàn giao
- Dự án Unity 6.3 LTS độc lập: [TuTien-VFX-3D](../../TuTien-VFX-3D/README.md). Scene gốc, bootstrap URP, sân luyện quyền có camera/UI, 4 mục tiêu, rig khớp đơn giản; không dùng model nhân vật hoàn chỉnh.
- 20 đòn đơn và 8 combo tay không. Dữ liệu keypose, 60 tick mô phỏng/giây, vệt chi thật theo đường chi, spark/nét tiếp xúc nếu trúng, bụi riêng với 16 tile alpha; seed và kết quả replay xác định. Số dame 100–1000 tại mỗi hit. Không vũ khí, không linh khí, không hàm ý tính chân thực võ thuật ngoài game.
- Skill nguồn [tutien-vfx-3d](../../skills/tutien-vfx-3d/SKILL.md): phương pháp phân lớp, brief concept, review khung thật và checklist chất lượng. Viết mới cho Unity, không nhập subject skill Niagara hoặc script của repository tham khảo.
- [Concept vector ba nhịp](concept/hand-contact-brief.svg) là bản định hướng nguyên gốc, **không** phải ảnh chụp Unity.

## Kiểm chứng trên cloud
| Hạng mục | Kết quả |
|---|---|
| `python TuTien-VFX-3D/tools/check_martial_source.py` | PASS 13.490 assertion mô hình tham chiếu/dữ liệu; 1.017 pose tick (độ dài chi, hữu hạn), mỗi 20 đòn snap trúng/far trượt; 131.072 mẫu damage có seed; 17 GUID asset khác nhau; kiểm atlas và ngưỡng ngân sách hình học. Đây không phải test C# chạy trong engine. |
| Parser C# tree-sitter | PASS 7 file source, không lỗi cú pháp/cùng khai báo `var` nhiều biến. Đây không phải compiler Unity hoặc kiểm tra semantic/API. |
| Kiểm định cấu trúc skill | `Skill is valid!` |
| HTML reviewer | JavaScript `node --check` PASS. Concept SVG parse XML PASS. |
| Python frame checker | Fixture tổng hợp 3 PNG: 1 cặp trùng, 6,94444% pixel đổi >8 sau cặp kế tiếp, PASS. Không phải capture thật. |
| Browser reviewer | CHƯA chạy: `BrowserType.launch: Target page, context or browser has been closed`; launcher báo `/usr/bin/chromium: 153: exec: /usr/lib/chromium/chromium: not found`. Dừng tại đây, không cài hoặc đổi môi trường. |
| Editor / Player / GPU | CHƯA CHẠY resolve UPM, C# compile, import scene/pipeline/shader, Play mode, native capture, nghiệm thu nhìn từng khung, build, GPU profiler, draw call/CPU/GPU FPS. Không có claim đã đạt hình ảnh/hiệu năng. |

## Cổng nghiệm thu lần đầu
1. Unity Hub: mở đúng thư mục dự án, kiểm Console và resolve package; kiểm pipeline URP và scene có 1 host. Nếu lỗi version/pipeline, ghi log đầy đủ; không đổi phiên bản bừa.
2. Play Game view 1600×900 hoặc 1920×1080: thấy rig, 4 mục tiêu và HUD; chọn đủ 28 mục. Test Z snap, R, Play/step/scrub, miss, seed, camera, layer; số dame chỉ xuất khi trúng, trong [100,1000]. Không pink shader, import lỗi, UI che điểm đánh hoặc clip pose.
3. Quay frame trước/đúng/sau impact; kiểm hand/foot effector trùng điểm flash, không flash sai mục tiêu khi hụt, bụi xuất đúng gót/va đất. Xem ở shoulder, side, reverse, high. Đưa PNG thật vào reviewer để so với brief; xem từng khung và chọn sửa một lỗi/lượt.
4. Profile trên máy đích theo số mục tiêu/đòn đồng thời. Kiểm draw calls, CPU ms, GPU ms, allocations, overdraw, vật liệu/atlas. Giới hạn source chỉ là ngân sách thiết kế; game MMO sau này cần pooling toàn bản đồ, culling, LOD, đo các cấu hình thấp–cao trước khi chốt.
