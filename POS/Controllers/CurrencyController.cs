using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class CurrencyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CurrencyController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Currency/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Currency/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Currency()); // Create new currency
            }

            var currency = await _context.Currency.FindAsync(id);
            if (currency == null)
            {
                return NotFound();
            }
            return View(currency);
        }

        // POST: Currency/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Currency currency)
        {
            // Check if currency name already exists
            var existingCurrency = await _context.Currency
                .FirstOrDefaultAsync(c => c.Symbol == currency.Symbol && c.Id != currency.Id);

            if (existingCurrency != null)
            {
                TempData["warning"] = "Currency with this Symbol already exists.";
                return View(currency);
            }

            if (ModelState.IsValid)
            {
                if (currency.Id == 0) // Create new currency
                {
                    _context.Add(currency);
                    TempData["success"] = "Currency Created Successfully!";
                }
                else // Edit existing currency
                {
                    var existingEntity = await _context.Currency.FindAsync(currency.Id);
                    if (existingEntity != null)
                    {
                        existingEntity.Name = currency.Name;
                        existingEntity.Code = currency.Code;
                        existingEntity.Symbol = currency.Symbol;
                        existingEntity.ExchangeRate = currency.ExchangeRate;
                        existingEntity.UpdatedDateTime = currency.UpdatedDateTime;
                        _context.Update(existingEntity);
                        TempData["success"] = "Currency Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(currency);
        }

        // POST: Currency/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var currency = await _context.Currency.FindAsync(id);
            if (currency == null)
            {
                return Json(new { success = false, message = "Currency not found." });
            }

            _context.Currency.Remove(currency);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Currency deleted successfully." });
        }

        // POST: Currency/GetCurrencyList
        [HttpPost]
        public async Task<IActionResult> GetCurrencyList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Currency.AsQueryable();

            // Search by name, code, or symbol
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(c => c.Name.Contains(searchValue)
                                      || c.Code.Contains(searchValue)
                                      || c.Symbol.Contains(searchValue));
            }

            query = query.OrderByDescending(c => c.Id); // Sort by Id or any other field

            int totalRecords = await query.CountAsync();
            var currencyList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = currencyList
            });
        }
        private bool CurrencyExists(int id)
        {
            return _context.Currency.Any(e => e.Id == id);
        }

    }
}
