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
    public class StockAdjustmentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StockAdjustmentController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: StockAdjustment/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: StockAdjustment/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new StockAdjustment());
            }

            // Fetch StockAdjustment and include AdjustmentDetails with Product data
            var stockAdjustment = await _context.StockAdjustments
                .Include(sa => sa.AdjustmentDetails)
                .ThenInclude(ad => ad.Product)
                .ThenInclude(ad => ad.Unit)
                .FirstOrDefaultAsync(sa => sa.Id == id);

            if (stockAdjustment == null)
            {
                return NotFound();
            }

            var adjustmentDetailsViewModel = stockAdjustment.AdjustmentDetails.Select(detail => new
            {
                ProductId = detail.ProductId,
                ProductName = $"{detail.Product?.Name ?? "Name"} ({detail.Product?.Code ?? "Code"})",
                SerialNo = detail.SerialNo,
                Quantity = detail.Quantity,
                CostPerUnit = detail.CostPerUnit,
                TotalCost = detail.TotalCost,
                AdjustmentType = detail.AdjustmentType,
                Unit = detail.Product?.Unit.UnitName,
                Stock = stockAdjustment.LocationType.Equals("Warehouse", StringComparison.OrdinalIgnoreCase)
                        ? _context.Stocks
                            .Where(s => s.ProductId == detail.ProductId && s.WarehouseId == stockAdjustment.LocationId)
                            .Sum(s => (decimal?)s.Quantity) ?? 0 // Stock in warehouse
                        : _context.Stocks
                            .Where(s => s.ProductId == detail.ProductId && s.StoreId == stockAdjustment.LocationId)
                            .Sum(s => (decimal?)s.Quantity) ?? 0 // Stock in store
            }).ToList();


            // Serialize the list to JSON and pass it to the view
            TempData["AdjustmentDetailsJson"] = JsonConvert.SerializeObject(adjustmentDetailsViewModel);
            TempData["LocationType"] = stockAdjustment.LocationType;
            TempData["LocationId"] = stockAdjustment.LocationId;
            TempData["LocationName"] = stockAdjustment.LocationType.Equals("Warehouse", StringComparison.OrdinalIgnoreCase)
                                     ? _context.Warehouse.FirstOrDefault(w => w.Id == stockAdjustment.LocationId)?.Name
                                     : _context.Store.FirstOrDefault(s => s.Id == stockAdjustment.LocationId)?.StoreName;
            return View(stockAdjustment);
        }

        // POST: StockAdjustment/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(StockAdjustment stockAdjustment, string AdjustmentDetailsJson)
        {
            ModelState.Remove("AdjustmentDetails");

            var adjustmentDetails = string.IsNullOrEmpty(AdjustmentDetailsJson)
                ? new List<StockAdjustmentDetail>()
                : JsonConvert.DeserializeObject<List<StockAdjustmentDetail>>(AdjustmentDetailsJson) ?? new List<StockAdjustmentDetail>();

            adjustmentDetails = adjustmentDetails.Where(detail => detail.ProductId != 0).ToList();

            if (!adjustmentDetails.Any())
            {
                ModelState.AddModelError("AdjustmentDetails", "At least one product must be added for stock adjustment.");
            }

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (stockAdjustment.Id == 0)
                    {
                        // New stock adjustment
                        _context.StockAdjustments.Add(stockAdjustment);
                        await _context.SaveChangesAsync();

                        adjustmentDetails.ForEach(detail => detail.StockAdjustmentId = stockAdjustment.Id);
                        _context.StockAdjustmentDetails.AddRange(adjustmentDetails);

                        await UpdateStock(adjustmentDetails, stockAdjustment.LocationId, stockAdjustment.LocationType);

                        TempData["success"] = "Stock Adjustment created successfully!";
                    }
                    else
                    {
                        // Existing stock adjustment update
                        var existingAdjustment = await _context.StockAdjustments
                            .Include(sa => sa.AdjustmentDetails)
                            .FirstOrDefaultAsync(sa => sa.Id == stockAdjustment.Id);

                        if (existingAdjustment != null)
                        {
                            _context.Entry(existingAdjustment).CurrentValues.SetValues(stockAdjustment);
                            _context.StockAdjustmentDetails.RemoveRange(existingAdjustment.AdjustmentDetails);

                            adjustmentDetails.ForEach(detail => detail.StockAdjustmentId = stockAdjustment.Id);
                            _context.StockAdjustmentDetails.AddRange(adjustmentDetails);

                            await UpdateStock(adjustmentDetails, stockAdjustment.LocationId, stockAdjustment.LocationType);

                            TempData["success"] = "Stock Adjustment updated successfully!";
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

            TempData["LocationType"] = stockAdjustment.LocationType;
            TempData["LocationId"] = stockAdjustment.LocationId;

            TempData["AdjustmentDetailsJson"] = JsonConvert.SerializeObject(adjustmentDetails);
            stockAdjustment.AdjustmentDetails = adjustmentDetails;
            TempData["error"] = "Failed to save the Stock Adjustment. Please review the errors.";
            return View(stockAdjustment);
        }

        // Update stock quantities based on adjustment type
        private async Task UpdateStock(List<StockAdjustmentDetail> adjustmentDetails, int locationId, string locationType)
        {
            foreach (var detail in adjustmentDetails)
            {
                // Find the existing stock record based on the reference number
                var stock = await _context.Stocks
                    .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.ReferenceNo == $"AD-{detail.StockAdjustmentId}");

                if (stock != null)
                {
                    // Update the existing stock record
                    stock.Quantity = detail.AdjustmentType == "Increase"
                        ? detail.Quantity
                        : -detail.Quantity;

                    stock.TransactionDate = DateTime.Now;
                    stock.Remarks = $"Updated Adjustment Order #{detail.StockAdjustmentId}";

                    _context.Stocks.Update(stock);
                }
                else
                {
                    // Create a new stock record if it doesn't exist
                    stock = new Stock
                    {
                        ReferenceNo = $"AD-{detail.StockAdjustmentId}",
                        ProductId = detail.ProductId,
                        Quantity = detail.AdjustmentType == "Increase" ? detail.Quantity : -detail.Quantity,
                        StockType = "Adjustment",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Adjustment Order #{detail.StockAdjustmentId}"
                    };

                    // Assign location based on type
                    if (locationType?.ToLower() == "warehouse")
                    {
                        stock.WarehouseId = locationId;
                    }
                    else
                    {
                        stock.StoreId = locationId;
                    }

                    _context.Stocks.Add(stock);
                }
            }

            await _context.SaveChangesAsync();
        }


        // This action handles DataTables AJAX requests for fetching Stock Adjustments
        [HttpPost]
        public async Task<IActionResult> GetStockAdjustmentList()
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
            var query = _context.StockAdjustments
                .AsNoTracking()
                .Where(sa => string.IsNullOrEmpty(searchValue) || sa.Reason.Contains(searchValue) || sa.Id.ToString().Contains(searchValue)) // Filter by Reason or search term
                .OrderByDescending(sa => sa.Id)
                .Select(sa => new
                {
                    sa.Id,
                    sa.AdjustmentDate,
                    sa.LocationId,
                    sa.LocationType,
                    sa.Reason,
                    TotalCost = sa.AdjustmentDetails.Sum(d => d.TotalCost), // Calculate TotalCost from AdjustmentDetails
                    // Conditional join to Warehouse or Store
                    LocationName = sa.LocationType == "Warehouse"
                        ? _context.Warehouse.Where(w => w.Id == sa.LocationId).Select(w => w.Name).FirstOrDefault()
                        : _context.Store.Where(s => s.Id == sa.LocationId).Select(s => s.StoreName).FirstOrDefault()
                });


            // Fetch total and filtered record counts
            int totalRecords = await _context.StockAdjustments.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Retrieve paginated data
            var stockAdjustments = await query.Skip(skip).Take(pageSize).ToListAsync();

            // Return data in the format required by DataTables
            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = stockAdjustments
            });
        }


        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1, string? locationType = null, int? locationId = null)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "location":
                    if (locationType?.ToLower() == "warehouse")
                    {
                        result = await _context.Warehouse
                            .Where(w => string.IsNullOrEmpty(searchTerm) || w.Name.Contains(searchTerm))
                            .OrderByDescending(w => w.AddedDateTime) // Show recent items first
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .Select(w => new { id = w.Id, text = w.Name })
                            .ToListAsync();
                    }
                    else if (locationType?.ToLower() == "store")
                    {
                        result = await _context.Store
                            .Where(s => string.IsNullOrEmpty(searchTerm) || s.StoreName.Contains(searchTerm))
                            .OrderByDescending(s => s.AddedDateTime) // Show recent items first
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .Select(s => new { id = s.Id, text = s.StoreName })
                            .ToListAsync();
                    }
                    break;

                case "products":
                    if (locationType == null || locationId == null)
                    {
                        return Json(new { items = new List<object>(), hasMore = false });
                    }
                    result = await _context.Products
                        .Where(p => string.IsNullOrEmpty(searchTerm) || p.Name.Contains(searchTerm) || p.Code.Contains(searchTerm))
                        .OrderByDescending(p => p.AddedDateTime) // Show recent items first
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new
                        {
                            id = p.ProductId,
                            text = $"{p.Name} - {p.Code}",
                            cost = p.ProductCost,
                            unit = p.Unit.UnitName,
                            stock = locationType.ToLower() == "warehouse"
                                ? _context.Stocks
                                    .Where(s => s.ProductId == p.ProductId && s.WarehouseId == locationId)
                                    .Sum(s => (decimal?)s.Quantity) ?? 0 // Available stock in warehouse
                                : _context.Stocks
                                    .Where(s => s.ProductId == p.ProductId && s.StoreId == locationId)
                                    .Sum(s => (decimal?)s.Quantity) ?? 0 // Available stock in store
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
                var stockAdjustment = await _context.StockAdjustments
                    .Include(sa => sa.AdjustmentDetails)
                    .FirstOrDefaultAsync(sa => sa.Id == id);

                if (stockAdjustment == null)
                {
                    return Json(new { success = false, message = "Stock adjustment not found." });
                }

                // Remove associated stock transactions
                foreach (var detail in stockAdjustment.AdjustmentDetails)
                {
                    var stock = await _context.Stocks
                        .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.ReferenceNo == $"AD-{detail.StockAdjustmentId}");
                    if (stock != null && stock.Quantity != 0)
                    {
                        _context.Stocks.Remove(stock); // Remove the stock if quantity is non-zero
                    }
                }

                _context.StockAdjustments.Remove(stockAdjustment);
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
