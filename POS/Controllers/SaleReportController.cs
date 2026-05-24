using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;
using System.Globalization;
using System.Text;

namespace POS.Controllers
{
    public class SaleReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly IDefaultSettingService _defaultSettingService;
        public SaleReportController(IEmailSender emailSender, IDefaultSettingService defaultSettingService, ApplicationDbContext context)
        {
            _emailSender = emailSender;
            _defaultSettingService = defaultSettingService;
            _context = context;
        }
        public IActionResult Sale()
        {
            return View();
        }
        public IActionResult TopSelling()
        {
            return View();
        }
        public IActionResult TopSellingCategory()
        {
            return View();
        }
        public IActionResult TopSellingBrands()
        {
            return View();
        }
        public IActionResult SaleReturn()
        {
            return View();
        }
        public IActionResult CustomerAccount()
        {
            return View();
        }
        // This action returns the print-friendly view.
        public IActionResult PrintCustomerLedger()
        {
            return View();
        }

        // AJAX GET: /SaleReport/GenerateSaleReport
        // Example parameters: storeId, dateRange
        [HttpGet]
        public async Task<IActionResult> GenerateSaleReport(int storeId, string dateRange)
        {
            // Parse date range if provided (e.g. "MM/DD/YYYY - MM/DD/YYYY")
            // Adjust parsing logic to match the format you capture from your date picker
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
                        endDate = end.Date.AddDays(1).AddSeconds(-1); // Include entire day
                }
            }

            // Query sales
            var query = _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Where(s => !s.IsReturn); // Example: filter out returns, if needed

            // Filter by store if not 'All' (you might pass 0 as 'All')
            if (storeId > 0)
                query = query.Where(s => s.StoreId == storeId);

            // Filter by date range if provided
            if (startDate.HasValue && endDate.HasValue)
            {
                query = query.Where(s => s.SaleDate >= startDate.Value && s.SaleDate <= endDate.Value);
            }

            var sales = await query.ToListAsync();

            // Prepare a list of summary info or minimal details for the table
            var saleReportList = sales.Select(s => new
            {
                s.Id,
                SaleDate = s.SaleDate.ToString("yyyy-MM-dd"),
                CustomerName = s.Customer != null ? s.Customer.Name : "N/A",
                StoreName = s.Store != null ? s.Store.StoreName : "N/A",
                s.TotalCost,
                s.PaidAmount,
                s.Balance,
                s.Status,
                s.PaymentStatus,
                s.PaymentType
            }).ToList();

            // Return JSON that your view will consume
            return Json(saleReportList);
        }

        // AJAX GET: /SaleReport/GetSaleDetails?saleId=5
        // Returns more detailed info about the selected sale
        [HttpGet]
        public async Task<IActionResult> GetSaleDetails(int saleId)
        {
            var sale = await _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)
                .FirstOrDefaultAsync(s => s.Id == saleId);

            if (sale == null)
            {
                return NotFound();
            }

            // Build a data object to return to the modal
            // Optionally, you could return a PartialView instead of JSON
            var saleDetails = new
            {
                sale.Id,
                SaleDate = sale.SaleDate.ToString("yyyy-MM-dd"),
                CustomerName = sale.Customer?.Name,
                StoreName = sale.Store?.StoreName,
                sale.Discount,
                sale.OrderTax,
                sale.ShippingCost,
                sale.TotalCost,
                sale.PaidAmount,
                sale.Balance,
                sale.Status,
                sale.PaymentStatus,
                sale.PaymentType,
                Note = sale.Note ?? "",
                Items = sale.SaleDetails.Select(d => new
                {
                    ProductName = d.Product != null ? d.Product.Name : "N/A",
                    d.SerialNo,
                    d.NetUnitPrice,
                    d.Quantity,
                    d.Discount,
                    d.Tax,
                    d.Subtotal
                }).ToList()
            };

            return Json(saleDetails);
        }

        ///// <summary>
        ///// AJAX GET: /SaleReport/GenerateTopSellingReport
        ///// Fetches top-selling products data within a specified date range (and optional store).
        ///// </summary>
        ///// <param name="storeId">Store ID as a string (e.g., "0" or "All" for no filter; or an integer for a specific store).</param>
        ///// <param name="dateRange">Expected format "MM/DD/YYYY - MM/DD/YYYY".</param>
        ///// <returns>JSON result containing grouped and aggregated sales data.</returns>
        //[HttpGet]
        //public async Task<IActionResult> GenerateTopSellingReport(string storeId, string dateRange)
        //{
        //    try
        //    {
        //        // 1) Parse the store ID
        //        int parsedStoreId;
        //        bool isStoreFilter = false;
        //        if (int.TryParse(storeId, out parsedStoreId) && parsedStoreId > 0)
        //        {
        //            isStoreFilter = true;
        //        }

        //        // 2) Parse the date range
        //        DateTime? startDate = null;
        //        DateTime? endDate = null;
        //        if (!string.IsNullOrWhiteSpace(dateRange))
        //        {
        //            var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
        //            if (dates.Length == 2)
        //            {
        //                if (DateTime.TryParseExact(dates[0], "MM/dd/yyyy", CultureInfo.InvariantCulture,
        //                    DateTimeStyles.None, out var sDate))
        //                {
        //                    startDate = sDate;
        //                }
        //                if (DateTime.TryParseExact(dates[1], "MM/dd/yyyy", CultureInfo.InvariantCulture,
        //                    DateTimeStyles.None, out var eDate))
        //                {
        //                    // End of the specified day
        //                    endDate = eDate.Date.AddDays(1).AddSeconds(-1);
        //                }
        //            }
        //        }

        //        // 3) Prepare the base query
        //        var baseQuery = _context.Stocks
        //            .Where(s => s.StockType == "Sale")
        //            .AsQueryable();

        //        if (isStoreFilter)
        //        {
        //            baseQuery = baseQuery.Where(s => s.StoreId == parsedStoreId);
        //        }

        //        if (startDate.HasValue && endDate.HasValue)
        //        {
        //            baseQuery = baseQuery.Where(s => s.TransactionDate >= startDate.Value
        //                                          && s.TransactionDate <= endDate.Value);
        //        }

        //        // 4) Extract only required fields (for efficient in-memory grouping later)
        //        var rawData = await baseQuery
        //            .Select(s => new
        //            {
        //                s.ProductId,
        //                ProductName = s.Product.Name,
        //                Category = s.Product.Category.CategoryName,
        //                Brand = s.Product.Brand.BrandName,
        //                s.StoreId,
        //                StoreName = s.Store.StoreName,
        //                s.Quantity,
        //                Unit = s.Product.Unit.UnitName,
        //                TransactionDate = s.TransactionDate
        //            })
        //            .ToListAsync();

        //        // 5) Group results in memory, aggregate, then order by total sold quantity
        //        var groupedData = rawData
        //            .GroupBy(x => new
        //            {
        //                x.ProductId,
        //                x.ProductName,
        //                x.Category,
        //                x.Brand,
        //                x.StoreId,
        //                x.StoreName,
        //                x.Unit
        //            })
        //            .Select(g => new
        //            {
        //                g.Key.ProductId,
        //                g.Key.ProductName,
        //                g.Key.Category,
        //                g.Key.Brand,
        //                g.Key.StoreId,
        //                g.Key.StoreName,
        //                TotalSoldQty = g.Sum(x => x.Quantity),
        //                Unit = g.Key.Unit,
        //                LastSaleDate = g.Max(x => x.TransactionDate)
        //            })
        //            .OrderByDescending(x => -(x.TotalSoldQty))
        //            .ToList();

        //        // 6) Return data as JSON
        //        return Json(groupedData);
        //    }
        //    catch (Exception ex)
        //    {
        //        // Return a standardized JSON error
        //        return BadRequest(new { message = $"Error: {ex.Message}" });
        //    }
        //}

        /// <summary>
        /// AJAX GET: /SaleReport/GenerateTopSellingReport
        /// Fetches top-selling products data within a specified date range and optional filters for store, category, and brand.
        /// </summary>
        /// <param name="storeId">Store ID as a string (e.g., "0" for no filter or a positive integer for a specific store).</param>
        /// <param name="categoryId">Category ID as a string (e.g., "0" for no filter or a positive integer for a specific category).</param>
        /// <param name="brandId">Brand ID as a string (e.g., "0" for no filter or a positive integer for a specific brand).</param>
        /// <param name="dateRange">Expected format "MM/DD/YYYY - MM/DD/YYYY".</param>
        /// <returns>JSON result containing grouped and aggregated sales data.</returns>
        [HttpGet]
        public async Task<IActionResult> GenerateTopSellingReport(string storeId, string categoryId, string brandId, string dateRange)
        {
            try
            {
                // 1) Parse and validate the Store filter.
                bool isStoreFilter = int.TryParse(storeId, out int parsedStoreId) && parsedStoreId > 0;

                // 2) Parse and validate the Category filter.
                bool isCategoryFilter = int.TryParse(categoryId, out int parsedCategoryId) && parsedCategoryId > 0;

                // 3) Parse and validate the Brand filter.
                bool isBrandFilter = int.TryParse(brandId, out int parsedBrandId) && parsedBrandId > 0;

                // 4) Parse the date range ("MM/dd/yyyy - MM/dd/yyyy").
                DateTime? startDate = null;
                DateTime? endDate = null;
                if (!string.IsNullOrWhiteSpace(dateRange))
                {
                    var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
                    if (dates.Length == 2)
                    {
                        if (DateTime.TryParseExact(dates[0], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var sDate))
                        {
                            startDate = sDate;
                        }
                        if (DateTime.TryParseExact(dates[1], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var eDate))
                        {
                            // Include entire end day
                            endDate = eDate.Date.AddDays(1).AddSeconds(-1);
                        }
                    }
                }

                // 5) Build the base query filtering for 'Sale' stocks.
                var baseQuery = _context.Stocks
                    .Where(s => s.StockType == "Sale")
                    .AsQueryable();

                if (isStoreFilter)
                {
                    baseQuery = baseQuery.Where(s => s.StoreId == parsedStoreId);
                }

                if (isCategoryFilter)
                {
                    baseQuery = baseQuery.Where(s => s.Product.CategoryId == parsedCategoryId);
                }

                if (isBrandFilter)
                {
                    baseQuery = baseQuery.Where(s => s.Product.BrandId == parsedBrandId);
                }

                if (startDate.HasValue && endDate.HasValue)
                {
                    baseQuery = baseQuery.Where(s => s.TransactionDate >= startDate.Value && s.TransactionDate <= endDate.Value);
                }

                // 6) Project only the necessary fields.
                var rawData = await baseQuery
                    .Select(s => new
                    {
                        s.ProductId,
                        ProductName = s.Product.Name,
                        Category = s.Product.Category.CategoryName,
                        Brand = s.Product.Brand.BrandName,
                        s.StoreId,
                        StoreName = s.Store.StoreName,
                        s.Quantity,
                        Unit = s.Product.Unit.UnitName,
                        TransactionDate = s.TransactionDate
                    })
                    .ToListAsync();

                // 7) Group the data by product and aggregate sales info.
                var groupedData = rawData
                    .GroupBy(x => new
                    {
                        x.ProductId,
                        x.ProductName,
                        x.Category,
                        x.Brand,
                        x.StoreId,
                        x.StoreName,
                        x.Unit
                    })
                    .Select(g => new
                    {
                        g.Key.ProductId,
                        g.Key.ProductName,
                        g.Key.Category,
                        g.Key.Brand,
                        g.Key.StoreId,
                        g.Key.StoreName,
                        TotalSoldQty = g.Sum(x => x.Quantity),
                        Unit = g.Key.Unit,
                        LastSaleDate = g.Max(x => x.TransactionDate)
                    })
                    .OrderByDescending(x => -(x.TotalSoldQty))
                    .ToList();

                // 8) Return the grouped data as JSON.
                return Json(groupedData);
            }
            catch (Exception ex)
            {
                // Return a standardized JSON error response.
                return BadRequest(new { message = $"Error: {ex.Message}" });
            }
        }




        // AJAX GET: /SaleReturnReport/GenerateSaleReturnReport?storeId=1&dateRange=MM/DD/YYYY - MM/DD/YYYY
        [HttpGet]
        public async Task<IActionResult> GenerateSaleReturnReport(int storeId, string dateRange)
        {
            // Parse date range (expected format: "MM/DD/YYYY - MM/DD/YYYY")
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
                        endDate = end.Date.AddDays(1).AddSeconds(-1); // Include entire end day
                }
            }

            // Build query for sale returns, including Customer and Store info
            var query = _context.SaleReturns
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .AsQueryable();

            // Filter by store if a valid storeId is provided (e.g., storeId > 0 means a specific store)
            if (storeId > 0)
            {
                query = query.Where(s => s.StoreId == storeId);
            }

            // Filter by date range if provided (using ReturnDate)
            if (startDate.HasValue && endDate.HasValue)
            {
                query = query.Where(s => s.ReturnDate >= startDate.Value && s.ReturnDate <= endDate.Value);
            }

            var saleReturns = await query.ToListAsync();

            // Prepare summary list for the report
            var saleReturnReportList = saleReturns.Select(s => new
            {
                s.Id,
                ReturnDate = s.ReturnDate.ToString("yyyy-MM-dd"),
                CustomerName = s.Customer != null ? s.Customer.Name : "N/A",
                StoreName = s.Store != null ? s.Store.StoreName : "N/A",
                s.TotalRefund,
                s.PaidAmount,
                s.RefundBalance,
                s.Status,
                s.PaymentStatus,
                s.PaymentType
            }).ToList();

            return Json(saleReturnReportList);
        }

        // AJAX GET: /SaleReturnReport/GetSaleReturnDetails?saleReturnId=5
        [HttpGet]
        public async Task<IActionResult> GetSaleReturnDetails(int saleReturnId)
        {
            var saleReturn = await _context.SaleReturns
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.SaleReturnDetails)
                    .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(s => s.Id == saleReturnId);

            if (saleReturn == null)
            {
                return NotFound();
            }

            // Build the detailed data object to return to the modal
            var saleReturnDetails = new
            {
                saleReturn.Id,
                ReturnDate = saleReturn.ReturnDate.ToString("yyyy-MM-dd"),
                CustomerName = saleReturn.Customer != null ? saleReturn.Customer.Name : "N/A",
                StoreName = saleReturn.Store != null ? saleReturn.Store.StoreName : "N/A",
                saleReturn.ReturnTax,
                saleReturn.TotalDiscount,
                saleReturn.ShippingCost,
                saleReturn.TotalRefund,
                saleReturn.PaidAmount,
                saleReturn.RefundBalance,
                saleReturn.Status,
                saleReturn.PaymentStatus,
                saleReturn.PaymentType,
                ReturnReason = saleReturn.ReturnReason ?? "",
                Notes = saleReturn.Notes ?? "",
                Items = saleReturn.SaleReturnDetails.Select(d => new
                {
                    ProductName = d.Product != null ? d.Product.Name : "N/A",
                    d.SerialNo,
                    d.NetUnitPrice,
                    d.SaleQty,
                    d.Quantity,
                    d.Discount,
                    d.Tax,
                    d.Subtotal
                }).ToList()
            };

            return Json(saleReturnDetails);
        }

        [HttpGet]
        public async Task<IActionResult> GenerateCustomerLedger(int customerId, string dateRange)
        {
            // Parse dateRange: "MM/DD/YYYY - MM/DD/YYYY"
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrEmpty(dateRange))
            {
                var parts = dateRange.Split(" - ");
                if (parts.Length == 2)
                {
                    if (DateTime.TryParse(parts[0], out DateTime s)) startDate = s.Date;
                    if (DateTime.TryParse(parts[1], out DateTime e)) endDate = e.Date;
                }
            }

            // 1. Compute the Opening Balance from all transactions before startDate
            decimal openingBalance = 0;
            if (startDate.HasValue)
            {
                var openingQuery = _context.CustomerAccounts.AsQueryable();

                if (customerId != 0)
                    openingQuery = openingQuery.Where(ca => ca.CustomerId == customerId);

                // All transactions strictly before the start date
                openingQuery = openingQuery.Where(ca => ca.TransactionDate < startDate.Value);

                // Sum credits as +, debits as -
                openingBalance = await openingQuery.SumAsync(ca =>
                    ca.TransactionType.ToUpper() == "CREDIT" ? ca.Amount : -ca.Amount);
            }

            // 2. Load all transactions within [startDate, endDate] (if provided)
            var transactionsQuery = _context.CustomerAccounts
                .Include(ca => ca.Customer)
                .AsQueryable();

            if (customerId != 0)
                transactionsQuery = transactionsQuery.Where(ca => ca.CustomerId == customerId);

            if (startDate.HasValue && endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date >= startDate.Value &&
                    ca.TransactionDate.Date <= endDate.Value);
            }
            else if (startDate.HasValue && !endDate.HasValue)
            {
                // If only start date is provided, get everything after that
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date >= startDate.Value);
            }
            else if (!startDate.HasValue && endDate.HasValue)
            {
                // If only end date is provided, get everything before that
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date <= endDate.Value);
            }

            // Order transactions by date ascending so we can build a running balance
            var transactions = await transactionsQuery
                .OrderBy(ca => ca.TransactionDate)
                .ThenBy(ca => ca.Id) // tie-breaker
                .ToListAsync();

            // 3. Build a ledger row list with running balance
            var ledgerRows = new List<object>();

            // Add an opening balance row if we have a date range
            if (startDate.HasValue || endDate.HasValue)
            {
                ledgerRows.Add(new
                {
                    date = startDate.HasValue
                        ? startDate.Value.ToString("dd-MM-yyyy")
                        : (endDate.HasValue ? endDate.Value.ToString("dd-MM-yyyy") : ""),
                    invoiceNo = "N/A",
                    description = "Opening Balance",
                    debit = 0m,
                    credit = 0m,
                    balance = openingBalance
                });
            }

            decimal runningBalance = openingBalance;
            foreach (var t in transactions)
            {
                bool isCredit = t.TransactionType.ToUpper() == "CREDIT";
                decimal amount = t.Amount;

                decimal debit = isCredit ? 0 : amount;
                decimal credit = isCredit ? amount : 0;

                // Update running balance
                runningBalance += (isCredit ? amount : -amount);

                ledgerRows.Add(new
                {
                    date = t.TransactionDate.ToString("dd-MM-yyyy"),
                    invoiceNo = t.ReferenceNo ?? "N/A",
                    description = t.Remarks ?? (isCredit ? "Credit Transaction" : "Debit Transaction"),
                    debit,
                    credit,
                    balance = runningBalance
                });
            }

            // 4. Return ledger rows as JSON
            return Json(ledgerRows);
        }


        [HttpPost]
        public async Task<IActionResult> SendCustomerLedgerEmail(int customerId, string dateRange)
        {
            try
            {
                // 1) Fetch the customer
                var customer = await _context.Customer.FindAsync(customerId);
                if (customer == null)
                {
                    return Json(new { success = false, message = "Customer not found." });
                }

                // 2) Check if there's an email
                if (string.IsNullOrWhiteSpace(customer.Email))
                {
                    return Json(new { success = false, noEmail = true, message = "Selected customer has no email." });
                }

                // 3) Generate ledger data (example)
                //    (You'd adapt from your existing 'GenerateCustomerLedger' logic.)
                //    Let's pretend we already have a list of ledger transactions:
                var ledgerData = await GetLedgerData(customerId, dateRange); // implement your logic

                if (ledgerData == null || !ledgerData.Any())
                {
                    return Json(new { success = false, message = "No ledger data to send." });
                }

                // 4) Build and send the email
                await SendCustomerLedgerEmailAsync(customer, dateRange, ledgerData);

                // 5) Return success
                return Json(new { success = true, message = "Email sent successfully." });
            }
            catch (Exception ex)
            {
                // log ex if needed
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Example: Build a professional HTML email and send the ledger to the customer's email.
        /// </summary>
        private async Task SendCustomerLedgerEmailAsync(Customer customer, string dateRange, List<(string Date, string InvoiceNo, string Description, decimal Debit, decimal Credit, decimal Balance)> ledgerRows)
        {
            // 1. Load default settings for branding
            var defaultSetting = await _defaultSettingService.GetDefaultSettingAsync();

            // 2. Branding / colors
            var headerColor = "#FA896B";
            var primaryTextColor = "#333333";
            var bodyBackgroundColor = "#f8f9fa";

            // 3. Company info
            var companyInfo = new
            {
                Name = (defaultSetting?.CompanyName ?? "DynSof").ToUpper(),
                Address = defaultSetting?.Address ?? "123 Innovation Drive, Tech City",
                Phone = defaultSetting?.CompanyPhone ?? "+1 (555) 123-4567",
                Website = defaultSetting?.DevelopedBy ?? "https://www.mydomain.com",
                Slogan = "Empowering Digital Solutions"
            };

            // 4. Content placeholders
            var emailContent = new
            {
                Subject = "Customer Ledger Report",
                Greeting = $"Hello {customer.Name},",
                Title = "Your Ledger Report",
                Message = @"Below is your ledger statement for the selected date range. 
                            If you have any questions, please contact our support team.",
                FooterNote = "Thank you for being a valued customer.",
                Signature = "Sincerely,",
                SupportTeam = $"{companyInfo.Name} Administration"
            };

            // 5. Create ledger table rows
            var ledgerTableRows = new StringBuilder();
            foreach (var row in ledgerRows)
            {
                ledgerTableRows.Append($@"
                    <tr>
                        <td>{row.Date}</td>
                        <td>{row.InvoiceNo}</td>
                        <td>{row.Description}</td>
                        <td style='color:red;'>{row.Debit:F2}</td>
                        <td style='color:green;'>{row.Credit:F2}</td>
                        <td>{row.Balance:F2}</td>
                    </tr>");
            }

            // 6. Build HTML body
            var htmlBody = $@"
            <!DOCTYPE html>
            <html lang='en'>
            <head>
              <meta charset='UTF-8'>
              <meta name='viewport' content='width=device-width, initial-scale=1.0'>
              <title>{emailContent.Subject}</title>
              <link href='https://fonts.googleapis.com/css2?family=Roboto:wght@400;500;700&display=swap' rel='stylesheet'>
              <style>
                body {{
                  margin: 0;
                  padding: 0;
                  background-color: {bodyBackgroundColor};
                  font-family: 'Roboto', sans-serif;
                  color: {primaryTextColor};
                  font-size: 14px;
                }}
                .container {{
                  max-width: 600px;
                  margin: 40px auto;
                  background-color: #ffffff;
                  border-radius: 8px;
                  overflow: hidden;
                  box-shadow: 0 4px 10px rgba(0, 0, 0, 0.1);
                }}
                .header {{
                  background-color: {headerColor};
                  padding: 20px;
                  text-align: center;
                  color: #ffffff;
                }}
                .header h1 {{
                  margin: 0;
                  font-size: 20px;
                  letter-spacing: 1px;
                  text-transform: uppercase;
                }}
                .header p {{
                  margin: 8px 0 0;
                  font-size: 12px;
                  opacity: 0.9;
                }}
                .content {{
                  padding: 20px;
                }}
                .content h2 {{
                  font-size: 16px;
                  color: {headerColor};
                  margin-bottom: 15px;
                }}
                .content p {{
                  font-size: 12px;
                  line-height: 1.5;
                  margin: 10px 0;
                }}
                .ledger-table {{
                  width: 100%;
                  border-collapse: collapse;
                  margin-top: 20px;
                }}
                .ledger-table th {{
                  background-color: {headerColor};
                  color: #ffffff;
                  padding: 8px;
                  text-align: left;
                  font-size: 12px;
                  text-transform: uppercase;
                }}
                .ledger-table td {{
                  border: 1px solid #ddd;
                  padding: 8px;
                  font-size: 12px;
                }}
                .footer {{
                  background-color: #f1f1f1;
                  padding: 15px;
                  text-align: center;
                  font-size: 10px;
                  color: #555555;
                }}
                .footer a {{
                  color: {headerColor};
                  text-decoration: none;
                  font-weight: bold;
                }}
                .footer a:hover {{
                  text-decoration: underline;
                }}
                @media (max-width: 600px) {{
                  .container {{
                    margin: 20px;
                  }}
                  .content {{
                    padding: 15px;
                  }}
                  .header h1 {{
                    font-size: 18px;
                  }}
                  .header p, .content p {{
                    font-size: 12px;
                  }}
                  .content h2 {{
                    font-size: 14px;
                  }}
                  .footer {{
                    font-size: 10px;
                  }}
                }}
              </style>
            </head>
            <body>
              <div class='container'>
                <div class='header'>
                  <h1>{companyInfo.Name}</h1>
                  <p>{companyInfo.Slogan}</p>
                </div>
                <div class='content'>
                  <p>{emailContent.Greeting}</p>
                  <h2>{emailContent.Title}</h2>
                  <p>{emailContent.Message}</p>
                  {(string.IsNullOrEmpty(dateRange) ? "" : $"<p><strong>Date Range:</strong> {dateRange}</p>")}
                  <table class='ledger-table'>
                    <thead>
                      <tr>
                        <th>Date</th>
                        <th>Invoice #</th>
                        <th>Description</th>
                        <th>Debit</th>
                        <th>Credit</th>
                        <th>Balance</th>
                      </tr>
                    </thead>
                    <tbody>
                      {ledgerTableRows}
                    </tbody>
                  </table>
                  <p>{emailContent.FooterNote}</p>
                  <p>{emailContent.Signature}<br/>{emailContent.SupportTeam}</p>
                </div>
                <div class='footer'>
                  <p>{companyInfo.Address} | {companyInfo.Phone}</p>
                  <p><a href='{companyInfo.Website}'>{companyInfo.Website}</a></p>
                  <p>&copy; {DateTime.Now.Year} {companyInfo.Name}. All rights reserved.</p>
                </div>
              </div>
            </body>
            </html>";

            // 7. Send the email via our IEmailSender
            await _emailSender.SendEmailAsync(customer.Email, emailContent.Subject, htmlBody);
        }

        /// <summary>
        /// Retrieves the ledger data for the specified customer and date range, mirroring the logic from GenerateCustomerLedger.
        /// </summary>
        private async Task<List<(string Date, string InvoiceNo, string Description, decimal Debit, decimal Credit, decimal Balance)>>
            GetLedgerData(int customerId, string dateRange)
        {
            // 1) Parse dateRange: "MM/DD/YYYY - MM/DD/YYYY"
            DateTime? startDate = null;
            DateTime? endDate = null;
            if (!string.IsNullOrEmpty(dateRange))
            {
                var parts = dateRange.Split(" - ");
                if (parts.Length == 2)
                {
                    if (DateTime.TryParse(parts[0], out DateTime s)) startDate = s.Date;
                    if (DateTime.TryParse(parts[1], out DateTime e)) endDate = e.Date;
                }
            }

            // 2) Compute the Opening Balance (transactions before startDate)
            decimal openingBalance = 0;
            if (startDate.HasValue)
            {
                var openingQuery = _context.CustomerAccounts.AsQueryable();

                if (customerId != 0)
                    openingQuery = openingQuery.Where(ca => ca.CustomerId == customerId);

                // All transactions strictly before the start date
                openingQuery = openingQuery.Where(ca => ca.TransactionDate < startDate.Value);

                // Sum credits as +, debits as -
                openingBalance = await openingQuery.SumAsync(ca =>
                    ca.TransactionType.ToUpper() == "CREDIT" ? ca.Amount : -ca.Amount);
            }

            // 3) Load all transactions within [startDate, endDate] (if provided)
            var transactionsQuery = _context.CustomerAccounts
                .Include(ca => ca.Customer)
                .AsQueryable();

            if (customerId != 0)
                transactionsQuery = transactionsQuery.Where(ca => ca.CustomerId == customerId);

            if (startDate.HasValue && endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date >= startDate.Value &&
                    ca.TransactionDate.Date <= endDate.Value);
            }
            else if (startDate.HasValue && !endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date >= startDate.Value);
            }
            else if (!startDate.HasValue && endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(ca =>
                    ca.TransactionDate.Date <= endDate.Value);
            }

            var transactions = await transactionsQuery
                .OrderBy(ca => ca.TransactionDate)
                .ThenBy(ca => ca.Id) // tie-breaker
                .ToListAsync();

            // 4) Build a strongly-typed ledger row list with running balance
            var result = new List<(string Date, string InvoiceNo, string Description, decimal Debit, decimal Credit, decimal Balance)>();

            // Optionally, add an Opening Balance row if we have a date range
            if (startDate.HasValue || endDate.HasValue)
            {
                // Format the "opening balance" date string as in your original code
                var openingDateStr = startDate.HasValue
                    ? startDate.Value.ToString("dd-MM-yyyy")
                    : (endDate.HasValue ? endDate.Value.ToString("dd-MM-yyyy") : "");

                result.Add((
                    Date: openingDateStr,
                    InvoiceNo: "N/A",
                    Description: "Opening Balance",
                    Debit: 0m,
                    Credit: 0m,
                    Balance: openingBalance
                ));
            }

            // 5) Calculate running balance and add each transaction
            decimal runningBalance = openingBalance;
            foreach (var t in transactions)
            {
                bool isCredit = t.TransactionType.ToUpper() == "CREDIT";
                decimal amount = t.Amount;

                decimal debit = isCredit ? 0 : amount;
                decimal credit = isCredit ? amount : 0;
                runningBalance += (isCredit ? amount : -amount);

                result.Add((
                    Date: t.TransactionDate.ToString("dd-MM-yyyy"),
                    InvoiceNo: t.ReferenceNo ?? "N/A",
                    Description: string.IsNullOrWhiteSpace(t.Remarks)
                        ? (isCredit ? "Credit Transaction" : "Debit Transaction")
                        : t.Remarks,
                    Debit: debit,
                    Credit: credit,
                    Balance: runningBalance
                ));
            }

            return result;
        }


        [HttpGet]
        public async Task<IActionResult> GenerateTopSellingCategoryReport(string storeId, string categoryId, string dateRange)
        {
            try
            {
                // 1) Parse the store ID and determine if a filter should be applied.
                int parsedStoreId = 0;
                bool isStoreFilter = int.TryParse(storeId, out parsedStoreId) && parsedStoreId > 0;

                // 2) Parse the category ID and determine if a filter should be applied.
                int parsedCategoryId = 0;
                bool isCategoryFilter = int.TryParse(categoryId, out parsedCategoryId) && parsedCategoryId > 0;

                // 3) Parse the date range in "MM/dd/yyyy - MM/dd/yyyy" format.
                DateTime? startDate = null;
                DateTime? endDate = null;
                if (!string.IsNullOrWhiteSpace(dateRange))
                {
                    var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
                    if (dates.Length == 2)
                    {
                        if (DateTime.TryParseExact(dates[0], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var sDate))
                            startDate = sDate;
                        if (DateTime.TryParseExact(dates[1], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var eDate))
                            endDate = eDate.Date.AddDays(1).AddSeconds(-1); // Include entire day
                    }
                }

                // 4) Prepare the base query for "Sale" stocks.
                var baseQuery = _context.Stocks
                    .Where(s => s.StockType == "Sale")
                    .AsQueryable();

                if (isStoreFilter)
                {
                    baseQuery = baseQuery.Where(s => s.StoreId == parsedStoreId);
                }

                if (isCategoryFilter)
                {
                    // Assumes that the Stock entity has a navigation to Product,
                    // and that Product has a CategoryId property.
                    baseQuery = baseQuery.Where(s => s.Product.CategoryId == parsedCategoryId);
                }

                if (startDate.HasValue && endDate.HasValue)
                {
                    baseQuery = baseQuery.Where(s => s.TransactionDate >= startDate.Value && s.TransactionDate <= endDate.Value);
                }

                // 5) Extract required fields.
                var rawData = await baseQuery
                    .Select(s => new
                    {
                        CategoryId = s.Product.CategoryId,
                        Category = s.Product.Category.CategoryName,
                        Quantity = s.Quantity,
                        TransactionDate = s.TransactionDate
                    })
                    .ToListAsync();

                // 6) Group data by category and aggregate total quantity and last sale date.
                var groupedData = rawData
                    .GroupBy(x => new { x.CategoryId, x.Category })
                    .Select(g => new
                    {
                        g.Key.CategoryId,
                        g.Key.Category,
                        TotalSoldQty = g.Sum(x => x.Quantity),
                        LastSaleDate = g.Max(x => x.TransactionDate)
                    })
                    // Order by total sold quantity descending (using a negative value for consistency)
                    .OrderByDescending(x => -(x.TotalSoldQty))
                    .ToList();

                // 7) Return the aggregated data as JSON.
                return Json(groupedData);
            }
            catch (Exception ex)
            {
                // Return a standardized JSON error
                return BadRequest(new { message = $"Error: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GenerateTopSellingBrandReport(string storeId, string brandId, string dateRange)
        {
            try
            {
                // 1) Parse the store ID and determine if a filter should be applied.
                int parsedStoreId = 0;
                bool isStoreFilter = int.TryParse(storeId, out parsedStoreId) && parsedStoreId > 0;

                // 2) Parse the Brand ID and determine if a filter should be applied.
                int parsedBrandId = 0;
                bool isBrandFilter = int.TryParse(brandId, out parsedBrandId) && parsedBrandId > 0;

                // 3) Parse the date range in "MM/dd/yyyy - MM/dd/yyyy" format.
                DateTime? startDate = null;
                DateTime? endDate = null;
                if (!string.IsNullOrWhiteSpace(dateRange))
                {
                    var dates = dateRange.Split('-', StringSplitOptions.TrimEntries);
                    if (dates.Length == 2)
                    {
                        if (DateTime.TryParseExact(dates[0], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var sDate))
                            startDate = sDate;
                        if (DateTime.TryParseExact(dates[1], "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var eDate))
                            endDate = eDate.Date.AddDays(1).AddSeconds(-1); // Include entire day
                    }
                }

                // 4) Prepare the base query for "Sale" stocks.
                var baseQuery = _context.Stocks
                    .Where(s => s.StockType == "Sale")
                    .AsQueryable();

                if (isStoreFilter)
                {
                    baseQuery = baseQuery.Where(s => s.StoreId == parsedStoreId);
                }

                if (isBrandFilter)
                {
                    // Assumes that the Stock entity has a navigation to Product,
                    // and that Product has a Brand ID property.
                    baseQuery = baseQuery.Where(s => s.Product.BrandId == parsedBrandId);
                }

                if (startDate.HasValue && endDate.HasValue)
                {
                    baseQuery = baseQuery.Where(s => s.TransactionDate >= startDate.Value && s.TransactionDate <= endDate.Value);
                }

                // 5) Extract required fields.
                var rawData = await baseQuery
                    .Select(s => new
                    {
                        BrandId = s.Product.BrandId,
                        Brand = s.Product.Brand.BrandName,
                        Quantity = s.Quantity,
                        TransactionDate = s.TransactionDate
                    })
                    .ToListAsync();

                // 6) Group data by category and aggregate total quantity and last sale date.
                var groupedData = rawData
                    .GroupBy(x => new { x.BrandId, x.Brand })
                    .Select(g => new
                    {
                        g.Key.BrandId,
                        g.Key.Brand,
                        TotalSoldQty = g.Sum(x => x.Quantity),
                        LastSaleDate = g.Max(x => x.TransactionDate)
                    })
                    // Order by total sold quantity descending (using a negative value for consistency)
                    .OrderByDescending(x => -(x.TotalSoldQty))
                    .ToList();

                // 7) Return the aggregated data as JSON.
                return Json(groupedData);
            }
            catch (Exception ex)
            {
                // Return a standardized JSON error
                return BadRequest(new { message = $"Error: {ex.Message}" });
            }
        }

    }
}
