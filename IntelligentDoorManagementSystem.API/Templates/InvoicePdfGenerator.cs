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
        // Cấu hình License QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;
        // QuestPDF.Settings.EnableDebugging = true; // Bật nếu cần debug layout

        // Đường dẫn logo (nếu có sẵn)
        var relativePath = "Templates/Images/Logo_ADSFO.png";
        var fullPath = Path.Combine(env.ContentRootPath, relativePath);

        // Đọc ảnh logo thành mảng byte
        byte[] imageBytes = null;
        if (File.Exists(fullPath))
        {
            imageBytes = File.ReadAllBytes(fullPath);
        }

        // Thông tin công ty (tiếng Việt)
        const string companyName = "Hệ Thống Cửa Tích Hợp AI Cho Văn Phòng";
        const string companyAbbr = "ADSFO";

        // ===== Tạo tài liệu PDF =====
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);

                // ===== Header: Logo + Thông tin công ty + Tiêu đề "HÓA ĐƠN" =====
                page.Header().Row(row =>
                {
                    if (imageBytes != null)
                    {
                        row.ConstantColumn(100).Element(logoCol =>
                        {
                            logoCol.AlignMiddle();
                            logoCol.Image(imageBytes, ImageScaling.FitWidth);
                        });
                    }
                    else
                    {
                        row.ConstantColumn(100).Element(logoCol =>
                        {
                            logoCol.AlignMiddle();
                            logoCol.Background(Colors.Grey.Lighten2)
                                .Height(50)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("Logo ADSFO")
                                .FontSize(10)
                                .FontColor(Colors.Grey.Darken2);
                        });
                    }

                    row.RelativeColumn().Element(companyCol =>
                    {
                        companyCol.PaddingLeft(10).Column(col =>
                        {
                            col.Item().Text("Hệ Thống Cửa Tích Hợp AI Cho Văn Phòng")
                                .FontSize(14).Bold();
                            col.Item().Text("ADSFO")
                                .FontSize(10).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    row.RelativeColumn().Element(titleCol =>
                    {
                        titleCol.AlignRight().AlignBottom()
                            .Text("HÓA ĐƠN")
                            .FontSize(20).Bold()
                            .FontColor(Colors.Blue.Medium);
                    });
                });

                // ===== Nội dung chính =====
                page.Content().Column(col =>
                {
                    col.Spacing(15);

                    // Thông tin Hóa đơn & Đơn hàng
                    col.Item().Row(row =>
                    {
                        // Bên trái: Thông tin hóa đơn
                        row.RelativeColumn().Element(left =>
                        {
                            left.Column(c =>
                            {
                                c.Item().Text($"Mã hóa đơn: {invoice.InvoiceCode}")
                                    .FontSize(12);
                                c.Item().Text($"Ngày lập: {invoice.InvoiceDate:dd/MM/yyyy}")
                                    .FontSize(12);
                                c.Item().Text($"Phương thức thanh toán: {invoice.PaymentMethod}")
                                    .FontSize(12);
                                c.Item().Text($"Trạng thái thanh toán: {invoice.PaymentStatus}")
                                    .FontSize(12);
                            });
                        });

                        // Bên phải: Thông tin đơn hàng
                        row.RelativeColumn().Element(right =>
                        {
                            right.Column(c =>
                            {
                                c.Item().Text($"Mã đơn hàng: {invoice.OrderCode}")
                                    .FontSize(12);
                                c.Item().Text($"Trạng thái đơn hàng: {invoice.OrderStatus}")
                                    .FontSize(12);
                                c.Item().Text($"Tổng nhân viên: {invoice.TotalMaxEmployees}")
                                    .FontSize(12);
                                c.Item().Text($"Tổng thiết bị: {invoice.TotalDevices}")
                                    .FontSize(12);
                            });
                        });
                    });

                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    // Danh sách gói Subscription
                    col.Item().Text("Danh sách gói Subscription")
                          .FontSize(14)
                          .Bold()
                          .Underline();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30); // Số thứ tự
                            columns.RelativeColumn();    // Tên gói
                            columns.RelativeColumn();    // Loại gói
                            columns.RelativeColumn();    // Nhân viên tối đa
                            columns.RelativeColumn();    // Số thiết bị
                            columns.RelativeColumn();    // Thời gian
                        });

                        // Header của bảng
                        table.Header(header =>
                        {
                            header.Cell().Text("#").Bold();
                            header.Cell().Text("Tên gói").Bold();
                            header.Cell().Text("Loại gói").Bold();
                            header.Cell().Text("Nhân viên tối đa").Bold();
                            header.Cell().Text("Số thiết bị").Bold();
                            header.Cell().Text("Thời gian").Bold();
                        });

                        // Duyệt qua các Subscription
                        int index = 1;
                        foreach (var sub in invoice.Subscriptions)
                        {
                            table.Cell().Text(index++.ToString());
                            table.Cell().Text(sub.SubscriptionName);
                            table.Cell().Text(sub.PackageType);
                            table.Cell().Text(sub.MaxEmployees.ToString());
                            table.Cell().Text(sub.DeviceCount.ToString());
                            table.Cell().Text($"{sub.DurationMonths} tháng");
                        }
                    });

                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                    // Tính tổng tiền
                    col.Item().Row(row =>
                    {
                        row.RelativeColumn().Text("Tổng tiền:")
                            .FontSize(12)
                            .AlignRight()
                            .Bold();
                        double totalPrice = invoice.TotalPrice;
                        row.ConstantColumn(100)
                            .Text($"{totalPrice:C}")
                            .FontSize(12)
                            .AlignRight()
                            .Bold();
                    });

                    // Mô tả
                    col.Item().Text($"Mô tả: {invoice.Description}")
                          .FontSize(12)
                          .FontColor(Colors.Grey.Darken1);
                });

                // ===== Footer =====
                page.Footer().Element(footer =>
                {
                    footer.AlignCenter();
                    footer.Text("Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!")
                          .FontSize(10);
                });
            });
        });

        // Tạo PDF dưới dạng mảng byte
        return document.GeneratePdf();
    }
}
