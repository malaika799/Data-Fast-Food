using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using Newtonsoft.Json;
using System.Net.Mail;
using System.Net;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Identity.UI.Services;
using POS.Services;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;

namespace POS.Controllers
{
    public class QuotationController : Controller
    {
        private readonly IDefaultSettingService _defaultSettingService;
        private readonly IEmailSender _emailSender;
        private readonly ApplicationDbContext _context;
        private readonly IDataProtectionProvider _dataProtectionProvider;

        public QuotationController(
            ApplicationDbContext context,
            IDefaultSettingService defaultSettingService,
            IEmailSender emailSender,
            IDataProtectionProvider dataProtectionProvider)
        {
            _context = context;
            _defaultSettingService = defaultSettingService;
            _emailSender = emailSender;
            _dataProtectionProvider = dataProtectionProvider;
        }

        // GET: Quotation/Index
        public IActionResult Index()
        {
            return View();
        }

        [AllowAnonymous]
        public IActionResult Print(string encryptedId)
        {
            if (string.IsNullOrEmpty(encryptedId))
            {
                return BadRequest("Invalid quotation identifier.");
            }

            int id;
            try
            {
                // Use the same purpose string to create a protector.
                var protector = _dataProtectionProvider.CreateProtector("QuotationIdProtector");
                id = int.Parse(protector.Unprotect(encryptedId));
            }
            catch
            {
                return BadRequest("Invalid quotation identifier.");
            }

            var quotation = _context.Quotations
                .Include(d => d.QuotationDetails)
                .Include(d => d.Customer)
                .Include(d => d.BankAccount)
                .Include(d => d.Store)
                .FirstOrDefault(d => d.Id == id);

            if (quotation == null)
            {
                return NotFound();
            }

            return View(quotation);
        }

        // GET: Quotation/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                // Creating new Quotation
                return View(new Quotation());
            }

            // Fetch existing Quotation and include QuotationDetails
            var quotation = await _context.Quotations
                .Include(q => q.QuotationDetails)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quotation == null)
            {
                return NotFound();
            }

            // Pass the currently selected IDs (for showing the dropdown selections)
            ViewData["SelectedCustomerId"] = quotation.CustomerId;
            ViewData["SelectedStoreId"] = quotation.StoreId;
            ViewData["SelectedBankAccountId"] = quotation.BankAccountId;

            // Prepare QuotationDetails to JSON for the client side
            var quotationDetailsViewModel = quotation.QuotationDetails.Select(detail => new
            {
                ProductName = detail.ProductName,
                SerialNo = detail.SerialNo,
                NetUnitPrice = detail.NetUnitPrice,
                Quantity = detail.Quantity,
                LineDiscount = detail.LineDiscount,   // <--- changed
                Tax = detail.Tax,
                Subtotal = detail.Subtotal
            }).ToList();

            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(quotationDetailsViewModel);

            return View(quotation);
        }

        // POST: Quotation/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Quotation quotation, string OrderDetailsJson)
        {
            // Remove navigation properties from validation
            ModelState.Remove("Customer");
            ModelState.Remove("Store");
            ModelState.Remove("QuotationDetails");
            ModelState.Remove("BankAccount");

            // Deserialize QuotationDetails from JSON
            var quotationDetails = string.IsNullOrEmpty(OrderDetailsJson)
                ? new List<QuotationDetail>()
                : JsonConvert.DeserializeObject<List<QuotationDetail>>(OrderDetailsJson) ?? new List<QuotationDetail>();

            // Filter out any invalid row
            quotationDetails = quotationDetails
                .Where(d => !string.IsNullOrEmpty(d.ProductName) && d.NetUnitPrice >= 0 && d.Quantity > 0)
                .ToList();

            if (ModelState.IsValid)
            {
                // If creating a new Quotation
                if (quotation.Id == 0)
                {
                    _context.Quotations.Add(quotation);
                    await _context.SaveChangesAsync();

                    // Now associate the newly created Quotation with its details
                    foreach (var detail in quotationDetails)
                    {
                        detail.QuotationId = quotation.Id;
                    }
                    _context.QuotationDetails.AddRange(quotationDetails);

                    TempData["success"] = "Quotation created successfully!";
                }
                else
                {
                    // Editing an existing Quotation
                    var existingQuotation = await _context.Quotations
                        .Include(q => q.QuotationDetails)
                        .FirstOrDefaultAsync(q => q.Id == quotation.Id);

                    if (existingQuotation == null)
                    {
                        return NotFound();
                    }

                    // Update main Quotation fields
                    _context.Entry(existingQuotation).CurrentValues.SetValues(quotation);

                    // Remove old details, then add the new list
                    _context.QuotationDetails.RemoveRange(existingQuotation.QuotationDetails);

                    foreach (var detail in quotationDetails)
                    {
                        detail.QuotationId = quotation.Id;
                    }
                    _context.QuotationDetails.AddRange(quotationDetails);

                    TempData["success"] = "Quotation updated successfully!";
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // If we get here, ModelState is not valid -> reload the same form
            ViewData["SelectedCustomerId"] = quotation.CustomerId;
            ViewData["SelectedStoreId"] = quotation.StoreId;
            ViewData["SelectedBankAccountId"] = quotation.BankAccountId;

            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(quotationDetails);
            quotation.QuotationDetails = quotationDetails;

            TempData["error"] = "Failed to save the Quotation. Please review the errors.";
            return View(quotation);
        }

        // DataTables AJAX for listing Quotations
        [HttpPost]
        public async Task<IActionResult> GetQuotationList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            var protector = _dataProtectionProvider.CreateProtector("QuotationIdProtector");

            // Query
            var query = _context.Quotations
                .AsNoTracking()
                .Include(q => q.Customer)
                .Include(q => q.Store)
                .Where(q => string.IsNullOrEmpty(searchValue)
                            || q.Customer.Name.Contains(searchValue)
                            || q.Store.StoreName.Contains(searchValue))
                .OrderByDescending(q => q.Id)
                .Select(q => new
                {
                    q.Id,
                    EncryptedId = protector.Protect(q.Id.ToString()),
                    StoreName = q.Store.StoreName,
                    CustomerName = q.Customer.Name,
                    q.TotalCost,
                    q.QuotationStatus,
                    q.QuotationDate
                });

            int totalRecords = await _context.Quotations.CountAsync();
            int filteredRecords = await query.CountAsync();

            var quotations = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = quotations
            });
        }

        // Select2 AJAX for dropdown data
        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "customer":
                    result = await _context.Customer
                        .Where(c => c.Name.Contains(searchTerm) || c.PhoneNumber.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = $"{c.Name} - {c.PhoneNumber}" })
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
                    result = await _context.Products
                        .Where(p => p.Name.Contains(searchTerm))
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
                        .ToListAsync();
                    break;
                case "bankaccount":
                    result = await _context.BankAccounts
                        .Where(p => p.Name.Contains(searchTerm)
                                    || p.AccountNumber.Contains(searchTerm)
                                    || p.AccountHolderName.Contains(searchTerm))
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = $"{p.Name} - {p.AccountNumber}" })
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
                case "products":
                    item = await _context.Products
                        .Where(p => p.ProductId == id)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
                        .FirstOrDefaultAsync();
                    break;
                case "bankaccount":
                    item = await _context.BankAccounts
                        .Where(p => p.Id == id)
                        .Select(p => new { id = p.Id, text = $"{p.Name} - {p.AccountNumber}" })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        // POST: Quotation/Delete
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (_context.Quotations == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Quotations' is null.");
            }

            var quotation = await _context.Quotations.FindAsync(id);
            if (quotation != null)
            {
                _context.Quotations.Remove(quotation);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        // POST: Quotation/SendQuotationEmail?id=5
        [HttpPost]
        public async Task<IActionResult> SendQuotationEmail(int id)
        {
            try
            {
                var quotation = await _context.Quotations
                    .Include(q => q.Customer)
                    .Include(q => q.QuotationDetails)
                    .Include(q => q.BankAccount)
                    .Include(q => q.Store)
                    .FirstOrDefaultAsync(q => q.Id == id);

                if (quotation == null)
                    return Json(new { success = false, message = "Quotation not found." });

                if (quotation.Customer == null || string.IsNullOrWhiteSpace(quotation.Customer.Email))
                    return Json(new { success = false, message = "The customer has no valid email address." });

                await SendQuotationEmailAsync(quotation);

                return Json(new { success = true, message = "Quotation emailed successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task SendQuotationEmailAsync(Quotation quotation)
        {
            // 1. Load default settings for branding
            var defaultSetting = await _defaultSettingService.GetDefaultSettingAsync();
            var protector = _dataProtectionProvider.CreateProtector("QuotationIdProtector");
            var encryptedId = protector.Protect(quotation.Id.ToString());
            var printUrl = $"{Request.Scheme}://{Request.Host}/Quotation/Print?encryptedId={Uri.EscapeDataString(encryptedId)}";

            // 2. Branding / colors
            var headerColor = "#FA896B";
            var primaryTextColor = "#333333";
            var bodyBackgroundColor = "#f8f9fa";

            var companyInfo = new
            {
                Name = (defaultSetting?.CompanyName ?? "DYN-SOF").ToUpper(),
                Address = defaultSetting?.Address ?? "123 Innovation Drive, Tech City",
                Phone = defaultSetting?.CompanyPhone ?? "+1 (555) 123-4567",
                Website = defaultSetting?.DevelopedBy ?? "https://www.example.com",
                Slogan = "Empowering Digital Solutions",
                CurrencySymbol = defaultSetting?.Currency?.Symbol ?? "$"
            };

            var emailContent = new
            {
                Subject = $"Quotation #{quotation.Id}",
                Greeting = $"Hello {quotation.Customer?.Name},",
                Title = "Your Quotation",
                Message = "Thank you for your interest in our products/services. Below is a summary of your quotation. If you have any questions, please contact us.",
                FooterNote = "We appreciate your business.",
                Signature = "Sincerely,",
                SupportTeam = $"{companyInfo.Name} Administration"
            };

            // 5. Build the HTML table for QuotationDetails
            var detailRows = new StringBuilder();
            var index = 1;
            foreach (var detail in quotation.QuotationDetails)
            {
                detailRows.Append($@"
                    <tr>
                        <td style='border:1px solid #ddd;padding:8px;text-align:center;'>{index++}</td>
                        <td style='border:1px solid #ddd;padding:8px;'>{detail.ProductName}</td>
                        <td style='border:1px solid #ddd;padding:8px;text-align:center;'>{detail.Quantity}</td>
                        <td style='border:1px solid #ddd;padding:8px;text-align:right;'>
                            {companyInfo.CurrencySymbol} {detail.NetUnitPrice.ToString("N2")}
                        </td>
                        <td style='border:1px solid #ddd;padding:8px;text-align:right;'>
                            {companyInfo.CurrencySymbol} {detail.Subtotal.ToString("N2")}
                        </td>
                    </tr>");
            }

            // Summaries
            var subtotal = quotation.QuotationDetails.Sum(x => x.Subtotal);
            var tax = quotation.OrderTax;
            var shipping = quotation.ShippingCost;
            var total = quotation.TotalCost;

            // 7. Construct the HTML body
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
                  max-width: 700px;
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
                .quotation-table {{
                  width: 100%;
                  border-collapse: collapse;
                  margin-top: 20px;
                }}
                .quotation-table th {{
                  background-color: {headerColor};
                  color: #ffffff;
                  padding: 8px;
                  text-align: left;
                  font-size: 12px;
                  text-transform: uppercase;
                }}
                .quotation-table td {{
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

                  <p style='font-size:12px;margin:10px 0;'>
                    <strong>Quotation ID:</strong> #{quotation.Id}<br/>
                    <strong>Date:</strong> {quotation.QuotationDate:MM/dd/yyyy}<br/>
                    {(quotation.ExpirationDate.HasValue ? $"<strong>Expiration Date:</strong> {quotation.ExpirationDate:MM/dd/yyyy}<br/>" : "")}
                  </p>

                  <table class='quotation-table'>
                    <thead>
                      <tr>
                        <th style='width:40px;text-align:center;'>#</th>
                        <th>Product</th>
                        <th style='width:80px;text-align:center;'>Qty</th>
                        <th style='width:100px;text-align:right;'>Unit Price</th>
                        <th style='width:100px;text-align:right;'>Subtotal</th>
                      </tr>
                    </thead>
                    <tbody>
                      {detailRows}
                    </tbody>
                  </table>

                  <table style='margin-top:10px;width:100%;border-collapse:collapse;font-size:12px;'>
                    <tr>
                      <td style='text-align:right;padding:5px;'>Subtotal:</td>
                      <td style='text-align:right;padding:5px;font-weight:bold;'>
                        {companyInfo.CurrencySymbol} {subtotal.ToString("N2")}
                      </td>
                    </tr>
                    <tr>
                      <td style='text-align:right;padding:5px;'>Tax (%):</td>
                      <td style='text-align:right;padding:5px;'>
                        {tax.ToString("N2")}%
                      </td>
                    </tr>
                    <tr>
                      <td style='text-align:right;padding:5px;'>Shipping:</td>
                      <td style='text-align:right;padding:5px;'>
                        {companyInfo.CurrencySymbol} {shipping.ToString("N2")}
                      </td>
                    </tr>
                    <tr>
                      <td style='text-align:right;padding:5px;'>Total:</td>
                      <td style='text-align:right;padding:5px;font-weight:bold;'>
                        {companyInfo.CurrencySymbol} {total.ToString("N2")}
                      </td>
                    </tr>
                  </table>

                  {(string.IsNullOrWhiteSpace(quotation.Note) ? "" : $@"
                    <div style='margin-top:10px;padding:10px;border:1px solid {headerColor};border-radius:5px;background-color:#eef7ff;font-size:12px;'>
                      <strong>Note:</strong> {quotation.Note}
                    </div>
                  ")}

                  <p style='margin-top:20px;'>{emailContent.FooterNote}</p>
                  <p>{emailContent.Signature}<br/>{emailContent.SupportTeam}</p>

                  <p style='text-align:center; margin-top:20px;'>
                    <a href='{printUrl}' target='_blank' style='display:inline-block; background-color:{headerColor}; color:#ffffff; padding:10px 20px; text-decoration:none; border-radius:5px; font-size:14px;'>
                      Print Quotation
                    </a>
                  </p>

                </div>
                <div class='footer'>
                  <p>{companyInfo.Address} | {companyInfo.Phone}</p>
                  <p><a href='{companyInfo.Website}'>{companyInfo.Website}</a></p>
                  <p>&copy; {DateTime.Now.Year} {companyInfo.Name}. All rights reserved.</p>
                </div>
              </div>
            </body>
            </html>";

            // 8. Send the email
            await _emailSender.SendEmailAsync(
                quotation.Customer.Email,
                emailContent.Subject,
                htmlBody
            );
        }
    }
}
