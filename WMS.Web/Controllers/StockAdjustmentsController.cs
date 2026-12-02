
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WMS.Business.Services.Products;
using WMS.Business.Services.Warehouses;
using WMS.Business.Services.WarehouseStocks;
using WMS.Entities.Inventory;
using WMS.Web.ViewModels.StockAdjustments;

namespace WMS.Web.Controllers
{
    public class StockAdjustmentsController : Controller
    {
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IProductService _productService;
        private readonly IWarehouseService _warehouseService;

        public StockAdjustmentsController(
            IWarehouseStockService warehouseStockService,
            IProductService productService,
            IWarehouseService warehouseService)
        {
            _warehouseStockService = warehouseStockService;
            _productService = productService;
            _warehouseService = warehouseService;
        }

        // START NEW MODIFICATION
        // استقبال رقم المنتج ونوع التسوية من الرابط.
        // عند فتح الشاشة من زر إعادة التعبئة، يتم تحديد المنتج
        // ونوع العملية AdjustmentIn تلقائياً.
        [HttpGet]
        public async Task<IActionResult> Create(
            int? productId,
            InventoryMovementType? adjustmentType)
        {
            var model = new StockAdjustmentViewModel();

            // تحديد المنتج المطلوب مسبقاً إذا تم تمرير رقمه.
            if (productId.HasValue && productId.Value > 0)
            {
                model.ProductId = productId.Value;
            }

            // قبول أنواع التسوية المسموح بها فقط.
            if (adjustmentType == InventoryMovementType.AdjustmentIn ||
                adjustmentType == InventoryMovementType.AdjustmentOut)
            {
                model.AdjustmentType = adjustmentType;
            }
            // عند فتح الشاشة بمنتج محدد دون تحديد نوع العملية،
            // نجعل النوع الافتراضي إضافة مخزون.
            else if (productId.HasValue && productId.Value > 0)
            {
                model.AdjustmentType = InventoryMovementType.AdjustmentIn;
            }

            // تحميل القوائم مع الاحتفاظ بالقيم المحددة مسبقاً.
            await LoadDropdownsAsync(
                model.ProductId,
                model.AdjustmentType);

            return View(model);
        }
        // END NEW MODIFICATION

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StockAdjustmentViewModel model)
        {
            // START NEW MODIFICATION
            // التحقق من نوع التسوية على الخادم.
            if (model.AdjustmentType != InventoryMovementType.AdjustmentIn &&
                model.AdjustmentType != InventoryMovementType.AdjustmentOut)
            {
                ModelState.AddModelError(
                    nameof(model.AdjustmentType),
                    "Invalid adjustment type. Please select a valid type."
                );
            }
            // END NEW MODIFICATION

            if (!ModelState.IsValid)
            {
                // إعادة تحميل القوائم مع الاحتفاظ بالاختيارات السابقة.
                await LoadDropdownsAsync(
                    model.ProductId,
                    model.AdjustmentType);

                return View(model);
            }

            try
            {
                await _warehouseStockService.AdjustStockAsync(
                    model.ProductId,
                    model.WarehouseId,
                    model.AdjustmentType.GetValueOrDefault(),
                    model.Quantity,
                    model.BatchNumber,
                    model.ManufactureDate,
                    model.ExpiryDate,
                    model.ReferenceNumber,
                    model.Notes,
                    model.OperationKey
                );

                TempData["SuccessMessage"] =
                    "Stock adjustment completed successfully.";

                return RedirectToAction("Index", "WarehouseStocks");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                // الاحتفاظ بالمنتج ونوع التسوية بعد ظهور الخطأ.
                await LoadDropdownsAsync(
                    model.ProductId,
                    model.AdjustmentType);

                return View(model);
            }
        }

        // START NEW MODIFICATION
        // تحميل قوائم المنتجات والمستودعات وأنواع التسوية.
        // يمكن تحديد المنتج ونوع العملية مسبقاً عند فتح الشاشة.
        private async Task LoadDropdownsAsync(
            int? selectedProductId = null,
            InventoryMovementType? selectedAdjustmentType = null)
        {
            // جلب المنتجات النشطة فقط.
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

            // جلب المستودعات النشطة فقط.
            var warehouses = await _warehouseService.GetAllAsync();

            ViewBag.Warehouses = new SelectList(
                warehouses
                    .Where(w => w.IsActive)
                    .OrderBy(w => w.Name)
                    .Select(w => new
                    {
                        w.Id,
                        DisplayName = w.WarehouseCode + " - " + w.Name
                    }),
                "Id",
                "DisplayName"
            );

            // عرض أنواع التسوية المسموح بها فقط،
            // مع تحديد النوع المطلوب مسبقاً إن وجد.
            ViewBag.AdjustmentTypes = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Text = "Adjustment In - Add Stock",
                    Value = InventoryMovementType.AdjustmentIn.ToString(),
                    Selected = selectedAdjustmentType ==
                               InventoryMovementType.AdjustmentIn
                },
                new SelectListItem
                {
                    Text = "Adjustment Out - Remove Stock",
                    Value = InventoryMovementType.AdjustmentOut.ToString(),
                    Selected = selectedAdjustmentType ==
                               InventoryMovementType.AdjustmentOut
                }
            };
        }
        // END NEW MODIFICATION

        public IActionResult Index()
        {
            return View();
        }
    }
}
