

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using WMS.Business.Services.Products;
using WMS.Business.Services.WarehouseStocks;
using WMS.Business.Services.Warehouses;
using WMS.Web.ViewModels.InventoryValuation;

namespace WMS.Web.Controllers
{
    public class InventoryValuationController : Controller
    {
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IProductService _productService;
        private readonly IWarehouseService _warehouseService;
        private readonly IWebHostEnvironment _environment;

        // Prevent registering the same PDF fonts more than once.
        private static readonly object FontLock = new();
        private static bool _fontsRegistered;

        // Constructor: receives the required services through Dependency Injection.
        public InventoryValuationController(
            IWarehouseStockService warehouseStockService,
            IProductService productService,
            IWarehouseService warehouseService,
            IWebHostEnvironment environment)
        {
            _warehouseStockService = warehouseStockService;
            _productService = productService;
            _warehouseService = warehouseService;
            _environment = environment;
        }

        // Displays the inventory valuation report.
        // ProductId and WarehouseId are optional filters.
        [HttpGet]
        public async Task<IActionResult> Index(
            int? productId,
            int? warehouseId)
        {
            // Create the ViewModel and preserve the selected filters.
            var viewModel = new InventoryValuationViewModel
            {
                ProductId = productId,
                WarehouseId = warehouseId
            };

            // Load valuation records using the selected filters.
            viewModel.Items = await _warehouseStockService
                .GetInventoryValuationAsync(productId, warehouseId);

            // Load products and warehouses into the filter dropdowns.
            await LoadDropdownsAsync(viewModel);

            return View(viewModel);
        }

        // Loads active products and warehouses for the report filters.
        private async Task LoadDropdownsAsync(
            InventoryValuationViewModel viewModel)
        {
            // Retrieve all products and display active products only.
            var products = await _productService.GetAllAsync();

            viewModel.Products = products
                .Where(product => product.IsActive)
                .OrderBy(product => product.Name)
                .Select(product => new SelectListItem
                {
                    Value = product.Id.ToString(),
                    Text = $"{product.ProductNumber} - {product.Name}",
                    Selected = product.Id == viewModel.ProductId
                })
                .ToList();

            // Retrieve all warehouses and display active warehouses only.
            var warehouses = await _warehouseService.GetAllAsync();

            viewModel.Warehouses = warehouses
                .Where(warehouse => warehouse.IsActive)
                .OrderBy(warehouse => warehouse.Name)
                .Select(warehouse => new SelectListItem
                {
                    Value = warehouse.Id.ToString(),
                    Text = $"{warehouse.WarehouseCode} - {warehouse.Name}",
                    Selected = warehouse.Id == viewModel.WarehouseId
                })
                .ToList();
        }

        // START NEW MODIFICATION: Export Inventory Valuation to Excel.

        // Exports the inventory valuation report using the selected filters.
        [HttpGet]
        public async Task<IActionResult> ExportToExcel(
            int? productId,
            int? warehouseId)
        {
            // Retrieve valuation records using the same filters as the Index page.
            var items = (await _warehouseStockService
                .GetInventoryValuationAsync(productId, warehouseId))
                .ToList();

            // Calculate the report summary.
            decimal totalQuantity = items.Sum(item => item.Quantity);
            decimal totalValue = items.Sum(item => item.TotalValue);

            // Create a new Excel workbook.
            using var workbook = new XLWorkbook();

            // Add a worksheet for inventory valuation records.
            var worksheet = workbook.Worksheets.Add("Inventory Valuation");

            // Define the number of report columns.
            const int columnCount = 7;

            // Add the bilingual report title.
            worksheet.Range(1, 1, 1, columnCount).Merge();

            worksheet.Cell("A1").Value =
                "Inventory Valuation Report | تقرير تقييم المخزون";

            worksheet.Range(1, 1, 1, columnCount).Style.Font.Bold = true;
            worksheet.Range(1, 1, 1, columnCount).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, columnCount).Style.Font.FontColor =
                XLColor.DarkBlue;

            worksheet.Range(1, 1, 1, columnCount).Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            worksheet.Range(1, 1, 1, columnCount).Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            worksheet.Row(1).Height = 32;

            // Display the report generation date.
            worksheet.Range(2, 1, 2, columnCount).Merge();

            worksheet.Cell("A2").Value =
                $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | تاريخ إنشاء التقرير";

            worksheet.Range(2, 1, 2, columnCount).Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Right;

            worksheet.Range(2, 1, 2, columnCount).Style.Font.Italic = true;
            worksheet.Range(2, 1, 2, columnCount).Style.Font.FontColor =
                XLColor.Gray;

            worksheet.Row(2).Height = 22;

            // Add summary cards for total quantity and total inventory value.
            int summarySplitColumn = columnCount / 2;
            int secondSummaryStartColumn = summarySplitColumn + 1;

            worksheet.Range(4, 1, 4, summarySplitColumn).Merge();
            worksheet.Cell("A4").Value =
                "Total Quantity | إجمالي الكمية";

            worksheet.Range(5, 1, 5, summarySplitColumn).Merge();
            worksheet.Cell("A5").Value = totalQuantity;

            worksheet.Range(4, secondSummaryStartColumn, 4, columnCount).Merge();
            worksheet.Cell(4, secondSummaryStartColumn).Value =
                "Total Inventory Value | إجمالي قيمة المخزون";

            worksheet.Range(5, secondSummaryStartColumn, 5, columnCount).Merge();
            worksheet.Cell(5, secondSummaryStartColumn).Value = totalValue;

            // Format the summary labels.
            var summaryLabels = worksheet.Range(4, 1, 4, columnCount);

            summaryLabels.Style.Font.Bold = true;
            summaryLabels.Style.Font.FontColor = XLColor.White;
            summaryLabels.Style.Fill.BackgroundColor = XLColor.DarkBlue;
            summaryLabels.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;
            summaryLabels.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            // Format the summary values.
            var summaryValues = worksheet.Range(5, 1, 5, columnCount);

            summaryValues.Style.Font.Bold = true;
            summaryValues.Style.Font.FontSize = 14;
            summaryValues.Style.Font.FontColor = XLColor.DarkBlue;
            summaryValues.Style.Fill.BackgroundColor = XLColor.AliceBlue;
            summaryValues.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;
            summaryValues.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            worksheet.Cell(5, 1).Style.NumberFormat.Format = "#,##0.000";
            worksheet.Cell(5, secondSummaryStartColumn)
                .Style.NumberFormat.Format = "#,##0.00";

            summaryLabels.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            summaryValues.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            worksheet.Row(4).Height = 25;
            worksheet.Row(5).Height = 30;

            // Define bilingual report table headers.
            string[] headers =
            {
                "#",
                "Product Number | رقم المنتج",
                "Product Name | اسم المنتج",
                "Warehouse | المستودع",
                "Quantity | الكمية",
                "Purchase Price | سعر الشراء",
                "Total Value | القيمة الإجمالية"
            };

            const int headerRow = 7;

            // Write the table headers.
            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            // Apply professional formatting to the table headers.
            var headerRange = worksheet.Range(
                headerRow, 1,
                headerRow, columnCount);

            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.DarkBlue;
            headerRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;
            headerRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;
            headerRange.Style.Alignment.WrapText = true;

            worksheet.Row(headerRow).Height = 38;

            // Write inventory valuation records.
            int row = headerRow + 1;
            int counter = 1;

            foreach (var item in items)
            {
                worksheet.Cell(row, 1).Value = counter;
                worksheet.Cell(row, 2).Value = item.ProductNumber;
                worksheet.Cell(row, 3).Value = item.ProductName;
                worksheet.Cell(row, 4).Value = item.WarehouseName;

                worksheet.Cell(row, 5).Value = item.Quantity;
                worksheet.Cell(row, 5).Style.NumberFormat.Format =
                    "#,##0.000";

                worksheet.Cell(row, 6).Value = item.PurchasePrice;
                worksheet.Cell(row, 6).Style.NumberFormat.Format =
                    "#,##0.00";

                worksheet.Cell(row, 7).Value = item.TotalValue;
                worksheet.Cell(row, 7).Style.NumberFormat.Format =
                    "#,##0.00";

                row++;
                counter++;
            }

            // Add a total row when the report contains records.
            if (items.Count > 0)
            {
                worksheet.Cell(row, 1).Value = "Total | الإجمالي";

                worksheet.Range(row, 1, row, 4).Merge();

                worksheet.Cell(row, 5).Value = totalQuantity;
                worksheet.Cell(row, 5).Style.NumberFormat.Format =
                    "#,##0.000";

                worksheet.Cell(row, 7).Value = totalValue;
                worksheet.Cell(row, 7).Style.NumberFormat.Format =
                    "#,##0.00";

                var totalRange = worksheet.Range(
                    row, 1,
                    row, columnCount);

                totalRange.Style.Font.Bold = true;
                totalRange.Style.Fill.BackgroundColor = XLColor.AliceBlue;
                totalRange.Style.Font.FontColor = XLColor.DarkBlue;
                totalRange.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;
            }

            // Format data rows and add table borders.
            if (items.Count > 0)
            {
                var dataRange = worksheet.Range(
                    headerRow + 1, 1,
                    headerRow + items.Count, columnCount);

                dataRange.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;

                dataRange.Style.Border.InsideBorder =
                    XLBorderStyleValues.Thin;

                dataRange.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;
            }

            // Enable filtering on the table.
            worksheet.Range(
                headerRow, 1,
                Math.Max(headerRow, headerRow + items.Count),
                columnCount).SetAutoFilter();

            // Keep the table header visible while scrolling.
            worksheet.SheetView.FreezeRows(headerRow);

            // Adjust column widths to fit their contents.
            worksheet.Columns(1, columnCount).AdjustToContents();

            worksheet.Column(1).Width = 8;
            worksheet.Column(2).Width = 20;
            worksheet.Column(3).Width = 28;
            worksheet.Column(4).Width = 24;
            worksheet.Column(5).Width = 16;
            worksheet.Column(6).Width = 20;
            worksheet.Column(7).Width = 22;

            // Save the workbook into a memory stream.
            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            // Generate a unique Excel file name.
            string fileName =
                $"InventoryValuation_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            // Return the Excel file for download.
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        // END NEW MODIFICATION: Export Inventory Valuation to Excel.

        // START NEW MODIFICATION: PDF Font Registration.

        // Registers the Arabic fonts included with the application.
        private void RegisterPdfFonts()
        {
            lock (FontLock)
            {
                if (_fontsRegistered)
                {
                    return;
                }

                string fontsDirectory = Path.Combine(
                    _environment.WebRootPath,
                    "fonts");

                string regularFontPath = Path.Combine(
                    fontsDirectory,
                    "NotoSansArabic-Regular.ttf");

                string boldFontPath = Path.Combine(
                    fontsDirectory,
                    "NotoSansArabic-Bold.ttf");

                // Verify that both font files exist.
                if (!System.IO.File.Exists(regularFontPath) ||
                    !System.IO.File.Exists(boldFontPath))
                {
                    throw new FileNotFoundException(
                        "Required PDF fonts were not found. " +
                        "Place NotoSansArabic-Regular.ttf and " +
                        "NotoSansArabic-Bold.ttf inside wwwroot/fonts.");
                }

                // Register the regular font.
                using (var regularFontStream =
                       System.IO.File.OpenRead(regularFontPath))
                {
                    FontManager.RegisterFontFromStream(regularFontStream);
                }

                // Register the bold font.
                using (var boldFontStream =
                       System.IO.File.OpenRead(boldFontPath))
                {
                    FontManager.RegisterFontFromStream(boldFontStream);
                }

                _fontsRegistered = true;
            }
        }

        // Formats PDF table header cells.
        private static IContainer HeaderCell(IContainer container)
        {
            return container
                .Background("#17365D")
                .Border(0.5f)
                .BorderColor("#FFFFFF")
                .Padding(5)
                .AlignCenter()
                .AlignMiddle();
        }

        // Formats PDF table data cells.
        private static IContainer DataCell(IContainer container)
        {
            return container
                .Border(0.5f)
                .BorderColor("#D9E2F3")
                .Padding(4)
                .AlignMiddle();
        }

        // END NEW MODIFICATION: PDF Font Registration.

        // START NEW MODIFICATION: Export Inventory Valuation to PDF.

        // Generates a bilingual PDF report using the selected filters.
        [HttpGet]
        public async Task<IActionResult> ExportToPdf(
            int? productId,
            int? warehouseId)
        {
            // Configure the QuestPDF license.
            // Community is suitable only when the application meets
            // QuestPDF Community License eligibility requirements.
            QuestPDF.Settings.License = LicenseType.Community;

            // Register Arabic fonts before generating the PDF.
            RegisterPdfFonts();

            // Retrieve valuation records using the same filters as the Index page.
            var items = (await _warehouseStockService
                .GetInventoryValuationAsync(productId, warehouseId))
                .ToList();

            // Calculate report totals.
            decimal totalQuantity = items.Sum(item => item.Quantity);
            decimal totalValue = items.Sum(item => item.TotalValue);

            // Generate the PDF document.
            byte[] pdfBytes = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(1, Unit.Centimetre);

                    // Use the registered Arabic font throughout the report.
                    page.DefaultTextStyle(style =>
                        style.FontFamily("Noto Sans Arabic")
                             .FontSize(8));

                    // PDF header.
                    page.Header().Column(column =>
                    {
                        column.Item()
                            .AlignCenter()
                            .Text("Inventory Valuation Report | تقرير تقييم المخزون")
                            .FontSize(16)
                            .Bold()
                            .FontColor("#17365D");

                        column.Item()
                            .PaddingTop(5)
                            .AlignRight()
                            .Text($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | تاريخ إنشاء التقرير")
                            .FontSize(8);
                    });

                    // PDF report content.
                    page.Content().PaddingTop(12).Column(column =>
                    {
                        // Display summary cards above the report table.
                        column.Item()
                            .PaddingBottom(12)
                            .Row(summary =>
                            {
                                // Summary card: total quantity.
                                summary.RelativeItem()
                                    .PaddingRight(5)
                                    .Background("#EEF3F8")
                                    .Border(0.5f)
                                    .BorderColor("#D9E2F3")
                                    .Padding(10)
                                    .Column(card =>
                                    {
                                        card.Item()
                                            .AlignCenter()
                                            .Text("Total Quantity | إجمالي الكمية")
                                            .FontSize(9)
                                            .Bold()
                                            .FontColor("#17365D");

                                        card.Item()
                                            .PaddingTop(4)
                                            .AlignCenter()
                                            .Text(totalQuantity.ToString("N3"))
                                            .FontSize(16)
                                            .Bold()
                                            .FontColor("#17365D");
                                    });

                                // Summary card: total inventory value.
                                summary.RelativeItem()
                                    .PaddingLeft(5)
                                    .Background("#EEF3F8")
                                    .Border(0.5f)
                                    .BorderColor("#D9E2F3")
                                    .Padding(10)
                                    .Column(card =>
                                    {
                                        card.Item()
                                            .AlignCenter()
                                            .Text("Total Inventory Value | إجمالي قيمة المخزون")
                                            .FontSize(9)
                                            .Bold()
                                            .FontColor("#17365D");

                                        card.Item()
                                            .PaddingTop(4)
                                            .AlignCenter()
                                            .Text(totalValue.ToString("N2"))
                                            .FontSize(16)
                                            .Bold()
                                            .FontColor("#17365D");
                                    });
                            });

                        // Display a message when no records match the filters.
                        if (items.Count == 0)
                        {
                            column.Item()
                                .PaddingTop(25)
                                .AlignCenter()
                                .Text("No inventory valuation records found | لا توجد سجلات لتقييم المخزون")
                                .FontSize(12)
                                .Italic();
                        }
                        else
                        {
                            // Create the inventory valuation table.
                            column.Item().Table(table =>
                            {
                                // Define the seven report columns.
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(25);
                                    columns.RelativeColumn(1.3f);
                                    columns.RelativeColumn(2.0f);
                                    columns.RelativeColumn(1.8f);
                                    columns.RelativeColumn(1.0f);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1.3f);
                                });

                                // Define bilingual table headers.
                                table.Header(header =>
                                {
                                    string[] headers =
                                    {
                                        "#",
                                        "Product Number\nرقم المنتج",
                                        "Product Name\nاسم المنتج",
                                        "Warehouse\nالمستودع",
                                        "Quantity\nالكمية",
                                        "Purchase Price\nسعر الشراء",
                                        "Total Value\nالقيمة الإجمالية"
                                    };

                                    foreach (string headerText in headers)
                                    {
                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text(headerText)
                                            .FontSize(7)
                                            .Bold()
                                            .FontColor("#FFFFFF");
                                    }
                                });

                                // Add each valuation record to the PDF table.
                                int counter = 1;

                                foreach (var item in items)
                                {
                                    // Row number.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignCenter()
                                        .Text(counter.ToString());

                                    // Product number.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignCenter()
                                        .Text(item.ProductNumber);

                                    // Product name.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignRight()
                                        .Text(item.ProductName);

                                    // Warehouse name.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignRight()
                                        .Text(item.WarehouseName);

                                    // Inventory quantity.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignCenter()
                                        .Text(item.Quantity.ToString("N3"));

                                    // Current purchase price.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignCenter()
                                        .Text(item.PurchasePrice.ToString("N2"));

                                    // Total inventory value.
                                    table.Cell()
                                        .Element(DataCell)
                                        .AlignCenter()
                                        .Text(item.TotalValue.ToString("N2"));

                                    counter++;
                                }

                                // Add a final totals row.
                                table.Cell()
                                    .ColumnSpan(4)
                                    .Element(DataCell)
                                    .AlignCenter()
                                    .Text("Total | الإجمالي")
                                    .Bold();

                                table.Cell()
                                    .Element(DataCell)
                                    .AlignCenter()
                                    .Text(totalQuantity.ToString("N3"))
                                    .Bold();

                                // Leave the purchase price total cell empty.
                                table.Cell()
                                    .Element(DataCell)
                                    .Text("-");

                                table.Cell()
                                    .Element(DataCell)
                                    .AlignCenter()
                                    .Text(totalValue.ToString("N2"))
                                    .Bold();
                            });
                        }
                    });

                    // PDF footer with page numbers.
                    page.Footer()
                        .AlignCenter()
                        .DefaultTextStyle(style =>
                            style.FontSize(8).FontColor("#666666"))
                        .Text(text =>
                        {
                            text.Span("Page ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                });
            }).GeneratePdf();

            // Generate a unique PDF file name.
            string fileName =
                $"InventoryValuation_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            // Return the PDF file for download.
            return File(
                pdfBytes,
                "application/pdf",
                fileName);
        }

        // END NEW MODIFICATION: Export Inventory Valuation to PDF.
    }
}
