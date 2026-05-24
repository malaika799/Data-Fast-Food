using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace POS.Controllers
{
    public class EmployeeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmployeeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Employee>> GetAllAsync()
        {
            return await _context.Employees.ToListAsync();
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.Employees.ToListAsync());
        }

        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null || id == 0)
            {
                // Create mode
                return View(new Employee());
            }
            else
            {
                // Edit mode
                var Employee = await _context.Employees.FindAsync(id);
                if (Employee == null)
                {
                    return NotFound();
                }
                return View(Employee);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Employee employee)
        {
            // You should add ModelState.IsValid check here if you have data annotations on your Employee model
            if (!ModelState.IsValid)
            {
                TempData["error"] = "Please correct the form errors.";
                return View(employee);
            }

            if (employee.Id == 0)
            {
                bool emailExists = await _context.Employees
                    .AnyAsync(e => e.Email.ToLower() == employee.Email.ToLower());

                if (emailExists)
                {
                    TempData["error"] = "Employee with this email already exists!";
                    return View(employee);
                }

                employee.HireDate = DateTime.Now;
                _context.Employees.Add(employee);
                TempData["success"] = "Employee created successfully!";
            }
            else
            {
                var existingEmployee = await _context.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == employee.Id);

                if (existingEmployee == null)
                {
                    // This scenario should ideally not happen if coming from an edit link,
                    // but it's good for robustness.
                    TempData["error"] = "Employee not found for update.";
                    return NotFound();
                }

                employee.HireDate = existingEmployee.HireDate; // Preserve original HireDate
                _context.Employees.Update(employee);
                TempData["success"] = "Employee updated successfully!";
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["error"] = "A concurrency error occurred. The employee might have been modified or deleted by another user.";
                return View(employee);
            }
            catch (Exception ex)
            {
                // Log the exception (e.g., using a logger like Serilog or NLog)
                // _logger.LogError(ex, "Error saving employee.");
                TempData["error"] = "An error occurred while saving the employee: " + ex.Message;
                return View(employee);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET action for Delete (optional, but good practice for confirmation page)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == id);
            if (employee == null)
            {
                return NotFound();
            }

            return View(employee); // This will return a confirmation view
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var Employee = await _context.Employees.FindAsync(id);
            if (Employee == null)
            {
                return Json(new { success = false, message = "Item not found." });
            }

            _context.Employees.Remove(Employee);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Deleted successfully." });
        }

        private bool EmployeeExists(int id)
        {
            return (_context.Employees?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        [HttpPost]
        public async Task<IActionResult> GetEmployeeList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();
            var sortColumn = Request.Form["columns[" + Request.Form["order[0][column]"].FirstOrDefault() + "][name]"].FirstOrDefault();
            var sortColumnDirection = Request.Form["order[0][dir]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 10;
            int skip = start != null ? int.Parse(start) : 0;

            // Base query for Employees
            var query = _context.Employees
                .AsNoTracking();

            // Apply search filter
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(e =>
                    e.FirstName.Contains(searchValue) ||
                    e.LastName.Contains(searchValue) ||
                    e.Email.Contains(searchValue) ||
                    e.PhoneNumber.Contains(searchValue) ||
                    e.Department.Contains(searchValue) ||
                    e.Position.Contains(searchValue)
                );
            }

            // Get total count of all employees (before filtering)
            int totalRecords = await _context.Employees.CountAsync(); // Total unfiltered records

            // Get count of filtered employees
            int filteredRecords = await query.CountAsync(); // Total records after search filter

            // Apply sorting (dynamic sorting based on DataTables request)
            if (!string.IsNullOrEmpty(sortColumn) && !string.IsNullOrEmpty(sortColumnDirection))
            {
                // Simple switch for demonstration. For more complex scenarios, consider using a library like System.Linq.Dynamic.Core
                switch (sortColumn.ToLower())
                {
                    case "firstname":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.FirstName) : query.OrderByDescending(e => e.FirstName);
                        break;
                    case "lastname":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.LastName) : query.OrderByDescending(e => e.LastName);
                        break;
                    case "email":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.Email) : query.OrderByDescending(e => e.Email);
                        break;
                    case "phonenumber":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.PhoneNumber) : query.OrderByDescending(e => e.PhoneNumber);
                        break;
                    case "dob":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.DateOfBirth) : query.OrderByDescending(e => e.DateOfBirth);
                        break;
                    case "hiredate":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.HireDate) : query.OrderByDescending(e => e.HireDate);
                        break;
                    case "position":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.Position) : query.OrderByDescending(e => e.Position);
                        break;
                    case "department":
                        query = sortColumnDirection == "asc" ? query.OrderBy(e => e.Department) : query.OrderByDescending(e => e.Department);
                        break;
                    default:
                        query = query.OrderByDescending(e => e.FirstName); // Default order
                        break;
                }
            }
            else
            {
                query = query.OrderByDescending(e => e.FirstName); // Default order if no sort column is provided
            }


            var employeeList = await query
                .Skip(skip)
                .Take(pageSize)
                .Select(e => new
                {
                    employeeId = e.Id, // Ensure the property name matches the client-side 'row.employeeId'
                    firstName = e.FirstName,
                    lastName = e.LastName,
                    email = e.Email,
                    phoneNumber = e.PhoneNumber,
                    dob = e.DateOfBirth,
                    hireDate = e.HireDate,
                    position = e.Position,
                    department = e.Department
                })
                .ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = employeeList
            });
        }

        public async Task<IActionResult> Detail(int? id)
        {
            if (id == null || _context.Employees == null)
            {
                return NotFound();
            }

            var Employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == id);
            if (Employee == null)
            {
                return NotFound();
            }

            return View(Employee);
        }

        [HttpPost]
        public async Task<IActionResult> AddEmployeePayment([FromBody] AddEmployeePaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return Json(new { success = false, errors });
            }

            try
            {
                var expense = new Expense
                {
                    EmployeeId = model.EmployeeId,
                    ExpenseTitle = model.ExpenseTitle,
                    Amount = model.Amount,
                    ExpenseDate = DateTime.Now,
                    ExpCategoryId = model.ExpCategoryId,
                    PaymentMethod = model.PaymentMethod,
                    Description = model.Description,
                    StoreId = model.StoreId,
                    AddedDateTime = DateTime.Now
                };

                _context.Expenses.Add(expense);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Payment added successfully." });
            }
            catch (Exception ex)
            {
                // Log the error here if you have a logger
                // _logger.LogError(ex, "Error saving employee payment");

                return Json(new { success = false, errors = new[] { "An error occurred while saving the payment.", ex.Message } });
            }
        }


        [HttpGet]
        public IActionResult GetExpenseCategories()
        {
            var categories = _context.ExpenseCategories
                .Select(c => new {
                    Id = c.Id,
                    Name = c.CategoryName
                })
                .ToList();

            return Json(categories);
        }



    }
}