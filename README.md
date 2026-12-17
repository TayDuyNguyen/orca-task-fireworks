# Task Fireworks

Khi agent chuyển sang trạng thái `done`, Task Fireworks phát hiệu ứng trên cửa sổ **Orca Desktop cho Windows**. Bạn vẫn có thể gõ và bấm chuột trong lúc hiệu ứng chạy.

![Ông già Noel cưỡi tuần lộc băng qua 19 chùm pháo hoa nhiều màu](images/preview.webp)

*Hiệu ứng mặc định kéo dài 5,8 giây. Các ảnh minh họa dùng nền tối để bạn dễ xem màu sắc. Trong Orca, nền hiệu ứng trong suốt.*

## Cài đặt

Dùng Orca Desktop 1.4.312 trở lên trên Windows 64-bit có .NET Framework 4.x và WPF. Mở PowerShell và chạy lệnh sau.

```powershell
orca plugin install TayDuyNguyen/orca-task-fireworks
```

Orca sẽ liệt kê quyền truy cập và in lệnh xác nhận. Nếu đồng ý, chạy lại lệnh có `--approve` do Orca cung cấp.

## Chọn và xem thử hiệu ứng

1. Mở **Settings → Plugins → Task Fireworks → Hiệu ứng khi hoàn thành**.
2. Chọn hiệu ứng bạn thích hoặc **Ngẫu nhiên** để plugin chọn một trong sáu hiệu ứng mỗi lần chạy.
3. Nhấn **Ctrl+D** trong Orca hoặc bấm biểu tượng tên lửa trên thanh trạng thái để xem thử ngay.

| Pháo hoa và ông già Noel | Đại tiệc pháo hoa |
| --- | --- |
| ![Ông già Noel giữa màn pháo hoa](images/festival.png) | ![Pháo hoa nhiều tầng](images/fireworks.png) |
| **Ông già Noel cưỡi tuần lộc** | **Mưa pháo giấy** |
| ![Tuần lộc chạy ngang với vệt sao vàng](images/santa.png) | ![Pháo giấy nhiều màu rơi xuống](images/confetti.png) |
| **Mưa sao băng** | **Pháo hoa nhẹ** |
| ![Sao băng kéo đuôi sáng](images/meteors.png) | ![Năm chùm pháo hoa nhỏ](images/gentle.png) |

## Cách hoạt động

Plugin dùng quyền `agent:read` để nhận sự kiện `agent.status.changed` và `settings:own` để đọc lựa chọn của bạn. Nếu Orca cung cấp kết quả của agent chính, plugin chỉ phát hiệu ứng khi kết quả là `success`. Các lần báo hoàn tất trùng lặp trong cùng một lượt được bỏ qua.

Khi bật plugin, worker Node.js dùng trình biên dịch C# của .NET Framework trên máy để tạo chương trình vẽ WPF trong thư mục tạm. Chương trình này chạy khi có hiệu ứng, bám theo cửa sổ Orca và tự thoát sau vài giây. Nếu Orca đang thu nhỏ, hiệu ứng sẽ được bỏ qua.
