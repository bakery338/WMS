
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WMS.Business.Services.Products;
using WMS.Business.Services.Warehouses;
using WMS.Business.Services.WarehouseStocks;
using WMS.Web.ViewModels.StockTransfers;

namespace WMS.Web.Controllers
{
    public class StockTransfersController : Controller
    {
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IProductService _productService;
        private readonly IWarehouseService _warehouseService;

        public StockTransfersController(
            IWarehouseStockService warehouseStockService,
            IProductService productService,
            IWarehouseService warehouseService)
        {
            _warehouseStockService = warehouseStockService;
            _productService = productService;
            _warehouseService = warehouseService;
        }

        // عرض شاشة تحويل المخزون.
        [HttpGet]
        public async Task<IActionResult> Create(
            int? productId,
            int? sourceWarehouseId)
        {
            var model = new StockTransferViewModel();

            // تحديد المنتج مسبقاً إذا تم تمرير رقمه.
            if (productId.HasValue && productId.Value > 0)
            {
                model.ProductId = productId.Value;
            }

            // تحديد المستودع المصدر مسبقاً إذا تم تمرير رقمه.
            if (sourceWarehouseId.HasValue &&
                sourceWarehouseId.Value > 0)
            {
                model.SourceWarehouseId = sourceWarehouseId.Value;
            }

            await LoadDropdownsAsync(
                model.ProductId,
                model.SourceWarehouseId,
                model.DestinationWarehouseId);

            return View(model);
        }

        // استقبال بيانات التحويل وتنفيذ العملية.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StockTransferViewModel model)
        {
            // منع التحويل من المستودع إلى المستودع نفسه.
            if (model.SourceWarehouseId > 0 &&
                model.DestinationWarehouseId > 0 &&
                model.SourceWarehouseId == model.DestinationWarehouseId)
            {
                ModelState.AddModelError(
                    nameof(model.DestinationWarehouseId),
                    "Source and destination warehouses must be different.");
            }

            // التحقق من أن الكمية لا تتجاوز ثلاث منازل عشرية.
            if (model.Quantity > 0 &&
                decimal.Round(model.Quantity, 3) != model.Quantity)
            {
                ModelState.AddModelError(
                    nameof(model.Quantity),
                    "Quantity cannot have more than 3 decimal places.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(
                    model.ProductId,
                    model.SourceWarehouseId,
                    model.DestinationWarehouseId);

                return View(model);
            }

            try
            {
                // تنفيذ التحويل من خلال خدمة المخزون الموجودة.
                await _warehouseStockService.TransferStockAsync(
                    model.ProductId,
                    model.SourceWarehouseId,
                    model.DestinationWarehouseId,
                    model.Quantity,
                    model.ReferenceNumber,
                    model.Notes,
                    model.OperationKey
                );

                TempData["SuccessMessage"] =
                    "Stock transfer completed successfully.";

                return RedirectToAction("Index", "WarehouseStocks");
            }
            catch (InvalidOperationException ex)
            {
                // عرض رسالة الخطأ مع الاحتفاظ ببيانات النموذج.
                ModelState.AddModelError(string.Empty, ex.Message);

                await LoadDropdownsAsync(
                    model.ProductId,
                    model.SourceWarehouseId,
                    model.DestinationWarehouseId);

                return View(model);
            }
        }

        // تحميل قوائم المنتجات والمستودعات النشطة.
        // نحتفظ بالاختيارات السابقة عند إعادة عرض الشاشة.
        private async Task LoadDropdownsAsync(
            int? selectedProductId = null,
            int? selectedSourceWarehouseId = null,
            int? selectedDestinationWarehouseId = null)
        {
            // جلب المنتجات النشطة وترتيبها حسب الاسم.
            var products = await _productService.GetAllAsync();

            ViewBag.Products = new SelectList(
                products
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Name)
                    .Select(p => new
                    {
                        p.Id,
                        DisplayName = p.ProductNumber + " - " + p.Name
                    }),
                "Id",
                "DisplayName",
                selectedProductId
            );

            // جلب المستودعات النشطة.
            var warehouses = await _warehouseService.GetAllAsync();

            var activeWarehouses = warehouses
                .Where(w => w.IsActive)
                .OrderBy(w => w.Name)
                .Select(w => new
                {
                    w.Id,
                    DisplayName = w.WarehouseCode + " - " + w.Name
                })
                .ToList();

            // قائمة المستودع المصدر.
            ViewBag.SourceWarehouses = new SelectList(
                activeWarehouses,
                "Id",
                "DisplayName",
                selectedSourceWarehouseId
            );

            // قائمة المستودع المستلم.
            ViewBag.DestinationWarehouses = new SelectList(
                activeWarehouses,
                "Id",
                "DisplayName",
                selectedDestinationWarehouseId
            );
        }
    }
}
