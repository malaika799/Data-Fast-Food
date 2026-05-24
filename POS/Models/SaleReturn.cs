using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class SaleReturn
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Return Date")]
        [Required(ErrorMessage = "Return date is required")]
        [DataType(DataType.Date)]
        public DateTime ReturnDate { get; set; } = DateTime.Now;

        [Display(Name = "Sale")]
        public int? SaleId { get; set; }

        [ForeignKey("SaleId")]
        public virtual Sale? Sale { get; set; }

        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public virtual Customer Customer { get; set; }

        [Display(Name = "Store")]
        public int StoreId { get; set; }

        [ForeignKey("StoreId")]
        public virtual Store Store { get; set; }

        [Display(Name = "Return Tax")]
        [Range(0, double.MaxValue, ErrorMessage = "Return tax must be a valid number")]
        public decimal ReturnTax { get; set; }

        [Display(Name = "Total Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Total discount must be a valid number")]
        public decimal TotalDiscount { get; set; }

        [Display(Name = "Shipping Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Shipping cost must be a valid number")]
        public decimal ShippingCost { get; set; }

        [Display(Name = "Total Refund")]
        [Range(0, double.MaxValue, ErrorMessage = "Total refund must be a valid number")]
        [Required(ErrorMessage = "Total refund is required")]
        public decimal TotalRefund { get; set; }

        [Display(Name = "Paid Amount")]
        [Range(0, double.MaxValue, ErrorMessage = "Paid amount must be a valid number")]
        public decimal PaidAmount { get; set; }

        [Display(Name = "Refund Balance")]
        [Range(0, double.MaxValue, ErrorMessage = "Refund balance must be a valid number")]
        public decimal RefundBalance { get; set; }

        [Display(Name = "Return Status")]
        [Required(ErrorMessage = "Return status is required")]
        public string Status { get; set; } // Example: Completed, Pending, etc.

        [Display(Name = "Payment Status")]
        [Required(ErrorMessage = "Payment status is required")]
        public string PaymentStatus { get; set; } // Example: Refunded, Partially Refunded, etc.

        [Display(Name = "Payment Type")]
        [Required(ErrorMessage = "Payment type is required")]
        public string PaymentType { get; set; } // Example: Cash, Card, etc.

        [Display(Name = "Reason for Return")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters")]
        public string? ReturnReason { get; set; }

        [Display(Name = "Additional Notes")]
        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        // Navigation property for SaleReturnDetails
        public virtual ICollection<SaleReturnDetail> SaleReturnDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class SaleReturnDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public virtual Products Product { get; set; }

        [Display(Name = "Serial No")]
        public string? SerialNo { get; set; }

        [Display(Name = "Net Unit Price")]
        [Range(0, double.MaxValue, ErrorMessage = "Net unit price must be a valid number")]
        public decimal NetUnitPrice { get; set; }

        [Required(ErrorMessage = "Quantity returned is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Sale qty must be at least 1")]
        public decimal SaleQty { get; set; }

        [Display(Name = "Quantity Returned")]
        [Required(ErrorMessage = "Quantity returned is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public decimal Quantity { get; set; }

        [Display(Name = "Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal Discount { get; set; }

        [Display(Name = "Tax")]
        [Range(0, double.MaxValue, ErrorMessage = "Tax must be a valid number")]
        public decimal Tax { get; set; }

        [Display(Name = "Subtotal")]
        [Range(0, double.MaxValue, ErrorMessage = "Subtotal must be a valid number")]
        public decimal Subtotal { get; set; }

        [Display(Name = "Sale Return")]
        public int SaleReturnId { get; set; }

        [ForeignKey("SaleReturnId")]
        public virtual SaleReturn SaleReturn { get; set; }
    }
}
