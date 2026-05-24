using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.ComponentModel.DataAnnotations;

namespace POS.Controllers
{
    public class SuppliersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SuppliersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Suppliers/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Suppliers/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new Supplier());
            }

            var supplier = await _context.Supplier.FindAsync(id);
            if (supplier == null)
            {
                return NotFound();
            }
            return View(supplier);
        }

        // POST: Suppliers/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(Supplier supplier)
        {
            // Check if Supplier Name already exists
            var existingName = await _context.Supplier
                .FirstOrDefaultAsync(s => s.Name == supplier.Name && s.Id != supplier.Id);
            if (existingName != null)
            {
                TempData["warning"] = "Supplier with this Name already exists.";
                return View(supplier);
            }

            // Check if Supplier Email already exists
            var existingEmail = await _context.Supplier
                .FirstOrDefaultAsync(s => s.Email == supplier.Email && s.Id != supplier.Id);
            if (existingEmail != null)
            {
                TempData["warning"] = "Supplier with this Email already exists.";
                return View(supplier);
            }

            if (ModelState.IsValid)
            {
                if (supplier.Id == 0) // Create new supplier
                {
                    supplier.AddedDateTime = DateTime.Now;
                    _context.Add(supplier);
                    TempData["success"] = "Supplier Created Successfully!";
                }
                else // Edit existing supplier
                {
                    var existingSupplier = await _context.Supplier.FindAsync(supplier.Id);
                    if (existingSupplier != null)
                    {
                        existingSupplier.Name = supplier.Name;
                        existingSupplier.Email = supplier.Email;
                        existingSupplier.PhoneNumber = supplier.PhoneNumber;
                        existingSupplier.Country = supplier.Country;
                        existingSupplier.City = supplier.City;
                        existingSupplier.Address = supplier.Address;
                        existingSupplier.BankName = supplier.BankName;
                        existingSupplier.AccountNo = supplier.AccountNo;
                        existingSupplier.AccountName = supplier.AccountName;
                        existingSupplier.UpdatedDateTime = DateTime.Now;
                        _context.Update(existingSupplier);
                        TempData["success"] = "Supplier Updated Successfully!";
                    }
                }
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(supplier);
        }

        // POST: Suppliers/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var supplier = await _context.Supplier.FindAsync(id);
            if (supplier == null)
            {
                return Json(new { success = false, message = "Supplier not found." });
            }

            _context.Supplier.Remove(supplier);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Supplier deleted successfully." });
        }

        // POST: Suppliers/GetSupplierList
        [HttpPost]
        public async Task<IActionResult> GetSupplierList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            int pageSize = length != null ? int.Parse(length) : 0;
            int skip = start != null ? int.Parse(start) : 0;

            var query = _context.Supplier.AsQueryable();

            // Search by name, email, or phone number
            if (!string.IsNullOrEmpty(searchValue))
            {
                query = query.Where(s => s.Name.Contains(searchValue)
                                      || s.Email.Contains(searchValue)
                                      || s.PhoneNumber.Contains(searchValue));
            }

            query = query.OrderByDescending(s => s.Id);

            int totalRecords = await query.CountAsync();
            var supplierList = await query.Skip(skip).Take(pageSize)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Email,
                    s.PhoneNumber,
                    s.AddedDateTime,
                    // Compute balance: sum of Credits minus sum of Debits
                    Balance = _context.SupplierAccounts
                              .Where(ca => ca.SupplierId == s.Id)
                              .Select(ca => ca.TransactionType == "Credit" ? ca.Amount : -ca.Amount)
                              .Sum()
                }).ToListAsync();

            return Json(new
            {
                draw = draw,
                recordsTotal = totalRecords,
                recordsFiltered = totalRecords,
                data = supplierList
            });
        }

        // POST: Suppliers/AddAdvancePayment
        [HttpPost]
        public async Task<IActionResult> AddAdvancePayment([FromBody] SupplierAdvancePaymentViewModel model)
        {
            if (ModelState.IsValid)
            {
                var advancePayment = new SupplierAccount
                {
                    SupplierId = model.SupplierId,
                    TransactionType = "Credit", // Advance payment (supplier account increases)
                    PaymentType = model.PaymentType,
                    Amount = model.Amount,
                    TransactionDate = DateTime.Now,
                    Remarks = model.Remarks
                };

                _context.SupplierAccounts.Add(advancePayment);
                await _context.SaveChangesAsync();

                decimal newBalance = _context.SupplierAccounts
                              .Where(ca => ca.SupplierId == model.SupplierId)
                              .Select(ca => ca.TransactionType == "Credit" ? ca.Amount : -ca.Amount)
                              .Sum();

                return Json(new { success = true, newBalance });
            }
            return Json(new { success = false, errors = ModelState });
        }

        private bool SupplierExists(int id)
        {
            return _context.Supplier.Any(e => e.Id == id);
        }
    }



    // ViewModel for adding supplier advance payment
    public class SupplierAdvancePaymentViewModel
    {
        public int SupplierId { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Payment Type is required")]
        public string PaymentType { get; set; }

        public string Remarks { get; set; }
    }
}
