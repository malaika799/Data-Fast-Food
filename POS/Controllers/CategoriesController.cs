using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Categories
        public IActionResult Index()
        {
            return View();
        }

        // GET: Categories/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Category()); // Create new category
            }

            var category = await _context.Category.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            return View(category); 
        }

        [HttpPost]
        public async Task<IActionResult> Upsert(Category category)
        {
            // Check if category already exists
            var existingCategory = await _context.Category
                .FirstOrDefaultAsync(c => c.CategoryName == category.CategoryName && c.Id != category.Id);

            if (existingCategory != null)
            {
                TempData["warning"] = "Category with this name already exists.";
                return View(category);
            }

            if (ModelState.IsValid)
            {
                if (category.Id == 0) // Create new category
                {
                    category.AddedDateTime = DateTime.Now; // Set Added Date Time
                    _context.Add(category);
                    TempData["success"] = "Category Created Successfully!";
                }
                else // Edit existing category
                {
                    var existingEntity = await _context.Category.FindAsync(category.Id);
                    if (existingEntity != null)
                    {
                        // Preserve AddedDateTime and update the UpdatedDateTime
                        existingEntity.CategoryName = category.CategoryName;
                        existingEntity.Count = category.Count;
                        existingEntity.UpdatedDateTime = DateTime.Now; // Update Updated Date Time

                        _context.Update(existingEntity);
                        TempData["success"] = "Category Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }
       
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (_context.Category == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Category' is null.");
            }

            // Check if the city has any associated product
            var count = await _context.Products.CountAsync(o => o.CategoryId == id);
            if (count > 0)
            {
                // Return a response indicating that the Category cannot be deleted
                return Json(new { success = false, message = "Category cannot be deleted because it has associated Products." });
            }

            var category = await _context.Category.FindAsync(id);
            if (category != null)
            {
                _context.Category.Remove(category);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });  
        }

        [HttpPost]
        public async Task<IActionResult> GetCategoryList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Category
                .AsNoTracking()
                .Where(u => string.IsNullOrEmpty(searchValue) || u.CategoryName.Contains(searchValue))
                .OrderByDescending(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.CategoryName,
                    u.AddedDateTime,
                    Count = _context.Products.Count(o => o.CategoryId == u.Id) // Ensure 0 for cities without offices
                });

            int totalRecords = await query.CountAsync();
            var productList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,   // Total records before filtering
                recordsFiltered = totalRecords, // Total records after filtering
                data = productList
            });
        }

    }
}
