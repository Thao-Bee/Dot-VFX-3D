# Lát thử 001 — receipt ngày 28/12/2026

## Đã tạo
- 4 kỹ pháp gốc: TBC (không yêu cầu căn, nguyên khí), TCL (Kim), XVT (Hỏa), LATK (Lôi). Mỗi pháp có 3 mastery và 1/2/3 hit tương ứng; tick-rate 60, resource/chiêu có giai đoạn cảnh báo, impact, recovery.
- Module Unity URP gồm shader gốc, 8 source C#, data JSON, 15 file .meta ổn định, hướng dẫn, editor menu tạo scene mới và 12 prefab mới, không chỉnh render pipeline/ghi đè asset.
- Dữ liệu tách gameplay reference và đồ họa. Mesh procedural 3 lớp; bậc chất lượng chỉ đổi lượng detail; có seed, tick-scrub, replay, slowmo, 1/4/8/16 lượt cùng khung, target dời vị trí, check căn/cảnh giới, HP giả lập.
- Nhật ký tham chiếu hai đoạn văn học cổ, bản hợp đồng lore/khí/linh căn/cảnh giới và bảng thiết kế/QA. Không mượn asset thương mại. Bản thuần phàm không lửa/sét/tiên khí.

## Đã kiểm trên cloud — KHÔNG phải Unity runtime
- `python tools/check_catalog.py`: PASS **15.043 assertion của model tham chiếu Python và data**. Đúng 12 mastery, tâm/tầm biên/ngoài tầm, hit trước/đúng tick, replay độc lập, energy, căn/cảnh giới; GUID 15 không trùng. Giới hạn lý thuyết 16 lượt: warning **4.160**/12.288 vertices; core **10.624**/24.576 vertices; detail mức Low/Medium/High **1.280/2.816/5.120**. Cận trên tính theo công thức source, chưa đo renderer.
- `python tools/check_csharp_syntax.py`: 8/8 file parse không có lỗi cú pháp Tree-sitter (tree_sitter 0.27.0, tree_sitter_c_sharp 0.25.1), **không phải compile C# với UnityEngine**.
- Link tài liệu nội bộ qua kiểm tra đường dẫn, tất cả file Unity .meta GUID riêng biệt.

## Chưa chạy
Unity Editor compile, shader import, tạo/rà prefab native, Play Mode, visual scoring, hình ảnh chụp thực, build và FPS/performance Profiler đều **NOT RUN** theo phạm vi source-only owner yêu cầu. Nền tảng hiện tại không có Editor. Tài liệu Unity 6 đã đối chiếu: [Mesh API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.html), [URP shader structure](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-basic-unlit-structure.html), [EditorWindow UI Toolkit](https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-HowTo-CreateEditorWindow.html), [Unity Linux requirements](https://docs.unity3d.com/6000.0/Documentation/Manual/system-requirements.html).

**Bước tiếp:** import đúng URP, test 1/4/8/16 lượt, step từng khung, review hình nguyên tố/góc đòn/độ tương phản và chỉ chốt sau receipt. Không triển khai game chính hay môi trường multiplayer trước đó.
