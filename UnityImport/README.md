# Import module vào Unity URP

Đây là **source module**, chưa phải project Unity đã mở. Không có Packages/manifest.json hay giả file ProjectSettings. Tạo project 3D URP bằng Unity Editor LTS đã được owner cấp license (khuyến nghị Unity 6.x và URP đi kèm template). Chép thư mục `Assets/DotVfxLab` vào Assets của project mới, giữ các .meta phát sinh trong lần import sau.

1. Chờ Unity import và compile, Console sạch. Nếu thiếu URP thì dùng project URP đúng (không đổi pipeline dự án chính).
2. Unity menu **Tools > Dot VFX Lab > Create New Arena**: tạo một scene riêng tại Assets/DotVfxLab/Generated/, tên duy nhất, không ghi đè scene hiện có. Các rối, sàn, grid và mesh FX dùng vật liệu/tham chiếu shader từ scene; không cần tải asset ngoài.
3. Mở **Tools > Dot VFX Lab > Controls**, vào Play. Cửa sổ Editor là thiết bị thử, không phải HUD phát hành.
4. Chọn công pháp/mastery; Play/Pause/Reset, Step ±1 tick ở 60 Hz, scrub, tốc độ 0.25–2x. Dịch dummy để thử miss. Chọn 1/4/8/16 lượt, Low/Medium/High. Nút camera đổi góc để nhìn silhouette. Bảng kết quả tính từ dữ liệu timeline và khoảng cách xz, không phải server combat. Buffers báo số vertex/dropped. Cùng tick, seed, dữ liệu phải tái tạo hình tương đương và HP giống nhau bất kể tốc độ.
5. Thực hiện [ma trận QA](../docs/04-qa-budget.md). Dừng và ghi lại shader/compile error trước khi sửa tiếp.

Kiến trúc: catalog JSON → validated timeline → sampler deterministic → procedural vertex batches; gameplay dummy không phụ thuộc chất lượng VFX. Menu generator chỉ tạo scene mới. Không có hệ thống account/mạng, gacha, VFX Graph, package install, save hay âm nhạc. Kiểm tra trực quan trên Editor thật vẫn bắt buộc.

Nguồn API tham chiếu: [Unity Mesh](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.html), [URP custom shader basics](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-basic-unlit-structure.html), [Unity UI Toolkit EditorWindow](https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-HowTo-CreateEditorWindow.html). Phiên bản Editor cụ thể cần được xác nhận bằng ProjectVersion.txt sau khi cài/khởi tạo.

## Dùng hiệu ứng riêng trong một scene/game của bạn

Sau import, chọn **Tools > Dot VFX Lab > Generate 12 Skill Prefabs**. Menu sinh 12 prefab mới có tên TBC_1..3, TCL_1..3, XVT_1..3, LATK_1..3, trong GeneratedPrefabs (không ghi đè). Kéo prefab vào scene URP; gốc prefab tại chân nhân vật, hướng local +Z là hướng ra đòn, điểm ngắm mặc định 2.8m về +Z. Press Play để preview một lượt. VFX hiển thị độc lập, không cần lab puppet. 

Tích hợp timeline riêng: component `VfxSkillPlayer` có `Play(seed)`, `SampleAt(simulationTick, seed)`, `SetQuality(DetailTier)`, `Cancel()`; prefab bật autoPlay chỉ để preview (tắt khi hệ combat quản lý). Điều kiện cast, chi phí, hit, damage, quyền server do game quản lý, không phải VFX. Một player dùng ba batch nhỏ; pool theo vòng đời. Lab stress riêng gộp nhiều lượt bằng ba mesh chung, chưa khẳng định single-cast prefab đủ hiệu năng MMO. Không nên instantiate/destroy prefab theo từng hạt. 

**Không có .vfx graph/.prefab đã bake trong commit này:** prefab generator tạo tài sản native đúng cách bằng Unity Editor trên project đích. Do chưa có Editor, chưa xác nhận Unity import hoặc prefab generation thực tế. Không mở Unity Editor/đăng nhập Unity theo chỉ thị mới nhất của owner.
