using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using static System.Net.Mime.MediaTypeNames;
using System.IdentityModel.Tokens.Jwt;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace POS.Controllers
{
    public class PurchaseOrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PurchaseOrderController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: PurchaseOrder/Index
        public IActionResult Index()
        {
            var banks = _context.BankAccounts.Select(b => new BankViewModel
            {
                Id = b.Id,
                DisplayName = $"{b.Name} ({b.AccountNumber})"
            }).ToList();

            return View(banks);
        }


        // GET: PurchaseOrder/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new PurchaseOrder());
            }
            // Fetch PurchaseOrder and include OrderDetails with Product data
            var purchaseOrder = await _context.PurchaseOrders
                .Include(p => p.OrderDetails)
                .ThenInclude(d => d.Product) // Ensure Product details are included
                .FirstOrDefaultAsync(p => p.Id == id);

            if (purchaseOrder == null)
            {
                return NotFound();
            }

            ViewData["SelectedSupplierId"] = purchaseOrder.SupplierId;
            ViewData["SelectedWarehouseId"] = purchaseOrder.WarehouseId;

            var orderDetailsViewModel = purchaseOrder.OrderDetails.Select(detail => new
            {
                ProductId = detail.ProductId,
                ProductName = $"{detail.Product?.Name ?? "Name"} ({detail.Product?.Code ?? "Code"})",
                Serial = detail.SerialNo,
                NetUnitCost = detail.NetUnitCost,
                Quantity = detail.Quantity,
                Discount = detail.Discount,
                Tax = detail.Tax,
                Subtotal = detail.Subtotal
            }).ToList();

            // Serialize the list to JSON and pass it to the view
            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(orderDetailsViewModel);

            return View(purchaseOrder);
        }

        // POST: PurchaseOrder/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(PurchaseOrder purchaseOrder, string OrderDetailsJson)
        {
            ModelState.Remove("Supplier");
            ModelState.Remove("Warehouse");
            ModelState.Remove("OrderDetails");
            ModelState.Remove("Currency");
            purchaseOrder.CurrencyId = 1;

            var orderDetails = string.IsNullOrEmpty(OrderDetailsJson)
                ? new List<PurchaseOrderDetail>()
                : (JsonConvert.DeserializeObject<List<PurchaseOrderDetail>>(OrderDetailsJson) ?? new List<PurchaseOrderDetail>())
                .Where(detail => detail.ProductId > 0).ToList();

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (purchaseOrder.Id == 0)
                    {
                        // New purchase order
                        _context.PurchaseOrders.Add(purchaseOrder);
                        await _context.SaveChangesAsync();

                        orderDetails.ForEach(detail => detail.PurchaseOrderId = purchaseOrder.Id);
                        _context.PurchaseOrderDetails.AddRange(orderDetails);

                        if (purchaseOrder.Status == "Received")
                        {
                            await UpdateStock(orderDetails, purchaseOrder.WarehouseId);
                        }

                        await UpdateSupplierAccount(purchaseOrder, null, 0);

                        TempData["success"] = "Purchase Order created successfully!";
                    }
                    else
                    {
                        // Existing purchase order update
                        var existingOrder = await _context.PurchaseOrders
                            .Include(p => p.OrderDetails)
                            .FirstOrDefaultAsync(p => p.Id == purchaseOrder.Id);

                        if (existingOrder != null)
                        {
                            var originalPaidAmount = existingOrder.PaidAmount;

                            var originalQuantities = existingOrder.OrderDetails
                                .ToDictionary(detail => detail.ProductId, detail => detail.Quantity);

                            _context.Entry(existingOrder).CurrentValues.SetValues(purchaseOrder);
                            _context.PurchaseOrderDetails.RemoveRange(existingOrder.OrderDetails);

                            orderDetails.ForEach(detail => detail.PurchaseOrderId = purchaseOrder.Id);
                            _context.PurchaseOrderDetails.AddRange(orderDetails);

                            if (purchaseOrder.Status == "Received")
                            {
                                await UpdateStock(orderDetails, purchaseOrder.WarehouseId, originalQuantities);
                            }

                            await UpdateSupplierAccount(purchaseOrder, existingOrder, originalPaidAmount);

                            TempData["success"] = "Purchase Order updated successfully!";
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

            ViewData["SelectedSupplierId"] = purchaseOrder.SupplierId;
            ViewData["SelectedWarehouseId"] = purchaseOrder.WarehouseId;
            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(orderDetails);

            purchaseOrder.OrderDetails = orderDetails;
            TempData["error"] = "Failed to save the Purchase Order. Please review the errors.";
            return View(purchaseOrder);
        }

        // Update stock quantities
        private async Task UpdateStock(List<PurchaseOrderDetail> orderDetails, int warehouseId, Dictionary<int, decimal>? originalQuantities = null)
        {
            foreach (var detail in orderDetails)
            {
                decimal previousQty = originalQuantities != null && originalQuantities.ContainsKey(detail.ProductId)
                    ? originalQuantities[detail.ProductId]
                    : 0;

                decimal quantityDifference = detail.Quantity - previousQty;

                var stock = await _context.Stocks
                    .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.WarehouseId == warehouseId && s.ReferenceNo == $"PO-{detail.PurchaseOrderId}");

                if (stock == null)
                {
                    stock = new Stock
                    {
                        ReferenceNo = $"PO-{detail.PurchaseOrderId}",
                        ProductId = detail.ProductId,
                        WarehouseId = warehouseId,
                        Quantity = detail.Quantity,
                        StockType = "Purchase",
                        TransactionDate = DateTime.Now,
                        Remarks = $"Purchase Order #{detail.PurchaseOrderId}"
                    };
                    _context.Stocks.Add(stock);
                }
                else
                {
                    stock.Quantity += quantityDifference;
                    _context.Stocks.Update(stock);
                }

                var product = await _context.Products.FindAsync(detail.ProductId);

                if (product != null)
                {
                    // Assign the original cost to ProductCost
                    product.ProductCost = detail.NetUnitCost;

                    // Update the product in the database
                    _context.Products.Update(product);
                }

            }
            await _context.SaveChangesAsync();
        }

        // Update supplier account transactions
        private async Task UpdateSupplierAccount(PurchaseOrder purchaseOrder, PurchaseOrder? existingOrder, decimal originalPaidAmount)
        {
            if (existingOrder != null)
            {
                // Check for an existing transaction
                var existingTransaction = await _context.SupplierAccounts
                    .FirstOrDefaultAsync(sa => sa.ReferenceNo == $"PO-{existingOrder.Id}" && sa.SupplierId == existingOrder.SupplierId);

                if (existingTransaction != null)
                {
                    // Update the existing transaction's amount
                    existingTransaction.Amount = purchaseOrder.TotalCost;
                    existingTransaction.TransactionDate = DateTime.Now; // Optional: Update the timestamp
                    existingTransaction.Remarks = $"Updated Purchase Order #{purchaseOrder.Id}";
                    _context.SupplierAccounts.Update(existingTransaction);
                }
                else
                {
                    // If no transaction exists, add a new one
                    var supplierAccount = new SupplierAccount
                    {
                        SupplierId = purchaseOrder.SupplierId,
                        ReferenceNo = $"PO-{purchaseOrder.Id}",
                        TransactionType = "Debit", // Purchase is considered a debit to the supplier's account
                        Amount = purchaseOrder.TotalCost,
                        TransactionDate = DateTime.Now,
                        PaymentType = purchaseOrder.PaymentType,
                        Remarks = $"Purchase Order #{purchaseOrder.Id}"
                    };
                    _context.SupplierAccounts.Add(supplierAccount);
                }
            }
            else
            {
                // Add new supplier account transaction for new orders
                var supplierAccount = new SupplierAccount
                {
                    SupplierId = purchaseOrder.SupplierId,
                    ReferenceNo = $"PO-{purchaseOrder.Id}",
                    TransactionType = "Debit", // Purchase is considered a debit to the supplier's account
                    Amount = purchaseOrder.TotalCost,
                    TransactionDate = DateTime.Now,
                    PaymentType = purchaseOrder.PaymentType,
                    Remarks = $"Purchase Order #{purchaseOrder.Id}"
                };
                _context.SupplierAccounts.Add(supplierAccount);
            }

            // Update payment transaction if applicable
            if (purchaseOrder.PaidAmount > (originalPaidAmount))
            {
                var paymentTransaction = new SupplierAccount
                {
                    SupplierId = purchaseOrder.SupplierId,
                    ReferenceNo = $"PO-{purchaseOrder.Id}",
                    TransactionType = "Credit",
                    Amount = purchaseOrder.PaidAmount - originalPaidAmount,
                    TransactionDate = DateTime.Now,
                    PaymentType = purchaseOrder.PaymentType,
                    Remarks = $"Payment for Purchase Order #{purchaseOrder.Id}"
                };

                _context.SupplierAccounts.Add(paymentTransaction);
            }
            else
            {
                //var paymentTransaction = new SupplierAccount
                //{
                //    SupplierId = purchaseOrder.SupplierId,
                //    ReferenceNo = $"PO-{purchaseOrder.Id}",
                //    TransactionType = "Debit",
                //    Amount = -(purchaseOrder.PaidAmount - originalPaidAmount),
                //    TransactionDate = DateTime.Now,
                //    PaymentType = purchaseOrder.PaymentType,
                //    Remarks = $"Return Payment for Purchase Order #{purchaseOrder.Id}"
                //};

                //_context.SupplierAccounts.Add(paymentTransaction);
            }

            await _context.SaveChangesAsync();
        }



        // This action handles DataTables AJAX requests for fetching Purchase Orders
        [HttpPost]
        public async Task<IActionResult> GetPurchaseOrderList()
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
            var query = _context.PurchaseOrders
                .AsNoTracking()
                .Include(po => po.Supplier)
                .Include(po => po.Warehouse)
                .Where(po => string.IsNullOrEmpty(searchValue) ||
                             po.Supplier.Name.Contains(searchValue) ||
                             po.Id.ToString().Contains(searchValue) ||
                             po.Warehouse.Name.Contains(searchValue))
                .OrderByDescending(po => po.Id)
                .Select(po => new
                {
                    po.Id,
                    WarehouseName = po.Warehouse.Name,
                    SupplierName = po.Supplier.Name,
                    po.TotalCost,
                    po.Status,
                    po.PaymentStatus,
                    po.PaidAmount,
                    po.OrderDate
                });

            // Fetch total and filtered record counts
            int totalRecords = await _context.PurchaseOrders.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Retrieve paginated data
            var purchaseOrders = await query.Skip(skip).Take(pageSize).ToListAsync();

            // Return data in the format required by DataTables
            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = purchaseOrders
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "supplier":
                    result = await _context.Supplier
                        .Where(c => c.Name.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm)) // Use Contains for string matching
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .ToListAsync();
                    break;
                case "warehouse":
                    result = await _context.Warehouse
                        .Where(p => p.Name.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm)) // Use Contains for string matching
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = p.Name })
                        .ToListAsync();
                    break;
                case "products":
                    result = await _context.Products
                        .Where(p => p.Name.Contains(searchTerm) || p.Code.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm))
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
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
                case "products":
                    item = await _context.Products
                        .Where(p => p.ProductId == id)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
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
                // Fetch the purchase order
                var purchaseOrder = await _context.PurchaseOrders
                    .Include(po => po.OrderDetails)
                    .FirstOrDefaultAsync(po => po.Id == id);

                if (purchaseOrder == null)
                {
                    return Json(new { success = false, message = "Purchase order not found." });
                }

                // Remove related stock transactions based on the reference number
                var referenceNo = $"PO-{id}";
                var stocksToRemove = await _context.Stocks
                    .Where(s => s.ReferenceNo == referenceNo && s.WarehouseId == purchaseOrder.WarehouseId)
                    .ToListAsync();

                if (stocksToRemove.Any())
                {
                    _context.Stocks.RemoveRange(stocksToRemove);
                }

                // Remove any additional transactions or records related to this order
                var orderTransactions = await _context.SupplierAccounts
                    .Where(t => t.ReferenceNo.Contains($"PO-{id}"))
                    .ToListAsync();

                if (orderTransactions.Any())
                {
                    _context.SupplierAccounts.RemoveRange(orderTransactions);
                }

                // Finally, remove the purchase order itself
                _context.PurchaseOrders.Remove(purchaseOrder);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Purchase order and all related transactions deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }


        //This is for Purchase Index page 
        [HttpGet]
        public IActionResult GetOrderDetails(int id)
        {
            var order = _context.PurchaseOrders
                .Where(o => o.Id == id)
                .Select(o => new
                {
                    PayableAmount = o.Balance, // Calculate remaining payable amount
                })
                .FirstOrDefault();

            if (order == null)
                return Json(new { success = false, message = "Order not found." });

            return Json(order);
        }


        [HttpPost]
        public async Task<IActionResult> AddPayment(int orderId, decimal payingAmount, string paymentType, int? bankId, string remarks)
        {
            if (payingAmount <= 0)
            {
                return Json(new { success = false, message = "Paying amount must be greater than 0." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Fetch the purchase order
                var purchaseOrder = await _context.PurchaseOrders
                    .FirstOrDefaultAsync(po => po.Id == orderId);

                if (purchaseOrder == null)
                {
                    return Json(new { success = false, message = "Purchase order not found." });
                }

                if (payingAmount > purchaseOrder.Balance)
                {
                    return Json(new { success = false, message = "Paying amount exceeds the remaining balance." });
                }

                // Update the balance and payment status of the purchase order
                purchaseOrder.PaidAmount += payingAmount;
                purchaseOrder.Balance -= payingAmount;
                purchaseOrder.PaymentStatus = purchaseOrder.Balance == 0 ? "Paid" : "Partial";

                _context.PurchaseOrders.Update(purchaseOrder);

                // Add a new supplier account transaction for the payment
                var supplierPayment = new SupplierAccount
                {
                    SupplierId = purchaseOrder.SupplierId,
                    ReferenceNo = $"PO-{purchaseOrder.Id}",
                    TransactionType = "Credit", // Payment reduces the balance
                    Amount = payingAmount,
                    TransactionDate = DateTime.Now,
                    Remarks = remarks ?? $"Payment for Purchase Order #{purchaseOrder.Id}",
                    PaymentType = paymentType,
                    BankId = bankId // BankId is only relevant for non-cash payments
                };

                _context.SupplierAccounts.Add(supplierPayment);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Payment added successfully!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        public async Task<IActionResult> Print(int id)
        {
            var purchaseOrder = await _context.PurchaseOrders
                .Include(po => po.Supplier)
                .Include(po => po.Warehouse)
                .Include(po => po.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(po => po.Id == id);

            if (purchaseOrder == null)
            {
                return NotFound();
            }

            return View(purchaseOrder);
        }



    }
}
