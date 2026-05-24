using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class BankAccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BankAccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: BankAccount/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: BankAccount/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new BankAccount()); // Create new bank account
            }

            // Fetch PurchaseOrder and include OrderDetails with Product data
            var bankAccount = await _context.BankAccounts
                .FirstOrDefaultAsync(p => p.Id == id);

            if (bankAccount == null)
            {
                return NotFound();
            }

            ViewData["SelectedCurrencyId"] = bankAccount.CurrencyId;

            return View(bankAccount);
        }

        // POST: BankAccount/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(BankAccount bankAccount)
        {
            // Check if a bank account with the same account number already exists
            var existingBankAccount = await _context.BankAccounts
                .FirstOrDefaultAsync(b => b.AccountNumber == bankAccount.AccountNumber && b.Id != bankAccount.Id);

            if (existingBankAccount != null)
            {
                TempData["warning"] = "A bank account with this account number already exists.";
                return View(bankAccount);
            }

            ModelState.Remove("Currency");

            if (ModelState.IsValid)
            {
                if (bankAccount.Id == 0) // Create new bank account
                {
                    _context.Add(bankAccount);
                    TempData["success"] = "Bank Account Created Successfully!";
                }
                else // Edit existing bank account
                {
                    var existingEntity = await _context.BankAccounts.FindAsync(bankAccount.Id);
                    if (existingEntity != null)
                    {
                        existingEntity.Name = bankAccount.Name;
                        existingEntity.BranchName = bankAccount.BranchName;
                        existingEntity.AccountNumber = bankAccount.AccountNumber;
                        existingEntity.IFSCCode = bankAccount.IFSCCode;
                        existingEntity.AccountHolderName = bankAccount.AccountHolderName;
                        existingEntity.CurrencyId = bankAccount.CurrencyId;
                        existingEntity.Remarks = bankAccount.Remarks;
                        existingEntity.UpdatedAt = DateTime.Now;
                        _context.Update(existingEntity);
                        TempData["success"] = "Bank Account Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["SelectedCurrenyId"] = bankAccount.CurrencyId;
            return View(bankAccount);
        }

        // POST: BankAccount/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var bankAccount = await _context.BankAccounts.FindAsync(id);
            if (bankAccount == null)
            {
                return Json(new { success = false, message = "Bank Account not found." });
            }

            _context.BankAccounts.Remove(bankAccount);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Bank Account deleted successfully." });
        }

        // POST: BankAccount/GetBankAccountList
        [HttpPost]
        public async Task<IActionResult> GetBankAccountList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.BankAccounts.Include(b => b.Currency).AsQueryable();

            // Search by name, branch name, account number, or account holder name
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(b => b.Name.Contains(searchValue)
                                      || b.BranchName.Contains(searchValue)
                                      || b.AccountNumber.Contains(searchValue)
                                      || b.AccountHolderName.Contains(searchValue));
            }

            query = query.OrderByDescending(b => b.Id);

            int totalRecords = await query.CountAsync();
            var bankAccountList = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = bankAccountList
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "currency":
                    result = await _context.Currency
                        .Where(c => c.Name.Contains(searchTerm) || c.Symbol.Contains(searchTerm) || c.Code.Contains(searchTerm))
                        .OrderBy(c => c.Symbol)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Symbol })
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
                case "currency":
                    item = await _context.Currency
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.Symbol })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }
        
    }
}
