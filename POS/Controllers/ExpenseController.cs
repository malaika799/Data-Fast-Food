using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    public class ExpenseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExpenseController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }



        // GET: Expenses/Upsert (Create)
        public async Task<IActionResult> Upsert(int? id)
        {
            Expense expense = new Expense();

            if (id != null)
            {
                // Fetch the existing expense record for editing
                expense = await _context.Expenses.FindAsync(id);

                if (expense == null)
                {
                    return NotFound();
                }
            }

            // Ensure these values are set correctly for dropdowns
            ViewData["SelectedStoreId"] = expense.StoreId;
            ViewData["SelectedBankId"] = expense.BankId;
            ViewData["SelectedExpCategoryId"] = expense.ExpCategoryId;

            return View(expense);
        }

        // POST: Expenses/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Expense expense)
        {
            ModelState.Remove("Bank");
            ModelState.Remove("ExpCategory");
            ModelState.Remove("Store");
            if (ModelState.IsValid)
            {
                if (expense.Id == 0)
                {
                    _context.Add(expense);
                    await _context.SaveChangesAsync();
                    TempData["success"] = "Expense added successfully.";
                }
                else
                {
                    _context.Update(expense);
                    await _context.SaveChangesAsync();
                    TempData["success"] = "Expense updated successfully.";
                }
                return RedirectToAction(nameof(Index));
            }

            // If validation fails, return to the same view with error messages
            return View(expense);
        }

        public IActionResult ExpCategory()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GetExpenseCategories()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            var query = _context.ExpenseCategories.AsNoTracking()
                .Where(ec => string.IsNullOrEmpty(searchValue) || ec.CategoryName.Contains(searchValue))
                .OrderByDescending(ec => ec.Id);

            int totalRecords = await query.CountAsync();
            var data = await query.Skip(skip).Take(pageSize).ToListAsync();

            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetExpenseCategory(int id)
        {
            var expenseCategory = await _context.ExpenseCategories.FindAsync(id);
            if (expenseCategory == null) return NotFound();

            return Json(expenseCategory);
        }

        [HttpPost]
        public async Task<IActionResult> SaveExpenseCategory([FromForm] ExpenseCategory expenseCategory)
        {
            if (!ModelState.IsValid) return Json(new { success = false, message = "Invalid data." });

            if (expenseCategory.Id == 0)
            {
                expenseCategory.AddedDateTime = DateTime.Now;
                await _context.ExpenseCategories.AddAsync(expenseCategory);
            }
            else
            {
                var existing = await _context.ExpenseCategories.FindAsync(expenseCategory.Id);
                if (existing == null) return Json(new { success = false, message = "Category not found." });

                existing.CategoryName = expenseCategory.CategoryName;
                existing.Description = expenseCategory.Description;
                existing.UpdatedDateTime = DateTime.Now;
                _context.ExpenseCategories.Update(existing);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Category saved successfully." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteExpenseCategory(int id)
        {
            var expenseCategory = await _context.ExpenseCategories.FindAsync(id);
            if (expenseCategory == null) return Json(new { success = false, message = "Category not found." });

            _context.ExpenseCategories.Remove(expenseCategory);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Category deleted successfully." });
        }

        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "bank":
                    result = await _context.BankAccounts
                        .Where(c => c.Name.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .ToListAsync();
                    break;
                case "expcategory":
                    result = await _context.ExpenseCategories
                        .Where(p => p.CategoryName.Contains(searchTerm)) // Use Contains for string matching
                        .OrderBy(p => p.CategoryName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.Id, text = p.CategoryName })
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
                case "bank":
                    item = await _context.BankAccounts
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .FirstOrDefaultAsync();
                    break;
                case "expcategory":
                    item = await _context.ExpenseCategories
                        .Where(p => p.Id == id)
                        .Select(p => new { id = p.Id, text = p.CategoryName })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        [HttpPost]
        public IActionResult GetExpenseList()
        {
            var draw = HttpContext.Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();
            var sortColumnIndex = Request.Form["order[0][column]"].FirstOrDefault();
            var sortColumn = Request.Form[$"columns[{sortColumnIndex}][data]"].FirstOrDefault();
            var sortDirection = Request.Form["order[0][dir]"].FirstOrDefault();

            int pageSize = length != null ? Convert.ToInt32(length) : 0;
            int skip = start != null ? Convert.ToInt32(start) : 0;

            var query = _context.Expenses.Select(e => new
            {
                e.Id,
                e.ExpenseTitle,
                e.Amount,
                e.ExpenseDate,
                e.PaymentMethod
            });

            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(e => e.ExpenseTitle.Contains(searchValue) || e.PaymentMethod.Contains(searchValue) || e.Id.ToString().Contains(searchValue));
            }

            var totalRecords = query.Count();
            var data = query.Skip(skip).Take(pageSize).ToList();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = data
            });
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var expense = _context.Expenses.Find(id);

            if (expense == null)
            {
                return Json(new { success = false, message = "Expense not found." });
            }

            try
            {
                _context.Expenses.Remove(expense);
                _context.SaveChanges();
                return Json(new { success = true, message = "Expense deleted successfully." });
            }
            catch
            {
                return Json(new { success = false, message = "An error occurred while deleting the expense." });
            }
        }
    }
}
