using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class PurchaseReturn
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Return Date")]
        [Required(ErrorMessage = "Return date is required")]
        [DataType(DataType.Date)]
        public DateTime ReturnDate { get; set; }

        [Required]
        [Display(Name = "Supplier")]
        public int SupplierId { get; set; }

        [ForeignKey("SupplierId")]
        public virtual Supplier Supplier { get; set; }

        [Display(Name = "Warehouse")]
        [Required(ErrorMessage = "Warehouse is required")]
        public int WarehouseId { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }

        [Display(Name = "Return Tax")]
        [Range(0, double.MaxValue, ErrorMessage = "Return tax must be a valid number")]
        public decimal ReturnTax { get; set; }

        [Display(Name = "Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal Discount { get; set; }

        [Display(Name = "Shipping Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Shipping cost must be a valid number")]
        public decimal ShippingCost { get; set; }

        [Display(Name = "Total Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Total cost must be a valid number")]
        [Required(ErrorMessage = "Total cost is required")]
        public decimal TotalCost { get; set; }

        [Display(Name = "Refunded Amount")]
        [Range(0, double.MaxValue, ErrorMessage = "Refunded Amount must be a valid number")]
        [Required(ErrorMessage = "Refunded Amount is required")]
        public decimal RefundedAmount { get; set; }

        [Display(Name = "Balance")]
        [Range(0, double.MaxValue, ErrorMessage = "Balance must be a valid number")]
        [Required(ErrorMessage = "Balance Amount is required")]
        public decimal Balance { get; set; }

        [Display(Name = "Status")]
        [Required(ErrorMessage = "Return status is required")]
        public string Status { get; set; } // Example: Pending, Completed, etc.

        [Display(Name = "Payment Status")]
        [Required(ErrorMessage = "Payment status is required")]
        public string PaymentStatus { get; set; } // Example: Refunded, Pending, etc.

        [Display(Name = "Payment Type")]
        [Required(ErrorMessage = "Payment Type is required")]
        public string PaymentType { get; set; } // Example: Cash, Bank Transfer, etc.

        [Display(Name = "Note")]
        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        // Navigation Property for PurchaseReturnDetails (Items in the return)
        public virtual ICollection<PurchaseReturnDetail> ReturnDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class PurchaseReturnDetail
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

        [Display(Name = "Net Unit Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Net Unit Cost must be a valid number")]
        public decimal NetUnitCost { get; set; }

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Display(Name = "Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal Discount { get; set; }

        [Display(Name = "Tax")]
        [Range(0, double.MaxValue, ErrorMessage = "Tax must be a valid number")]
        public decimal Tax { get; set; }

        [Display(Name = "Subtotal")]
        [Range(0, double.MaxValue, ErrorMessage = "Subtotal must be a valid number")]
        public decimal Subtotal { get; set; }

        [Display(Name = "Purchase Return")]
        public int PurchaseReturnId { get; set; }

        [ForeignKey("PurchaseReturnId")]
        public virtual PurchaseReturn PurchaseReturn { get; set; }
    }
}
