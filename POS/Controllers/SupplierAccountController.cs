using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    public class SupplierAccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SupplierAccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Payment History with Pagination
        [HttpGet]
        public async Task<IActionResult> GetPaymentHistory(int Id, int page = 1, int pageSize = 10)
        {
            try
            {
                var query = _context.SupplierAccounts
                    .Include(sa => sa.Supplier)
                    .Include(sa => sa.Bank) // Include related Bank data
                    .Where(sa => sa.ReferenceNo == $"PO-{Id}" && sa.TransactionType == "Credit")
                    .OrderByDescending(sa => sa.TransactionDate);

                // Get total count for pagination
                var totalRecords = await query.CountAsync();

                // Fetch paginated data
                var payments = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(sa => new
                    {
                        sa.Id,
                        sa.TransactionDate,
                        sa.PaymentType,
                        sa.Amount,
                        BankName = sa.Bank != null ? sa.Bank.Name : null,
                        sa.Remarks
                    })
                    .ToListAsync();

                return Json(new
                {
                    success = true,
                    data = payments,
                    totalRecords,
                    page,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                // Log error and return failure response
                return Json(new
                {
                    success = false,
                    message = "An error occurred while fetching payment history.",
                    error = ex.Message
                });
            }
        }

        // DELETE: Delete Payment
        [HttpPost]
        public async Task<IActionResult> DeletePayment(int paymentId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Fetch the payment record
                var payment = await _context.SupplierAccounts.FindAsync(paymentId);

                if (payment == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Payment record not found."
                    });
                }

                // Fetch the related purchase order using the payment reference
                var purchaseOrder = await _context.PurchaseOrders
                    .FirstOrDefaultAsync(po => ("PO-" + po.Id) == payment.ReferenceNo);


                if (purchaseOrder == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Related purchase order not found."
                    });
                }

                // Update the purchase order's paid amount and balance
                purchaseOrder.PaidAmount -= payment.Amount;
                purchaseOrder.Balance += payment.Amount;

                // Update the payment status based on the new balance
                if (purchaseOrder.Balance == 0)
                {
                    purchaseOrder.PaymentStatus = "Paid";
                }
                else if (purchaseOrder.PaidAmount == 0)
                {
                    purchaseOrder.PaymentStatus = "Unpaid";
                }
                else
                {
                    purchaseOrder.PaymentStatus = "Partial";
                }

                _context.PurchaseOrders.Update(purchaseOrder);

                // Remove the payment record
                _context.SupplierAccounts.Remove(payment);

                // Save changes to the database
                await _context.SaveChangesAsync();

                // Commit the transaction
                await transaction.CommitAsync();

                return Json(new
                {
                    success = true,
                    message = "Payment deleted successfully.",
                    orderId = purchaseOrder.Id // To reload the payment history
                });
            }
            catch (Exception ex)
            {
                // Rollback the transaction in case of error
                await transaction.RollbackAsync();

                // Log error and return failure response
                return Json(new
                {
                    success = false,
                    message = "An error occurred while deleting the payment.",
                    error = ex.Message
                });
            }
        }

    }
}
