using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class BrandsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BrandsController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }
        // GET: Brands/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Brand()); // Create new brand
            }

            var brand = await _context.Brand.FindAsync(id);
            if (brand == null)
            {
                return NotFound();
            }
            return View(brand);
        }

        [HttpPost]
        public async Task<IActionResult> Upsert(Brand brand)
        {
            // Check if brand name already exists
            var existingBrand = await _context.Brand
                .FirstOrDefaultAsync(b => b.BrandName == brand.BrandName && b.Id != brand.Id);

            if (existingBrand != null)
            {
                TempData["warning"] = "Brand with this name already exists.";
                return View(brand);
            }

            if (ModelState.IsValid)
            {
                if (brand.Id == 0) // Create new brand
                {
                    brand.AddedDateTime = DateTime.Now; // Set Added Date Time
                    _context.Add(brand);
                    TempData["success"] = "Brand Created Successfully!";
                }
                else // Edit existing brand
                {
                    var existingEntity = await _context.Brand.FindAsync(brand.Id);
                    if (existingEntity != null)
                    {
                        // Preserve AddedDateTime and update the UpdatedDateTime
                        existingEntity.BrandName = brand.BrandName;
                        existingEntity.Count = brand.Count;
                        existingEntity.UpdatedDateTime = DateTime.Now; // Update Updated Date Time

                        _context.Update(existingEntity);
                        TempData["success"] = "Brand Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(brand);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (_context.Brand == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Brand' is null.");
            }

            // Check if the brand has any associated product
            var count = await _context.Products.CountAsync(o => o.BrandId == id);
            if (count > 0)
            {
                return Json(new { success = false, message = "Brand cannot be deleted because it has associated Products." });
            }

            var Brand = await _context.Brand.FindAsync(id);
            if (Brand != null)
            {
                _context.Brand.Remove(Brand);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> GetBrandList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            // Precompute product counts
            var productCounts = await _context.Products
                .AsNoTracking()
                .GroupBy(p => p.BrandId)
                .Select(g => new { BrandId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.BrandId, g => g.Count);

            var query = _context.Brand
                .AsNoTracking()
                .Where(u => string.IsNullOrEmpty(searchValue) || u.BrandName.Contains(searchValue))
                .OrderByDescending(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.BrandName,
                    u.AddedDateTime,
                    Count = productCounts.ContainsKey(u.Id) ? productCounts[u.Id] : 0
                });

            int totalRecords = await _context.Brand.CountAsync(u => string.IsNullOrEmpty(searchValue) || u.BrandName.Contains(searchValue));
            var brandList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = brandList
            });
        }


    }
}
