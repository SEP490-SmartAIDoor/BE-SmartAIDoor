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

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(11));

                // Header
                page.Header().PaddingBottom(5).Row(row =>
                {
                    // Logo
                    if (imageBytes != null)
                    {
                        row.ConstantColumn(80).Image(imageBytes, ImageScaling.FitArea);
                    }
                    else
                    {
                        row.ConstantColumn(80).Height(40).Background(Colors.Grey.Lighten2)
                            .Text("Logo ADSFO").FontSize(10).FontColor(Colors.Grey.Darken2);
                    }

                    // Thông tin công ty (có thể bao gồm tên công ty, tổ chức nếu cần)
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

                // Nội dung chính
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
                            // Thêm thông tin Company và Organization
                            c.Item().Text($"Công ty: {invoice.CompanyName}");
                            c.Item().Text($"Tổ chức: {invoice.OrganizationName}");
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

                    col.Item().MinimalBox().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(25); // Số thứ tự
                            columns.RelativeColumn(3); // Tên gói
                            columns.RelativeColumn(2); // Loại gói
                            columns.RelativeColumn(2); // Nhân viên tối đa
                            columns.ConstantColumn(10); // Khoảng trống
                            columns.RelativeColumn(2); // Số thiết bị
                            columns.RelativeColumn(2); // Thời gian
                        });

                        table.Header(header =>
                        {
                            header.Cell().Padding(2).Text("#").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Tên gói").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Loại gói").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Nhân viên tối đa").FontSize(10).Bold();
                            header.Cell().Padding(2).Background(Colors.White);
                            header.Cell().Padding(2).Text("Số thiết bị").FontSize(10).Bold();
                            header.Cell().Padding(2).Text("Thời gian").FontSize(10).Bold();
                        });

                        int index = 1;
                        foreach (var sub in invoice.Subscriptions)
                        {
                            table.Cell().Padding(2).Text(index++.ToString()).FontSize(9);
                            table.Cell().Padding(2).Text(sub.SubscriptionName).FontSize(9);
                            table.Cell().Padding(2).Text(sub.PackageType).FontSize(9);
                            table.Cell().Padding(2).AlignLeft().Text(sub.MaxEmployees.ToString()).FontSize(9);
                            table.Cell().Padding(2).Background(Colors.White);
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
                        string formattedPrice = string.Format("{0:N0} đ", totalPrice);
                        grid.Item(4).AlignLeft().Text(formattedPrice).Bold();
                    });

                    // Mô tả
                    if (!string.IsNullOrEmpty(invoice.Description))
                    {
                        col.Item().PaddingTop(5).Text(text =>
                        {
                            text.Span("Mô tả: ").FontSize(11).Bold();
                            text.Span(invoice.Description).FontSize(11).FontColor(Colors.Grey.Darken1);
                        });
                    }
                });

                // Footer
                page.Footer().AlignCenter().PaddingTop(10)
                    .Text("Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!").FontSize(10);
            });
        });

        return document.GeneratePdf();
    }
}