using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;

public static class InvoicePdfGenerator
{
    public static byte[] GenerateInvoicePdf(InvoiceResponse invoice, IWebHostEnvironment env)
    {
        // Bật debug mode để dễ dàng phát hiện lỗi
        QuestPDF.Settings.EnableDebugging = true;

        // Cấu hình License QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;

        // Đường dẫn logo
        var relativePath = "Templates/Images/Logo_ADSFO.png";
        var fullPath = Path.Combine(env.ContentRootPath, relativePath);

        // Đọc ảnh logo thành mảng byte
        byte[] imageBytes = null;
        if (File.Exists(fullPath))
        {
            imageBytes = File.ReadAllBytes(fullPath);
        }

        // ===== Tạo tài liệu PDF =====
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(11));

                // ===== Header =====
                page.Header().PaddingBottom(5).Row(row =>
                {
                    // Logo - sử dụng cách tiếp cận đơn giản hơn
                    if (imageBytes != null)
                    {
                        row.ConstantColumn(80).Image(imageBytes, ImageScaling.FitArea);
                    }
                    else
                    {
                        row.ConstantColumn(80).Height(40).Background(Colors.Grey.Lighten2)
                            .Text("Logo ADSFO").FontSize(10).FontColor(Colors.Grey.Darken2);
                    }

                    // Thông tin công ty - đặt ColumnSpan để tránh xung đột kích thước
                    row.RelativeColumn(2).Padding(5).Column(col =>
                    {
                        col.Spacing(4);
                        col.Item().Text("Hệ Thống Cửa Tích Hợp AI Cho Văn Phòng")
                            .FontSize(13).Bold();
                        col.Item().Text("ADSFO")
                            .FontSize(10).FontColor(Colors.Grey.Darken1);
                    });

                    // Tiêu đề "HÓA ĐƠN"
                    row.RelativeColumn().AlignRight().AlignBottom()
                        .Text("HÓA ĐƠN").FontSize(18).Bold().FontColor(Colors.Blue.Medium);
                });

                // ===== Nội dung chính =====
                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    // Thông tin Hóa đơn & Đơn hàng
                    col.Item().Row(row =>
                    {
                        // Bên trái: Thông tin hóa đơn
                        row.RelativeColumn().Column(c =>
                        {
                            c.Spacing(5);
                            c.Item().Text($"Mã hóa đơn: {invoice.InvoiceCode}");
                            c.Item().Text($"Ngày lập: {invoice.InvoiceDate:dd/MM/yyyy}");
                            c.Item().Text($"Phương thức thanh toán: {invoice.PaymentMethod}");
                            c.Item().Text($"Trạng thái thanh toán: {invoice.PaymentStatus}");
                        });

                        // Bên phải: Thông tin đơn hàng
                        row.RelativeColumn().Column(c =>
                        {
                            c.Spacing(5);
                            c.Item().Text($"Mã đơn hàng: {invoice.OrderCode}");
                            c.Item().Text($"Trạng thái đơn hàng: {invoice.OrderStatus}");
                            c.Item().Text($"Tổng nhân viên: {invoice.TotalMaxEmployees}");
                            c.Item().Text($"Tổng thiết bị: {invoice.TotalDevices}");
                        });
                    });

                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    // Danh sách gói Subscription
                    col.Item().Text("Danh sách gói Subscription")
                        .FontSize(13)
                        .Bold()
                        .Underline();

                    // Table với khoảng cách được điều chỉnh
                    col.Item().MinimalBox().Table(table =>
                    {
                        // Định nghĩa cột với khoảng cách tốt hơn
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(25); // Số thứ tự
                            columns.RelativeColumn(3); // Tên gói
                            columns.RelativeColumn(2); // Loại gói
                            columns.RelativeColumn(2); // Nhân viên tối đa - tăng kích thước
                            columns.ConstantColumn(10); // Khoảng trống giữa hai cột
                            columns.RelativeColumn(2); // Số thiết bị
                            columns.RelativeColumn(2); // Thời gian
                        });

                        // Header của bảng - Padding để tạo khoảng cách
                        table.Header(header =>
                        {
                            header.Cell().Padding(2).Text("#").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Tên gói").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Loại gói").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Nhân viên tối đa").FontSize(10).Bold();
                            header.Cell().Padding(2).Background(Colors.White); // Cột trống tạo khoảng cách
                            header.Cell().Padding(2).Text("Số thiết bị").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Thời gian").FontSize(10).Bold();

                            // Style cho header
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black); // Cột khoảng cách
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                            header.Cell().BorderBottom(1).BorderColor(Colors.Black);
                        });

                        // Duyệt qua các Subscription với padding
                        int index = 1;
                        foreach (var sub in invoice.Subscriptions)
                        {
                            table.Cell().Padding(2).Text(index++.ToString()).FontSize(9);
                            table.Cell().Padding(2).Text(sub.SubscriptionName).FontSize(9);
                            table.Cell().Padding(2).Text(sub.PackageType).FontSize(9);
                            table.Cell().Padding(2).AlignLeft().Text(sub.MaxEmployees.ToString()).FontSize(9);
                            table.Cell().Padding(2).Background(Colors.White); // Cột trống tạo khoảng cách
                            table.Cell().Padding(2).AlignLeft().Text(sub.DeviceCount.ToString()).FontSize(9);
                            table.Cell().Padding(2).Text($"{sub.DurationMonths} tháng").FontSize(9);
                        }
                    });

                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    // Tính tổng tiền
                    col.Item().PaddingTop(5).Grid(grid =>
                    {
                        grid.Columns(12);

                        grid.Item(8).AlignRight().Text("Tổng tiền:").Bold();

                        double totalPrice = invoice.TotalPrice;

                        // Định dạng tiền theo VND
                        // Sử dụng string.Format với N0 để hiển thị số không có phần thập phân
                        // và thêm "đ" hoặc "VND" ở cuối
                        string formattedPrice = string.Format("{0:N0} đ", totalPrice);
                        // Hoặc có thể dùng: string formattedPrice = string.Format("{0:N0} VND", totalPrice);

                        grid.Item(4).AlignLeft().Text(formattedPrice).Bold();
                    });

                    // Mô tả - đảm bảo không bị tràn
                    if (!string.IsNullOrEmpty(invoice.Description))
                    {
                        col.Item().PaddingTop(5).Text(text =>
                        {
                            text.Span("Mô tả: ").FontSize(11).Bold();
                            text.Span(invoice.Description).FontSize(11).FontColor(Colors.Grey.Darken1);
                        });
                    }
                });

                // ===== Footer =====
                page.Footer().AlignCenter().PaddingTop(10)
                    .Text("Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!").FontSize(10);
            });
        });

        // Tạo PDF dưới dạng mảng byte
        return document.GeneratePdf();
    }
}