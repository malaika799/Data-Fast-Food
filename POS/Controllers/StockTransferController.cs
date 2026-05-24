using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using POS.Data;
using POS.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    public class StockTransferController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StockTransferController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: StockTransfer/Index
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult TransferWToS(int? id)
        {
            return View(new StockTransfer());
        }

        public IActionResult TransferWToW(int? id)
        {
            return View(new StockTransfer());
        }

        // POST: StockTransfer/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferWToW(StockTransfer stockTransfer, string TransferDetailsJson)
        {
            ModelState.Remove("TransferDetails");

            // Deserialize TransferDetails from the incoming JSON data
            var transferDetails = string.IsNullOrEmpty(TransferDetailsJson)
                ? new List<StockTransferDetail>()
                : JsonConvert.DeserializeObject<List<StockTransferDetail>>(TransferDetailsJson) ?? new List<StockTransferDetail>();

            // Filter out any products that don't have a valid ProductId
            transferDetails = transferDetails.Where(detail => detail.ProductId != 0).ToList();

            if (!transferDetails.Any())
            {
                ModelState.AddModelError("TransferDetails", "At least one product must be added for stock transfer.");
            }

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (stockTransfer.Id == 0)
                    {
                        // New stock transfer
                        _context.StockTransfers.Add(stockTransfer);
                        await _context.SaveChangesAsync();

                        // Assign TransferDetails to the StockTransfer and update the foreign key
                        transferDetails.ForEach(detail => detail.StockTransferId = stockTransfer.Id);
                        _context.StockTransferDetails.AddRange(transferDetails);

                        // Update stock based on the transfer (increase/decrease depending on transfer direction)
                        await UpdateStock(transferDetails, stockTransfer.FromWarehouseId, stockTransfer.ToWarehouseId, stockTransfer.ToStoreId, stockTransfer.TransferType);

                        TempData["success"] = "Stock Transfer created successfully!";
                    }
                    else
                    {
                        // Existing stock transfer update
                        var existingTransfer = await _context.StockTransfers
                            .Include(st => st.TransferDetails)
                            .FirstOrDefaultAsync(st => st.Id == stockTransfer.Id);

                        if (existingTransfer != null)
                        {
                            // Update stock transfer details
                            _context.Entry(existingTransfer).CurrentValues.SetValues(stockTransfer);
                            _context.StockTransferDetails.RemoveRange(existingTransfer.TransferDetails);

                            // Assign TransferDetails to the StockTransfer and update the foreign key
                            transferDetails.ForEach(detail => detail.StockTransferId = stockTransfer.Id);
                            _context.StockTransferDetails.AddRange(transferDetails);

                            // Update stock based on the transfer
                            await UpdateStock(transferDetails, stockTransfer.FromWarehouseId, stockTransfer.ToWarehouseId, stockTransfer.ToStoreId, stockTransfer.TransferType);

                            TempData["success"] = "Stock Transfer updated successfully!";
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    TempData["error"] = $"An error occurred: {ex.Message}";
                }
            }

            TempData["TransferDetailsJson"] = JsonConvert.SerializeObject(transferDetails);
            stockTransfer.TransferDetails = transferDetails;
            TempData["error"] = "Failed to save the Stock Transfer. Please review the errors.";
            return View(stockTransfer);
        }

        // Update stock quantities based on transfer type (Warehouse -> Store or Store -> Warehouse)
        private async Task UpdateStock(List<StockTransferDetail> transferDetails, int? fromWarehouseId, int? toWarehouseId, int? toStoreId, string? transferType)
        {
            foreach (var detail in transferDetails)
            {
                // Warehouse to Store Transfer (W -> S)
                if (transferType?.ToLower() == "warehousetostore")
                {
                    // Subtract from the warehouse stock: Create a new record with negative quantity
                    var fromWarehouseStock = new Stock
                    {
                        ReferenceNo = $"ST-{detail.StockTransferId}",
                        ProductId = detail.ProductId,
                        Quantity = -detail.Quantity, // Subtract quantity from warehouse
                        StockType = "Transfer", // Stock type is Transfer
                        TransactionDate = DateTime.Now,
                        Remarks = $"Transfer from Warehouse {fromWarehouseId} to Store {toStoreId} - Stock removed" // Explicit remark for removal
                    };

                    // Add the "subtract" stock entry for the From Warehouse
                    fromWarehouseStock.WarehouseId = fromWarehouseId;
                    _context.Stocks.Add(fromWarehouseStock);

                    // Add stock for the To Store: Create a new record with positive quantity
                    var toStoreStock = new Stock
                    {
                        ReferenceNo = $"ST-{detail.StockTransferId}",
                        ProductId = detail.ProductId,
                        Quantity = detail.Quantity, // Add quantity to store
                        StockType = "Transfer",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Received from Warehouse {fromWarehouseId} to Store {toStoreId} - Stock added" // Explicit remark for receiving stock
                    };
                    toStoreStock.StoreId = toStoreId;

                    // Add the stock entry for the To Store
                    _context.Stocks.Add(toStoreStock);
                }
                // Warehouse to Warehouse Transfer (W -> W)
                else if (transferType?.ToLower() == "warehousetowarehouse")
                {
                    // Subtract from the From Warehouse: Create a new record with negative quantity
                    var fromWarehouseStock = new Stock
                    {
                        ReferenceNo = $"ST-{detail.StockTransferId}",
                        ProductId = detail.ProductId,
                        Quantity = -detail.Quantity, // Subtract quantity from warehouse
                        StockType = "Transfer",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Transferred out from Warehouse {fromWarehouseId} to Warehouse {toWarehouseId} - Stock removed" // Explicit remark for removal
                    };
                    fromWarehouseStock.WarehouseId = fromWarehouseId;

                    // Add the stock entry for the From Warehouse (Subtract)
                    _context.Stocks.Add(fromWarehouseStock);

                    // Add stock for the To Warehouse: Create a new record with positive quantity
                    var toWarehouseStock = new Stock
                    {
                        ReferenceNo = $"ST-{detail.StockTransferId}",
                        ProductId = detail.ProductId,
                        Quantity = detail.Quantity, // Add quantity to destination warehouse
                        StockType = "Transfer",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Received at Warehouse {toWarehouseId} from Warehouse {fromWarehouseId}"
                    };
                    toWarehouseStock.WarehouseId = toWarehouseId;

                    // Add the stock entry for the To Warehouse (Receive)
                    _context.Stocks.Add(toWarehouseStock);
                }
            }

            // Save all the stock movement records to the database
            await _context.SaveChangesAsync();
        }
        [HttpPost]
        public async Task<IActionResult> GetStockTransferList()
        {
            // Retrieve DataTables parameters
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            // Set pagination parameters
            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            // Build query with search and related entities
            var query = _context.StockTransfers
                .AsNoTracking()
                .Where(st => string.IsNullOrEmpty(searchValue) || st.Note.Contains(searchValue) || st.Id.ToString().Contains(searchValue)) // Filter by Note or search term
                .OrderByDescending(st => st.TransferDate)
                .Select(st => new
                {
                    st.Id,
                    TransferDate = st.TransferDate,
                    TransferType = st.TransferType == "warehousetowarehouse" ? "W-W" : st.TransferType == "warehousetostore" ? "W-S" : "Unknown",
                    FromLocation = st.FromWarehouse != null ? st.FromWarehouse.Name : "Store: " + (st.ToStore != null ? st.ToStore.StoreName : "N/A"),
                    ToLocation = st.ToWarehouse != null ? st.ToWarehouse.Name : "Store: " + (st.ToStore != null ? st.ToStore.StoreName : "N/A"),
                    st.Status,
                    st.Note,
                    EditUrl = st.TransferType == "warehousetowarehouse"
                        ? Url.Action("TransferWToW", "StockTransfer", new { id = st.Id })
                        : Url.Action("TransferWToS", "StockTransfer", new { id = st.Id })
                });

            // Fetch total and filtered record counts
            int totalRecords = await _context.StockTransfers.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Retrieve paginated data
            var stockTransfers = await query.Skip(skip).Take(pageSize).ToListAsync();

            // Return data in the format required by DataTables
            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = stockTransfers
            });
        }


        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1, string locationType = "", int locationId = 0)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "warehouse":
                    result = await _context.Warehouse
                            .Where(w => w.Name.Contains(searchTerm))
                            .OrderBy(w => w.Name)
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .Select(w => new { id = w.Id, text = w.Name })
                            .ToListAsync();
                    break;
                case "store":
                    result = await _context.Store
                            .Where(w => w.StoreName.Contains(searchTerm))
                            .OrderBy(w => w.StoreName)
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .Select(w => new { id = w.Id, text = w.StoreName })
                            .ToListAsync();
                    break;
                case "products":
                    // Ensure we have a valid locationType and locationId for product stock calculation
                    if (string.IsNullOrEmpty(locationType) || locationId == 0)
                    {
                        return Json(new { items = new List<object>(), hasMore = false }); // Return no items if location is missing
                    }

                    result = await _context.Products
                        .Where(p => p.Name.Contains(searchTerm) || p.Code.Contains(searchTerm))
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new
                        {
                            id = p.ProductId,
                            text = $"{p.Name} - {p.Code}",
                            cost = p.ProductCost,
                            unit = p.Unit.UnitName,
                            stock = _context.Stocks
                                    .Where(s => s.ProductId == p.ProductId && s.WarehouseId == locationId)
                                    .Sum(s => (decimal?)s.Quantity) ?? 0 // Available stock in warehouse

                        })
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
                case "location":
                    item = await _context.Warehouse
                        .Where(w => w.Id == id)
                        .Select(w => new { id = w.Id, text = w.Name })
                        .FirstOrDefaultAsync();
                    break;
                case "products":
                    item = await _context.Products
                        .Where(p => p.ProductId == id)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", cost = p.ProductCost })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Fetch the stock adjustment
                var StockTransfer = await _context.StockTransfers
                    .Include(sa => sa.TransferDetails)
                    .FirstOrDefaultAsync(sa => sa.Id == id);

                if (StockTransfer == null)
                {
                    return Json(new { success = false, message = "Stock adjustment not found." });
                }

                // Remove associated stock transactions
                foreach (var detail in StockTransfer.TransferDetails)
                {
                    var stock = await _context.Stocks
                        .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.ReferenceNo == $"AD-{detail.StockTransferId}");
                    if (stock != null && stock.Quantity != 0)
                    {
                        _context.Stocks.Remove(stock); // Remove the stock if quantity is non-zero
                    }
                }

                _context.StockTransfers.Remove(StockTransfer);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Stock adjustment deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }
    }
}
