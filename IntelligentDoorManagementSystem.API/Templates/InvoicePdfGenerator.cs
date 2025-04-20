using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

public static class InvoicePdfGenerator
{
    // Color palette for modern design
    private static class BrandColors
    {
        public static Color Primary = Colors.Blue.Medium;
        public static Color Secondary = Colors.Grey.Lighten3;
        public static Color Accent = Colors.Blue.Lighten2;
        public static Color Text = Colors.Grey.Darken4;
        public static Color TextSecondary = Colors.Grey.Darken1;
        public static Color Border = Colors.Grey.Lighten3;
        public static Color Success = Colors.Green.Medium;
        public static Color Warning = Colors.Orange.Medium;
        public static Color Error = Colors.Red.Medium;
    }

    public static byte[] GenerateInvoicePdf(InvoiceResponse invoice, IWebHostEnvironment env)
    {
        QuestPDF.Settings.EnableDebugging = true;
        QuestPDF.Settings.License = LicenseType.Community;

        var relativePath = "Templates/Images/Logo_ADSFO.png";
        var fullPath = Path.Combine(env.ContentRootPath, relativePath);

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
                page.Margin(40);
                page.DefaultTextStyle(x => x
                    .FontSize(10)
                    .FontColor(BrandColors.Text)
                    .FontFamily("Segoe UI"));

                // Top Header with brand color accent
                page.Header().Element(header =>
                {
                    header.Column(column =>
                    {
                        column.Item().Row(row => { row.RelativeColumn().Height(8).Background(BrandColors.Primary); });

                        column.Item().PaddingTop(20).Row(row =>
                        {
                            row.ConstantColumn(100).Element(logo =>
                            {
                                if (imageBytes != null)
                                {
                                    logo.Image(imageBytes, ImageScaling.FitArea);
                                }
                                else
                                {
                                    logo.Height(50).Background(BrandColors.Secondary)
                                        .AlignCenter().AlignMiddle()
                                        .Text("ADSFO").FontSize(16).Bold().FontColor(BrandColors.Primary);
                                }
                            });

                            row.RelativeColumn(2).PaddingLeft(10).Element(companyInfo =>
                            {
                                companyInfo.Column(col =>
                                {
                                    col.Item().Text("Hệ Thống Cửa Tích Hợp AI Cho Văn Phòng")
                                        .FontSize(16).Bold().FontColor(BrandColors.Primary);
                                    col.Item().Text("ADSFO - AI-Integrated Door System for Offices")
                                        .FontSize(10).FontColor(BrandColors.TextSecondary);
                                    col.Item().Text("adsfoproject2025@gmail.com | https://fe-smartaidoor.vercel.app")
                                        .FontSize(9).FontColor(BrandColors.TextSecondary);
                                });
                            });

                            row.RelativeColumn().AlignRight().Element(invoiceLabel =>
                            {
                                invoiceLabel.Column(col =>
                                {
                                    col.Item().AlignRight().Text("HÓA ĐƠN")
                                        .FontSize(24).Bold().FontColor(BrandColors.Primary);

                                    col.Item().AlignRight().Text($"#{invoice.InvoiceCode}")
                                        .FontSize(12).FontColor(BrandColors.TextSecondary);
                                });
                            });
                        });
                    });
                });

                // Content
                page.Content().PaddingVertical(30).Column(col =>
                {
                    col.Spacing(20);

                    // Invoice Information - Card-like section
                    col.Item().Background(Colors.Grey.Lighten5).Border(1).BorderColor(BrandColors.Border).Padding(15)
                        .Column(infoCard =>
                        {
                            infoCard.Spacing(15);

                            infoCard.Item().Row(row =>
                            {
                                // Left column - Invoice info
                                row.RelativeColumn().Element(leftCol =>
                                {
                                    leftCol.Column(c =>
                                    {
                                        c.Item().Text("THÔNG TIN HÓA ĐƠN")
                                            .FontSize(12).Bold().FontColor(BrandColors.Primary);

                                        c.Item().PaddingTop(5).Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn();
                                                columns.RelativeColumn();
                                            });

                                            table.Cell().Text("Mã hóa đơn:").SemiBold();
                                            table.Cell().Text(invoice.InvoiceCode);

                                            table.Cell().Text("Ngày lập:").SemiBold();
                                            table.Cell().Text(invoice.InvoiceDate.ToString("dd/MM/yyyy"));

                                            table.Cell().Text("Phương thức:").SemiBold();
                                            table.Cell().Text(invoice.PaymentMethod);

                                            table.Cell().Text("Trạng thái:").SemiBold();
                                            table.Cell().Text(text =>
                                            {
                                                var (color, displayText) = invoice.PaymentStatus switch
                                                {
                                                    PaymentStatus.COMPLETED => (BrandColors.Success, "Đã hoàn thành"),
                                                    PaymentStatus.PENDING => (BrandColors.Warning, "Đang chờ xử lý"),
                                                    PaymentStatus.FAILED => (BrandColors.Error, "Thất bại"),
                                                    _ => (BrandColors.TextSecondary, invoice.PaymentStatus.ToString())
                                                };

                                                text.Span(displayText).FontColor(color);
                                            });
                                        });
                                    });
                                });

                                // Right column - Order info
                                row.RelativeColumn().Element(rightCol =>
                                {
                                    rightCol.Column(c =>
                                    {
                                        c.Item().Text("THÔNG TIN ĐƠN HÀNG")
                                            .FontSize(12).Bold().FontColor(BrandColors.Primary);

                                        c.Item().PaddingTop(5).Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn();
                                                columns.RelativeColumn();
                                            });

                                            table.Cell().Text("Mã đơn hàng:").SemiBold();
                                            table.Cell().Text(invoice.OrderCode);

                                            table.Cell().Text("Trạng thái:").SemiBold();
                                            table.Cell().Text(text =>
                                            {
                                                var (color, displayText) = invoice.OrderStatus switch
                                                {
                                                    OrderStatus.COMPLETED => (BrandColors.Success, "Đã hoàn thành"),
                                                    OrderStatus.PENDING => (BrandColors.Warning, "Đang chờ xử lý"),
                                                    OrderStatus.CANCELLED => (BrandColors.Error, "Đã hủy"),
                                                    _ => (BrandColors.TextSecondary, invoice.OrderStatus.ToString())
                                                };

                                                text.Span(displayText).FontColor(color);
                                            });

                                            table.Cell().Text("Công ty:").SemiBold();
                                            table.Cell().Text(invoice.CompanyName);

                                            table.Cell().Text("Tổ chức:").SemiBold();
                                            table.Cell().Text(invoice.OrganizationName ?? "N/A");
                                        });
                                    });
                                });
                            });

                            // Summary metrics in a modern card layout
                            infoCard.Item().BorderTop(1).BorderColor(BrandColors.Border).PaddingTop(10)
                                .Row(row =>
                                {
                                    CreateMetricCard(row, "TỔNG NHÂN VIÊN", invoice.TotalMaxEmployees.ToString(),
                                        "người");
                                    CreateMetricCard(row, "TỔNG THIẾT BỊ", invoice.TotalDevices.ToString(), "thiết bị");
                                    CreateMetricCard(row, "TỔNG GIÁ TRỊ", string.Format("{0:N0}", invoice.TotalPrice),
                                        "đ", true);
                                });
                        });

                    // Subscription list section with modern table
                    col.Item().Element(subscriptions =>
                    {
                        subscriptions.Column(c =>
                        {
                            c.Item().PaddingBottom(5).Text("DANH SÁCH GÓI DỊCH VỤ")
                                .FontSize(14).Bold().FontColor(BrandColors.Primary);

                            c.Item().Element(table =>
                            {
                                table.Table(t =>
                                {
                                    t.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(25); // #
                                        columns.RelativeColumn(3); // Tên gói
                                        columns.RelativeColumn(3); // Loại gói
                                        columns.RelativeColumn(3); // Nhân viên tối đa
                                        columns.RelativeColumn(2); // Số thiết bị
                                        columns.RelativeColumn(3); // Thời gian
                                        columns.RelativeColumn(3); // Giá cơ bản
                                    });

                                    t.Header(header =>
                                    {
                                        static IContainer HeaderStyle(IContainer container) => container
                                            .Background(BrandColors.Primary)
                                            .PaddingVertical(8)
                                            .PaddingHorizontal(6)
                                            .AlignMiddle()
                                            .BorderBottom(1)
                                            .BorderColor(Colors.White);

                                        header.Cell().Element(HeaderStyle).AlignCenter().Text("#")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignLeft().Text("TÊN GÓI")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignCenter().Text("LOẠI GÓI")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignCenter().Text("NHÂN VIÊN")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignCenter().Text("THIẾT BỊ")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignCenter().Text("THỜI GIAN")
                                            .FontColor(Colors.White);
                                        header.Cell().Element(HeaderStyle).AlignRight().Text("GIÁ CƠ BẢN")
                                            .FontColor(Colors.White);
                                    });

                                    int index = 1;
                                    foreach (var sub in invoice.Subscriptions)
                                    {
                                        bool isEvenRow = index % 2 == 0;

                                        static IContainer CellStyle(IContainer container, bool isEven) => container
                                            .Background(isEven ? Colors.White : Colors.Grey.Lighten5)
                                            .BorderBottom(1)
                                            .BorderColor(Colors.Grey.Lighten3)
                                            .PaddingVertical(8)
                                            .PaddingHorizontal(6)
                                            .AlignMiddle();

                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignCenter()
                                            .Text(index.ToString());
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignLeft()
                                            .Text(sub.SubscriptionName);
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignCenter()
                                            .Text(FormatPackageType(sub.PackageType.ToString()));
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignCenter()
                                            .Text(sub.MaxEmployees.ToString());
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignCenter()
                                            .Text(sub.DeviceCount.ToString());
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignCenter()
                                            .Text($"{sub.DurationMonths} tháng");
                                        t.Cell().Element(c => CellStyle(c, isEvenRow)).AlignRight()
                                            .Text(string.Format("{0:N0} đ", sub.BasePrice));

                                        index++;
                                    }
                                });
                            });
                        });
                    });

                    // Total summary section - Modern card-like element
                    col.Item().Background(BrandColors.Secondary).Padding(15).Column(summary =>
                    {
                        summary.Item().Row(row =>
                        {
                            row.RelativeColumn().Column(dates =>
                            {
                                dates.Item().Text("THỜI HẠN SỬ DỤNG").SemiBold().FontColor(BrandColors.Primary);
                                dates.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                    });

                                    table.Cell().Text("Ngày bắt đầu:").SemiBold();
                                    table.Cell().Text(invoice.StartDate?.ToString("dd/MM/yyyy") ?? "N/A");

                                    table.Cell().Text("Ngày kết thúc:").SemiBold();
                                    table.Cell().Text(invoice.EndDate?.ToString("dd/MM/yyyy") ?? "N/A");
                                });
                            });

                            row.RelativeColumn().Column(price =>
                            {
                                price.Item().AlignRight().Text("TỔNG THANH TOÁN").SemiBold()
                                    .FontColor(BrandColors.Primary);
                                price.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                    });

                                    table.Cell().AlignRight()
                                        .Text(invoice.IsYearlyPrice ? "Thanh toán hàng năm:" : "Thanh toán hàng tháng:")
                                        .SemiBold();
                                    table.Cell().AlignRight().Text(string.Format("{0:N0} đ", invoice.MonthlyPrice));

                                    table.Cell().AlignRight().Text("TỔNG TIỀN:").FontSize(12).Bold();
                                    table.Cell().AlignRight().Text(string.Format("{0:N0} đ", invoice.TotalPrice))
                                        .FontSize(12).Bold().FontColor(BrandColors.Primary);
                                });
                            });
                        });
                    });

                    // Description section if available
                    if (!string.IsNullOrEmpty(invoice.Description))
                    {
                        col.Item().Border(1).BorderColor(BrandColors.Border).Padding(10).Column(desc =>
                        {
                            desc.Item().Text("MÔ TẢ").SemiBold().FontColor(BrandColors.Primary);
                            desc.Item().PaddingTop(5).Text(invoice.Description)
                                .FontColor(BrandColors.TextSecondary);
                        });
                    }
                });

                // Footer with subtle design
                page.Footer().BorderTop(1).BorderColor(BrandColors.Border).PaddingTop(10).Row(row =>
                {
                    row.RelativeColumn().Column(col =>
                    {
                        col.Item().Text("ADSFO - AI-Integrated Door System for Offices").SemiBold();
                        col.Item().Text("Địa chỉ: 7Đ. D1, Long Thạnh Mỹ, Thủ Đức, Hồ Chí Minh").FontSize(8);
                        col.Item().Text("Email: adsfoproject2025@gmail.com | Hotline: 0123 456 789").FontSize(8);
                    });

                    row.RelativeColumn().AlignRight().AlignBottom()
                        .Text("Cảm ơn quý khách đã sử dụng dịch vụ của chúng tôi!")
                        .FontSize(9).Italic().FontColor(BrandColors.Primary);
                });
            });
        });

        return document.GeneratePdf();
    }

    // Helper method to create metric cards
    private static void CreateMetricCard(RowDescriptor row, string label, string value, string unit,
        bool highlight = false)
    {
        row.RelativeColumn().Border(1).BorderColor(BrandColors.Border).Background(Colors.White)
            .Padding(10).AlignCenter().Column(card =>
            {
                card.Item().AlignCenter().Text(label).FontSize(8).FontColor(BrandColors.TextSecondary);
                card.Item().AlignCenter().Text(text =>
                {
                    text.Span(value).FontSize(16).Bold().FontColor(highlight ? BrandColors.Primary : BrandColors.Text);
                    text.Span($" {unit}").FontSize(10).FontColor(BrandColors.TextSecondary);
                });
            });
    }

    // Format package type to be more user-friendly
    private static string FormatPackageType(string packageType)
    {
        return packageType.ToLower() switch
        {
            "basic" => "Cơ bản",
            "standard" => "Tiêu chuẩn",
            "premium" => "Cao cấp",
            "enterprise" => "Doanh nghiệp",
            _ => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(packageType.ToLower())
        };
    }
}