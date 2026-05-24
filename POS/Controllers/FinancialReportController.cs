using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using System.Globalization;

namespace POS.Controllers
{
    public class FinancialReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FinancialReportController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult Expense()
        {
            return View();
        }

        public IActionResult AccountSummary()
        {
            return View();
        }

        // AJAX GET: /ExpenseReport/GenerateExpenseReport?expCategoryId=...&dateRange=MM/DD/YYYY - MM/DD/YYYY
        [HttpGet]
        public async Task<IActionResult> GenerateExpenseReport(int expCategoryId, string dateRange)
        {
            // Parse the date range (expected format: "MM/DD/YYYY - MM/DD/YYYY")
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrWhiteSpace(dateRange))
            {
                var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
                if (dates.Length == 2)
                {
                    if (DateTime.TryParse(dates[0], out var start))
                        startDate = start.Date;

                    if (DateTime.TryParse(dates[1], out var end))
                        endDate = end.Date.AddDays(1).AddSeconds(-1); // Include the entire end day
                }
            }

            // Query expenses and include the expense category for display purposes
            var query = _context.Expenses
                .Include(e => e.ExpCategory)
                .AsQueryable();

            // If a specific category is selected (0 = All)
            if (expCategoryId > 0)
            {
                query = query.Where(e => e.ExpCategoryId == expCategoryId);
            }

            // Filter by date range if provided
            if (startDate.HasValue && endDate.HasValue)
            {
                query = query.Where(e => e.ExpenseDate >= startDate.Value && e.ExpenseDate <= endDate.Value);
            }

            var expenses = await query.ToListAsync();

            // Project the data into a summary object for the UI
            var expenseReportList = expenses.Select(e => new
            {
                id = e.Id,
                expenseDate = e.ExpenseDate.ToString("yyyy-MM-dd"),
                expenseTitle = e.ExpenseTitle,
                expCategoryName = e.ExpCategory != null ? e.ExpCategory.CategoryName : "N/A",
                paymentMethod = e.PaymentMethod,
                amount = e.Amount,
                referenceNumber = e.ReferenceNumber
            }).ToList();

            return Json(expenseReportList);
        }

        // AJAX GET: /ExpenseReport/GetExpenseDetails?expenseId=5
        // Returns detailed expense information for the modal.
        [HttpGet]
        public async Task<IActionResult> GetExpenseDetails(int expenseId)
        {
            var expense = await _context.Expenses
                .Include(e => e.ExpCategory)
                .Include(e => e.Bank)
                .FirstOrDefaultAsync(e => e.Id == expenseId);

            if (expense == null)
            {
                return NotFound();
            }

            var expenseDetails = new
            {
                id = expense.Id,
                expenseDate = expense.ExpenseDate.ToString("yyyy-MM-dd"),
                expenseTitle = expense.ExpenseTitle,
                expCategoryName = expense.ExpCategory != null ? expense.ExpCategory.CategoryName : "N/A",
                paymentMethod = expense.PaymentMethod,
                amount = expense.Amount,
                referenceNumber = expense.ReferenceNumber,
                description = expense.Description,
                attachmentURL = expense.AttachmentURL,
                bankName = expense.Bank != null ? expense.Bank.Name : "N/A"
            };

            return Json(expenseDetails);
        }





        public IActionResult ProfitLoss()
        {
            return View();
        }
        // AJAX GET: /ProfitLossReport/GenerateProfitLossReport?dateRange=MM/DD/YYYY - MM/DD/YYYY&calculationType=...
        [HttpGet]
        public async Task<IActionResult> GenerateProfitLossReport(string dateRange, string calculationType)
        {
            // Parse the date range (expected format: "MM/DD/YYYY - MM/DD/YYYY")
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrWhiteSpace(dateRange))
            {
                var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
                if (dates.Length == 2)
                {
                    if (DateTime.TryParse(dates[0], out var start))
                        startDate = start.Date;
                    if (DateTime.TryParse(dates[1], out var end))
                        endDate = end.Date.AddDays(1).AddSeconds(-1); // include the full end day
                }
            }
            if (!startDate.HasValue || !endDate.HasValue)
            {
                return BadRequest("Invalid date range");
            }

            // Pre-compute calculation type once.
            var calcType = calculationType.ToLower();

            // Retrieve sales data into memory first.
            var salesList = await _context.Sales
                .Where(s => !s.IsReturn && s.SaleDate >= startDate.Value && s.SaleDate <= endDate.Value)
                .ToListAsync();

            var salesData = salesList.Select(s => new
            {
                Date = s.SaleDate.Date,
                Value = calcType switch
                {
                    "gross" => s.TotalCost + s.Discount,                          // Gross: Add discount back
                    "net" => s.TotalCost,                                           // Net: Actual sale amount
                    "extax" => s.TotalCost - s.OrderTax,                            // Excluding tax
                    "inclshipping" => s.TotalCost + s.ShippingCost,                 // Including shipping cost
                    "full" => s.TotalCost + s.Discount + s.ShippingCost - s.OrderTax, // Full calculation
                    _ => s.TotalCost
                }
            }).ToList();

            // Retrieve purchase orders into memory first.
            var purchaseList = await _context.PurchaseOrders
                .Where(p => p.OrderDate >= startDate.Value && p.OrderDate <= endDate.Value)
                .ToListAsync();

            var purchaseData = purchaseList.Select(p => new
            {
                Date = p.OrderDate.Date,
                Value = calcType switch
                {
                    "gross" => p.TotalCost + p.Discount,
                    "net" => p.TotalCost,
                    "extax" => p.TotalCost - p.OrderTax,
                    "inclshipping" => p.TotalCost + p.ShippingCost,
                    "full" => p.TotalCost + p.Discount + p.ShippingCost - p.OrderTax,
                    _ => p.TotalCost
                }
            }).ToList();

            // Group sales and purchases by date.
            var salesGroup = salesData.GroupBy(x => x.Date)
                                        .Select(g => new { Date = g.Key, TotalSales = g.Sum(x => x.Value) });
            var purchaseGroup = purchaseData.GroupBy(x => x.Date)
                                            .Select(g => new { Date = g.Key, TotalPurchase = g.Sum(x => x.Value) });

            // Union all dates from both groups.
            var allDates = salesGroup.Select(x => x.Date)
                            .Union(purchaseGroup.Select(x => x.Date))
                            .Distinct();

            // Build the report list.
            var reportList = allDates.Select(date =>
            {
                var salesTotal = salesGroup.FirstOrDefault(x => x.Date == date)?.TotalSales ?? 0;
                var purchaseTotal = purchaseGroup.FirstOrDefault(x => x.Date == date)?.TotalPurchase ?? 0;
                return new
                {
                    date = date.ToString("yyyy-MM-dd"),
                    totalSales = salesTotal,
                    totalPurchase = purchaseTotal,
                    profit = salesTotal - purchaseTotal
                };
            }).OrderBy(x => x.date).ToList();

            return Json(reportList);
        }

        // AJAX GET: /ProfitLossReport/GetProfitLossDetails?reportDate=yyyy-MM-dd
        // Returns detailed breakdown for a specific date.
        [HttpGet]
        public async Task<IActionResult> GetProfitLossDetails(string reportDate)
        {
            if (!DateTime.TryParse(reportDate, out var date))
            {
                return BadRequest("Invalid date");
            }

            // For details, we use the "full" calculation as default.
            var salesDetails = await _context.Sales
                .Where(s => !s.IsReturn && s.SaleDate.Date == date.Date)
                .Select(s => new
                {
                    s.Id,
                    SaleDate = s.SaleDate,
                    // Full calculation: TotalCost + Discount + ShippingCost - OrderTax
                    ComputedValue = s.TotalCost + s.Discount + s.ShippingCost - s.OrderTax
                }).ToListAsync();

            var totalSales = salesDetails.Sum(x => x.ComputedValue);

            var purchaseDetails = await _context.PurchaseOrders
                .Where(p => p.OrderDate.Date == date.Date)
                .Select(p => new
                {
                    p.Id,
                    OrderDate = p.OrderDate,
                    ComputedValue = p.TotalCost + p.Discount + p.ShippingCost - p.OrderTax
                }).ToListAsync();

            var totalPurchase = purchaseDetails.Sum(x => x.ComputedValue);

            var profit = totalSales - totalPurchase;

            var details = new
            {
                date = date.ToString("yyyy-MM-dd"),
                totalSales = totalSales,
                totalPurchase = totalPurchase,
                profit = profit,
                sales = salesDetails,
                purchases = purchaseDetails
            };

            return Json(details);
        }


        [HttpGet]
        public async Task<IActionResult> GenerateAccountSummary(int storeId, string dateRange)
        {
            // 1. Parse the date range if provided
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrEmpty(dateRange))
            {
                var parts = dateRange.Split(" - ");
                if (parts.Length == 2)
                {
                    if (DateTime.TryParse(parts[0], out DateTime s))
                        startDate = s.Date;
                    if (DateTime.TryParse(parts[1], out DateTime e))
                        endDate = e.Date;
                }
            }

            // 2. Calculate Opening Balance (sum of all sales minus expenses before the start date)
            decimal openingBalance = 0m;
            if (startDate.HasValue)
            {
                // Sales before startDate
                var salesBeforeQuery = _context.Sales.AsQueryable();
                if (storeId != 0)
                    salesBeforeQuery = salesBeforeQuery.Where(s => s.StoreId == storeId);
                salesBeforeQuery = salesBeforeQuery.Where(s => s.SaleDate < startDate.Value);
                decimal totalSalesBefore = await salesBeforeQuery.SumAsync(s => s.PaidAmount);

                // Expenses before startDate
                var expenseBeforeQuery = _context.Expenses.AsQueryable();
                if (storeId != 0)
                    expenseBeforeQuery = expenseBeforeQuery.Where(e => e.StoreId == storeId);
                expenseBeforeQuery = expenseBeforeQuery.Where(e => e.ExpenseDate < startDate.Value);
                decimal totalExpensesBefore = await expenseBeforeQuery.SumAsync(e => e.Amount);

                openingBalance = totalSalesBefore - totalExpensesBefore;
            }

            // 3. Get Sales in [startDate, endDate]
            var salesQuery = _context.Sales.AsQueryable();
            if (storeId != 0)
                salesQuery = salesQuery.Where(s => s.StoreId == storeId);
            if (startDate.HasValue)
                salesQuery = salesQuery.Where(s => s.SaleDate >= startDate.Value);
            if (endDate.HasValue)
                salesQuery = salesQuery.Where(s => s.SaleDate <= endDate.Value);
            var salesInRange = await salesQuery.ToListAsync();

            // 4. Get Expenses in [startDate, endDate]
            var expenseQuery = _context.Expenses.AsQueryable();
            if (storeId != 0)
                expenseQuery = expenseQuery.Where(e => e.StoreId == storeId);
            if (startDate.HasValue)
                expenseQuery = expenseQuery.Where(e => e.ExpenseDate >= startDate.Value);
            if (endDate.HasValue)
                expenseQuery = expenseQuery.Where(e => e.ExpenseDate <= endDate.Value);
            var expensesInRange = await expenseQuery.ToListAsync();

            // 5. Combine Sales & Expenses into a single list of transactions
            var combinedTransactions = new List<StoreLedgerTransaction>();

            // Sales are considered as credits
            foreach (var sale in salesInRange)
            {
                combinedTransactions.Add(new StoreLedgerTransaction
                {
                    TransactionDate = sale.SaleDate,
                    Reference = $"Sale #{sale.Id}",
                    Description = $"Sale to customer ID: {sale.CustomerId}",
                    IsCredit = true,
                    Amount = sale.PaidAmount
                });
            }

            // Expenses are considered as debits
            foreach (var exp in expensesInRange)
            {
                combinedTransactions.Add(new StoreLedgerTransaction
                {
                    TransactionDate = exp.ExpenseDate,
                    Reference = $"Expense #{exp.Id}",
                    Description = exp.ExpenseTitle,
                    IsCredit = false,
                    Amount = exp.Amount
                });
            }

            // Sort transactions by date (ascending) and then by reference
            combinedTransactions = combinedTransactions
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.Reference)
                .ToList();

            // 6. Build ledger rows with a running balance, while accumulating totals for credits and debits
            var ledgerRows = new List<object>();
            decimal runningBalance = openingBalance;
            decimal Debit = 0m;
            decimal Credit = 0m;

            // Optional: Add an Opening Balance row if a date range is provided
            if (startDate.HasValue || endDate.HasValue)
            {
                ledgerRows.Add(new
                {
                    date = startDate.HasValue ? startDate.Value.ToString("dd-MM-yyyy") : endDate?.ToString("dd-MM-yyyy") ?? "",
                    invoiceNo = "N/A",
                    description = "Opening Balance",
                    debit = 0m,
                    credit = 0m,
                    balance = openingBalance
                });
            }

            // Process each transaction row
            foreach (var t in combinedTransactions)
            {
                decimal debit = t.IsCredit ? 0m : t.Amount;
                decimal credit = t.IsCredit ? t.Amount : 0m;

                // Update totals for the period
                Debit += debit;
                Credit += credit;

                // Update running balance
                runningBalance += (t.IsCredit ? t.Amount : -t.Amount);

                ledgerRows.Add(new
                {
                    date = t.TransactionDate.ToString("dd-MM-yyyy"),
                    invoiceNo = t.Reference,
                    description = t.Description,
                    debit,
                    credit,
                    balance = runningBalance
                });
            }

            // 7. Add a Closing Balance row with total debit and credit amounts
            if (startDate.HasValue || endDate.HasValue)
            {
                ledgerRows.Add(new
                {
                    date = endDate.HasValue ? endDate.Value.ToString("dd-MM-yyyy") : startDate?.ToString("dd-MM-yyyy") ?? "",
                    invoiceNo = "N/A",
                    description = "Closing Balance",
                    Debit,
                    Credit,   // Total credits for the date range
                    balance = runningBalance
                });
            }

            // 8. Return the ledger rows as JSON
            return Json(ledgerRows);
        }
    }

    // Assuming StoreLedgerTransaction is defined similar to the following:
    public class StoreLedgerTransaction
    {
        public DateTime TransactionDate { get; set; }
        public string Reference { get; set; }
        public string Description { get; set; }
        public bool IsCredit { get; set; }
        public decimal Amount { get; set; }
    }
}
