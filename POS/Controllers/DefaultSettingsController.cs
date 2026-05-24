using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;
using SixLabors.ImageSharp;  // Install ImageSharp via NuGet
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using static System.Net.Mime.MediaTypeNames;
using Image = SixLabors.ImageSharp.Image;

namespace POS.Controllers
{
    public class DefaultSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly string _imageDirectory = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");
        private readonly IDefaultSettingService _defaultSettingService;

        public DefaultSettingsController(ApplicationDbContext context, IDefaultSettingService defaultSettingService)
        {
            _context = context;
            _defaultSettingService = defaultSettingService;
        }

        public async Task<IActionResult> Index()
        {
            var defaultSetting = await _context.DefaultSettings
                .Include(d => d.Customer) // Ensures related Customer data is loaded
                .FirstOrDefaultAsync();

            if (defaultSetting == null)
                return NotFound("Default settings not found.");

            var currencies = await _context.Currency.ToListAsync();

            if (currencies == null || !currencies.Any())
                return NotFound("No currencies found.");

            ViewBag.Currencies = currencies;
            ViewData["DefaultCustomerID"] = defaultSetting.CustomerId;
            ViewData["DefaultCustomerName"] = defaultSetting.Customer?.Name ?? "Default Customer";

            ViewData["DefaultCurrencyID"] = defaultSetting.CurrencyId;
            var defaultCurrencyName = $"{defaultSetting.Currency?.Name} ({defaultSetting.Currency?.Symbol})";
            ViewData["DefaultCurrencyName"] = defaultCurrencyName;


            return View(defaultSetting);

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(DefaultSetting defaultSetting, IFormFile? ProductImage)
        {
            ModelState.Remove("Currency");
            ModelState.Remove("Customer");

            // Validate CurrencyId
            if (!_context.Currency.Any(c => c.Id == defaultSetting.CurrencyId))
            {
                ModelState.AddModelError("CurrencyId", "The selected currency is invalid or does not exist.");
                return View("Index", defaultSetting);
            }

            // Validate CustomerId
            if (!_context.Customer.Any(c => c.Id == defaultSetting.CustomerId))
            {
                ModelState.AddModelError("CustomerId", "The selected customer is invalid or does not exist.");
                return View("Index", defaultSetting);
            }

            if (!ModelState.IsValid)
            {
                ViewData["DefaultCustomerID"] = defaultSetting.CustomerId;
                ViewData["DefaultCustomerName"] = defaultSetting.Customer?.Name ?? "Default Customer";

                ViewData["DefaultCurrencyID"] = defaultSetting.CurrencyId;
                var defaultCurrencyName = $"{defaultSetting.Currency?.Name} ({defaultSetting.Currency?.Symbol})";
                ViewData["DefaultCurrencyName"] = defaultCurrencyName;

                return View("Index", defaultSetting);
            }

            var existingEntity = await _context.DefaultSettings.FirstOrDefaultAsync();
            if (existingEntity != null)
            {
                // Handle image upload and other fields
                if (ProductImage != null)
                {
                    if (ProductImage.Length > 1048576)
                    {
                        ModelState.AddModelError("LogoPath", "File size exceeds 1MB.");
                        return View("Index", defaultSetting);
                    }

                    // Handle Existing Image Deletion
                    if (!string.IsNullOrEmpty(existingEntity.LogoPath))
                    {
                        var existingFilePath = Path.Combine(_imageDirectory, existingEntity.LogoPath);
                        if (System.IO.File.Exists(existingFilePath))
                        {
                            System.IO.File.Delete(existingFilePath);
                        }
                    }

                    var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(ProductImage.FileName)}";
                    var filePath = Path.Combine(_imageDirectory, uniqueFileName);

                    if (!Directory.Exists(_imageDirectory)) Directory.CreateDirectory(_imageDirectory);

                    using (var image = Image.Load(ProductImage.OpenReadStream()))
                    {
                        using (var background = new Image<Rgba32>(image.Width, image.Height, Color.White))
                        {
                            background.Mutate(ctx => ctx.DrawImage(image, 1));
                            background.Mutate(x => x.Resize(500, 500));
                            await background.SaveAsJpegAsync(filePath);
                        }
                    }

                    existingEntity.LogoPath = Path.Combine("~/images/products", uniqueFileName);
                }
                else
                {
                    existingEntity.LogoPath = defaultSetting.LogoPath ?? Request.Form["ExistingLogoPath"];
                }

                // Update other properties
                UpdateDefaultSettingProperties(existingEntity, defaultSetting);
                _context.Update(existingEntity);

                TempData["success"] = "Default Setting Updated Successfully!";
            }

            await _context.SaveChangesAsync();

            await _defaultSettingService.RefreshDefaultSettingCacheAsync();

            return RedirectToAction(nameof(Index));
        }

        private void UpdateDefaultSettingProperties(DefaultSetting existing, DefaultSetting updated)
        {
            // Validate CurrencyId
            if (!_context.Currency.Any(c => c.Id == updated.CurrencyId))
            {
                throw new Exception("The selected currency does not exist in the database.");
            }

            // Validate CustomerId (if necessary)
            if (!_context.Customer.Any(c => c.Id == updated.CustomerId))
            {
                throw new Exception("The selected customer does not exist in the database.");
            }

            existing.CurrencyId = updated.CurrencyId;
            existing.IsCurrencyIconRightSide = updated.IsCurrencyIconRightSide;
            existing.CompanyName = updated.CompanyName;
            existing.DefaultEmail = updated.DefaultEmail;
            existing.CompanyPhone = updated.CompanyPhone;
            existing.SecondaryPhone = updated.SecondaryPhone;
            existing.AlternatePhone = updated.AlternatePhone;
            existing.Footer = updated.Footer;
            existing.DevelopedBy = updated.DevelopedBy;
            existing.CustomerId = updated.CustomerId;
            existing.Country = updated.Country;
            existing.State = updated.State;
            existing.City = updated.City;
            existing.PostalCode = updated.PostalCode;
            existing.Address = updated.Address;
            existing.DateFormat = updated.DateFormat;
            existing.UpdatedDateTime = DateTime.Now;
        }


        [HttpGet]
        [Route("api/currency")]
        public IActionResult GetCustomers(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<Currency> query = _context.Currency;

            if (top && string.IsNullOrEmpty(q))
            {
                query = query.Where(c => c.Name.Contains(q))
                             .OrderByDescending(c => c.AddedDateTime)
                             .Take(5);
            }
            else
            {
                // Standard search with pagination
                query = query.Where(c => c.Name.Contains(q))
                             .OrderBy(c => c.Name)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var customers = query
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name,
                    symbol = c.Symbol 
                })
                .ToList();


            return Ok(new
            {
                items = customers,
                hasMore = !top && customers.Count == pageSize
            });
        }
    }
}
