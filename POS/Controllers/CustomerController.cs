using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Customer/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Customer/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Customer()); // Create new customer
            }

            var customer = await _context.Customer.FindAsync(id);
            if (customer == null)
            {
                return NotFound();
            }
            return View(customer);
        }

        // POST: Customer/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Customer customer)
        {
            // Check if Customer Name already exists
            var existingName = await _context.Customer
                .FirstOrDefaultAsync(c => c.Name == customer.Name && c.Id != customer.Id);

            if (existingName != null)
            {
                TempData["warning"] = "Customer with this Name already exists.";
                return View(customer);
            }

            // Check if Customer Email already exists
            var existingEmail = await _context.Customer
                .FirstOrDefaultAsync(c => c.Email == customer.Email && c.Id != customer.Id);

            if (existingEmail != null)
            {
                TempData["warning"] = "Customer with this Email already exists.";
                return View(customer);
            }

            // Check if Customer Phone Number already exists
            var existingPhone = await _context.Customer
                .FirstOrDefaultAsync(c => c.PhoneNumber == customer.PhoneNumber && c.Id != customer.Id);

            if (existingPhone != null)
            {
                TempData["warning"] = "Customer with this Phone Number already exists.";
                return View(customer);
            }

            if (ModelState.IsValid)
            {
                if (customer.Id == 0)
                {
                    customer.AddedDateTime = DateTime.Now;
                    _context.Add(customer);
                    TempData["success"] = "Customer Created Successfully!";
                }
                else
                {
                    var existingCustomer = await _context.Customer.FindAsync(customer.Id);
                    if (existingCustomer != null)
                    {
                        existingCustomer.Name = customer.Name;
                        existingCustomer.Email = customer.Email;
                        existingCustomer.PhoneNumber = customer.PhoneNumber;
                        existingCustomer.OpeningBalance = customer.OpeningBalance;
                        existingCustomer.DOB = customer.DOB;
                        existingCustomer.Country = customer.Country;
                        existingCustomer.City = customer.City;
                        existingCustomer.Address = customer.Address;
                        existingCustomer.UpdatedDateTime = DateTime.Now;
                        _context.Update(existingCustomer);
                        TempData["success"] = "Customer Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }

        // POST: Customer/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _context.Customer.FindAsync(id);
            if (customer == null)
            {
                return Json(new { success = false, message = "Customer not found." });
            }

            _context.Customer.Remove(customer);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Customer deleted successfully." });
        }

        [HttpPost]
        public async Task<IActionResult> Add([FromBody] Customer customer)
        {
            ModelState.Remove("Email");

            if (!ModelState.IsValid)
            {
                return BadRequest(new { errors = ModelState });
            }

            // Check if Customer Phone Number already exists
            var existingPhone = await _context.Customer
                .FirstOrDefaultAsync(c => c.PhoneNumber == customer.PhoneNumber && c.Id != customer.Id);

            if (existingPhone != null)
            {
                return BadRequest(new { errors = new { PhoneNumber = "Customer with this Phone Number already exists." } });
            }

            // Save customer to the database
            _context.Customer.Add(customer);
            await _context.SaveChangesAsync();

            // Return customer ID for client-side processing
            return Json(new { customerId = customer.Id });
        }

        // POST: Customer/GetCustomerList
        [HttpPost]
        public async Task<IActionResult> GetCustomerList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Customer.AsQueryable();

            // Search by name, email, or phone number
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(c => c.Name.Contains(searchValue)
                                      || c.Email.Contains(searchValue)
                                      || c.PhoneNumber.Contains(searchValue));
            }

            query = query.OrderByDescending(c => c.Id);

            int totalRecords = await query.CountAsync();

            var customerList = await query.Skip(skip).Take(pageSize)
                .Select(c => new {
                    c.Id,
                    c.Name,
                    c.Email,
                    c.PhoneNumber,
                    c.AddedDateTime,
                    // Compute balance: sum of Credits minus sum of Debits
                    Balance = _context.CustomerAccounts
                              .Where(ca => ca.CustomerId == c.Id)
                              .Select(ca => ca.TransactionType == "Credit" ? ca.Amount : -ca.Amount)
                              .Sum()
                }).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = customerList
            });
        }

        // POST: Customer/AddAdvancePayment
        [HttpPost]
        public async Task<IActionResult> AddAdvancePayment([FromBody] AdvancePaymentViewModel model)
        {
            if (ModelState.IsValid)
            {
                var advancePayment = new CustomerAccount
                {
                    CustomerId = model.CustomerId,
                    TransactionType = "Credit",
                    PaymentType = model.PaymentType,
                    Amount = model.Amount,
                    TransactionDate = DateTime.Now,
                    Remarks = model.Remarks
                };

                _context.CustomerAccounts.Add(advancePayment);
                await _context.SaveChangesAsync();

                decimal newBalance = _context.CustomerAccounts
                              .Where(ca => ca.CustomerId == model.CustomerId)
                              .Select(ca => ca.TransactionType == "Credit" ? ca.Amount : -ca.Amount)
                              .Sum();

                //decimal newBalance = GetCustomerAdvanceBalance(model.CustomerId);
                return Json(new { success = true, newBalance });
            }
            return Json(new { success = false, errors = ModelState });
        }

        private bool CustomerExists(int id)
        {
            return _context.Customer.Any(e => e.Id == id);
        }
    }

    // ViewModel for adding advance payment
    public class AdvancePaymentViewModel
    {
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Payment Type is required")]
        public string PaymentType { get; set; }

        public string Remarks { get; set; }
    }
}
