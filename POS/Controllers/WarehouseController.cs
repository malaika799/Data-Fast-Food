using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class WarehouseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WarehouseController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Warehouse/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Warehouse/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Warehouse()); // Create new warehouse
            }

            var warehouse = await _context.Warehouse.FindAsync(id);
            if (warehouse == null)
            {
                return NotFound();
            }
            return View(warehouse);
        }

        // POST: Warehouse/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Warehouse warehouse)
        {
            // Check if a warehouse with the same name already exists
            var existingWarehouse = await _context.Warehouse
                .FirstOrDefaultAsync(w => w.Name == warehouse.Name && w.Id != warehouse.Id);

            if (existingWarehouse != null)
            {
                TempData["warning"] = "Warehouse with this name already exists.";
                return View(warehouse);
            }
            
            if (ModelState.IsValid)
            {
                if (warehouse.Id == 0) // Create new warehouse
                {
                    _context.Add(warehouse);
                    TempData["success"] = "Warehouse Created Successfully!";
                }
                else // Edit existing warehouse
                {
                    var existingEntity = await _context.Warehouse.FindAsync(warehouse.Id);
                    if (existingEntity != null)
                    {
                        existingEntity.Name = warehouse.Name;
                        existingEntity.Email = warehouse.Email;
                        existingEntity.PhoneNumber = warehouse.PhoneNumber;
                        existingEntity.Country = warehouse.Country;
                        existingEntity.City = warehouse.City;
                        existingEntity.ZipCode = warehouse.ZipCode;
                        existingEntity.UpdatedDateTime = DateTime.Now;
                        _context.Update(existingEntity);
                        TempData["success"] = "Warehouse Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(warehouse);
        }

        // POST: Warehouse/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var warehouse = await _context.Warehouse.FindAsync(id);
            if (warehouse == null)
            {
                return Json(new { success = false, message = "Warehouse not found." });
            }

            _context.Warehouse.Remove(warehouse);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Warehouse deleted successfully." });
        }

        // POST: Warehouse/GetWarehouseList
        [HttpPost]
        public async Task<IActionResult> GetWarehouseList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Warehouse.AsQueryable();

            // Search by name, email, phone number
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(w => w.Name.Contains(searchValue) || w.Email.Contains(searchValue) || w.Id.ToString().Contains(searchValue)
                                      || w.PhoneNumber.Contains(searchValue));
            }

            query = query.OrderByDescending(w => w.Id); // Sort by Id or any other field

            int totalRecords = await query.CountAsync();
            var warehouseList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = warehouseList
            });
        }

        private bool WarehouseExists(int id)
        {
            return _context.Warehouse.Any(e => e.Id == id);
        }
    }
}
