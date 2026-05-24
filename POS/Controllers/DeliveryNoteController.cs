using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Newtonsoft.Json;

namespace POS.Controllers
{
    public class DeliveryNoteController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DeliveryNoteController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: DeliveryNote/Index
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Print(int id)
        {
            var deliveryNote = _context.DeliveryNotes
                .Include(d => d.DeliveryNoteDetails)
                .Include(d => d.Customer)
                .FirstOrDefault(d => d.Id == id);

            if (deliveryNote == null)
            {
                return NotFound();
            }

            return View(deliveryNote);
        }


        // GET: DeliveryNote/Upsert
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id == null)
            {
                return View(new DeliveryNote());
            }

            // Fetch DeliveryNote and include DeliveryNoteDetails with Product data
            var deliveryNote = await _context.DeliveryNotes
                .Include(d => d.DeliveryNoteDetails)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (deliveryNote == null)
            {
                return NotFound();
            }

            ViewData["SelectedCustomerId"] = deliveryNote.CustomerId;

            var deliveryNoteDetailsViewModel = deliveryNote.DeliveryNoteDetails.Select(detail => new
            {
                ItemName = detail.ItemName,
                SerialNo = detail.SerialNo,
                UnitPrice = detail.UnitPrice,
                Quantity = detail.Quantity,
                Discount = detail.Discount,
                Tax = detail.Tax,
                Subtotal = detail.Subtotal
            }).ToList();

            // Serialize the list to JSON and pass it to the view
            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(deliveryNoteDetailsViewModel);

            return View(deliveryNote);
        }

        // POST: DeliveryNote/Upsert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(DeliveryNote deliveryNote, string OrderDetailsJson)
        {
            ModelState.Remove("Customer");
            ModelState.Remove("DeliveryNoteDetails");

            var deliveryNoteDetails = string.IsNullOrEmpty(OrderDetailsJson)
                ? new List<DeliveryNoteDetail>()
                : JsonConvert.DeserializeObject<List<DeliveryNoteDetail>>(OrderDetailsJson) ?? new List<DeliveryNoteDetail>();

            // Apply necessary filters if required
            deliveryNoteDetails = deliveryNoteDetails
                .Where(detail => !string.IsNullOrEmpty(detail.ItemName) && detail.UnitPrice >= 0 && detail.Quantity > 0)
                .ToList();

            if (ModelState.IsValid)
            {
                if (deliveryNote.Id == 0)
                {
                    _context.DeliveryNotes.Add(deliveryNote);
                    await _context.SaveChangesAsync();

                    deliveryNoteDetails.ForEach(detail => detail.DeliveryNoteId = deliveryNote.Id);
                    _context.DeliveryNoteDetails.AddRange(deliveryNoteDetails);
                    TempData["success"] = "Delivery Note created successfully!";
                }
                else
                {
                    var existingDeliveryNote = await _context.DeliveryNotes
                        .Include(d => d.DeliveryNoteDetails)
                        .FirstOrDefaultAsync(d => d.Id == deliveryNote.Id);

                    if (existingDeliveryNote != null)
                    {
                        _context.Entry(existingDeliveryNote).CurrentValues.SetValues(deliveryNote);

                        _context.DeliveryNoteDetails.RemoveRange(existingDeliveryNote.DeliveryNoteDetails);
                        deliveryNoteDetails.ForEach(detail => detail.DeliveryNoteId = deliveryNote.Id);
                        _context.DeliveryNoteDetails.AddRange(deliveryNoteDetails);

                        TempData["success"] = "Delivery Note updated successfully!";
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["SelectedCustomerId"] = deliveryNote.CustomerId;
            TempData["OrderDetailsJson"] = JsonConvert.SerializeObject(deliveryNoteDetails);

            deliveryNote.DeliveryNoteDetails = deliveryNoteDetails;
            TempData["error"] = "Failed to save the Delivery Note. Please review the errors.";
            return View(deliveryNote);
        }

        // This action handles DataTables AJAX requests for fetching DeliveryNotes
        [HttpPost]
        public async Task<IActionResult> GetDeliveryNoteList()
        {
            // Retrieve DataTables parameters
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Request.Form["start"].FirstOrDefault();
            var length = Request.Form["length"].FirstOrDefault();
            var searchValue = Request.Form["search[value]"].FirstOrDefault();

            // Set pagination parameters
            int pageSize = string.IsNullOrEmpty(length) ? 10 : int.Parse(length);
            int skip = string.IsNullOrEmpty(start) ? 0 : int.Parse(start);

            // Build query with search and related entities
            var query = _context.DeliveryNotes
                .AsNoTracking()
                .Include(d => d.Customer)
                .Where(d => string.IsNullOrEmpty(searchValue) ||
                             d.Customer.Name.Contains(searchValue) ||
                             d.DeliveryLocation.Contains(searchValue))
                .OrderByDescending(d => d.Id)
                .Select(d => new
                {
                    d.Id,
                    DeliveryLocation = d.DeliveryLocation,
                    CustomerName = d.Customer.Name,
                    d.TotalAmount,
                    d.DeliveryStatus,
                    d.RiderName,
                    d.CreatedDate
                });

            // Fetch total and filtered record counts
            int totalRecords = await _context.DeliveryNotes.CountAsync();
            int filteredRecords = await query.CountAsync();

            // Retrieve paginated data
            var deliveryNotes = await query.Skip(skip).Take(pageSize).ToListAsync();

            // Return data in the format required by DataTables
            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data = deliveryNotes
            });
        }
        
        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            int pageSize = 25;
            object? result = null;

            switch (entityType.ToLower())
            {
                case "customer":
                    result = await _context.Customer
                        .Where(c => c.Name.Contains(searchTerm) || c.PhoneNumber.Contains(searchTerm))
                        .OrderBy(c => c.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(c => new { id = c.Id, text = $"{c.Name} - {c.PhoneNumber}" })
                        .ToListAsync();
                    break;
                case "store":
                    result = await _context.Store
                        .Where(w => w.StoreName.Contains(searchTerm))
                        .OrderBy(w => w.StoreName)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(w => new { id = w.Id, text = w.StoreName })
                        .ToListAsync();
                    break;
                case "products":
                    result = await _context.Products
                        .Where(p => p.Name.Contains(searchTerm))
                        .OrderBy(p => p.Name)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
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
                case "customer":
                    item = await _context.Customer
                        .Where(c => c.Id == id)
                        .Select(c => new { id = c.Id, text = c.Name })
                        .FirstOrDefaultAsync();
                    break;
                case "store":
                    item = await _context.Store
                        .Where(w => w.Id == id)
                        .Select(w => new { id = w.Id, text = w.StoreName })
                        .FirstOrDefaultAsync();
                    break;
                case "products":
                    item = await _context.Products
                        .Where(p => p.ProductId == id)
                        .Select(p => new { id = p.ProductId, text = $"{p.Name} - {p.Code}", price = p.ProductCost })
                        .FirstOrDefaultAsync();
                    break;
            }

            return Json(item);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (_context.DeliveryNotes == null)
            {
                return Problem("Entity set 'ApplicationDbContext.DeliveryNotes' is null.");
            }

            var deliveryNote = await _context.DeliveryNotes.FindAsync(id);
            if (deliveryNote != null)
            {
                _context.DeliveryNotes.Remove(deliveryNote);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }
}
