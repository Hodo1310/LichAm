# Lịch âm Việt Nam

Lịch âm thay cho khay lịch của Windows 10 và Windows 11. Bấm vào đồng hồ trên thanh tác vụ là ra lịch có ngày âm, can chi, ngày hoàng đạo, tiết khí và giờ tốt.

**[Tải bản mới nhất (VN_LichAm_1.2.zip)](https://github.com/Hodo1310/LichAm/releases/latest)**

## Tính năng

- Icon số ngày âm cạnh đồng hồ, bấm vào đồng hồ hoặc icon để mở lịch.
- Phần đầu lịch hiện ngày âm, can chi, ngày hoàng đạo hoặc hắc đạo, tiết khí và giờ tốt của ngày đang chọn.
- Ô ngày có gạch xanh lá là ngày hoàng đạo, chấm cam là ngày lễ, chấm xanh dương là sự kiện bạn tự thêm.
- Thêm ngày giỗ, sinh nhật bằng chuột phải vào ngày trên lịch. Ngày giỗ để theo âm lịch. Mỗi ngày chương trình nhắc một lần các sự kiện sắp tới.
- Đổi ngày âm sang dương và ngược lại.
- Lăn chuột hoặc PageUp, PageDown để đổi tháng, phím mũi tên để chọn ngày, Home để về hôm nay.

Ngày hoàng đạo tính theo tháng âm lịch như phần lớn lịch vạn niên. Với việc lớn như khởi công, động thổ, nên đối chiếu thêm với người xem ngày.

## Cài đặt

1. Tải file zip ở mục [Releases](https://github.com/Hodo1310/LichAm/releases/latest) và giải nén cả thư mục ra một chỗ, ví dụ Desktop. Đừng chạy thẳng trong file zip.
2. Bấm đúp vào `Cai dat.cmd`.
3. Nếu Windows hiện bảng "Windows protected your PC", bấm "More info" rồi "Run anyway". Bảng này hiện vì chương trình chưa mua chữ ký số.

Chương trình được chép vào `%LOCALAPPDATA%\Programs\VN_LichAm`, có lối tắt trong menu Start và tự chạy khi mở máy. Không cần quyền quản trị, không cần cài thêm .NET.

Windows 11 thường giấu icon mới vào nhóm ẩn (mũi tên ^ cạnh đồng hồ). Bấm vào mũi tên rồi kéo icon số ngày âm ra thanh tác vụ để lúc nào cũng thấy.

Sự kiện lưu ở `%APPDATA%\VN_LichAm\su_kien.txt`. Chép file này sang máy mới là có lại danh sách. Gỡ cài đặt bằng `Go cai dat.cmd`, danh sách sự kiện vẫn được giữ lại.

## Build từ mã nguồn

Chạy `build.ps1` để biên dịch `VN_LichAm.exe` bằng trình biên dịch C# có sẵn trong Windows (.NET Framework 4). `dong_goi.ps1` biên dịch rồi đóng gói thành file zip kèm các file trong `dong_goi\`. Kiểm thử phần tính âm lịch nằm trong `tests\`.
