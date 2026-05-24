using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class RestaurantTablesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RestaurantTablesController(ApplicationDbContext context)
        {
            _context = context;
        }

        /* -------------------------------------------------
         *  INDEX – serves the DataTable view only
         * ------------------------------------------------*/
        public IActionResult Index()
        {
            return View();   // Views/RestaurantTables/Index.cshtml
        }

        /* -------------------------------------------------
         *  CREATE / EDIT (UPSERT)
         * ------------------------------------------------*/
        // GET: RestaurantTables/Upsert/{id?}
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id is null)
                return View(new RestaurantTable());          // create

            var table = await _context.RestaurantTables.FindAsync(id);
            if (table is null)
                return NotFound();

            return View(table);                               // edit
        }

        // POST: RestaurantTables/Upsert
        [HttpPost]
        public async Task<IActionResult> Upsert(RestaurantTable model)
        {
            // Uniqueness check – TableNumber must be unique (case-insensitive)
            var duplicate = await _context.RestaurantTables
                .FirstOrDefaultAsync(t =>
                    t.TableNumber.ToLower() == model.TableNumber.ToLower() &&
                    t.Id != model.Id);

            if (duplicate is not null)
            {
                TempData["warning"] = "A table with this number already exists.";
                return View(model);
            }

            if (!ModelState.IsValid)
                return View(model);

            /* ---------- Create ---------- */
            if (model.Id == 0)
            {
                model.AddedDateTime = DateTime.Now;
                model.Status = string.IsNullOrWhiteSpace(model.Status) ? "Available" : model.Status;
                _context.RestaurantTables.Add(model);
                TempData["success"] = "Table created successfully!";
            }
            /* ---------- Update ---------- */
            else
            {
                var existing = await _context.RestaurantTables.FindAsync(model.Id);
                if (existing is null) return NotFound();

                existing.TableNumber = model.TableNumber;
                existing.Capacity = model.Capacity;
                existing.Status = model.Status;
                existing.UpdatedDateTime = DateTime.Now;

                _context.RestaurantTables.Update(existing);
                TempData["success"] = "Table updated successfully!";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        /* -------------------------------------------------
         *  DELETE
         * ------------------------------------------------*/
        // POST: RestaurantTables/Delete/{id}
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            // Example of protecting deletion if there are related Orders, etc.
            // var hasOrders = await _context.Orders.AnyAsync(o => o.TableId == id);
            // if (hasOrders) return Json(new { success = false, message = "Table is in use." });

            var table = await _context.RestaurantTables.FindAsync(id);
            if (table is null)
                return Json(new { success = false, message = "Table not found." });

            _context.RestaurantTables.Remove(table);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        /* -------------------------------------------------
         *  DATA FOR DATATABLES
         * ------------------------------------------------*/
        // POST: RestaurantTables/GetTableList
        [HttpPost]
        public async Task<IActionResult> GetTableList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            var query = _context.RestaurantTables.AsNoTracking();

            /* --- filtering --- */
            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                query = query.Where(t =>
                    t.TableNumber.Contains(searchValue) ||
                    t.Status.Contains(searchValue));
            }

            /* --- ordering (newest first) --- */
            query = query.OrderByDescending(t => t.Id);

            int totalRecords = await query.CountAsync();

            var result = await query
                .Skip(skip)
                .Take(pageSize)
                .Select(t => new
                {
                    t.Id,
                    t.TableNumber,
                    t.Capacity,
                    t.Status,
                    t.AddedDateTime
                })
                .ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = result
            });
        }
    }
}
