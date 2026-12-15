# evd

Chạy Codex CLI trong terminal tích hợp của Visual Studio trên Windows x64. Mở **Tools → evd** để bắt đầu ngay tại thư mục solution.

**[Tải evd.vsix](https://github.com/bn4g2003/codex-in-vs/releases/latest/download/evd.vsix)** · [Bộ chuyển dữ liệu](https://github.com/bn4g2003/codex-in-vs/releases/latest/download/evd-setup.zip) · [Hướng dẫn tiếng Việt](HUONG-DAN.md)

## Cài nhanh

1. Nếu muốn dùng lại lịch sử và skills trong `%USERPROFILE%\.codex`, làm theo [hướng dẫn chuyển dữ liệu](HUONG-DAN.md#chuyen-du-lieu) trước lần mở evd đầu tiên.
2. Đóng Visual Studio, chạy `evd.vsix`, chọn phiên bản IDE và bấm **Install** hoặc **Update**.
3. Mở solution, chọn **Tools → evd** và đăng nhập theo hướng dẫn của CLI nếu được yêu cầu.

Đã thử trên Visual Studio 2022 Community 17.8 x64. Manifest cho phép cài trên Visual Studio 2026 x64. Phần tích hợp terminal trên VS 2026 chưa được kiểm thử.

## Build từ mã nguồn

Gói phát hành có sẵn Codex CLI 0.177.3. Để tự build, cài Visual Studio 2022 với MSBuild, .NET Framework 4.7.2 targeting pack, Node.js và npm. Trong Developer PowerShell tại thư mục repo, chạy các lệnh sau.

```powershell
npm.cmd install --prefix obj/vendor --no-save --ignore-scripts @openai/codex@0.177.3-win32-x64
New-Item -ItemType Directory -Path runtime -Force
Copy-Item 'obj/vendor/node_modules/@openai/codex/vendor/x86_64-pc-windows-msvc/*' runtime -Recurse -Force
MSBuild.exe evd.csproj /restore /p:Configuration=Release
```

File đầu ra nằm tại `bin\Release\net472\evd.vsix`. Thư mục `runtime` chứa các tệp nhị phân được tải về khi chuẩn bị build.

[OpenAI Codex](https://github.com/openai/codex/tree/rust-v0.177.3) được phân phối theo [Apache License 2.0](CODEX-LICENSE.txt). Xem [thông báo bản quyền Codex](CODEX-NOTICE.txt).
