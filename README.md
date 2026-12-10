# PicPair

Game nối cặp (kiểu Onet) màn hình ngang cho **PC (Windows)** và **Android**, làm bằng **Unity 6000.0.70f1 (2D URP)**.
Mặc định là 30 sinh vật dễ thương nguyên bản; người chơi có thể **tải ảnh của mình** lên để làm ô hình (ảnh chỉ lưu trên máy, không cần tài khoản).

A landscape pair-connect puzzle for Windows and Android. Players can turn their own photos into tiles (stored on the device only).

## Mở dự án

1. Mở Unity Hub, chọn **Add project from disk**, trỏ tới thư mục này, dùng Unity **6000.0.70f1**.
2. Mở scene `Assets/PicPair/Scenes/Main.unity` và bấm Play. (Game tự dựng toàn bộ giao diện bằng code, nên scene nào cũng chạy được.)

Menu **PicPair** trong editor:

| Lệnh | Việc làm |
|---|---|
| Generate Art | Vẽ lại toàn bộ sprite (ô, nút, icon, sinh vật) từ code |
| Setup > 2. Configure Project | Tạo font, scene, cấu hình Player (màn ngang, Android ID...) |
| Build > Windows / Android APK | Build ra thư mục `Builds/` |

## Luật chơi

- Nối hai ô giống nhau bằng đường gấp khúc tối đa 2 lần, đường có thể đi vòng ra ngoài viền bàn.
- Thanh thời gian, 3 gợi ý, 2 lần xáo, 1 lần đóng băng thời gian mỗi màn. Combo nhanh được cộng điểm, cộng giờ và thưởng gợi ý.
- Hết giờ được hồi sinh +30 giây một lần. Thắng được 1 đến 3 sao theo thời gian còn lại.

### Giai đoạn cơ chế (vô hạn màn)

| Màn | Cơ chế |
|---|---|
| 1 đến 5 | Cổ điển: ô đứng yên |
| 6 đến 10 | Rơi xuống lấp chỗ trống |
| 11 đến 15 | Trượt ngang (trái hoặc phải), xuất hiện ô băng |
| 16 đến 20 | Dồn vào giữa hoặc tản ra mép (ngang/dọc) |
| 21 trở đi | Hỗn loạn: luật ngẫu nhiên mỗi màn, thêm đá chắn đường và băng nhiều hơn |

**Luôn giải được:** bàn được dựng ngược (chơi thử bố cục đến hết mà không quan tâm hình, rồi gán cùng một hình cho mỗi cặp đã gỡ), nên mỗi màn chắc chắn có lời giải. Nếu người chơi đi vào thế bí, game tự xáo lại bằng cùng cách dựng đó.

## Cấu trúc code

```
Assets/PicPair/
  Scripts/Core      Luật chơi thuần C# (không phụ thuộc Unity): Board, Solver, LevelGenerator
  Scripts/Game      BoardView, TileView, GameScreen, Fx (hạt, chữ bay)
  Scripts/UI        App (khởi động, điều hướng), UIKit, Tween, các màn hình và hộp thoại
  Scripts/Services  Loc (Anh/Việt), SaveSystem, AudioFx (âm thanh tổng hợp), Haptics, Art
  Scripts/Images    Chọn ảnh, cắt vuông, bo góc, lưu ảnh người chơi
  Editor            ArtGenerator + Creatures (vẽ sprite bằng SDF), ProjectSetup, SpriteImport
  Tests/Editor      Test EditMode cho luật chơi
```

Thêm chuỗi ngôn ngữ: sửa bảng trong `Scripts/Services/Loc.cs`.
Thêm hình sinh vật mới vào bộ gốc: đặt PNG 256x256 trong `Resources/PicPair/Sprites/creatures/extra/` để ArtGenerator không ghi đè. Pokémon cổ điển (`creatures/pokemon/`), minh họa truyện tranh (`creatures/storybook/`) và món ăn pixel (`creatures/foodpixel/`) là các lựa chọn độc lập trong hộp thoại **Chọn bộ ảnh**.

## Ảnh người chơi

- PC: hộp thoại chọn file của Windows (chọn nhiều ảnh).
- Android: thư viện mã nguồn mở [NativeGallery](https://github.com/yasirkula/UnityNativeGallery) (đã khai báo trong `Packages/manifest.json`).
- Ảnh được cắt vuông 256 px, bo góc và lưu trong `Application.persistentDataPath/PicPair/photos`.

## Giấy phép tài nguyên

- Font SN Pro: SIL Open Font License (`Resources/PicPair/Fonts/SNPro-OFL.txt`).
- 40 hình thú gốc được dựng bằng code; các pack riêng gồm 20 hình đồ chơi 3D, 20 hình truyện tranh, 20 món ăn pixel và bộ Pokémon cổ điển (xem các file nguồn tương ứng trong `ArtSource/`). Màn nối cặp lưu trạng thái chưa hoàn thành để tiếp tục từ hộp thoại chọn bộ ảnh. Âm thanh hiện được tổng hợp trong dự án; hiệu ứng sai có thể nạp clip `Resources/PicPair/Audio/OhNo`. Bộ Pokémon dùng sprite FireRed/LeafGreen và Emerald lấy từ Pokémon Database; Pokémon thuộc quyền của Nintendo, Game Freak và The Pokémon Company. Xem `ArtSource/pokemon-sprite-source.txt`.
