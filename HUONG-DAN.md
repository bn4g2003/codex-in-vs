# Hướng dẫn sử dụng evd

## Cài đặt và mở CLI

Tải [evd.vsix](https://github.com/bn4g2003/codex-in-vs/releases/latest/download/evd.vsix), đóng Visual Studio, mở file và làm theo VSIX Installer. Nếu đang dùng Solution Assistant, trình cài sẽ nhận diện evd là bản cập nhật.

Mở solution rồi chọn **Tools → evd**. Khi chưa mở solution, chọn thư mục dự án trong hộp thoại. Tab terminal mang tên thư mục. Mở lại lệnh trong cùng workspace sẽ đưa tab đang chạy lên trước. Đăng nhập theo hướng dẫn trong terminal ở lần chạy đầu tiên.

## Gửi yêu cầu và chỉnh sửa file

Nhập yêu cầu rồi nhấn **Enter**. Khi muốn sửa trực tiếp, ghi rõ tên file và kết quả cần lưu. Ví dụ:

> Tạo main.cpp trong thư mục hiện tại, viết chương trình C++ nhập họ tên bằng std::getline rồi in lời chào. Lưu file và kiểm tra kết quả.

evd chạy với `--no-daemon --sandbox workspace-write --ask-for-approval on-request`. Nếu CLI chờ xác nhận, xem thao tác và chọn phương án trong terminal. Khi Visual Studio báo file đã thay đổi bên ngoài, chọn tải lại sau khi kiểm tra các chỉnh sửa chưa lưu.

| Lệnh | Công dụng |
| --- | --- |
| `/model` | Chọn model và mức suy luận |
| `/new` | Bắt đầu chat mới |
| `/resume` | Mở lại chat đã lưu |
| `/compact` | Rút gọn ngữ cảnh của phiên hiện tại |
| `/permissions` | Xem và chỉnh quyền |
| `/status` | Xem thông tin phiên |
| `/quit` | Thoát CLI |

Gõ `/` để xem danh sách lệnh của phiên bản đi kèm. evd đặt thanh trạng thái dưới ô nhập ở chế độ trống khi khởi chạy.

<a id="chuyen-du-lieu"></a>
## Chuyển dữ liệu

Bước này tùy chọn. Chạy trước khi mở evd lần đầu để tránh tạo sẵn thư mục đích. Cần Python 3.12 trở lên với lệnh `python.exe` và hai thư mục trên cùng ổ đĩa.

1. Tải và giải nén [evd-setup.zip](https://github.com/bn4g2003/codex-in-vs/releases/latest/download/evd-setup.zip). Giữ `evd-setup.cmd` và `evd-migrate.py` cùng thư mục.
2. Thoát Visual Studio, Codex CLI và Codex Desktop, kể cả biểu tượng chạy nền. Sao lưu thư mục `%USERPROFILE%\.codex` ở nơi riêng tư nếu cần.
3. Chạy `evd-setup.cmd`. Script chuyển nguyên thư mục sang `%LOCALAPPDATA%\evd\Profile`, gồm skills, lịch sử, cấu hình và thông tin đăng nhập. Script cập nhật đường dẫn lịch sử SQLite và đặt `CODEX_HOME` cho tài khoản Windows.
4. Đăng xuất Windows rồi đăng nhập lại. Mở **Tools → evd**, kiểm tra lịch sử bằng `/resume` trong thư mục dự án tương ứng.

Script chuyển các launcher npm của `@openai/codex` vào `%LOCALAPPDATA%\evd\npm-backup`. Các công cụ npm khác tiếp tục dùng PATH hiện có. Để kiểm tra, mở CMD thường và chạy `where codex`. Nếu còn kết quả, xem đường dẫn của bản CLI khác được phát hiện.

Profile cũ tại `%LOCALAPPDATA%\SolutionAssistant\Profile` được giữ riêng. evd dùng profile đó khi thư mục mới chưa tồn tại. Nếu cả nguồn và đích đã có dữ liệu, script dừng để tránh ghi đè. Các ứng dụng tự đặt đường dẫn riêng có thể tạo lại `.codex`.

### Kiểm tra và hoàn tác

Mở CMD trong thư mục đã giải nén. Dùng `evd-setup.cmd --check` để xem đường dẫn và kiểm tra lệnh trên PATH. Để hoàn tác sau khi chuyển, đóng các ứng dụng như ở bước 2 rồi chạy `evd-setup.cmd --undo`. Script chuyển profile và các launcher do nó lưu về vị trí cũ, đồng thời gỡ biến CODEX_HOME ở cấp người dùng. Đăng xuất Windows rồi đăng nhập lại.

## Gỡ extension

Vào **Extensions → Manage Extensions → Installed**, chọn **evd → Uninstall** rồi đóng IDE. Dữ liệu profile được lưu ngoài thư mục cài đặt.
