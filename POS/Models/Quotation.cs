using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class Quotation
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Quotation Date")]
        [Required(ErrorMessage = "Quotation date is required")]
        [DataType(DataType.Date)]
        public DateTime QuotationDate { get; set; }

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public virtual Customer Customer { get; set; }

        [Display(Name = "Store")]
        [Required(ErrorMessage = "Store is required")]
        public int StoreId { get; set; }

        [ForeignKey("StoreId")]
        public virtual Store Store { get; set; }

        [Display(Name = "Order Tax (%)")]
        [Range(0, double.MaxValue, ErrorMessage = "Order tax must be a valid number")]
        public decimal OrderTax { get; set; }

        [Display(Name = "Order Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal Discount { get; set; } = 0;

        [Display(Name = "Shipping Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Shipping cost must be a valid number")]
        public decimal ShippingCost { get; set; }

        [Display(Name = "Total Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Total cost must be a valid number")]
        [Required(ErrorMessage = "Total cost is required")]
        public decimal TotalCost { get; set; }

        [Display(Name = "Quotation Status")]
        [Required(ErrorMessage = "Quotation status is required")]
        public string QuotationStatus { get; set; } // e.g., Sent, Pending, etc.

        [Display(Name = "Expiration Date")]
        [DataType(DataType.Date)]
        public DateTime? ExpirationDate { get; set; }

        [Display(Name = "Payment Type")]
        public string? PaymentType { get; set; } // e.g., Cash, Card, etc.

        [Display(Name = "Bank Account")]
        [Required(ErrorMessage = "Bank Account is required")]
        public int BankAccountId { get; set; }

        [ForeignKey("BankAccountId")]
        public virtual BankAccount BankAccount { get; set; }

        [Display(Name = "Note")]
        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        // Navigation Property for QuotationDetails (line items)
        public virtual ICollection<QuotationDetail> QuotationDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class QuotationDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Product Name")]
        public string? ProductName { get; set; }

        [Display(Name = "Serial")]
        public string? SerialNo { get; set; }

        [Display(Name = "Net Unit Price")]
        [Range(0, double.MaxValue, ErrorMessage = "Net Unit Price must be a valid number")]
        public decimal NetUnitPrice { get; set; }

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Display(Name = "Line Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal LineDiscount { get; set; }

        [Display(Name = "Tax (%)")]
        [Range(0, double.MaxValue, ErrorMessage = "Tax must be a valid number")]
        public decimal Tax { get; set; }

        [Display(Name = "Subtotal")]
        [Range(0, double.MaxValue, ErrorMessage = "Subtotal must be a valid number")]
        public decimal Subtotal { get; set; }

        [Display(Name = "Quotation")]
        public int QuotationId { get; set; }

        [ForeignKey("QuotationId")]
        public virtual Quotation Quotation { get; set; }
    }
}
