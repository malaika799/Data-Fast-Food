using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Newtonsoft.Json;

namespace POS.Controllers
{
    public class PurchaseReturnController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PurchaseReturnController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: PurchaseReturn/Index
        public IActionResult Index()
        {
            ViewBag.Banks = _context.BankAccounts.Select(b => new
            {
                Id = b.Id,
                Name = b.Name + " (" + b.AccountNumber + ")"
            }).ToList();

            return View();
        }

        // GET: PurchaseReturn/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new PurchaseReturn());
            }

            // Fetch PurchaseReturn and include ReturnDetails with Product data
            var purchaseReturn = await _context.PurchaseReturns
                .Include(pr => pr.ReturnDetails)
                .ThenInclude(d => d.Product) // Ensure Product details are included
                .FirstOrDefaultAsync(pr => pr.Id == id);

            if (purchaseReturn == null)
            {
                return NotFound();
            }

            ViewData["SelectedSupplierId"] = purchaseReturn.SupplierId;
            ViewData["SelectedWarehouseId"] = purchaseReturn.WarehouseId;

            var returnDetailsViewModel = purchaseReturn.ReturnDetails.Select(detail => new
            {
                id = detail.ProductId,
                text = $"{detail.Product?.Name ?? "Name"} ({detail.Product?.Code ?? "Code"})",
                cost = detail.NetUnitCost,
                unit = detail.Product?.Unit?.UnitName ?? "Unit",
                stock = _context.Stocks
                .Where(s => s.ProductId == detail.ProductId && s.WarehouseId == purchaseReturn.WarehouseId)
                .Sum(s => (decimal?)s.Quantity) ?? 0, // Available stock in the specified warehouse
                quantity = detail.Quantity,
                discount = detail.Discount,
                tax = detail.Tax,
                subtotal = detail.Subtotal,
                serial = detail.SerialNo
            }).ToList();

            // Serialize the list to JSON and pass it to the view
            TempData["ReturnDetailsJson"] = JsonConvert.SerializeObject(returnDetailsViewModel);


            return View(purchaseReturn);
        }

        // POST: PurchaseReturn/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(PurchaseReturn purchaseReturn, string ReturnDetailsJson)
        {
            ModelState.Remove("Supplier");
            ModelState.Remove("Warehouse");
            ModelState.Remove("ReturnDetails");

            var returnDetails = string.IsNullOrEmpty(ReturnDetailsJson)
                ? new List<PurchaseReturnDetail>()
                : (JsonConvert.DeserializeObject<List<PurchaseReturnDetail>>(ReturnDetailsJson) ?? new List<PurchaseReturnDetail>())
                .Where(detail => detail.ProductId > 0).ToList();

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (purchaseReturn.Id == 0)
                    {
                        // New purchase return
                        _context.PurchaseReturns.Add(purchaseReturn);
                        await _context.SaveChangesAsync();

                        returnDetails.ForEach(detail => detail.PurchaseReturnId = purchaseReturn.Id);
                        _context.PurchaseReturnDetails.AddRange(returnDetails);

                        if (purchaseReturn.Status == "Completed")
                        {
                            await UpdateStock(returnDetails, purchaseReturn.WarehouseId);
                        }

                        await UpdateSupplierAccount(purchaseReturn, null, 0);

                        TempData["success"] = "Purchase Return created successfully!";
                    }
                    else
                    {
                        // Existing purchase return update
                        var existingReturn = await _context.PurchaseReturns
                            .Include(pr => pr.ReturnDetails)
                            .FirstOrDefaultAsync(pr => pr.Id == purchaseReturn.Id);

                        if (existingReturn != null)
                        {
                            var originalRefundedAmount = existingReturn.RefundedAmount;

                            var originalQuantities = existingReturn.ReturnDetails
                                .ToDictionary(detail => detail.ProductId, detail => detail.Quantity);

                            _context.Entry(existingReturn).CurrentValues.SetValues(purchaseReturn);
                            _context.PurchaseReturnDetails.RemoveRange(existingReturn.ReturnDetails);

                            returnDetails.ForEach(detail => detail.PurchaseReturnId = purchaseReturn.Id);
                            _context.PurchaseReturnDetails.AddRange(returnDetails);

                            if (purchaseReturn.Status == "Completed")
                            {
                                await UpdateStock(returnDetails, purchaseReturn.WarehouseId, originalQuantities);
                            }

                            await UpdateSupplierAccount(purchaseReturn, existingReturn, originalRefundedAmount);

                            TempData["success"] = "Purchase Return updated successfully!";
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

            ViewData["SelectedSupplierId"] = purchaseReturn.SupplierId;
            ViewData["SelectedWarehouseId"] = purchaseReturn.WarehouseId;
            TempData["ReturnDetailsJson"] = JsonConvert.SerializeObject(returnDetails);

            purchaseReturn.ReturnDetails = returnDetails;
            TempData["error"] = "Failed to save the Purchase Return. Please review the errors.";
            return View(purchaseReturn);
        }

        // Update stock quantities
        private async Task UpdateStock(List<PurchaseReturnDetail> returnDetails, int warehouseId, Dictionary<int, int>? originalQuantities = null)
        {
            foreach (var detail in returnDetails)
            {
                int previousQty = originalQuantities != null && originalQuantities.ContainsKey(detail.ProductId)
                    ? originalQuantities[detail.ProductId]
                    : 0;

                int quantityDifference = detail.Quantity - previousQty;

                var stock = await _context.Stocks
                    .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.WarehouseId == warehouseId && s.ReferenceNo == $"PR-{detail.PurchaseReturnId}");

                if (stock == null)
                {
                    stock = new Stock
                    {
                        ReferenceNo = $"PR-{detail.PurchaseReturnId}",
                        ProductId = detail.ProductId,
                        WarehouseId = warehouseId,
                        Quantity = -detail.Quantity,
                        StockType = "Return",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Purchase Return #{detail.PurchaseReturnId}"
                    };
                    _context.Stocks.Add(stock);
                }
                else
                {
                    stock.Quantity -= quantityDifference;
                    _context.Stocks.Update(stock);
                }
            }
            await _context.SaveChangesAsync();
        }

        // Update supplier account transactions
        private async Task UpdateSupplierAccount(PurchaseReturn purchaseReturn, PurchaseReturn? existingReturn, decimal originalRefundedAmount)
        {
            if (existingReturn != null)
            {
                // Check for an existing transaction
                var existingTransaction = await _context.SupplierAccounts
                    .FirstOrDefaultAsync(sa => sa.ReferenceNo == $"PR-{existingReturn.Id}" && sa.SupplierId == existingReturn.SupplierId);

                if (existingTransaction != null)
                {
                    // Update the existing transaction's amount
                    existingTransaction.Amount = -purchaseReturn.TotalCost;
                    existingTransaction.TransactionDate = DateTime.Now;
                    existingTransaction.Remarks = $"Updated Purchase Return #{purchaseReturn.Id}";
                    _context.SupplierAccounts.Update(existingTransaction);
                }
                else
                {
                    var supplierAccount = new SupplierAccount
                    {
                        SupplierId = purchaseReturn.SupplierId,
                        ReferenceNo = $"PR-{purchaseReturn.Id}",
                        TransactionType = "Credit", // Return reduces the supplier's debit
                        Amount = purchaseReturn.TotalCost,
                        TransactionDate = DateTime.Now,
                        PaymentType = purchaseReturn.PaymentType,
                        Remarks = $"Purchase Return #{purchaseReturn.Id}"
                    };
                    _context.SupplierAccounts.Add(supplierAccount);
                }
            }
            else
            {
                var supplierAccount = new SupplierAccount
                {
                    SupplierId = purchaseReturn.SupplierId,
                    ReferenceNo = $"PR-{purchaseReturn.Id}",
                    TransactionType = "Credit",
                    Amount = purchaseReturn.TotalCost,
                    TransactionDate = DateTime.Now,
                    PaymentType = purchaseReturn.PaymentType,
                    Remarks = $"Purchase Return #{purchaseReturn.Id}"
                };
                _context.SupplierAccounts.Add(supplierAccount);
            }

            if (purchaseReturn.RefundedAmount > originalRefundedAmount)
            {
                //var refundTransaction = new SupplierAccount
                //{
                //    SupplierId = purchaseReturn.SupplierId,
                //    ReferenceNo = $"PR-{purchaseReturn.Id}",
                //    TransactionType = "Debit", // Refund increases supplier's debit
                //    Amount = purchaseReturn.RefundedAmount - originalRefundedAmount,
                //    TransactionDate = DateTime.Now,
                //    PaymentType = purchaseReturn.PaymentType,
                //    Remarks = $"Refund for Purchase Return #{purchaseReturn.Id}"
                //};

                //_context.SupplierAccounts.Add(refundTransaction);
            }

            await _context.SaveChangesAsync();
        }
        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1, int locationId = 0)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "supplier":
                    result = await _context.Supplier
                        .Where(c => c.Name.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .ToListAsync();
                    break;
                case "warehouse":
                    result = await _context.Warehouse
                        .Where(p => p.Name.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = p.Name })
                        .ToListAsync();
                    break;
                case "products":
                    // Ensure we have a valid locationType and locationId for product stock calculation
                    if (locationId == 0)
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
        public async Task<IActionResult> GetItemById(int id, string entityType)
        {
            object? item = null;
            switch (entityType.ToLower())
            {
                case "supplier":
                    item = await _context.Supplier
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .FirstOrDefaultAsync();
                    break;
                case "warehouse":
                    item = await _context.Warehouse
                        .Where(p => p.Id == id)
                        .Select(p => new { id = p.Id, text = p.Name })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        [HttpPost]
        public async Task<IActionResult> GetPurchaseReturnList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            var query = _context.PurchaseReturns
                .AsNoTracking()
                .Include(pr => pr.Supplier)
                .Include(pr => pr.Warehouse)
                .Where(pr => string.IsNullOrEmpty(searchValue) ||
                             pr.Supplier.Name.Contains(searchValue) ||
                             pr.Warehouse.Name.Contains(searchValue));

            int totalRecords = await _context.PurchaseReturns.CountAsync();
            int filteredRecords = await query.CountAsync();

            var purchaseReturns = await query
                .OrderByDescending(pr => pr.Id)
                .Skip(skip)
                .Take(pageSize)
                .Select(pr => new
                {
                    pr.Id,
                    WarehouseName = pr.Warehouse.Name,
                    SupplierName = pr.Supplier.Name,
                    pr.TotalCost,
                    pr.RefundedAmount,
                    pr.Status,
                    RefundStatus = pr.PaymentStatus,
                    pr.ReturnDate
                }).ToListAsync();

            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = purchaseReturns
            });
        }


        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var purchaseReturn = await _context.PurchaseReturns
                    .Include(pr => pr.ReturnDetails)
                    .FirstOrDefaultAsync(pr => pr.Id == id);

                if (purchaseReturn == null)
                {
                    return Json(new { success = false, message = "Purchase Return not found." });
                }

                var referenceNo = $"PR-{id}";
                var stocksToRemove = await _context.Stocks
                    .Where(s => s.ReferenceNo == referenceNo && s.WarehouseId == purchaseReturn.WarehouseId)
                    .ToListAsync();

                if (stocksToRemove.Any())
                {
                    _context.Stocks.RemoveRange(stocksToRemove);
                }

                var returnTransactions = await _context.SupplierAccounts
                    .Where(t => t.ReferenceNo.Contains($"PR-{id}"))
                    .ToListAsync();

                if (returnTransactions.Any())
                {
                    _context.SupplierAccounts.RemoveRange(returnTransactions);
                }

                _context.PurchaseReturns.Remove(purchaseReturn);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Purchase Return and all related transactions deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        [HttpGet]
        [Route("PurchaseReturn/GetReturnDetails/{returnId}")]
        public IActionResult GetReturnDetails(int returnId)
        {
            var purchaseReturn = _context.PurchaseReturns
                .Where(r => r.Id == returnId)
                .Select(r => new
                {
                    RefundableAmount = r.Balance,
                })
                .FirstOrDefault();

            if (purchaseReturn == null)
                return Json(new { success = false, message = "Return not found." });

            return Json(purchaseReturn);
        }

        [HttpPost]
        public async Task<IActionResult> AddRefund(int returnId, decimal refundingAmount, string paymentType, int? bankId, string remarks)
        {
            if (refundingAmount <= 0)
            {
                return Json(new { success = false, message = "Refunding amount must be greater than 0." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var purchaseReturn = await _context.PurchaseReturns
                    .FirstOrDefaultAsync(pr => pr.Id == returnId);

                if (purchaseReturn == null)
                {
                    return Json(new { success = false, message = "Purchase Return not found." });
                }

                if (refundingAmount > purchaseReturn.Balance)
                {
                    return Json(new { success = false, message = "Refunding amount exceeds the remaining balance." });
                }

                purchaseReturn.RefundedAmount += refundingAmount;
                purchaseReturn.Balance -= refundingAmount;
                purchaseReturn.PaymentStatus = purchaseReturn.Balance == 0 ? "Refunded" : "Partial";

                _context.PurchaseReturns.Update(purchaseReturn);

                var refundTransaction = new SupplierAccount
                {
                    SupplierId = purchaseReturn.SupplierId,
                    ReferenceNo = $"PR-{purchaseReturn.Id}",
                    TransactionType = "Debit",
                    Amount = refundingAmount,
                    TransactionDate = DateTime.Now,
                    Remarks = remarks ?? $"Refund for Purchase Return #{purchaseReturn.Id}",
                    PaymentType = paymentType,
                    BankId = bankId
                };

                _context.SupplierAccounts.Add(refundTransaction);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Refund added successfully!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        public async Task<IActionResult> Print(int id)
        {
            var purchaseReturn = await _context.PurchaseReturns
                .Include(pr => pr.Supplier)
                .Include(pr => pr.Warehouse)
                .Include(pr => pr.ReturnDetails)
                    .ThenInclude(rd => rd.Product)
                .FirstOrDefaultAsync(pr => pr.Id == id);

            if (purchaseReturn == null)
            {
                return NotFound();
            }

            return View(purchaseReturn);
        }
    }
}
