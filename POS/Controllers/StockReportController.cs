using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using System.Globalization;

namespace POS.Controllers
{
    public class StockReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StockReportController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult LowStock() => View();
        public IActionResult StockMovement() => View();
        public IActionResult StockSummary() => View();
        public IActionResult Store() => View();
        public IActionResult Warehouse() => View();

        [HttpGet]
        public IActionResult GetProducts(string searchTerm, int pageSize, int page = 1)
        {
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p => p.Name.Contains(searchTerm));
            }

            var totalCount = query.Count();
            var products = query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new { id = p.ProductId, text = p.Name })
                .ToList();

            return Json(new { items = products, totalCount });
        }

        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "store":
                    result = await _context.Store
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.StoreName.Contains(searchTerm))
                        .OrderBy(c => c.StoreName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.StoreName })
                        .ToListAsync();
                    break;
                case "customer":
                    result = await _context.Customer
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.Name.Contains(searchTerm) || c.PhoneNumber.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name + " " + c.PhoneNumber })
                        .ToListAsync();
                    break;
                case "supplier":
                    result = await _context.Supplier
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.Name.Contains(searchTerm) || c.PhoneNumber.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name + " " + c.PhoneNumber })
                        .ToListAsync();
                    break;
                case "expensecategory":
                    result = await _context.ExpenseCategories
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.CategoryName.Contains(searchTerm))
                        .OrderBy(c => c.CategoryName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.CategoryName })
                        .ToListAsync();
                    break;
                case "warehouse":
                    result = await _context.Warehouse
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.Name.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .ToListAsync();
                    break;
                case "product":
                    result = await _context.Products
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.Name.Contains(searchTerm) || c.Code.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.ProductId, text = c.Name + "-" + c.Code })
                        .ToListAsync();
                    break;
                case "category":
                    result = await _context.Category
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.CategoryName.Contains(searchTerm))
                        .OrderBy(c => c.CategoryName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.CategoryName })
                        .ToListAsync();
                    break;
                case "brand":
                    result = await _context.Brand
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.BrandName.Contains(searchTerm))
                        .OrderBy(c => c.BrandName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.BrandName })
                        .ToListAsync();
                    break;
            }
            return Json(new { items = result, hasMore = (result as List<object>)?.Count == pageSize });
        }

        [HttpGet]
        public async Task<IActionResult> GetItemById(int id, string entityType)
        {
            object? item = null;
            switch (entityType.ToLower())
            {
                case "store":
                    item = await _context.Store
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.StoreName })
                        .FirstOrDefaultAsync();
                    break;
            }
            return Json(item);
        }

        // Helper method to apply date range filter to a Stock query
        private IQueryable<Stock> ApplyDateRangeFilter(IQueryable<Stock> query, string dateRange)
        {
            if (!string.IsNullOrEmpty(dateRange))
            {
                var parts = dateRange.Split('-');
                if (parts.Length == 2 &&
                    DateTime.TryParse(parts[0].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startDate) &&
                    DateTime.TryParse(parts[1].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime endDate))
                {
                    // Include the entire end day
                    endDate = endDate.AddDays(1).AddTicks(-1);
                    query = query.Where(s => s.TransactionDate >= startDate && s.TransactionDate <= endDate);
                }
            }
            return query;
        }

        [HttpGet]
        public async Task<IActionResult> GetStockReport(int storeId, int productId, string dateRange)
        {
            try
            {
                var stockDataQuery = _context.Stocks.AsQueryable();

                if (storeId > 0)
                {
                    stockDataQuery = stockDataQuery.Where(s => s.StoreId == storeId);
                }
                if (productId > 0)
                {
                    stockDataQuery = stockDataQuery.Where(s => s.ProductId == productId);
                }

                // Apply date filter if provided
                stockDataQuery = ApplyDateRangeFilter(stockDataQuery, dateRange);

                var stockData = await stockDataQuery
                    .GroupBy(s => new
                    {
                        s.Product.ProductId,
                        s.Product.Name,
                        s.Product.Code,
                        s.Product.Category.CategoryName,
                        s.Product.Unit.UnitName,
                        StoreName = storeId > 0 ? s.Store.StoreName : "All"
                    })
                    .Select(g => new
                    {
                        ProductId = g.Key.ProductId,
                        ProductName = g.Key.Name,
                        Code = g.Key.Code,
                        Category = g.Key.CategoryName,
                        Unit = g.Key.UnitName,
                        AvailableQuantity = g.Where(s => s.StoreId != null).Sum(s => s.Quantity),
                        Location = g.Key.StoreName
                    })
                    .ToListAsync();

                return Json(stockData);
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while generating the report.");
            }
        }

        [HttpPost]
        public IActionResult ExportStockReportToPdf(int storeId, int productId, string dateRange)
        {
            try
            {
                var stockQuery = _context.Stocks.AsQueryable();

                if (storeId != 0)
                {
                    stockQuery = stockQuery.Where(s => s.StoreId == storeId);
                }
                if (productId != 0)
                {
                    stockQuery = stockQuery.Where(s => s.ProductId == productId);
                }

                // Apply date filter if provided
                stockQuery = ApplyDateRangeFilter(stockQuery, dateRange);

                var reportData = stockQuery
                    .GroupBy(s => new
                    {
                        s.Product.ProductId,
                        s.Product.Name,
                        s.Product.Code,
                        s.Product.Category.CategoryName,
                        s.Product.Unit.UnitName,
                        StoreName = storeId > 0 ? s.Store.StoreName : "All"
                    })
                    .Select(g => new StockReportItem
                    {
                        ProductId = g.Key.ProductId,
                        ProductName = g.Key.Name,
                        Code = g.Key.Code,
                        Category = g.Key.CategoryName,
                        Unit = g.Key.UnitName,
                        AvailableQuantity = g.Where(s => s.StoreId != null).Sum(s => s.Quantity),
                        Location = g.Key.StoreName
                    })
                    .Where(item => item.AvailableQuantity > 1)
                    .ToList();

                if (!reportData.Any())
                {
                    return Content("<h3>No data found for the selected criteria.</h3>", "text/html");
                }

                return View("PrintStoreStockReport", new StockReportPdfViewModel
                {
                    StoreId = storeId,
                    ReportData = reportData
                });
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while generating the report.");
            }
        }

        [HttpGet]
        public IActionResult GenerateStockHistoryReport(int ProductId, int StoreId, string dateRange)
        {
            var stockQuery = _context.Stocks.Where(s => s.ProductId == ProductId);

            if (StoreId == 0)
            {
                stockQuery = stockQuery.Where(s => s.StoreId != null);
            }
            else if (StoreId > 0)
            {
                stockQuery = stockQuery.Where(s => s.StoreId == StoreId);
            }

            // Apply date filter for history records
            stockQuery = ApplyDateRangeFilter(stockQuery, dateRange);

            var stockHistory = stockQuery
                .OrderByDescending(s => s.TransactionDate)
                .Select(stock => new
                {
                    ReferenceNo = stock.ReferenceNo,
                    Store = stock.Store.StoreName ?? "N/A",
                    StockType = stock.StockType,
                    Quantity = stock.Quantity,
                    Unit = stock.Product.Unit.UnitName,
                    TransactionDate = stock.TransactionDate.ToString("yyyy-MM-dd"),
                    Remarks = stock.Remarks
                })
                .ToList();

            return Json(stockHistory);
        }

        // -------------------- WAREHOUSE REPORT METHODS (UPDATED) --------------------

        [HttpGet]
        public IActionResult GetWarehouseStockReport(int warehouseId, int productId, string dateRange)
        {
            try
            {
                var stockDataQuery = _context.Stocks.AsQueryable();

                if (warehouseId > 0)
                {
                    stockDataQuery = stockDataQuery.Where(s => s.WarehouseId == warehouseId);
                }
                if (productId > 0)
                {
                    stockDataQuery = stockDataQuery.Where(s => s.ProductId == productId);
                }

                // Apply date range filter here
                stockDataQuery = ApplyDateRangeFilter(stockDataQuery, dateRange);

                var stockData = stockDataQuery
                    .GroupBy(s => new
                    {
                        s.Product.ProductId,
                        s.Product.Name,
                        s.Product.Code,
                        s.Product.Category.CategoryName,
                        s.Product.Unit.UnitName,
                        WarehouseName = warehouseId > 0 ? s.Warehouse.Name : "All"
                    })
                    .Select(g => new
                    {
                        ProductId = g.Key.ProductId,
                        ProductName = g.Key.Name,
                        Code = g.Key.Code,
                        Category = g.Key.CategoryName,
                        Unit = g.Key.UnitName,
                        AvailableQuantity = g.Where(s => s.WarehouseId != null).Sum(s => s.Quantity),
                        Location = g.Key.WarehouseName
                    })
                    .ToList();

                return Json(stockData);
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while generating the report.");
            }
        }

        [HttpGet]
        public IActionResult GenerateWarehouseHistoryReport(int ProductId, int warehouseId, string dateRange)
        {
            var stockQuery = _context.Stocks.Where(s => s.ProductId == ProductId);

            if (warehouseId == 0)
            {
                stockQuery = stockQuery.Where(s => s.WarehouseId != null);
            }
            else if (warehouseId > 0)
            {
                stockQuery = stockQuery.Where(s => s.WarehouseId == warehouseId);
            }

            // Apply date range filter
            stockQuery = ApplyDateRangeFilter(stockQuery, dateRange);

            var stockHistory = stockQuery
                .OrderByDescending(s => s.TransactionDate)
                .Select(stock => new
                {
                    ReferenceNo = stock.ReferenceNo,
                    Warehouse = stock.Warehouse.Name ?? "N/A",
                    StockType = stock.StockType,
                    Quantity = stock.Quantity,
                    Unit = stock.Product.Unit.UnitName,
                    TransactionDate = stock.TransactionDate.ToString("yyyy-MM-dd"),
                    Remarks = stock.Remarks
                })
                .ToList();

            return Json(stockHistory);
        }

        [HttpPost]
        public IActionResult ExportWarehouseStockReportToPdf(int warehouseId, int productId, string dateRange)
        {
            try
            {
                var stockQuery = _context.Stocks.AsQueryable();

                if (warehouseId > 0)
                {
                    stockQuery = stockQuery.Where(s => s.WarehouseId == warehouseId);
                }
                if (productId > 0)
                {
                    stockQuery = stockQuery.Where(s => s.ProductId == productId);
                }

                // Apply date range filter if provided
                stockQuery = ApplyDateRangeFilter(stockQuery, dateRange);

                var reportData = stockQuery
                    .GroupBy(s => new
                    {
                        s.Product.ProductId,
                        s.Product.Name,
                        s.Product.Code,
                        s.Product.Category.CategoryName,
                        s.Product.Unit.UnitName,
                        WarehouseName = warehouseId > 0 ? s.Warehouse.Name : "All"
                    })
                    .Select(g => new StockReportItem
                    {
                        ProductId = g.Key.ProductId,
                        ProductName = g.Key.Name,
                        Code = g.Key.Code,
                        Category = g.Key.CategoryName,
                        Unit = g.Key.UnitName,
                        AvailableQuantity = g.Where(s => s.WarehouseId != null).Sum(s => s.Quantity),
                        Location = g.Key.WarehouseName
                    })
                    .Where(item => item.AvailableQuantity >= 0)
                    .ToList();

                if (!reportData.Any())
                {
                    return Content("<h3>No data found for the selected criteria.</h3>", "text/html");
                }

                // Return a Razor view for PDF generation (similar to PrintStoreStockReport).
                // Adjust the view name/model to your own PDF layout for warehouse.
                // This example references a hypothetical "PrintWarehouseStockReport" view.
                return View("PrintWarehouseStockReport", new StockReportPdfViewModel
                {
                    StoreId = warehouseId,  // You can rename StoreId -> WarehouseId in your PDF VM if you prefer
                    ReportData = reportData
                });
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while generating the PDF report.");
            }
        }

        // -------------------------------------------------------------------------

        [HttpGet]
        public IActionResult StockSummaryHistoryReport(int ProductId)
        {
            var stockQuery = _context.Stocks.Where(s => s.ProductId == ProductId);
            var stockHistory = stockQuery
                .OrderByDescending(s => s.TransactionDate)
                .Select(stock => new
                {
                    ReferenceNo = stock.ReferenceNo,
                    Location = stock.Warehouse != null ? "W-" + stock.Warehouse.Name : stock.Store != null ? "S-" + stock.Store.StoreName : "N/A",
                    StockType = stock.StockType,
                    Quantity = stock.Quantity,
                    Unit = stock.Product.Unit.UnitName,
                    TransactionDate = stock.TransactionDate.ToString("yyyy-MM-dd"),
                    Remarks = stock.Remarks
                })
                .ToList();

            return Json(stockHistory);
        }

        [HttpGet]
        public IActionResult GetStockSummary()
        {
            var totalProducts = _context.Products.Count();
            var totalBrands = _context.Brand?.Count();
            var totalStock = _context.Stocks.Sum(s => s.Quantity);

            return Json(new
            {
                TotalProducts = totalProducts,
                TotalBrands = totalBrands,
                TotalStock = totalStock
            });
        }

        //[HttpGet]
        //public async Task<IActionResult> GenerateLowStockReport(string locationby, int locationtId)
        //{
        //    try
        //    {
        //        if (string.IsNullOrEmpty(locationby))
        //        {
        //            locationby = "All";
        //        }

        //        var stockQuery = _context.Stocks
        //            .Include(s => s.Product)
        //                .ThenInclude(p => p.Category)
        //            .Include(s => s.Product)
        //                .ThenInclude(p => p.Unit)
        //            .Include(s => s.Store)
        //            .Include(s => s.Warehouse)
        //            .Where(s => s.StockType != "Transfer")
        //            .AsQueryable();

        //        if (!locationby.Equals("All", StringComparison.OrdinalIgnoreCase))
        //        {
        //            if (locationby.Equals("Store", StringComparison.OrdinalIgnoreCase))
        //            {
        //                stockQuery = stockQuery.Where(s => s.StoreId == locationtId);
        //            }
        //            else if (locationby.Equals("Warehouse", StringComparison.OrdinalIgnoreCase))
        //            {
        //                stockQuery = stockQuery.Where(s => s.WarehouseId == locationtId);
        //            }
        //        }

        //        var groupedData = await stockQuery
        //            .GroupBy(s => new
        //            {
        //                s.ProductId,
        //                ProductName = s.Product.Name,
        //                Code = s.Product.Code,
        //                CategoryName = s.Product.Category.CategoryName,
        //                UnitName = s.Product.Unit.UnitName,
        //                ReorderLevel = s.Product.QuantityAlert,
        //                LocationLabel = locationby.Equals("Store", StringComparison.OrdinalIgnoreCase)
        //                                    ? s.Store.StoreName
        //                                : locationby.Equals("Warehouse", StringComparison.OrdinalIgnoreCase)
        //                                    ? s.Warehouse.Name
        //                                : "All"
        //            })
        //            .Select(g => new
        //            {
        //                g.Key.ProductId,
        //                ProductName = g.Key.ProductName,
        //                Code = g.Key.Code,
        //                Category = g.Key.CategoryName,
        //                Unit = g.Key.UnitName,
        //                ReorderLevel = g.Key.ReorderLevel,
        //                AvailableQuantity = g.Sum(s => s.Quantity),
        //                Location = g.Key.LocationLabel
        //            })
        //            .Where(x => x.AvailableQuantity <= x.ReorderLevel)
        //            .OrderBy(x => x.AvailableQuantity)
        //            .ToListAsync();

        //        return Json(groupedData);
        //    }
        //    catch (Exception)
        //    {
        //        return StatusCode(500, "An error occurred while generating the report.");
        //    }
        //}

        //[HttpGet]
        //public async Task<IActionResult> LowStockReport(int? warehouseId, int? storeId)
        //{
        //    if (warehouseId == null && storeId == null)
        //    {
        //        return Json(new { success = false, message = "Please select a warehouse or a store." });
        //    }

        //    var query = _context.Products.Select(p => new
        //    {
        //        Product = p,
        //        StockSum = _context.Stocks
        //            .Where(s => s.ProductId == p.ProductId
        //                     && (warehouseId.HasValue ? s.WarehouseId == warehouseId.Value : true)
        //                     && (storeId.HasValue ? s.StoreId == storeId.Value : true))
        //            .Sum(s => (decimal?)s.Quantity) ?? 0
        //    });

        //    var lowStockProducts = await query
        //        .Where(x => x.StockSum < x.Product.QuantityAlert)
        //        .Select(x => new
        //        {
        //            ProductId = x.Product.ProductId,
        //            ProductName = x.Product.Name,
        //            Code = x.Product.Code,
        //            Category = x.Product.Category.CategoryName,
        //            StockQuantity = x.StockSum,
        //            AlertQuantity = x.Product.QuantityAlert
        //        })
        //        .ToListAsync();

        //    return Json(new { success = true, data = lowStockProducts });
        //}

        [HttpGet]
        public async Task<IActionResult> LowStockReport(int? warehouseId, int? storeId)
        {
            if (!warehouseId.HasValue && !storeId.HasValue)
            {
                return Json(new { success = false, message = "Please select a warehouse or a store." });
            }

            var query = _context.Products.Select(p => new
            {
                Product = p,
                // Fix: Use OR logic so that if both warehouse and store are provided, 
                // we include stock from EITHER warehouseId OR storeId.
                StockSum = _context.Stocks
                    .Where(s => s.ProductId == p.ProductId
                        && (
                            (warehouseId.HasValue && s.WarehouseId == warehouseId.Value)
                            || (storeId.HasValue && s.StoreId == storeId.Value)
                        ))
                    .Sum(s => (decimal?)s.Quantity) ?? 0
            });

            var lowStockProducts = await query
                .Where(x => x.StockSum < x.Product.QuantityAlert)
                .Select(x => new
                {
                    ProductId = x.Product.ProductId,
                    ProductName = x.Product.Name,
                    Code = x.Product.Code,
                    Category = x.Product.Category.CategoryName,
                    StockQuantity = x.StockSum,
                    AlertQuantity = x.Product.QuantityAlert
                })
                .ToListAsync();

            return Json(new { success = true, data = lowStockProducts });
        }


        [HttpGet]
        public async Task<IActionResult> GetStockMomentReport(string movementType, string dateRange)
        {
            try
            {
                var query = _context.StockTransfers
                    .Include(st => st.FromWarehouse)
                    .Include(st => st.ToWarehouse)
                    .Include(st => st.ToStore)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(movementType) && movementType != "All")
                {
                    if (movementType == "WTOS")
                        query = query.Where(st => st.TransferType == "warehousetostore");
                    else if (movementType == "WTOW")
                        query = query.Where(st => st.TransferType == "warehousetowarehouse");
                }

                if (!string.IsNullOrEmpty(dateRange))
                {
                    var parts = dateRange.Split('-');
                    if (parts.Length == 2 &&
                        DateTime.TryParse(parts[0].Trim(), out DateTime startDate) &&
                        DateTime.TryParse(parts[1].Trim(), out DateTime endDate))
                    {
                        endDate = endDate.AddDays(1).AddTicks(-1);
                        query = query.Where(st => st.TransferDate >= startDate && st.TransferDate <= endDate);
                    }
                }

                var results = await query
                    .OrderByDescending(st => st.TransferDate)
                    .Select(st => new
                    {
                        st.Id,
                        st.TransferDate,
                        TransferType = st.TransferType == "warehousetostore" ? "W-S" : st.TransferType == "warehousetowarehouse" ? "W-W" : "Unknown",
                        FromLocation = st.FromWarehouse != null ? st.FromWarehouse.Name : "N/A",
                        ToLocation = st.ToWarehouse != null ? st.ToWarehouse.Name : (st.ToStore != null ? "STORE: " + st.ToStore.StoreName : "N/A"),
                        st.Status,
                        st.Note
                    })
                    .ToListAsync();

                return Json(results);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetStockTransferDetails(int id)
        {
            var transfer = await _context.StockTransfers
                .Include(st => st.FromWarehouse)
                .Include(st => st.ToWarehouse)
                .Include(st => st.ToStore)
                .Include(st => st.TransferDetails)
                    .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(st => st.Id == id);

            if (transfer == null)
            {
                return NotFound("Transfer not found.");
            }

            var detailItems = transfer.TransferDetails.Select(d => new
            {
                ProductName = d.Product.Name,
                d.Quantity,
                d.UnitCost,
                d.Subtotal
            });

            var result = new
            {
                transfer.Id,
                transfer.TransferDate,
                TransferType = transfer.TransferType == "warehousetostore" ? "Warehouse -> Store" : "Warehouse -> Warehouse",
                FromLocation = transfer.FromWarehouse?.Name ?? "N/A",
                ToLocation = transfer.ToWarehouse != null ? transfer.ToWarehouse.Name : transfer.ToStore != null ? "STORE: " + transfer.ToStore.StoreName : "N/A",
                transfer.Status,
                transfer.Note,
                Items = detailItems
            };

            return Json(result);
        }
    }
}
