# Con Nước 3D — bộ tài liệu làm lại

Bản 2D không cho thấy rõ chênh lệch giữa mực nước và độ cao ô: không biết lúc nào bè mắc cạn, lúc nào
chèo bè qua được. Vì vậy game được làm lại bằng 3D, mỗi ô là một khối hộp. **Luật và vòng lặp lượt giữ
nguyên**; lõi luật (`Core`), nhập liệu (`Input`), 266 test và 10 màn được chép sang. Chỉ tầng hiển thị được làm mới.

| File | Nội dung |
|---|---|
| [`01_CAU_TRUC_GAME.md`](01_CAU_TRUC_GAME.md) | Cấu trúc game: một lượt chạy qua đâu, luật đã chốt thêm, kiến trúc, file nào giữ/sửa/viết mới, hợp đồng view, **quy ước thế giới 3D** (độ cao khối, mặt nước, bè nổi/cạn, camera), dữ liệu, scene |
| [`02_LO_TRINH.md`](02_LO_TRINH.md) | 14 giai đoạn, từng bước: bạn làm gì, Claude làm gì, xong khi nào |
| [`03_PROMPTS.md`](03_PROMPTS.md) | Prompt mở đầu phiên **P0**, prompt cho từng bước, prompt dùng lúc gặp lỗi / xem code / đổi luật / thiết kế màn |
| [`04_KHUNG_SCRIPT.md`](04_KHUNG_SCRIPT.md) | Quy ước script theo template Unity, khung biên dịch được cho mọi script 3D mới |
| [`ScriptTemplates/`](ScriptTemplates) | 3 template Unity của dự án (MonoBehaviour, ScriptableObject, Empty C#), chép vào `Assets/ScriptTemplates` |

## Bắt đầu

1. Làm giai đoạn 0 trong `02_LO_TRINH.md` (tạo project `ConNuoc3D`, git, template, chép tài liệu).
2. Mở Claude Code ở thư mục `ConNuoc3D`, dán **P0** (sửa dòng cuối thành "Bước 0.5") rồi **P0.5**.
3. Mỗi bước sau: P0 nếu là phiên mới → prompt của bước → làm phần của bạn → kiểm tra ✅ → commit.

## Chia việc

- **Bạn**: mọi việc trong Unity Editor (scene, prefab, material, layer, Canvas, kéo tham chiếu), tạo file
  script từ template, tinh chỉnh cảm giác (camera, độ cao bậc, nhảy, nước), viết một số test và hàm được
  giao, kiểm tra từng bước, quyết định mọi điều luật chưa nói tới.
- **Claude**: điền code theo khung, giải thích, đưa từng bước bấm trong Editor, xem lại code bạn viết,
  ghi quyết định vào `NOTES.md`.
