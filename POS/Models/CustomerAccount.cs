using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class CustomerAccount
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Reference No")]
        public string? ReferenceNo { get; set; } // "SaleID", "PurchaseID"

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }
        [ForeignKey("CustomerId")]
        public virtual Customer Customer { get; set; }

        [Required]
        [Display(Name = "Transaction Type")]
        public string TransactionType { get; set; } // "Credit", "Debit"

        [Required]
        [Display(Name = "Payment Type")]
        public string PaymentType { get; set; } // "Cash", "Bank Transfer", "Cheque", etc.

        [Display(Name = "Bank")]
        public int? BankId { get; set; } // Nullable for cash transactions

        [ForeignKey("BankId")]
        public virtual BankAccount? Bank { get; set; } // Navigation property for Bank

        [Required]
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "Transaction Date")]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Display(Name = "Remarks")]
        public string? Remarks { get; set; }
    }

}
