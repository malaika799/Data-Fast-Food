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
    public class SaleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SaleController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Sale/Index
        public IActionResult Index()
        {
            //ViewBag.Banks = _context.BankAccounts.Select(b => new
            //{
            //    Id = b.Id,
            //    Name = b.Name + " (" + b.AccountNumber + ")"
            //}).ToList();

            return View();
        } 
        // GET: Sale/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                // Create mode: Return a new Sale object
                return View(new Sale());
            }

            // Fetch Sale and include SaleDetails with Product data
            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                .ThenInclude(d => d.Product) // Include Product details
                .ThenInclude(p => p.Unit) // Include Unit details through Product
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                return NotFound();
            }

            // Pass selected CustomerId and StoreId to the view
            ViewData["SelectedCustomerId"] = sale.CustomerId;
            ViewData["SelectedStoreId"] = sale.StoreId;

            // Prepare SaleDetailsViewModel
            var saleDetailsViewModel = sale.SaleDetails.Select(detail => new
            {
                ProductId = detail.ProductId,
                ProductName = $"{detail.Product?.Name ?? "Unknown Product"} ({detail.Product?.Code ?? "N/A"})",
                Serial = detail.SerialNo,
                NetUnitPrice = detail.NetUnitPrice,
                Quantity = detail.Quantity,
                Discount = detail.Discount,
                Tax = detail.Tax,
                Unit = detail.Product?.Unit?.UnitName ?? "N/A",
                Stock = 0,
                Subtotal = detail.Subtotal
            }).ToList();

            // Serialize SaleDetailsViewModel to JSON and pass it to TempData
            TempData["SaleDetailsJson"] = JsonConvert.SerializeObject(saleDetailsViewModel);

            return View(sale);
        }

        // POST: Sale/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Sale sale, string SaleDetailsJson)
        {
            ModelState.Remove("Customer");
            ModelState.Remove("Store");
            ModelState.Remove("SaleDetails");

            var saleDetails = string.IsNullOrEmpty(SaleDetailsJson)
                ? new List<SaleDetail>()
                : (JsonConvert.DeserializeObject<List<SaleDetail>>(SaleDetailsJson) ?? new List<SaleDetail>())
                    .Where(detail => detail.ProductId > 0).ToList();

            // Check that each sale detail's net unit price is not lower than its product's cost price.
            //foreach (var detail in saleDetails)
            //{
            //    // Load the product if not already loaded.
            //    if (detail.Product == null)
            //    {
            //        detail.Product = _context.Products.FirstOrDefault(p => p.ProductId == detail.ProductId);
            //    }

            //    if (detail.Product == null)
            //    {
            //        ModelState.AddModelError(string.Empty,
            //            $"Product information is missing for product with ID {detail.ProductId}.");
            //    }
            //    else if (detail.NetUnitPrice < detail.Product.ProductCost)
            //    {
            //        ModelState.AddModelError(string.Empty,
            //            $"Sale price for product {detail.Product.Name} is lower than its cost price.");
            //    }
            //}

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (sale.Id == 0)
                    {
                        // New sale
                        _context.Sales.Add(sale);
                        await _context.SaveChangesAsync();

                        saleDetails.ForEach(detail => detail.SaleId = sale.Id);
                        _context.SaleDetails.AddRange(saleDetails);

                        //if (sale.Status == "Completed")
                        //{
                        //    await UpdateStock(saleDetails, sale.StoreId);
                        //}

                        await UpdateCustomerAccount(sale, null, 0);
                        TempData["success"] = "Sale created successfully!";
                    }
                    else
                    {
                        // Existing sale update
                        var existingSale = await _context.Sales
                            .Include(s => s.SaleDetails)
                            .FirstOrDefaultAsync(s => s.Id == sale.Id);

                        if (existingSale != null)
                        {
                            var originalPaidAmount = existingSale.PaidAmount;
                            var originalQuantities = existingSale.SaleDetails
                                .ToDictionary(detail => detail.ProductId, detail => detail.Quantity);

                            _context.Entry(existingSale).CurrentValues.SetValues(sale);
                            _context.SaleDetails.RemoveRange(existingSale.SaleDetails);

                            saleDetails.ForEach(detail => detail.SaleId = sale.Id);
                            _context.SaleDetails.AddRange(saleDetails);

                            //if (sale.Status == "Completed")
                            //{
                            //    await UpdateStock(saleDetails, sale.StoreId, originalQuantities);
                            //}

                            await UpdateCustomerAccount(sale, existingSale, originalPaidAmount);
                            TempData["success"] = "Sale updated successfully!";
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

            ViewData["SelectedCustomerId"] = sale.CustomerId;
            ViewData["SelectedStoreId"] = sale.StoreId;
            TempData["SaleDetailsJson"] = JsonConvert.SerializeObject(saleDetails);
            sale.SaleDetails = saleDetails;
            TempData["error"] = "Failed to save the Sale. Please review the errors.";
            return View(sale);
        }


        //// Update stock quantities
        //private async Task UpdateStock(List<SaleDetail> saleDetails, int storeId, Dictionary<int, decimal>? originalQuantities = null)
        //{
        //    foreach (var detail in saleDetails)
        //    {
        //        decimal previousQty = originalQuantities != null && originalQuantities.ContainsKey(detail.ProductId)
        //            ? originalQuantities[detail.ProductId]
        //            : 0;

        //        decimal quantityDifference = previousQty - detail.Quantity;

        //        var stock = await _context.Stocks
        //            .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.StoreId == storeId && s.ReferenceNo == $"SO-{detail.SaleId}");

        //        if (stock == null)
        //        {
        //            stock = new Stock
        //            {
        //                ReferenceNo = $"SO-{detail.SaleId}",
        //                ProductId = detail.ProductId,
        //                StoreId = storeId,
        //                Quantity = -detail.Quantity, // Decrease stock for sales
        //                StockType = "Sale",
        //                TransactionDate = DateTime.Now,
        //                Remarks = $"Sale #{detail.SaleId}"
        //            };
        //            _context.Stocks.Add(stock);
        //        }
        //        else
        //        {
        //            stock.Quantity += quantityDifference;
        //            _context.Stocks.Update(stock);
        //        }
        //    }
        //    await _context.SaveChangesAsync();
        //}

        // Update customer account transactions
        private async Task UpdateCustomerAccount(Sale sale, Sale? existingSale, decimal originalPaidAmount)
        {
            if (existingSale != null)
            {
                // Check for an existing transaction
                var existingTransaction = await _context.CustomerAccounts
                    .FirstOrDefaultAsync(ca => ca.ReferenceNo == $"SO-{existingSale.Id}" && ca.CustomerId == existingSale.CustomerId);

                if (existingTransaction != null)
                {
                    // Update the existing transaction's amount
                    existingTransaction.Amount = sale.TotalCost;
                    existingTransaction.TransactionDate = DateTime.Now; // Optional: Update the timestamp
                    existingTransaction.Remarks = $"Updated Sale #{sale.Id}";
                    _context.CustomerAccounts.Update(existingTransaction);
                }
                else
                {
                    // If no transaction exists, add a new one
                    var customerAccount = new CustomerAccount
                    {
                        CustomerId = sale.CustomerId,
                        ReferenceNo = $"SO-{sale.Id}",
                        TransactionType = "Debit", // Sale is considered a credit to the customer's account
                        Amount = sale.TotalCost,
                        TransactionDate = DateTime.Now,
                        PaymentType = sale.PaymentType,
                        Remarks = $"Sale #{sale.Id}"
                    };
                    _context.CustomerAccounts.Add(customerAccount);
                }
            }
            else
            {
                // Add new customer account transaction for new sales
                var customerAccount = new CustomerAccount
                {
                    CustomerId = sale.CustomerId,
                    ReferenceNo = $"SO-{sale.Id}",
                    TransactionType = "Debit", // Sale is considered a credit to the customer's account
                    Amount = sale.TotalCost,
                    TransactionDate = DateTime.Now,
                    PaymentType = sale.PaymentType,
                    Remarks = $"Sale #{sale.Id}"
                };
                _context.CustomerAccounts.Add(customerAccount);
            }

            // Update payment transaction if applicable
            if (sale.PaidAmount > originalPaidAmount)
            {
                var paymentTransaction = new CustomerAccount
                {
                    CustomerId = sale.CustomerId,
                    ReferenceNo = $"SO-{sale.Id}",
                    TransactionType = "Credit",
                    Amount = sale.PaidAmount - originalPaidAmount,
                    TransactionDate = DateTime.Now,
                    PaymentType = sale.PaymentType,
                    Remarks = $"Payment for Sale #{sale.Id}"
                };

                _context.CustomerAccounts.Add(paymentTransaction);
            }

            await _context.SaveChangesAsync();
        }

        // This action handles DataTables AJAX requests for fetching Sales
        [HttpPost]
        public async Task<IActionResult> GetSaleList()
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
            var query = _context.Sales
                .AsNoTracking()
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.SaleDetails) // Include the related SaleDetails
                .Where(s => string.IsNullOrEmpty(searchValue) ||
                             s.Customer.Name.Contains(searchValue) ||
                             s.Id.ToString().Contains(searchValue) ||
                             s.Store.StoreName.Contains(searchValue) ||
                             s.SaleDetails.Any(sd => sd.SerialNo.Contains(searchValue))) // Search in IMEI numbers
                .OrderByDescending(s => s.Id)
                .Select(s => new
                {
                    s.Id,
                    StoreName = s.Store.StoreName,
                    CustomerName = s.Customer.Name,
                    s.TotalCost,
                    s.Discount,
                    s.Status,
                    s.PaymentStatus,
                    s.PaidAmount,
                    s.IsReturn,
                    s.SaleDate
                });

            // Fetch total and filtered record counts
            int totalRecords = await _context.Sales.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Retrieve paginated data
            var sales = await query.Skip(skip).Take(pageSize).ToListAsync();

            // Return data in the format required by DataTables
            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = sales
            });
        }


        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1, int storeId=0)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "customer":
                    result = await _context.Customer
                        .Where(c => c.Name.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .ToListAsync();
                    break;
                case "store":
                    result = await _context.Store
                        .Where(w => w.StoreName.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm) )
                        .OrderBy(w => w.StoreName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(w => new { id = w.Id, text = w.StoreName })
                        .ToListAsync();
                    break;
                case "table":
                    result = await _context.RestaurantTables
                        .Where(w => w.TableNumber.Contains(searchTerm) || string.IsNullOrEmpty(searchTerm))
                        .OrderBy(w => w.TableNumber)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(w => new { id = w.Id, text = w.TableNumber })
                        .ToListAsync();
                    break;
                case "products":
                    if (storeId == 0)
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
                            price = p.ProductPrice,
                            unit = p.Unit.UnitName,
                            stock = 0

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
                case "customer":
                    item = await _context.Customer
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .FirstOrDefaultAsync();
                    break;
                case "store":
                    item = await _context.Store
                        .Where(w => w.Id == id)
                        .Select(w => new { id = w.Id, text = w.StoreName })
                        .FirstOrDefaultAsync();
                    break;
                case "table":
                    item = await _context.RestaurantTables
                        .Where(w => w.Id == id)
                        .Select(w => new { id = w.Id, text = w.TableNumber })
                        .FirstOrDefaultAsync();
                    break;
                case "products":
                    item = await _context.Products
                        .Where(p => p.ProductId == id)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductPrice })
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
                // Fetch the sale order
                var saleOrder = await _context.Sales
                    .Include(so => so.SaleDetails)
                    .FirstOrDefaultAsync(so => so.Id == id);

                if (saleOrder == null)
                {
                    return Json(new { success = false, message = "Sale order not found." });
                }

                // Remove related stock transactions based on the reference number
                var referenceNo = $"SO-{id}";
                //var stocksToRemove = await _context.Stocks
                //    .Where(s => s.ReferenceNo == referenceNo && s.StoreId == saleOrder.StoreId)
                //    .ToListAsync();

                //if (stocksToRemove.Any())
                //{
                //    _context.Stocks.RemoveRange(stocksToRemove);
                //}
                //else
                //{
                //    Console.WriteLine($"No stocks found for ReferenceNo: {referenceNo} and StoreId: {saleOrder.StoreId}");
                //}

                // Remove any additional transactions or records related to this order
                var orderTransactions = await _context.CustomerAccounts
                    .Where(t => t.ReferenceNo.Contains($"SO-{id}"))
                    .ToListAsync();

                if (orderTransactions.Any())
                {
                    _context.CustomerAccounts.RemoveRange(orderTransactions);
                }

                // Finally, remove the sale order itself
                _context.Sales.Remove(saleOrder);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Sale order and all related transactions deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

        //This is for Sale Index page for  
        [HttpGet]
        public IActionResult GetOrderDetails(int id)
        {
            var order = _context.Sales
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
                // Fetch the sale order
                var saleOrder = await _context.Sales
                    .FirstOrDefaultAsync(so => so.Id == orderId);

                if (saleOrder == null)
                {
                    return Json(new { success = false, message = "Sale order not found." });
                }

                if (payingAmount > saleOrder.Balance)
                {
                    return Json(new { success = false, message = "Paying amount exceeds the remaining balance." });
                }

                // Update the balance and payment status of the sale order
                saleOrder.PaidAmount += payingAmount;
                saleOrder.Balance -= payingAmount;
                saleOrder.PaymentStatus = saleOrder.Balance == 0 ? "Paid" : "Partial";

                _context.Sales.Update(saleOrder);

                // Add a new customer account transaction for the payment
                var customerPayment = new CustomerAccount
                {
                    CustomerId = saleOrder.CustomerId,
                    ReferenceNo = $"SO-{saleOrder.Id}",
                    TransactionType = "Credit", // Payment reduces the balance
                    Amount = payingAmount,
                    TransactionDate = DateTime.Now,
                    Remarks = remarks ?? $"Payment for Sale Order #{saleOrder.Id}",
                    PaymentType = paymentType,
                    BankId = bankId // BankId is only relevant for non-cash payments
                };

                _context.CustomerAccounts.Add(customerPayment);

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
            var sale = await _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                return NotFound();
            }

            // Only compute the current balance if the customer is not a walk-in.
            if (sale.Customer != null && sale.CustomerId != 1)
            {
                var creditSum = await _context.CustomerAccounts
                                    .Where(ca => ca.CustomerId == sale.Customer.Id && ca.TransactionType == "Credit")
                                    .SumAsync(ca => ca.Amount);
                var debitSum = await _context.CustomerAccounts
                                    .Where(ca => ca.CustomerId == sale.Customer.Id && ca.TransactionType == "Debit")
                                    .SumAsync(ca => ca.Amount);

                // Here, we assume current balance equals credits minus debits.
                sale.Balance = creditSum - debitSum;
            }
            else if (sale.Customer != null)
            {
                sale.Balance = 0;
            }

            return View(sale);
        }



    }
}
