using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class StoreController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StoreController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Store/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Store/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Store()); // Create new store
            }

            var store = await _context.Store.FindAsync(id);
            if (store == null)
            {
                return NotFound();
            }
            return View(store);
        }

        // POST: Store/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Store store)
        {
            // Check if a store with the same name already exists
            var existingStore = await _context.Store
                .FirstOrDefaultAsync(s => s.StoreName == store.StoreName && s.Id != store.Id);

            if (existingStore != null)
            {
                TempData["warning"] = "Store with this name already exists.";
                return View(store);
            }

            if (ModelState.IsValid)
            {
                if (store.Id == 0) // Create new store
                {
                    _context.Add(store);
                    TempData["success"] = "Store Created Successfully!";
                }
                else // Edit existing store
                {
                    var existingEntity = await _context.Store.FindAsync(store.Id);
                    if (existingEntity != null)
                    {
                        existingEntity.StoreName = store.StoreName;
                        existingEntity.Email = store.Email;
                        existingEntity.PhoneNumber = store.PhoneNumber;
                        existingEntity.Country = store.Country;
                        existingEntity.City = store.City;
                        existingEntity.ZipCode = store.ZipCode;
                        existingEntity.UpdatedDateTime = DateTime.Now;
                        _context.Update(existingEntity);
                        TempData["success"] = "Store Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(store);
        }

        // POST: Store/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var store = await _context.Store.FindAsync(id);
            if (store == null)
            {
                return Json(new { success = false, message = "Store not found." });
            }

            _context.Store.Remove(store);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Store deleted successfully." });
        }

        // POST: Store/GetStoreList
        [HttpPost]
        public async Task<IActionResult> GetStoreList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Store.AsQueryable();

            // Search by store name, email, phone number
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(s => s.StoreName.Contains(searchValue) || s.Email.Contains(searchValue) || s.Id.ToString().Contains(searchValue)
                                      || s.PhoneNumber.Contains(searchValue) );
            }

            query = query.OrderByDescending(s => s.Id);

            int totalRecords = await query.CountAsync();
            var storeList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = storeList
            });
        }
    }
}
