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
    public class PurchaseReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDefaultSettingService _defaultSettingService;
        private readonly IEmailSender _emailSender;
        public PurchaseReportController(IEmailSender emailSender, IDefaultSettingService defaultSettingService, ApplicationDbContext context)
        {
            _emailSender = emailSender;
            _defaultSettingService = defaultSettingService;
            _context = context;
        }

        // GET: /PurchaseReport/Purchase
        // Returns the Purchase Report view
        public IActionResult Purchase()
        {
            return View();
        }
        public IActionResult PurchaseReturn()
        {
            return View();
        }
        public IActionResult SupplierAccount()
        {
            return View();
        }

        public IActionResult PrintSupplierLedger()
        {
            return View();
        }

        // AJAX GET: /PurchaseReport/GeneratePurchaseReport?warehouseId=...&dateRange=MM/DD/YYYY - MM/DD/YYYY
        [HttpGet]
        public async Task<IActionResult> GeneratePurchaseReport(int warehouseId, string dateRange)
        {
            // Parse date range (e.g., "MM/DD/YYYY - MM/DD/YYYY")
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

            // Query PurchaseOrders with related Supplier and Warehouse info
            var query = _context.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.Warehouse)
                .AsQueryable();

            // Filter by warehouse if a specific warehouse is selected (warehouseId > 0)
            if (warehouseId > 0)
                query = query.Where(p => p.WarehouseId == warehouseId);

            // Filter by date range if provided
            if (startDate.HasValue && endDate.HasValue)
                query = query.Where(p => p.OrderDate >= startDate.Value && p.OrderDate <= endDate.Value);

            var purchases = await query.ToListAsync();

            // Prepare a list of summary information for the report table
            var purchaseReportList = purchases.Select(p => new
            {
                p.Id,
                OrderDate = p.OrderDate.ToString("yyyy-MM-dd"),
                SupplierName = p.Supplier != null ? p.Supplier.Name : "N/A",
                WarehouseName = p.Warehouse != null ? p.Warehouse.Name : "N/A",
                p.TotalCost,
                p.PaidAmount,
                p.Balance,
                p.Status,
                p.PaymentStatus,
                p.PaymentType
            }).ToList();

            return Json(purchaseReportList);
        }

        // AJAX GET: /PurchaseReport/GetPurchaseDetails?purchaseId=5
        // Returns detailed information about the selected purchase order for the modal view
        [HttpGet]
        public async Task<IActionResult> GetPurchaseDetails(int purchaseId)
        {
            var purchase = await _context.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.Warehouse)
                .Include(p => p.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(p => p.Id == purchaseId);

            if (purchase == null)
                return NotFound();

            var purchaseDetails = new
            {
                purchase.Id,
                OrderDate = purchase.OrderDate.ToString("yyyy-MM-dd"),
                SupplierName = purchase.Supplier != null ? purchase.Supplier.Name : "N/A",
                WarehouseName = purchase.Warehouse != null ? purchase.Warehouse.Name : "N/A",
                purchase.OrderTax,
                purchase.Discount,
                purchase.ShippingCost,
                purchase.TotalCost,
                purchase.PaidAmount,
                purchase.Balance,
                purchase.Status,
                purchase.PaymentStatus,
                purchase.PaymentType,
                Note = purchase.Note ?? "",
                Items = purchase.OrderDetails.Select(d => new
                {
                    ProductName = d.Product != null ? d.Product.Name : "N/A",
                    d.SerialNo,
                    d.NetUnitCost,
                    d.Quantity,
                    d.Discount,
                    d.Tax,
                    d.Subtotal
                }).ToList()
            };

            return Json(purchaseDetails);
        }


        // AJAX GET: /PurchaseReturnReport/GeneratePurchaseReturnReport?warehouseId=...&dateRange=MM/DD/YYYY - MM/DD/YYYY
        [HttpGet]
        public async Task<IActionResult> GeneratePurchaseReturnReport(int warehouseId, string dateRange)
        {
            // Parse the date range if provided (e.g. "MM/DD/YYYY - MM/DD/YYYY")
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
                        endDate = end.Date.AddDays(1).AddSeconds(-1); // Include the full day
                }
            }

            // Query PurchaseReturn records including Supplier and Warehouse details
            var query = _context.PurchaseReturns
                .Include(pr => pr.Supplier)
                .Include(pr => pr.Warehouse)
                .AsQueryable();

            // Filter by warehouse if a specific warehouse is selected (warehouseId > 0)
            if (warehouseId > 0)
            {
                query = query.Where(pr => pr.WarehouseId == warehouseId);
            }

            // Filter by date range if provided (using ReturnDate)
            if (startDate.HasValue && endDate.HasValue)
            {
                query = query.Where(pr => pr.ReturnDate >= startDate.Value && pr.ReturnDate <= endDate.Value);
            }

            var purchaseReturns = await query.ToListAsync();

            // Prepare a list of summary data for the report table
            var purchaseReturnReportList = purchaseReturns.Select(pr => new
            {
                pr.Id,
                returnDate = pr.ReturnDate.ToString("yyyy-MM-dd"),
                supplierName = pr.Supplier != null ? pr.Supplier.Name : "N/A",
                warehouseName = pr.Warehouse != null ? pr.Warehouse.Name : "N/A",
                pr.TotalCost,
                refundedAmount = pr.RefundedAmount,
                pr.Balance,
                pr.Status,
                pr.PaymentStatus,
                pr.PaymentType
            }).ToList();

            return Json(purchaseReturnReportList);
        }

        // AJAX GET: /PurchaseReturnReport/GetPurchaseReturnDetails?purchaseReturnId=5
        // Returns detailed information about a specific purchase return record.
        [HttpGet]
        public async Task<IActionResult> GetPurchaseReturnDetails(int purchaseReturnId)
        {
            var purchaseReturn = await _context.PurchaseReturns
                .Include(pr => pr.Supplier)
                .Include(pr => pr.Warehouse)
                .Include(pr => pr.ReturnDetails)
                    .ThenInclude(rd => rd.Product)
                .FirstOrDefaultAsync(pr => pr.Id == purchaseReturnId);

            if (purchaseReturn == null)
            {
                return NotFound();
            }

            // Build a detailed data object to return to the frontend
            var purchaseReturnDetails = new
            {
                purchaseReturn.Id,
                returnDate = purchaseReturn.ReturnDate.ToString("yyyy-MM-dd"),
                supplierName = purchaseReturn.Supplier != null ? purchaseReturn.Supplier.Name : "N/A",
                warehouseName = purchaseReturn.Warehouse != null ? purchaseReturn.Warehouse.Name : "N/A",
                purchaseReturn.ReturnTax,
                purchaseReturn.Discount,
                purchaseReturn.ShippingCost,
                purchaseReturn.TotalCost,
                refundedAmount = purchaseReturn.RefundedAmount,
                purchaseReturn.Balance,
                purchaseReturn.Status,
                purchaseReturn.PaymentStatus,
                purchaseReturn.PaymentType,
                note = purchaseReturn.Note ?? "",
                items = purchaseReturn.ReturnDetails.Select(rd => new
                {
                    productName = rd.Product != null ? rd.Product.Name : "N/A",
                    rd.SerialNo,
                    rd.NetUnitCost,
                    rd.Quantity,
                    rd.Discount,
                    rd.Tax,
                    rd.Subtotal
                }).ToList()
            };

            return Json(purchaseReturnDetails);
        }

        [HttpGet]
        public async Task<IActionResult> GenerateSupplierLedger(int supplierId, string dateRange)
        {
            try
            {
                // 1. Parse the date range: "MM/DD/YYYY - MM/DD/YYYY"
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

                // 2. Compute the Opening Balance (sum of all transactions before startDate)
                decimal openingBalance = 0m;
                if (startDate.HasValue)
                {
                    var openingQuery = _context.SupplierAccounts.AsQueryable();
                    if (supplierId != 0)
                        openingQuery = openingQuery.Where(sa => sa.SupplierId == supplierId);

                    openingQuery = openingQuery.Where(sa => sa.TransactionDate < startDate.Value);
                    openingBalance = await openingQuery.SumAsync(sa =>
                        sa.TransactionType.ToUpper() == "CREDIT" ? sa.Amount : -sa.Amount);
                }

                // 3. Load transactions within the specified date range
                var transactionsQuery = _context.SupplierAccounts
                    .Include(sa => sa.Supplier)
                    .Include(sa => sa.Bank) // if you need bank details
                    .AsQueryable();

                if (supplierId != 0)
                    transactionsQuery = transactionsQuery.Where(sa => sa.SupplierId == supplierId);

                if (startDate.HasValue && endDate.HasValue)
                {
                    transactionsQuery = transactionsQuery.Where(sa =>
                        sa.TransactionDate.Date >= startDate.Value &&
                        sa.TransactionDate.Date <= endDate.Value);
                }
                else if (startDate.HasValue && !endDate.HasValue)
                {
                    transactionsQuery = transactionsQuery.Where(sa =>
                        sa.TransactionDate.Date >= startDate.Value);
                }
                else if (!startDate.HasValue && endDate.HasValue)
                {
                    transactionsQuery = transactionsQuery.Where(sa =>
                        sa.TransactionDate.Date <= endDate.Value);
                }

                var transactions = await transactionsQuery
                    .OrderBy(sa => sa.TransactionDate)
                    .ThenBy(sa => sa.Id)
                    .ToListAsync();

                // 4. Build ledger rows with running balance
                var ledgerRows = new List<object>();

                // Add an opening balance row if a date filter is applied
                if (startDate.HasValue || endDate.HasValue)
                {
                    ledgerRows.Add(new
                    {
                        transactionDate = startDate.HasValue
                            ? startDate.Value.ToString("dd-MM-yyyy")
                            : (endDate.HasValue ? endDate.Value.ToString("dd-MM-yyyy") : ""),
                        referenceNo = "N/A",
                        remarks = "Opening Balance",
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
                    decimal debit = isCredit ? 0m : amount;
                    decimal credit = isCredit ? amount : 0m;
                    runningBalance += (isCredit ? amount : -amount);

                    ledgerRows.Add(new
                    {
                        transactionDate = t.TransactionDate.ToString("dd-MM-yyyy"),
                        referenceNo = t.ReferenceNo ?? "N/A",
                        remarks = t.Remarks ?? (isCredit ? "Credit Transaction" : "Debit Transaction"),
                        debit = debit,
                        credit = credit,
                        balance = runningBalance
                    });
                }

                // 5. Return the ledger rows as JSON
                return Json(ledgerRows);
            }
            catch (Exception ex)
            {
                // Optionally log the error here
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SendSupplierLedgerEmail(int supplierId, string dateRange)
        {
            try
            {
                // 1) Fetch the supplier
                var supplier = await _context.Supplier.FindAsync(supplierId);
                if (supplier == null)
                {
                    return Json(new { success = false, message = "Supplier not found." });
                }

                // 2) Check if there's an email
                if (string.IsNullOrWhiteSpace(supplier.Email))
                {
                    return Json(new { success = false, noEmail = true, message = "Selected supplier has no email." });
                }

                // 3) Get the exact same ledger data
                var ledgerData = await GetSupplierLedgerData(supplierId, dateRange);
                if (ledgerData == null || !ledgerData.Any())
                {
                    return Json(new { success = false, message = "No ledger data available to send." });
                }

                // 4) Send the ledger via email
                await SendSupplierLedgerEmailAsync(supplier, dateRange, ledgerData);

                // 5) Return success
                return Json(new { success = true, message = "Email sent successfully." });
            }
            catch (Exception ex)
            {
                // log ex if needed
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<List<(string TransactionDate, string ReferenceNo, string Remarks, decimal Debit, decimal Credit, decimal Balance)>>
        GetSupplierLedgerData(int supplierId, string dateRange)
        {
            // 1) Parse dateRange: "MM/DD/YYYY - MM/DD/YYYY"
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

            // 2) Compute Opening Balance (transactions before startDate)
            decimal openingBalance = 0m;
            if (startDate.HasValue)
            {
                var openingQuery = _context.SupplierAccounts.AsQueryable();
                if (supplierId != 0)
                    openingQuery = openingQuery.Where(sa => sa.SupplierId == supplierId);

                openingQuery = openingQuery.Where(sa => sa.TransactionDate < startDate.Value);

                // Sum "CREDIT" as +, "DEBIT" as -
                openingBalance = await openingQuery.SumAsync(sa =>
                    sa.TransactionType.ToUpper() == "CREDIT" ? sa.Amount : -sa.Amount);
            }

            // 3) Load transactions in the [startDate, endDate] range
            var transactionsQuery = _context.SupplierAccounts
                .Include(sa => sa.Supplier)
                .AsQueryable();

            if (supplierId != 0)
                transactionsQuery = transactionsQuery.Where(sa => sa.SupplierId == supplierId);

            if (startDate.HasValue && endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(sa =>
                    sa.TransactionDate.Date >= startDate.Value &&
                    sa.TransactionDate.Date <= endDate.Value);
            }
            else if (startDate.HasValue && !endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(sa =>
                    sa.TransactionDate.Date >= startDate.Value);
            }
            else if (!startDate.HasValue && endDate.HasValue)
            {
                transactionsQuery = transactionsQuery.Where(sa =>
                    sa.TransactionDate.Date <= endDate.Value);
            }

            var transactions = await transactionsQuery
                .OrderBy(sa => sa.TransactionDate)
                .ThenBy(sa => sa.Id)
                .ToListAsync();

            // 4) Build the ledger rows with running balance
            var ledgerRows = new List<(string, string, string, decimal, decimal, decimal)>();

            // Opening balance row if date filter is used
            if (startDate.HasValue || endDate.HasValue)
            {
                var openingDateStr = startDate.HasValue
                    ? startDate.Value.ToString("dd-MM-yyyy")
                    : endDate.HasValue ? endDate.Value.ToString("dd-MM-yyyy") : "";

                ledgerRows.Add((
                    TransactionDate: openingDateStr,
                    ReferenceNo: "N/A",
                    Remarks: "Opening Balance",
                    Debit: 0m,
                    Credit: 0m,
                    Balance: openingBalance
                ));
            }

            decimal runningBalance = openingBalance;
            foreach (var t in transactions)
            {
                bool isCredit = t.TransactionType.ToUpper() == "CREDIT";
                decimal amount = t.Amount;
                decimal debit = isCredit ? 0 : amount;
                decimal credit = isCredit ? amount : 0;

                runningBalance += (isCredit ? amount : -amount);

                ledgerRows.Add((
                    TransactionDate: t.TransactionDate.ToString("dd-MM-yyyy"),
                    ReferenceNo: t.ReferenceNo ?? "N/A",
                    Remarks: string.IsNullOrWhiteSpace(t.Remarks)
                        ? (isCredit ? "Credit Transaction" : "Debit Transaction")
                        : t.Remarks,
                    Debit: debit,
                    Credit: credit,
                    Balance: runningBalance
                ));
            }

            return ledgerRows;
        }




        /// <summary>
        /// Example method that builds a pro HTML email with the supplier ledger.
        /// </summary>
        private async Task SendSupplierLedgerEmailAsync(
            Supplier supplier,
            string dateRange,
            List<(string TransactionDate, string ReferenceNo, string Remarks, decimal Debit, decimal Credit, decimal Balance)> ledgerRows)
        {
            // 1) Load default settings for branding
            var defaultSetting = await _defaultSettingService.GetDefaultSettingAsync();

            // 2) Branding / colors
            var headerColor = "#FA896B";
            var primaryTextColor = "#333333";
            var bodyBackgroundColor = "#f8f9fa";

            // 3) Company info
            var companyInfo = new
            {
                Name = (defaultSetting?.CompanyName ?? "DynSof").ToUpper(),
                Address = defaultSetting?.Address ?? "123 Innovation Drive, Tech City",
                Phone = defaultSetting?.CompanyPhone ?? "+1 (555) 123-4567",
                Website = defaultSetting?.DevelopedBy ?? "https://www.mydomain.com",
                Slogan = "Empowering Digital Solutions"
            };

            // 4) Email content placeholders
            var emailContent = new
            {
                Subject = "Supplier Ledger Report",
                Greeting = $"Hello {supplier.Name},",
                Title = "Your Ledger Statement",
                Message = "Please find below your supplier ledger for the selected date range. If you have any questions, feel free to contact us.",
                FooterNote = "Thank you for your continued partnership.",
                Signature = "Sincerely,",
                SupportTeam = $"{companyInfo.Name} Administration"
            };

            // 5) Build the ledger table rows as HTML
            var tableRows = new StringBuilder();
            foreach (var row in ledgerRows)
            {
                tableRows.Append($@"
            <tr>
                <td>{row.TransactionDate}</td>
                <td>{row.ReferenceNo}</td>
                <td>{row.Remarks}</td>
                <td style='color:red;'>{row.Debit:F2}</td>
                <td style='color:green;'>{row.Credit:F2}</td>
                <td>{row.Balance:F2}</td>
            </tr>");
            }

            // 6) Construct the complete HTML body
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
          max-width: 1200px;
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
                <th>Order No</th>
                <th>Description</th>
                <th>Debit</th>
                <th>Credit</th>
                <th>Balance</th>
              </tr>
            </thead>
            <tbody>
              {tableRows}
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

            // 7) Finally, send the email
            await _emailSender.SendEmailAsync(supplier.Email, emailContent.Subject, htmlBody);
        }
    }
}
