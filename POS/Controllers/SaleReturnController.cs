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
    public class SaleReturnController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SaleReturnController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: SaleReturn/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: SaleReturns/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var saleReturn = await _context.SaleReturns
                .Include(sr => sr.Customer)
                .Include(sr => sr.Store)
                .Include(sr => sr.Sale)
                .Include(sr => sr.SaleReturnDetails)
                    .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(sr => sr.Id == id);

            if (saleReturn == null)
                return NotFound();

            return View(saleReturn);
        }

        [HttpGet]
        public async Task<IActionResult> Upsert(int? id, int? saleId)
        {
            var saleReturn = new SaleReturn();

            if (id != null && id > 0)
            {
                // Editing an existing return order
                saleReturn = await _context.SaleReturns
                    .Include(sr => sr.Customer)
                    .Include(sr => sr.Store)
                    .Include(sr => sr.SaleReturnDetails)
                        .ThenInclude(srd => srd.Product) // Include Product for details
                    .FirstOrDefaultAsync(sr => sr.Id == id || sr.SaleId == id);

                if (saleReturn == null) return NotFound();

                saleReturn.SaleReturnDetails = saleReturn.SaleReturnDetails.Select(sd => new SaleReturnDetail
                {
                    ProductId = sd.ProductId,
                    Product = sd.Product, // Ensure Product is set
                    SaleQty = sd.SaleQty, // Ensure this is the correct property for the original sale quantity
                    NetUnitPrice = sd.NetUnitPrice,
                    Quantity = sd.Quantity, // Default quantity to the original sale quantity
                    Discount = sd.Discount,
                    Tax = sd.Tax,
                    Subtotal = sd.Subtotal
                }).ToList();

            }
            else if (saleId != null && saleId > 0)
            {
                // Creating a new return order based on a sale
                var sale = await _context.Sales
                    .Include(s => s.Customer) // Include Customer details
                    .Include(s => s.Store)    // Include Store details
                    .Include(s => s.SaleDetails)
                        .ThenInclude(sd => sd.Product) // Include Product for SaleDetails
                    .FirstOrDefaultAsync(s => s.Id == saleId);

                if (sale == null) return NotFound();

                // Map sale data to sale return
                saleReturn.SaleId = sale.Id;
                saleReturn.CustomerId = sale.CustomerId;
                saleReturn.Customer = sale.Customer; // Explicitly set Customer
                saleReturn.StoreId = sale.StoreId;
                saleReturn.Store = sale.Store; // Explicitly set Store
                saleReturn.SaleReturnDetails = sale.SaleDetails.Select(sd => new SaleReturnDetail
                {
                    ProductId = sd.ProductId,
                    Product = sd.Product, // Set Product explicitly
                    SaleQty = sd.Quantity,
                    NetUnitPrice = sd.NetUnitPrice,
                    Quantity = 0, // Default quantity to the original sale quantity
                    Discount = sd.Discount,
                    Tax = sd.Tax,
                    Subtotal = sd.Subtotal
                }).ToList();
            }

            return View(saleReturn);
        }


        // POST: SaleReturn/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(SaleReturn saleReturn, string SaleReturnDetailsJson)
        {
            ModelState.Remove("Customer");
            ModelState.Remove("Store");
            ModelState.Remove("SaleReturnDetails");

            if (saleReturn.PaymentStatus == "Refunded")
            {
                saleReturn.PaidAmount = saleReturn.TotalRefund;
            }

            var saleReturnDetails = string.IsNullOrEmpty(SaleReturnDetailsJson)
                ? new List<SaleReturnDetail>()
                : (JsonConvert.DeserializeObject<List<SaleReturnDetail>>(SaleReturnDetailsJson) ?? new List<SaleReturnDetail>())
                .Where(detail => detail.ProductId > 0).ToList();

            if (ModelState.IsValid)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    if (saleReturn.Id == 0)
                    {
                        // New Sale Return
                        _context.SaleReturns.Add(saleReturn);
                        await _context.SaveChangesAsync();

                        saleReturnDetails.ForEach(detail => detail.SaleReturnId = saleReturn.Id);
                        _context.SaleReturnDetails.AddRange(saleReturnDetails);

                        // Update the IsReturn field in the Sales table
                        var sale = await _context.Sales.FirstOrDefaultAsync(s => s.Id == saleReturn.SaleId);
                        if (sale != null)
                        {
                            sale.IsReturn = true; // Set IsReturn to true
                            _context.Sales.Update(sale); // Mark the sale entity as updated
                        }

                        // Save changes to the database
                        await _context.SaveChangesAsync();


                        await UpdateStockOnReturn(saleReturnDetails, saleReturn.StoreId);
                        await UpdateCustomerAccount(saleReturn, null, 0);

                        TempData["success"] = "Sale return created successfully!";
                    }
                    else
                    {
                        // Update existing Sale Return
                        var existingSaleReturn = await _context.SaleReturns
                            .Include(sr => sr.SaleReturnDetails)
                            .FirstOrDefaultAsync(sr => sr.Id == saleReturn.Id);

                        if (existingSaleReturn != null)
                        {
                            var originalPaidAmount = existingSaleReturn.PaidAmount;

                            _context.Entry(existingSaleReturn).CurrentValues.SetValues(saleReturn);
                            _context.SaleReturnDetails.RemoveRange(existingSaleReturn.SaleReturnDetails);

                            saleReturnDetails.ForEach(detail => detail.SaleReturnId = saleReturn.Id);
                            _context.SaleReturnDetails.AddRange(saleReturnDetails);

                            await UpdateStockOnReturn(saleReturnDetails, saleReturn.StoreId);
                            await UpdateCustomerAccount(saleReturn, existingSaleReturn, originalPaidAmount);

                            TempData["success"] = "Sale return updated successfully!";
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

            TempData["SaleReturnDetailsJson"] = JsonConvert.SerializeObject(saleReturnDetails);

            saleReturn.SaleReturnDetails = saleReturnDetails;
            TempData["error"] = "Failed to save the Sale Return. Please review the errors.";
            return View(saleReturn);
        }

        // Update stock quantities on return
        private async Task UpdateStockOnReturn(List<SaleReturnDetail> saleReturnDetails, int storeId)
        {
            foreach (var detail in saleReturnDetails)
            {
                if (detail.Quantity > 0)
                {
                    var stock = await _context.Stocks
                    .FirstOrDefaultAsync(s => s.ProductId == detail.ProductId && s.StoreId == storeId && s.ReferenceNo == $"SR-{detail.SaleReturnId}");

                    if (stock == null)
                    {
                        stock = new Stock
                        {
                            ReferenceNo = $"SR-{detail.SaleReturnId}",
                            ProductId = detail.ProductId,
                            StoreId = storeId,
                            Quantity = detail.Quantity, // Increase stock for return
                            StockType = "Return",
                            TransactionDate = DateTime.Now,
                            Remarks = $"Return #{detail.SaleReturnId}"
                        };
                        _context.Stocks.Add(stock);
                    }
                    else
                    {
                        stock.Quantity = detail.Quantity;
                        _context.Stocks.Update(stock);
                    }
                }
            }
            await _context.SaveChangesAsync();
        }

        // Update customer account transactions on return
        private async Task UpdateCustomerAccount(SaleReturn saleReturn, SaleReturn? existingSaleReturn, decimal originalPaidAmount)
        {
            // Check if SaleReturn already exists
            if (existingSaleReturn != null)
            {
                // Fetch all existing Credit transactions matching the criteria
                var existingCreditTransactions = await _context.CustomerAccounts
                    .Where(ca => ca.ReferenceNo == $"SR-{existingSaleReturn.Id}" && ca.CustomerId == existingSaleReturn.CustomerId)
                    .ToListAsync();

                if (existingCreditTransactions != null && existingCreditTransactions.Any())
                {
                    foreach (var transaction in existingCreditTransactions)
                    {
                        transaction.Amount = -saleReturn.TotalRefund; // Negative value for refund
                        transaction.TransactionDate = DateTime.Now;
                        transaction.Remarks = $"Updated Credit Return #{saleReturn.Id}";

                        // Update each transaction
                        _context.CustomerAccounts.Update(transaction);
                    }
                }

            }
            else
            {
                // Create new Credit transaction for SaleReturn
                var paymentCredit = new CustomerAccount
                {
                    CustomerId = saleReturn.CustomerId,
                    ReferenceNo = $"SR-{saleReturn.Id}",
                    TransactionType = "Credit",
                    Amount = -saleReturn.TotalRefund, // Negative value for refund
                    TransactionDate = DateTime.Now,
                    PaymentType = saleReturn.PaymentType,
                    Remarks = $"Credit for Sale Return #{saleReturn.Id}"
                };
                _context.CustomerAccounts.Add(paymentCredit);

                // Create new Debit transaction for SaleReturn
                var paymentDebit = new CustomerAccount
                {
                    CustomerId = saleReturn.CustomerId,
                    ReferenceNo = $"SR-{saleReturn.Id}",
                    TransactionType = "Debit",
                    Amount = -saleReturn.TotalRefund, // Negative value for refund
                    TransactionDate = DateTime.Now,
                    PaymentType = saleReturn.PaymentType,
                    Remarks = $"Debit for Sale Return #{saleReturn.Id}"
                };
                _context.CustomerAccounts.Add(paymentDebit);
            }

            // Save changes to the database
            await _context.SaveChangesAsync();
        }


        [HttpPost]
        public async Task<IActionResult> GetReturnList()
        {
            try
            {
                var draw = Request.Form["draw"].FirstOrDefault();
                var start = int.Parse(Request.Form["start"].FirstOrDefault() ?? "0");
                var length = int.Parse(Request.Form["length"].FirstOrDefault() ?? "10");
                var searchValue = Request.Form["search[value]"].FirstOrDefault();

                var query = _context.SaleReturns
                    .AsNoTracking()
                    .Include(sr => sr.Customer)
                    .Include(sr => sr.Store)
                    .Where(sr => string.IsNullOrEmpty(searchValue) ||
                                 (sr.Customer != null && sr.Customer.Name.Contains(searchValue)) ||
                                 (sr.Store != null && sr.Store.StoreName.Contains(searchValue)))
                    .OrderByDescending(sr => sr.Id);

                var totalRecords = await _context.SaleReturns.CountAsync();
                var filteredRecords = await query.CountAsync();

                var saleReturns = await query
                    .Skip(start)
                    .Take(length)
                    .Select(sr => new
                    {
                        sr.Id,
                        StoreName = sr.Store.StoreName,
                        CustomerName = sr.Customer.Name,
                        sr.TotalRefund,
                        sr.Status,
                        sr.PaymentStatus,
                        sr.PaidAmount,
                        sr.ReturnDate
                    })
                    .ToListAsync();

                return Json(new
                {
                    draw,
                    recordsTotal = totalRecords,
                    recordsFiltered = filteredRecords,
                    data = saleReturns
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex); // Log error details
                return StatusCode(500, "An error occurred while processing your request.");
            }
        }


        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var saleReturn = await _context.SaleReturns
                    .Include(sr => sr.SaleReturnDetails)
                    .FirstOrDefaultAsync(sr => sr.Id == id);

                if (saleReturn == null)
                {
                    return Json(new { success = false, message = "Sale return not found." });
                }

                var referenceNo = $"SR-{id}";
                var stocksToRemove = await _context.Stocks
                    .Where(s => s.ReferenceNo == referenceNo && s.StoreId == saleReturn.StoreId)
                    .ToListAsync();

                if (stocksToRemove.Any())
                {
                    _context.Stocks.RemoveRange(stocksToRemove);
                }

                var accountTransactions = await _context.CustomerAccounts
                    .Where(t => t.ReferenceNo.Contains(referenceNo))
                    .ToListAsync();

                if (accountTransactions.Any())
                {
                    _context.CustomerAccounts.RemoveRange(accountTransactions);
                }

                // Update the IsReturn field in the Sales table
                var sale = await _context.Sales.FirstOrDefaultAsync(s => s.Id == saleReturn.SaleId);
                if (sale != null)
                {
                    sale.IsReturn = false; // Set IsReturn to true
                    _context.Sales.Update(sale); // Mark the sale entity as updated
                }

                _context.SaleReturns.Remove(saleReturn);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Sale return and related transactions deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }
    }
}
