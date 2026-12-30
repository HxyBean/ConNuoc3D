# Con Nước 3D: hướng dẫn làm model

Tài liệu này dành cho việc thay hình tạm (khối hộp, trụ, cầu) bằng model thật, làm trong Blender hoặc
lấy từ bộ Kenney 3D (CC0). **Không cần sửa code**: mọi model được gắn qua `Assets/Data/BoardStyle.asset`.
Các con số bên dưới lấy từ `BoardStyle.metrics` hiện tại. Nếu bạn đổi `Base Height` / `Step` thì phải đổi
cả kích thước model theo.

---

## 1. Quy ước chung

| Mục | Quy ước |
|---|---|
| Đơn vị | 1 đơn vị Unity = 1 ô = 1 m trong Blender |
| Trục | +Y là chiều cao. Ô (x, y) của file màn nằm ở (x, 0, −y): hàng 0 ở xa camera nhất |
| Gốc tọa độ (pivot) | **Ở đáy, giữa ô**: (0, 0, 0) là tâm mặt đáy, trừ khi bảng ghi khác |
| Hướng nhìn | Camera nhìn từ phía Nam (−Z) sang Bắc (+Z), nghiêng xuống 50°. Người chơi thấy **mặt trên** và **mặt Nam** (mặt hướng về −Z); mặt Đông/Tây gần như không thấy |
| Collider | Không đặt collider trong model. Khối đất dùng Box Collider của prefab `Block` |

### Xuất FBX từ Blender
1. Chọn object → **Object → Apply → All Transforms**, để scale = 1, rotation = 0, pivot đúng chỗ.
2. **File → Export → FBX**:
   - Include: Selected Objects, chỉ Mesh;
   - Transform: Scale **1.0**, Apply Scalings = **FBX All**, Forward = **−Z Forward**, Up = **Y Up**, tick **Apply Transform**;
   - Geometry: Smoothing = Face; bỏ tick "Add Leaf Bones".
3. Trong Unity, ở Inspector của file FBX, tab Model: Scale Factor 1, tick **Convert Units**; tab Materials:
   Material Creation Mode = **None** (dùng material của dự án).
4. Kiểm tra: kéo model vào scene ở (0, 0, 0). Đáy phải nằm đúng Y = 0, mặt trên đúng độ cao trong bảng.

---

## 2. Khối đất, đá, tường

Độ cao mặt trên = `Base + h × Step` = **0,2 + h × 0,25**.

| Ô | Mặt trên (Y) | Model | Ghi chú |
|---|---|---|---|
| h0 (bùn) | **0,20** | 1 × 0,20 × 1 | luôn bị ngập (nước thấp nhất 0,325) |
| h1 (cát ướt) | **0,45** | 1 × 0,45 × 1 | |
| h2 (cát khô) | **0,70** | 1 × 0,70 × 1 | |
| h3 (cỏ) | **0,95** | 1 × 0,95 × 1 | |
| h4 (đá, `S`, `H`) | **1,20** | 1 × 1,20 × 1 | không bao giờ ngập (nước cao nhất 1,075) |
| Tường `#` thấp | 1,20 | dùng prefab `Block` + material `M_Wall` | tường có ô trống phía sau (NOTES.md) |
| Tường `#` cao | 1,45 | dùng prefab `Block` + material `M_Wall` | tường hàng sau cùng / sau nó là tường |

- Mặt nước ở mức w nằm ở `0,325 + w × 0,25`, tức **giữa hai bậc**: 0,325 · 0,575 · 0,825 · 1,075.
  Đừng đặt chi tiết nhô cao hơn mặt trên quá **0,1**, để nước phủ lên vẫn thấy rõ ô bị ngập.
- Bề ngang đúng **1 × 1**, sát nhau, không vát cạnh quá 0,03. Ô nước rộng 1,002 phủ lên khối, nên khối
  to hơn 1 sẽ làm mặt nước nhấp nháy.
- **Cách thay:** trong `BoardStyle`, mục **Ground Prefab Overrides**, gán 5 prefab theo thứ tự h0 → h4.
  Prefab nào đã gán thì giữ nguyên kích thước và material của chính nó (code không kéo giãn, không tô màu
  lại). Ô nào để trống thì vẫn dùng `Block` + material theo độ cao. Prefab override phải có **Box Collider**
  (đúng hộp 1 × độ cao × 1), vì việc chọn ô bằng chạm là raycast trúng collider này. Layer **Board** và
  component `TileBlock` thì code tự gắn khi dựng màn.
- Tường hiện chưa có override: muốn đổi hình tường thì thay mesh trong `Block.prefab` (giữ hộp 1 × 1 × 1,
  đáy ở 0, vì code kéo giãn theo chiều cao) hoặc chỉ đổi `M_Wall`.

### Khối có sẵn (sinh bằng script)
`Tools/Blender/make_ground_blocks.py` dựng sẵn 5 khối và atlas theo đúng bảng trên (chạy Blender ở chế độ
nền, lệnh ở đầu file). Muốn sửa tay: mở `ArtSource/ground_blocks.blend`, sửa, rồi xuất FBX theo mục 1.
Muốn đổi màu hay vân thì sửa script rồi chạy lại: kết quả luôn giống nhau với cùng script.

## 3. Vật thể

| Vật | Gán vào `BoardStyle` | Kích thước gợi ý | Pivot | Yêu cầu |
|---|---|---|---|---|
| Bè | **Raft Prefab** | 0,8 × **0,18** × 0,8 (dày đúng `Raft Thickness`) | đáy, giữa | không collider. Bè nổi lún 0,08 (`Raft Draft`) dưới mặt nước, nên phần dưới 0,08 sẽ bị nước che |
| Cần gạt | **Lever Prefab** | đế ≤ 0,35 × 0,1 × 0,35, tay gạt cao ≈ 0,4 | đáy, giữa (đặt trên mặt ô) | gắn **Lever View**: *Handle* = object con xoay quanh trục **Z cục bộ** (−35° mở / +35° khóa), *Padlock* = khóa móc (để tắt), *Tinted* = các Renderer nhận màu vùng |
| Hải đăng | **Lighthouse Prefab** | cao 0,6–0,9, rộng ≤ 0,4 | đáy, giữa (trên ô `H`) | gắn **Lighthouse View** (ở gốc hoặc con): *Beacon* = một Point Light, *Lamp* = Renderer của đèn (đổi màu khi thắng) |
| Ngọc | **Pearl Prefab** | đường kính ≈ 0,25 | **tâm** | gắn **Pearl View** (tự xoay). Ngọc lơ lửng 0,2 trên mặt ô |
| Mây | model con của `Board/Player` | cao ≈ 0,6, rộng ≤ 0,35 | **chân**, giữa | xóa collider. Đứng trên mặt ô hoặc mặt bè; không cao hơn 0,8 kẻo che hàng sau |
| Ô xem trước / gợi ý | **Preview / Route / Key Marker Prefab** | tấm phẳng 0,6–0,9 | tâm, nằm trên mặt phẳng XZ | material **Unlit, Transparent**, không collider, không đổ bóng |
| Thanh viền vùng | Zone Border View → **Bar Prefab** | hộp 1 × 1 × 1 | **tâm** | code kéo giãn theo cạnh; material Transparent để thấy độ mờ (vùng mở 0,35) |
| Ô nước | **Water Cell Prefab** | hộp 1 × 1 × 1 | đáy, giữa | code kéo cao tới mặt nước; không collider |

## 4. Giới hạn cho mobile

- **Tam giác:** khối đất ≤ 300; bè, cần gạt, ngọc ≤ 500; hải đăng, Mây ≤ 1 500. Một màn 7 × 11 kèm vành
  tường có khoảng 120 khối, nên giữ cả bàn cờ **dưới 40 000 tam giác**.
- **Texture:** 256 × 256 cho khối, 512 × 512 cho Mây / hải đăng. Gộp vào **một atlas** dùng chung nếu được.
  Nén ASTC 6×6 trên Android. Không cần normal map; vẽ bóng (AO) thẳng vào màu.
- **Material:** URP **Simple Lit** hoặc **Lit** với Smoothness thấp, ít material khác nhau để Unity gộp
  batch được (SRP Batcher). Chỉ nước và dấu đánh dấu là Transparent.
- **Bóng:** chỉ khối đất, bè và Mây đổ bóng. Tắt Cast Shadows cho ngọc, dấu, viền vùng.

## 5. Đọc được độ cao ở 48 dp

Ở pitch 50°, một ô rộng khoảng 54 dp nhưng chỉ cao khoảng 41 dp trên màn hình.
- **Màu mặt trên là tín hiệu chính:** 5 độ cao phải khác hẳn nhau về **độ sáng**, không chỉ về màu
  (bùn tối → cát ướt → cát khô → cỏ → đá sáng). Thử chụp màn hình rồi chuyển sang ảnh xám: vẫn phải
  phân biệt được.
- **Mặt Nam (mặt trước) cho biết khối cao bao nhiêu:** vẽ mỗi bậc 0,25 một **vạch ngang** trên mặt Nam
  (h2 có 2 vạch…), như các vạch đếm của bản 2D.
- Mặt trên để **trơn**, ít chi tiết: dấu xem trước, dấu gợi ý, ngọc và viền vùng đều nằm trên đó.
- Không trang trí nhô cao (cây, đá to) trên ô đi được: chúng che hàng phía sau và làm sai độ cao.
- Bè: mặt trên sáng, khác hẳn màu cát h2 (bè hay nằm trên ô h2). Viền bè tối để thấy rõ khe nước dưới đáy
  khi bè nổi.

---

## Phụ lục (12.2, tùy chọn): shader nước bằng Shader Graph

Bạn tự làm theo từng bước; không cần sửa code, chỉ thay material `M_Water`.

1. **Chuẩn bị:** Project Settings → Graphics → URP Asset (cả `Mobile_RPAsset` và `PC_RPAsset`) → tick
   **Depth Texture**. Create → Shader Graph → URP → **Lit Shader Graph**, đặt tên `SG_Water`.
2. **Graph Settings** (Graph Inspector): Surface Type = **Transparent**, Blending Mode = Alpha, Render Face = Front.
3. **Độ sâu:**
   - node **Scene Depth** (Sampling = Eye) − node **Screen Position** (Mode = Raw) tách kênh **A** (dùng node
     Split) → được khoảng cách từ mặt nước tới đáy phía sau, gọi là *Depth*;
   - **Divide** *Depth* cho property `Depth Range` (Float, mặc định 0,6) → **Saturate** → *DepthT*.
4. **Màu theo độ sâu:** property `Shallow Color` (xanh nhạt, alpha 0,35) và `Deep Color` (xanh đậm, alpha
   0,75) → node **Lerp** (T = *DepthT*) → nối RGB vào **Base Color**, kênh A vào **Alpha**.
5. **Bọt ở mép:**
   - **One Minus** của **Saturate**(*Depth* / `Foam Width` (mặc định 0,08)) → *Foam*;
   - **Multiply** *Foam* với node **Step** (Edge = 0,5, In = Gradient Noise UV × 12) để mép bọt lởm chởm;
   - **Add** kết quả vào Base Color (màu trắng) và vào Alpha.
6. **Gợn nhẹ:** node **Time** × 0,05 → **Add** vào UV của node **Gradient Noise** (Scale 8) → **Remap**
   (−0,02 … 0,02) → **Add** vào **Normal (Tangent Space)** qua node **Normal From Height** (Strength 0,05).
7. **Smoothness** = 0,9, **Metallic** = 0. Save Asset. Tạo material từ `SG_Water`, kéo vào
   **Water Cell Prefab** (hoặc thay material trong `M_Water`).

**Chi phí trên mobile:** Depth Texture tốn thêm một lượt vẽ độ sâu, và mỗi ô nước là một hộp trong suốt
riêng, nên số ô ngập là số lần vẽ chồng. Nếu máy tầm trung tụt dưới 60 fps: bỏ bước 6 (gợn) trước, rồi
giảm `Foam Width`; cuối cùng có thể tắt Depth Texture và giữ màu đơn như hiện tại.
