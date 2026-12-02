
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.WarehouseStocks;
using WMS.Business.Services.Warehouses;
using WMS.Entities.Inventory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;

namespace WMS.Web.Controllers
{
    public class InventoryMovementsController : Controller
    {
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IWarehouseService _warehouseService;
        private readonly IWebHostEnvironment _environment;

        // Prevent registering the same fonts more than once.
        private static readonly object FontLock = new();
        private static bool _fontsRegistered;

        // Constructor injection provides access to required services.
        public InventoryMovementsController(
            IWarehouseStockService warehouseStockService,
            IWarehouseService warehouseService,
            IWebHostEnvironment environment)
        {
            _warehouseStockService = warehouseStockService;
            _warehouseService = warehouseService;
            _environment = environment;
        }

        // Display inventory movements with optional search and filters.
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? warehouseId,
            InventoryMovementType? movementType,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var movements = await _warehouseStockService
                .SearchMovementsAsync(
                    searchTerm,
                    warehouseId,
                    movementType,
                    fromDate,
                    toDate);

            ViewBag.Warehouses = await _warehouseService.GetAllAsync();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.SelectedWarehouseId = warehouseId;
            ViewBag.SelectedMovementType = movementType;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            ViewBag.MovementTypes = Enum.GetValues<InventoryMovementType>();

            return View(movements);
        }

        // START UPDATED MODIFICATION: Export Inventory Movements to Excel.
        // Export filtered movements with transfer source and destination details.
        [HttpGet]
        public async Task<IActionResult> ExportToExcel(
            string? searchTerm,
            int? warehouseId,
            InventoryMovementType? movementType,
            DateTime? fromDate,
            DateTime? toDate)
        {
            // Retrieve movements using the same filters as the Index page.
            var movements = (await _warehouseStockService
                .SearchMovementsAsync(
                    searchTerm,
                    warehouseId,
                    movementType,
                    fromDate,
                    toDate)).ToList();

            // Calculate the report summary.
            int totalMovements = movements.Count;

            // This is the sum of movement quantities, not the current stock balance.
            decimal totalMovementQuantity =
                movements.Sum(movement => movement.Quantity);

            // Check whether the filtered results contain any transfer movements.
            bool hasTransfers = movements.Any(
                movement => movement.MovementType == InventoryMovementType.Transfer);

            // Use 12 columns when transfers exist, otherwise retain the original 10.
            int columnCount = hasTransfers ? 12 : 10;

            // Create a new Excel workbook.
            using var workbook = new XLWorkbook();

            // Add a worksheet for inventory movement records.
            var worksheet = workbook.Worksheets.Add("Inventory Movements");

            // START NEW MODIFICATION: Dynamic Excel Report Title.

            // Merge the title across all report columns.
            worksheet.Range(1, 1, 1, columnCount).Merge();

            worksheet.Cell("A1").Value =
                "Inventory Movement History | سجل حركات المخزون";

            worksheet.Range(1, 1, 1, columnCount).Style.Font.Bold = true;
            worksheet.Range(1, 1, 1, columnCount).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, columnCount).Style.Font.FontColor = XLColor.DarkBlue;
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
            worksheet.Range(2, 1, 2, columnCount).Style.Font.FontColor = XLColor.Gray;

            worksheet.Row(2).Height = 22;

            // END NEW MODIFICATION: Dynamic Excel Report Title.

            // START NEW MODIFICATION: Dynamic Excel Summary Cards.

            // Determine the middle column to divide the two summary cards.
            int summarySplitColumn = columnCount / 2;
            int secondSummaryStartColumn = summarySplitColumn + 1;

            // Merge cells for the total movements summary label.
            worksheet.Range(4, 1, 4, summarySplitColumn).Merge();

            worksheet.Cell("A4").Value =
                "Total Movements | إجمالي الحركات";

            // Merge cells for the total movements value.
            worksheet.Range(5, 1, 5, summarySplitColumn).Merge();

            worksheet.Cell("A5").Value = totalMovements;

            // Merge cells for the total quantity summary label.
            worksheet.Range(4, secondSummaryStartColumn, 4, columnCount).Merge();

            worksheet.Cell(4, secondSummaryStartColumn).Value =
                "Total Movement Quantity | إجمالي كميات الحركات";

            // Merge cells for the total quantity value.
            worksheet.Range(5, secondSummaryStartColumn, 5, columnCount).Merge();

            worksheet.Cell(5, secondSummaryStartColumn).Value =
                totalMovementQuantity;

            // Apply the summary label formatting.
            var summaryLabels = worksheet.Range(4, 1, 4, columnCount);

            summaryLabels.Style.Font.Bold = true;
            summaryLabels.Style.Font.FontColor = XLColor.White;
            summaryLabels.Style.Fill.BackgroundColor = XLColor.DarkBlue;
            summaryLabels.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;
            summaryLabels.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            // Apply the summary value formatting.
            var summaryValues = worksheet.Range(5, 1, 5, columnCount);

            summaryValues.Style.Font.Bold = true;
            summaryValues.Style.Font.FontSize = 14;
            summaryValues.Style.Font.FontColor = XLColor.DarkBlue;
            summaryValues.Style.Fill.BackgroundColor = XLColor.AliceBlue;
            summaryValues.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;
            summaryValues.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            // Format the total quantity with three decimal places.
            worksheet.Cell(5, secondSummaryStartColumn)
                .Style.NumberFormat.Format = "0.000";

            // Add borders around the summary cards.
            summaryLabels.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            summaryValues.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            worksheet.Row(4).Height = 25;
            worksheet.Row(5).Height = 30;

            // END NEW MODIFICATION: Dynamic Excel Summary Cards.

            // START NEW MODIFICATION: Dynamic Excel Table Headers.

            // Define the original headers for reports without transfers.
            string[] normalHeaders =
            {
                "ID",
                "Movement Type",
                "Product Name",
                "Product Number",
                "Warehouse",
                "Batch Number",
                "Quantity",
                "Movement Date",
                "Reference Number",
                "Notes"
            };

            // Define additional headers when transfer movements exist.
            string[] transferHeaders =
            {
                "ID",
                "Movement Type",
                "Product Name",
                "Product Number",
                "Source Warehouse / Warehouse",
                "Destination Warehouse",
                "Source Batch / Batch Number",
                "Destination Batch",
                "Quantity",
                "Movement Date",
                "Reference Number",
                "Notes"
            };

            // Select the correct header layout for the filtered records.
            string[] headers = hasTransfers
                ? transferHeaders
                : normalHeaders;

            // Write the table headers into row 7.
            const int headerRow = 7;

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1).Value = headers[i];
            }

            // Apply professional formatting to the table header.
            var headerRange = worksheet.Range(
                headerRow, 1,
                headerRow, headers.Length);

            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.DarkBlue;

            headerRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            headerRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            headerRange.Style.Alignment.WrapText = true;

            worksheet.Row(headerRow).Height = 35;

            // END NEW MODIFICATION: Dynamic Excel Table Headers.

            // START NEW MODIFICATION: Export Movement Data.

            // Begin writing movement records from row 8.
            int row = headerRow + 1;

            foreach (var movement in movements)
            {
                // Get the related batch information.
                var batch = movement.ToProductBatch
                    ?? movement.FromProductBatch;

                // Write movement ID.
                worksheet.Cell(row, 1).Value = movement.Id;

                // Write movement type.
                worksheet.Cell(row, 2).Value =
                    movement.MovementType.ToString();

                // Write product name.
                worksheet.Cell(row, 3).Value =
                    batch?.Product?.Name ?? "N/A";

                // Write product number.
                worksheet.Cell(row, 4).Value =
                    batch?.Product?.ProductNumber ?? "N/A";

                if (hasTransfers)
                {
                    // START NEW MODIFICATION: Transfer Source and Destination.

                    if (movement.MovementType == InventoryMovementType.Transfer)
                    {
                        // Display the source warehouse.
                        worksheet.Cell(row, 5).Value =
                            movement.FromProductBatch?.Warehouse?.Name ?? "N/A";

                        // Display the destination warehouse.
                        worksheet.Cell(row, 6).Value =
                            movement.ToProductBatch?.Warehouse?.Name ?? "N/A";

                        // Display the source batch number.
                        worksheet.Cell(row, 7).Value =
                            movement.FromProductBatch?.BatchNumber ?? "N/A";

                        // Display the destination batch number.
                        worksheet.Cell(row, 8).Value =
                            movement.ToProductBatch?.BatchNumber ?? "N/A";
                    }
                    else
                    {
                        // For normal movements, use the usual warehouse column.
                        worksheet.Cell(row, 5).Value =
                            batch?.Warehouse?.Name ?? "N/A";

                        // Destination warehouse does not apply to normal movements.
                        worksheet.Cell(row, 6).Value = "-";

                        // For normal movements, use the usual batch column.
                        worksheet.Cell(row, 7).Value =
                            batch?.BatchNumber ?? "N/A";

                        // Destination batch does not apply to normal movements.
                        worksheet.Cell(row, 8).Value = "-";
                    }

                    // Quantity, date, reference and notes start at column 9.
                    worksheet.Cell(row, 9).Value = movement.Quantity;

                    worksheet.Cell(row, 9).Style.NumberFormat.Format =
                        "0.000";

                    worksheet.Cell(row, 10).Value = movement.MovementDate;

                    worksheet.Cell(row, 10).Style.DateFormat.Format =
                        "yyyy-MM-dd HH:mm";

                    worksheet.Cell(row, 11).Value =
                        movement.ReferenceNumber ?? "-";

                    worksheet.Cell(row, 12).Value =
                        movement.Notes ?? "-";

                    // END NEW MODIFICATION: Transfer Source and Destination.
                }
                else
                {
                    // Preserve the original layout when no transfers exist.

                    worksheet.Cell(row, 5).Value =
                        batch?.Warehouse?.Name ?? "N/A";

                    worksheet.Cell(row, 6).Value =
                        batch?.BatchNumber ?? "N/A";

                    worksheet.Cell(row, 7).Value = movement.Quantity;

                    worksheet.Cell(row, 7).Style.NumberFormat.Format =
                        "0.000";

                    worksheet.Cell(row, 8).Value = movement.MovementDate;

                    worksheet.Cell(row, 8).Style.DateFormat.Format =
                        "yyyy-MM-dd HH:mm";

                    worksheet.Cell(row, 9).Value =
                        movement.ReferenceNumber ?? "-";

                    worksheet.Cell(row, 10).Value =
                        movement.Notes ?? "-";
                }

                row++;
            }

            // END NEW MODIFICATION: Export Movement Data.

            // Format all data rows if records exist.
            if (row > headerRow + 1)
            {
                var dataRange = worksheet.Range(
                    headerRow + 1, 1,
                    row - 1, columnCount);

                // Add borders to improve readability.
                dataRange.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;

                dataRange.Style.Border.InsideBorder =
                    XLBorderStyleValues.Thin;

                // Center-align the data vertically.
                dataRange.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;
            }

            // Enable filtering on the table header and data rows.
            worksheet.Range(
                headerRow, 1,
                Math.Max(headerRow, row - 1),
                columnCount).SetAutoFilter();

            // Keep the table header visible while scrolling.
            worksheet.SheetView.FreezeRows(headerRow);

            // Automatically adjust column widths to fit their content.
            worksheet.Columns(1, columnCount).AdjustToContents();

            // Set reasonable widths for long text columns.
            if (hasTransfers)
            {
                worksheet.Column(5).Width = 24;
                worksheet.Column(6).Width = 24;
                worksheet.Column(7).Width = 25;
                worksheet.Column(8).Width = 25;
                worksheet.Column(11).Width = 22;
                worksheet.Column(12).Width = 40;
            }
            else
            {
                worksheet.Column(9).Width = 22;
                worksheet.Column(10).Width = 40;
            }

            // Save the workbook into a memory stream.
            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            // Generate a unique file name using the current date and time.
            string fileName =
                $"InventoryMovements_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            // Return the Excel file for download.
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        // END UPDATED MODIFICATION: Export Inventory Movements to Excel.

        // Register the Arabic fonts included with the application.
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

        // Format PDF table header cells.
        private static IContainer HeaderCell(IContainer container)
        {
            return container
                .Background("#17365D")
                .Border(0.5f)
                .BorderColor("#FFFFFF")
                .Padding(4)
                .AlignCenter()
                .AlignMiddle();
        }

        // Format PDF table data cells.
        private static IContainer DataCell(IContainer container)
        {
            return container
                .Border(0.5f)
                .BorderColor("#D9E2F3")
                .Padding(3)
                .AlignMiddle();
        }

        // Generate a bilingual PDF report using QuestPDF.
        [HttpGet]
        public async Task<IActionResult> ExportToPdf(
            string? searchTerm,
            int? warehouseId,
            InventoryMovementType? movementType,
            DateTime? fromDate,
            DateTime? toDate)
        {
            // Configure the QuestPDF license.
            // Community is suitable only when the application meets
            // QuestPDF Community License eligibility requirements.
            QuestPDF.Settings.License = LicenseType.Community;

            // Register the Arabic fonts before generating the document.
            RegisterPdfFonts();

            // Retrieve movements using the same filters as the Index page.
            var movements = (await _warehouseStockService
                .SearchMovementsAsync(
                    searchTerm,
                    warehouseId,
                    movementType,
                    fromDate,
                    toDate)).ToList();

            // Calculate the report summary.
            int totalMovements = movements.Count;

            decimal totalMovementQuantity =
                movements.Sum(movement => movement.Quantity);

            // START NEW MODIFICATION: Detect Transfer Movements.

            // Check whether the filtered report contains transfer movements.
            // Transfer reports need separate source and destination columns.
            bool hasTransfers = movements.Any(
                movement => movement.MovementType == InventoryMovementType.Transfer);

            // END NEW MODIFICATION: Detect Transfer Movements.

            // Create the PDF document.
            byte[] pdfBytes = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());

                    page.Margin(1, Unit.Centimetre);

                    page.DefaultTextStyle(style =>
                        style.FontFamily("Noto Sans Arabic")
                             .FontSize(7));

                    // PDF header.
                    page.Header().Column(column =>
                    {
                        column.Item()
                            .AlignCenter()
                            .Text("Inventory Movement History | سجل حركات المخزون")
                            .FontSize(15)
                            .Bold()
                            .FontColor("#17365D");

                        column.Item()
                            .PaddingTop(5)
                            .AlignRight()
                            .Text($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | تاريخ إنشاء التقرير")
                            .FontSize(8);
                    });

                    // PDF content.
                    page.Content().PaddingTop(10).Column(column =>
                    {
                        // Display the report summary above the movement table.
                        column.Item()
                            .PaddingBottom(10)
                            .Row(summary =>
                            {
                                // Card 1: Total number of movements.
                                summary.RelativeItem()
                                    .PaddingRight(5)
                                    .Background("#EEF3F8")
                                    .Border(0.5f)
                                    .BorderColor("#D9E2F3")
                                    .Padding(8)
                                    .Column(card =>
                                    {
                                        card.Item()
                                            .AlignCenter()
                                            .Text("Total Movements | إجمالي الحركات")
                                            .FontSize(8)
                                            .Bold()
                                            .FontColor("#17365D");

                                        card.Item()
                                            .PaddingTop(3)
                                            .AlignCenter()
                                            .Text(totalMovements.ToString("N0"))
                                            .FontSize(14)
                                            .Bold()
                                            .FontColor("#17365D");
                                    });

                                // Card 2: Total movement quantity.
                                summary.RelativeItem()
                                    .PaddingLeft(5)
                                    .Background("#EEF3F8")
                                    .Border(0.5f)
                                    .BorderColor("#D9E2F3")
                                    .Padding(8)
                                    .Column(card =>
                                    {
                                        card.Item()
                                            .AlignCenter()
                                            .Text("Total Movement Quantity | إجمالي كميات الحركات")
                                            .FontSize(8)
                                            .Bold()
                                            .FontColor("#17365D");

                                        card.Item()
                                            .PaddingTop(3)
                                            .AlignCenter()
                                            .Text(totalMovementQuantity.ToString("N3"))
                                            .FontSize(14)
                                            .Bold()
                                            .FontColor("#17365D");
                                    });
                            });

                        if (movements.Count == 0)
                        {
                            column.Item()
                                .PaddingTop(20)
                                .AlignCenter()
                                .Text("No inventory movements found | لا توجد حركات مخزون")
                                .FontSize(11)
                                .Italic();
                        }
                        else
                        {
                            column.Item().Table(table =>
                            {
                                // START NEW MODIFICATION: Dynamic PDF Columns.

                                // Define the table width according to the report type.
                                // Transfer reports use 12 columns.
                                // Normal reports keep the original 10 columns.
                                table.ColumnsDefinition(columns =>
                                {
                                    if (hasTransfers)
                                    {
                                        columns.ConstantColumn(20);
                                        columns.RelativeColumn(1.15f);
                                        columns.RelativeColumn(1.35f);
                                        columns.RelativeColumn(1.05f);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.5f);
                                        columns.RelativeColumn(1.5f);
                                        columns.RelativeColumn(0.7f);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.05f);
                                        columns.RelativeColumn(1.4f);
                                    }
                                    else
                                    {
                                        columns.ConstantColumn(25);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.6f);
                                        columns.RelativeColumn(1.2f);
                                        columns.RelativeColumn(1.3f);
                                        columns.RelativeColumn(2.2f);
                                        columns.RelativeColumn(0.9f);
                                        columns.RelativeColumn(1.5f);
                                        columns.RelativeColumn(1.3f);
                                        columns.RelativeColumn(2.0f);
                                    }
                                });

                                // END NEW MODIFICATION: Dynamic PDF Columns.

                                // Define bilingual column headers.
                                table.Header(header =>
                                {
                                    if (hasTransfers)
                                    {
                                        // START NEW MODIFICATION: Transfer PDF Headers.

                                        string[] pdfHeaders =
                                        {
                                            "#",
                                            "Movement Type\nنوع الحركة",
                                            "Product Name\nاسم المنتج",
                                            "Product Number\nرقم المنتج",
                                            "Source Warehouse\nمستودع المصدر",
                                            "Destination Warehouse\nمستودع الوجهة",
                                            "Source Batch\nدفعة المصدر",
                                            "Destination Batch\nدفعة الوجهة",
                                            "Quantity\nالكمية",
                                            "Movement Date\nتاريخ الحركة",
                                            "Reference Number\nرقم المرجع",
                                            "Notes\nملاحظات"
                                        };

                                        foreach (string headerText in pdfHeaders)
                                        {
                                            header.Cell()
                                                .Element(HeaderCell)
                                                .Text(headerText)
                                                .FontSize(5.5f)
                                                .Bold()
                                                .FontColor("#FFFFFF");
                                        }

                                        // END NEW MODIFICATION: Transfer PDF Headers.
                                    }
                                    else
                                    {
                                        // Preserve the original headers when no transfers exist.
                                        string[] pdfHeaders =
                                        {
                                            "#",
                                            "Movement Type\nنوع الحركة",
                                            "Product Name\nاسم المنتج",
                                            "Product Number\nرقم المنتج",
                                            "Warehouse\nالمستودع",
                                            "Batch Number\nرقم الدفعة",
                                            "Quantity\nالكمية",
                                            "Movement Date\nتاريخ الحركة",
                                            "Reference Number\nرقم المرجع",
                                            "Notes\nملاحظات"
                                        };

                                        foreach (string headerText in pdfHeaders)
                                        {
                                            header.Cell()
                                                .Element(HeaderCell)
                                                .Text(headerText)
                                                .FontSize(7)
                                                .Bold()
                                                .FontColor("#FFFFFF");
                                        }
                                    }
                                });

                                // Add movement records to the PDF table.
                                foreach (var movement in movements)
                                {
                                    // Get product information from the related batch.
                                    var batch = movement.ToProductBatch
                                        ?? movement.FromProductBatch;

                                    if (hasTransfers)
                                    {
                                        // START NEW MODIFICATION: Transfer PDF Data.

                                        // Movement ID.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.Id.ToString())
                                            .FontSize(5.5f);

                                        // Movement type.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.MovementType.ToString())
                                            .FontSize(5.5f);

                                        // Product name.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(batch?.Product?.Name ?? "N/A")
                                            .FontSize(5.5f);

                                        // Product number.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(batch?.Product?.ProductNumber ?? "N/A")
                                            .FontSize(5.5f);

                                        if (movement.MovementType == InventoryMovementType.Transfer)
                                        {
                                            // Source warehouse.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignRight()
                                                .Text(movement.FromProductBatch?.Warehouse?.Name ?? "N/A")
                                                .FontSize(5.5f);

                                            // Destination warehouse.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignRight()
                                                .Text(movement.ToProductBatch?.Warehouse?.Name ?? "N/A")
                                                .FontSize(5.5f);

                                            // Source batch number.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignCenter()
                                                .Text(movement.FromProductBatch?.BatchNumber ?? "N/A")
                                                .FontSize(5.5f);

                                            // Destination batch number.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignCenter()
                                                .Text(movement.ToProductBatch?.BatchNumber ?? "N/A")
                                                .FontSize(5.5f);
                                        }
                                        else
                                        {
                                            // Normal movement warehouse.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignRight()
                                                .Text(batch?.Warehouse?.Name ?? "N/A")
                                                .FontSize(5.5f);

                                            // No destination warehouse for normal movements.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignCenter()
                                                .Text("-")
                                                .FontSize(5.5f);

                                            // Normal movement batch number.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignCenter()
                                                .Text(batch?.BatchNumber ?? "N/A")
                                                .FontSize(5.5f);

                                            // No destination batch for normal movements.
                                            table.Cell()
                                                .Element(DataCell)
                                                .AlignCenter()
                                                .Text("-")
                                                .FontSize(5.5f);
                                        }

                                        // Movement quantity.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.Quantity.ToString("N3"))
                                            .FontSize(5.5f);

                                        // Movement date.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.MovementDate.ToString("yyyy-MM-dd HH:mm"))
                                            .FontSize(5.5f);

                                        // Reference number.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.ReferenceNumber ?? "-")
                                            .FontSize(5.5f);

                                        // Movement notes.
                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(movement.Notes ?? "-")
                                            .FontSize(5.5f);

                                        // END NEW MODIFICATION: Transfer PDF Data.
                                    }
                                    else
                                    {
                                        // Preserve the original 10-column layout.

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.Id.ToString());

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(movement.MovementType.ToString());

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(batch?.Product?.Name ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(batch?.Product?.ProductNumber ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(batch?.Warehouse?.Name ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(batch?.BatchNumber ?? "N/A")
                                            .FontSize(5.5f);

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.Quantity.ToString("N3"));

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignCenter()
                                            .Text(movement.MovementDate.ToString("yyyy-MM-dd HH:mm"));

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(movement.ReferenceNumber ?? "-");

                                        table.Cell()
                                            .Element(DataCell)
                                            .AlignRight()
                                            .Text(movement.Notes ?? "-");
                                    }
                                }
                            });
                        }
                    });

                    // PDF footer.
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
                $"InventoryMovements_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return File(
                pdfBytes,
                "application/pdf",
                fileName);
        }
    }
}
