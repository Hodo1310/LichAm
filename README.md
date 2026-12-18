# Lịch âm Việt Nam

Lịch âm thay cho khay lịch của Windows 10 và Windows 11. Bấm vào đồng hồ trên thanh tác vụ là ra lịch có ngày âm, can chi, ngày hoàng đạo, tiết khí và giờ tốt.

**[Tải bản mới nhất](https://github.com/Hodo1310/LichAm/releases/latest)**, chọn file `VN_LichAm.exe` ở mục Assets rồi bấm đúp là tự cài. Miễn phí, không quảng cáo, không cần quyền Admin.

| Lịch | Sự kiện của bạn |
|---|---|
| ![Lịch âm](docs/lich.png) | ![Danh sách sự kiện](docs/su-kien.png) |

## Tính năng

**Xem lịch**
- Icon số ngày âm nằm cạnh đồng hồ. Bấm vào đồng hồ hoặc icon là mở lịch, hoặc bấm phím Win+Alt+L.
- Đang xem video toàn màn hình, trình chiếu hay chơi game thì bấm vào góc đồng hồ không mở lịch, nút của chương trình đó vẫn bấm được bình thường.
- Phần đầu lịch hiện ngày âm, can chi, ngày hoàng đạo hoặc hắc đạo, tiết khí và giờ tốt.
- Dưới đó là tối đa 4 dòng, mỗi ngày lễ hoặc sự kiện một dòng, xếp từ gần đến xa: của ngày đang chọn, các ngày trong 45 ngày tới, và Tết. Mỗi dòng có ngày và còn bao nhiêu ngày.
- Ô ngày có gạch xanh lá là ngày hoàng đạo, chấm cam là ngày lễ, chấm xanh dương là sự kiện bạn tự thêm.
- Lăn chuột hoặc bấm PageUp, PageDown để đổi tháng, phím mũi tên để chọn ngày, Home để về hôm nay.
- Màu lịch theo chế độ sáng, tối và màu nhấn của Windows.

**Ngày giỗ, sinh nhật**
- Bấm chuột phải vào một ngày trên lịch để thêm sự kiện. Ngày giỗ nên để theo âm lịch.
- Sự kiện lặp lại hằng năm. Mỗi ngày chương trình nhắc một lần các sự kiện sắp tới, nhắc trước bao nhiêu ngày thì bạn tự chọn.
- Giỗ rơi vào tháng nhuận thì tính vào tháng thường. Giỗ ngày 30 mà năm đó tháng thiếu thì tính vào ngày 29.
- Nhắc trước một ngày và đúng ngày mùng 1, ngày rằm. Không cần thì bỏ dấu ở "Nhắc trước mùng 1 và rằm" trong menu chuột phải.
- Bấm "Xuất ra lịch..." trong hộp Sự kiện để lưu file `.ics`, nhập vào Google Calendar (Cài đặt > Nhập và xuất) thì điện thoại cũng hiện và nhắc. Ngày âm lịch được tính sẵn 10 năm.

**Đổi ngày**
- Đổi ngày âm sang dương và ngược lại, có chọn tháng nhuận.

**Tự báo bản mới**
- Mỗi ngày chương trình hỏi GitHub một lần. Có bản mới thì hiện thông báo cạnh đồng hồ, chân lịch có thêm nút "Cập nhật ngay" và menu chuột phải có dòng "Cập nhật lên bản ...". Nút ở lại đến khi cập nhật xong. Bấm vào là tải và cài, sự kiện và cài đặt giữ nguyên.
- Muốn kiểm tra ngay thì bấm chuột phải vào icon số ngày âm, chọn "Kiểm tra bản mới". Không muốn được báo thì bỏ dấu ở "Tự báo bản mới".

Âm lịch tính theo thuật toán thiên văn của Hồ Ngọc Đức, múi giờ Việt Nam. Ngày hoàng đạo tính theo tháng âm lịch như phần lớn lịch vạn niên. Với việc lớn như khởi công, động thổ, bạn nên đối chiếu thêm với người xem ngày.

## Cài đặt

1. Tải file `VN_LichAm.exe` ở mục [Releases](https://github.com/Hodo1310/LichAm/releases/latest).
2. Bấm đúp vào file vừa tải. Chương trình tự cài rồi chạy, file tải về xoá được.

Chương trình được chép vào `%LOCALAPPDATA%\Programs\VN_LichAm`, có lối tắt ở menu Start và Desktop, tự chạy khi mở máy. Không cần quyền Admin, không cần cài thêm .NET. Vẫn có file zip kèm `Cai dat.cmd` cho ai quen cài kiểu cũ.

Sự kiện lưu ở `%APPDATA%\VN_LichAm\su_kien.txt`. Gỡ cài đặt ở Settings > Apps (tìm "Lịch âm Việt Nam"), danh sách sự kiện vẫn được giữ lại.

Từ bản 1.3, chương trình tự báo và tự cập nhật. Máy đang dùng bản 1.2 trở về trước thì tải bản mới cài đè một lần, sau đó không phải cài tay nữa.

## Hỏi đáp

**Windows báo "Windows protected your PC" khi cài?**
Chương trình chưa mua chữ ký số nên SmartScreen cảnh báo. Bấm "More info" rồi "Run anyway".

**Không thấy icon số ngày âm cạnh đồng hồ?**
Windows 11 thường giấu icon mới vào nhóm ẩn, là mũi tên ^ cạnh đồng hồ. Bấm vào mũi tên rồi kéo icon số ngày âm ra thanh tác vụ để lúc nào cũng thấy.

**Đổi máy có mất danh sách ngày giỗ không?**
Không mất nếu bạn chép file `%APPDATA%\VN_LichAm\su_kien.txt` sang máy mới.

## Build từ mã nguồn

Chạy `build.ps1` để biên dịch `VN_LichAm.exe` bằng trình biên dịch C# có sẵn trong Windows (.NET Framework 4). `dong_goi.ps1` biên dịch rồi đóng gói thành file zip kèm các file trong `dong_goi\`. Mỗi bản phát hành trên GitHub phải kèm cả file zip và file `VN_LichAm.exe`, vì phần tự cập nhật tải file exe. Kiểm thử nằm trong `tests\`. GitHub Actions tự biên dịch và chạy kiểm thử trên Windows mỗi lần đẩy lên nhánh `main` hoặc mở PR. Muốn phát hành thì tăng số phiên bản trong `src\AssemblyInfo.cs` rồi gộp vào `main`: GitHub tự tạo bản phát hành `v<phiên bản>` kèm `VN_LichAm.exe` và file zip, nội dung lấy từ lời nhắn của lần gộp. Không tăng số phiên bản thì không phát hành. Bản phát hành tạo tay trên trang GitHub mà chưa có file thì cũng được tự gắn file.

| Thư mục | Nội dung |
|---|---|
| `src\LunarCore.cs` | Tính âm lịch, can chi, đổi ngày âm dương |
| `src\Almanac.cs` | Ngày hoàng đạo, hắc đạo, giờ hoàng đạo, 24 tiết khí |
| `src\Holidays.cs` | Ngày lễ dương lịch và âm lịch |
| `src\Events.cs`, `src\EventsForm.cs` | Sự kiện của người dùng và nhắc ngày |
| `src\CalendarForm.cs`, `src\ConvertForm.cs`, `src\Theme.cs` | Giao diện lịch, đổi ngày, màu theo Windows |
| `src\ClockHook.cs`, `src\TrayApp.cs` | Bắt cú bấm vào đồng hồ, icon ở khay hệ thống |
| `src\Updater.cs` | Hỏi GitHub bản mới, tải `VN_LichAm.exe` và thay file đang chạy |
| `src\Installer.cs` | Tự cài khi bấm đúp file tải về, gỡ cài đặt từ Settings > Apps |
| `tests\` | Kiểm thử phần tính âm lịch và phần cập nhật |
| `src\app.ico`, `src\app.svg` | Icon chương trình và bản vẽ gốc |
| `docs\` | Ảnh chụp giao diện cho trang này |

## Giấy phép

Lịch âm Việt Nam phát hành theo giấy phép [MIT](LICENSE). Bạn được dùng, sửa và chia sẻ lại mã nguồn, kể cả cho việc thương mại, miễn là giữ lại dòng ghi tên tác giả và nội dung giấy phép.
