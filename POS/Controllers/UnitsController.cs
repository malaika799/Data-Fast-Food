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
    public class UnitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UnitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Units
        public IActionResult Index()
        {
            return View();
        }

        // GET: Units/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Unit()); // Return empty model for create
            }

            var unit = await _context.Unit.FindAsync(id);
            if (unit == null)
            {
                return NotFound();
            }
            return View(unit);
        }

        // POST: Units/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Unit unit)
        {
            // Check if the Unit name already exists (excluding the current one being edited)
            var existingUnit = await _context.Unit
                .FirstOrDefaultAsync(u => u.UnitName == unit.UnitName && u.Id != unit.Id);

            if (existingUnit != null)
            {
                TempData["warning"] = "Unit with this name already exists.";
                return View(unit);
            }

            if (ModelState.IsValid)
            {
                if (unit.Id == 0) // Create new Unit
                {
                    unit.AddedDateTime = DateTime.Now;
                    _context.Add(unit);
                    TempData["success"] = "Unit Created Successfully!";
                }
                else // Edit existing Unit
                {
                    var existingEntity = await _context.Unit.FindAsync(unit.Id);
                    if (existingEntity != null)
                    {
                        existingEntity.UnitName = unit.UnitName;
                        existingEntity.Count = unit.Count;
                        existingEntity.UpdatedDateTime = DateTime.Now;

                        _context.Update(existingEntity);
                        TempData["success"] = "Unit Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(unit);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (_context.Unit == null)
            {
                return Problem("Entity set 'ApplicationDbContext.Unit' is null.");
            }

            // Check if the brand has any associated product
            var count = await _context.Products.CountAsync(o => o.UnitId == id);
            if (count > 0)
            {
                return Json(new { success = false, message = "Unit cannot be deleted because it has associated Products." });
            }

            var Unit = await _context.Unit.FindAsync(id);
            if (Unit != null)
            {
                _context.Unit.Remove(Unit);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        // POST: Units/GetUnitList
        [HttpPost]
        public async Task<IActionResult> GetUnitList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Unit
                .AsNoTracking()
                .Where(u => string.IsNullOrEmpty(searchValue) || u.UnitName.Contains(searchValue))
                .OrderByDescending(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.UnitName,
                    u.AddedDateTime,
                    Count = _context.Products.Count(o => o.UnitId == u.Id)
                });

            // Get total count
            int totalRecords = await _context.Unit.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Paginate results
            var unitList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = unitList
            });
        }

    }
}
