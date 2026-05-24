using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;

namespace POS.Controllers
{
    public class CustomerAccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CustomerAccountController(ApplicationDbContext context)
        {
            _context = context;
        }
        // GET: Payment History with Pagination
        [HttpGet]
        public async Task<IActionResult> GetPaymentHistory(int Id, int page = 1, int pageSize = 10)
        {
            try
            {
                var query = _context.CustomerAccounts
                    .Include(ca => ca.Customer)
                    .Include(ca => ca.Bank) // Include related Bank data
                    .Where(ca => ca.ReferenceNo == $"SO-{Id}" && ca.TransactionType == "Credit")
                    .OrderByDescending(ca => ca.TransactionDate);

                // Get total count for pagination
                var totalRecords = await query.CountAsync();

                // Fetch paginated data
                var payments = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(ca => new
                    {
                        ca.Id,
                        ca.TransactionDate,
                        ca.PaymentType,
                        ca.Amount,
                        BankName = ca.Bank != null ? ca.Bank.Name : null,
                        ca.Remarks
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
                var payment = await _context.CustomerAccounts.FindAsync(paymentId);

                if (payment == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Payment record not found."
                    });
                }

                // Fetch the related sale order using the payment reference
                var saleOrder = await _context.Sales
                    .FirstOrDefaultAsync(so => ("SO-" + so.Id) == payment.ReferenceNo);

                if (saleOrder == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Related sale order not found."
                    });
                }

                // Update the sale order's paid amount and balance
                saleOrder.PaidAmount -= payment.Amount;
                saleOrder.Balance += payment.Amount;

                // Update the payment status based on the new balance
                if (saleOrder.Balance == 0)
                {
                    saleOrder.PaymentStatus = "Paid";
                }
                else if (saleOrder.PaidAmount == 0)
                {
                    saleOrder.PaymentStatus = "Unpaid";
                }
                else
                {
                    saleOrder.PaymentStatus = "Partial";
                }

                _context.Sales.Update(saleOrder);

                // Remove the payment record
                _context.CustomerAccounts.Remove(payment);

                // Save changes to the database
                await _context.SaveChangesAsync();

                // Commit the transaction
                await transaction.CommitAsync();

                return Json(new
                {
                    success = true,
                    message = "Payment deleted successfully.",
                    orderId = saleOrder.Id // To reload the payment history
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
