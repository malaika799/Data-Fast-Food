using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using System.Globalization;
using System.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace POS.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _hostEnvironment;

        public ProductsController(ApplicationDbContext db, IWebHostEnvironment hostEnvironment)
        {
            _db = db;
            _hostEnvironment = hostEnvironment;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult StockAlert()
        {
            return View();
        }

        public IActionResult ImportProducts()
        {
            return View();
        }

        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Products { Code = GenerateRandomProductCode() }); // For creating a new product
            }

            var product = await _db.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            // Ensure these values are set correctly for dropdowns
            ViewData["SelectedCategoryId"] = product.CategoryId;
            ViewData["SelectedBrandId"] = product.BrandId;
            ViewData["SelectedUnitId"] = product.UnitId;

            return View(product);
        }

        // Detail Product Page
        public async Task<IActionResult> Detail(int id)
        {
            var product = await _db.Products
                                   .Include(c => c.Category)
                                   .Include(b => b.Brand)
                                   .Include(u => u.Unit)
                                   .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }


        private string GenerateRandomProductCode()
        {
            // Generate a random code consisting of 6 alphanumeric characters
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 6)
                                        .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        [HttpPost]
        public async Task<IActionResult> Upsert(Products product, IFormFile? ProductImage)
        {
            ModelState.Remove("Category");
            ModelState.Remove("Brand");
            ModelState.Remove("Unit");

            if (ModelState.IsValid)
            {

                // Check if the product name already exists (case-insensitive) in the database
                var existingProduct = await _db.Products
                    .Where(p => p.Name.ToLower() == product.Name.ToLower() && p.ProductId != product.ProductId)
                    .FirstOrDefaultAsync();

                if (existingProduct != null)
                {
                    // Display warning alert using Toastr if product name already exists
                    TempData["warning"] = "Product name already exists!";
                    return View(product);
                }

                string wwwRootPath = _hostEnvironment.WebRootPath;
                string defaultImagePath = "/images/products/default.jpg";

                if (ProductImage != null)
                {
                    // Generate unique file name for the new image
                    string fileName = Path.GetFileNameWithoutExtension(ProductImage.FileName);
                    string extension = Path.GetExtension(ProductImage.FileName);
                    string newFileName = fileName + "_" + System.Guid.NewGuid() + extension;
                    string path = Path.Combine(wwwRootPath + "/images/products/", newFileName);

                    // Delete existing image if any and if it's not the default image
                    if (!string.IsNullOrEmpty(product.ImageUrl) && product.ImageUrl != defaultImagePath)
                    {
                        string oldImagePath = Path.Combine(wwwRootPath, product.ImageUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }

                    // Save the new image to the server
                    using (var fileStream = new FileStream(path, FileMode.Create))
                    {
                        await ProductImage.CopyToAsync(fileStream);
                    }

                    product.ImageUrl = "/images/products/" + newFileName;
                }
                else if (product.ProductId == 0)
                {
                    // Set default image for new products if no image is provided
                    product.ImageUrl = defaultImagePath;
                }

                if (product.ProductId == 0)
                {
                    // Create new product
                    product.AddedDateTime = DateTime.Now; // Set the AddedDateTime for new products
                    _db.Products.Add(product);
                    TempData["success"] = "Product Created Successfully!";
                }
                else
                {
                    // Retrieve the existing product to preserve the AddedDateTime
                    var productFromDb = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == product.ProductId);
                    if (productFromDb != null)
                    {
                        // Preserve the original AddedDateTime and update the UpdatedDateTime
                        product.AddedDateTime = productFromDb.AddedDateTime;
                        product.UpdatedDateTime = DateTime.Now;
                        _db.Products.Update(product);
                        TempData["success"] = "Product Updated Successfully!";
                    }
                }

                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // Fetch distinct categories, brands, and units from the database
            ViewData["SelectedCategoryId"] = product.CategoryId;
            ViewData["SelectedBrandId"] = product.BrandId;
            ViewData["SelectedUnitId"] = product.UnitId;

            return View(product);
        }

        // New Delete Action Method
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null)
            {
                return Json(new { success = false, message = "Error while deleting. Product not found." });
            }

            string wwwRootPath = _hostEnvironment.WebRootPath;

            // Delete associated images from the server (skip deleting default image)
            if (!string.IsNullOrEmpty(product.ImageUrl) && !product.ImageUrl.Contains("default.jpg"))
            {
                var imagePath = Path.Combine(wwwRootPath, product.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            // Remove the product from the database
            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
            return Json(new { success = true, message = "Product deleted successfully." });
        }

        [HttpPost]
        public IActionResult DeleteImage(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || imageUrl.Contains("default.jpg"))
            {
                return Json(new { success = false, message = "Default image cannot be deleted." });
            }

            string wwwRootPath = _hostEnvironment.WebRootPath;
            string fullImagePath = Path.Combine(wwwRootPath, imageUrl.TrimStart('/'));

            if (System.IO.File.Exists(fullImagePath))
            {
                System.IO.File.Delete(fullImagePath);
                return Json(new { success = true, message = "Image deleted successfully." });
            }
            else
            {
                return Json(new { success = false, message = "Image not found." });
            }
        }


        // This action will handle DataTables AJAX request for fetching product list
        [HttpPost]
        public async Task<IActionResult> GetProductList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _db.Products
                .AsNoTracking()
                .Where(p => string.IsNullOrEmpty(searchValue) ||
                            p.Name.Contains(searchValue) ||
                            p.Code.Contains(searchValue) ||
                            p.Category.CategoryName.Contains(searchValue) ||
                            p.Brand.BrandName.Contains(searchValue))
                .OrderByDescending(p => p.Name) // Order by Name for consistency
                .Select(p => new
                {
                    p.ProductId,
                    p.ImageUrl,
                    p.Name,
                    p.Code,
                    p.Category.CategoryName,
                    p.Brand.BrandName,
                    p.ProductCost,
                    p.ProductPrice,
                    p.Unit.UnitName,
                    p.AddedDateTime,
                    // Calculate total available quantity from the Stock table
                    AvailableQuantity = _db.Stocks
                    .Where(s => s.ProductId == p.ProductId && s.StockType != "Transfer")
                    .Sum(s => (decimal?)s.Quantity) ?? 0
                });

            // Get total count
            int totalRecords = await _db.Products.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Paginate results
            var productList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = productList
            });
        }

        [HttpPost]
        public async Task<IActionResult> GetLowStockList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _db.Products
                       .Include(c => c.Category)
                       .Include(b => b.Brand)
                       .Include(u => u.Unit)
                       .AsQueryable();

            query = query.Where(p => p.AvailableQuantity < p.QuantityAlert);

            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(p => p.Name.Contains(searchValue) ||
                                         p.Code.Contains(searchValue) ||
                                         p.Category.CategoryName.Contains(searchValue) ||
                                         p.Brand.BrandName.Contains(searchValue));
            }

            query = query.OrderByDescending(p => p.AddedDateTime);

            int totalRecords = await query.CountAsync();

            var productList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = productList
            });
        }


        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "category":
                    result = await _db.Category
                        .Where(c => string.IsNullOrEmpty(searchTerm) || c.CategoryName.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(c => c.CategoryName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.CategoryName })
                        .ToListAsync();
                    break;
                case "brand":
                    result = await _db.Brand
                        .Where(p => string.IsNullOrEmpty(searchTerm) || p.BrandName.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(p => p.BrandName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = p.BrandName })
                        .ToListAsync();
                    break;
                case "unit":
                    result = await _db.Unit
                        .Where(p => string.IsNullOrEmpty(searchTerm) || p.UnitName.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(p => p.UnitName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = p.UnitName })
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
                case "category":
                    item = await _db.Category
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.CategoryName })
                        .FirstOrDefaultAsync();
                    break;
                case "brand":
                    item = await _db.Brand
                        .Where(p => p.Id == id)
                        .Select(p => new { id = p.Id, text = p.BrandName })
                        .FirstOrDefaultAsync();
                    break;
                case "unit":
                    item = await _db.Unit
                        .Where(p => p.Id == id)
                        .Select(p => new { id = p.Id, text = p.UnitName })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        // POST: Import CSV File
        [HttpPost]
        public IActionResult ImportCSV(ImportProductViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please upload a valid CSV file.";
                return RedirectToAction("ImportCSV");
            }

            try
            {
                using (var reader = new StreamReader(model.CsvFile.OpenReadStream()))
                {
                    var products = new List<Products>();
                    var lineNumber = 0;

                    while (!reader.EndOfStream)
                    {
                        var line = reader.ReadLine();
                        lineNumber++;

                        // Skip header row
                        if (lineNumber == 1) continue;

                        var values = line.Split(',');

                        if (values.Length < 8)
                        {
                            TempData["Error"] = $"Error parsing CSV at line {lineNumber}. Ensure all required columns are present.";
                            return RedirectToAction("ImportCSV");
                        }

                        var product = new Products
                        {
                            Name = values[0],
                            Code = values[1],
                            CategoryId = int.Parse(values[2]),
                            BrandId = int.Parse(values[3]),
                            UnitId = int.Parse(values[4]),
                            ProductCost = decimal.Parse(values[5], CultureInfo.InvariantCulture),
                            ProductPrice = decimal.Parse(values[6], CultureInfo.InvariantCulture),
                            QuantityAlert = decimal.Parse(values[7], CultureInfo.InvariantCulture),

                            // Default values for other fields
                            SubCategory = "Default SubCategory",
                            ImageUrl = "/images/products/default.jpg",
                            TaxType = "Exclusive",
                            TaxValue = 0,
                            AvailableQuantity = 0,
                            AddedDateTime = DateTime.Now
                        };

                        products.Add(product);
                    }

                    if (products.Count > 0)
                    {
                        _db.Products.AddRange(products);
                        _db.SaveChanges();
                        TempData["Success"] = "Products imported successfully!";
                    }
                    else
                    {
                        TempData["Error"] = "No products to import.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred while processing the file: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        public IActionResult DownloadCSVFormat()
        {
            var csvFormat = "Product Name,Code,CategoryId,BrandId,UnitId,Cost,Price,Quantity Alert\n";
            var byteArray = System.Text.Encoding.UTF8.GetBytes(csvFormat);
            var stream = new MemoryStream(byteArray);

            return File(stream, "text/csv", "CSV_Template.csv");
        }
    }
}
