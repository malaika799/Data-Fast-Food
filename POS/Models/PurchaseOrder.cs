using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class PurchaseOrder
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Order date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Order Date")]
        public DateTime OrderDate { get; set; }

        [Required(ErrorMessage = "Supplier is required")]
        [Display(Name = "Supplier")]
        public int SupplierId { get; set; }

        [ForeignKey("SupplierId")]
        public virtual Supplier Supplier { get; set; }

        [Required(ErrorMessage = "Warehouse is required")]
        [Display(Name = "Warehouse")]
        public int WarehouseId { get; set; }

        [ForeignKey("WarehouseId")]
        public virtual Warehouse Warehouse { get; set; }

        [Required(ErrorMessage = "Currency is required")]
        [Display(Name = "Currency")]
        public int CurrencyId { get; set; }

        [ForeignKey("CurrencyId")]
        public virtual Currency Currency { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Order tax must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Order Tax")]
        public decimal OrderTax { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Discount")]
        public decimal Discount { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Shipping cost must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Shipping Cost")]
        public decimal ShippingCost { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Total cost must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Total Cost")]
        public decimal TotalCost { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Paid amount must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Paid Amount")]
        public decimal PaidAmount { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Balance must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Balance")]
        public decimal Balance { get; set; }

        [Required(ErrorMessage = "Order status is required")]
        [Display(Name = "Status")]
        public string Status { get; set; } // Example: Pending, Received, etc.

        [Required(ErrorMessage = "Payment status is required")]
        [Display(Name = "Payment Status")]
        public string PaymentStatus { get; set; } // Example: Paid, Unpaid, etc.

        [Required(ErrorMessage = "Payment type is required")]
        [Display(Name = "Payment Type")]
        public string PaymentType { get; set; } // Example: Cash, Check, etc.

        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        [Display(Name = "Note")]
        public string? Note { get; set; }

        // Navigation Property for PurchaseOrderDetails (Items in the order)
        public virtual ICollection<PurchaseOrderDetail> OrderDetails { get; set; }

        [Required]
        [Display(Name = "Created Date")]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class PurchaseOrderDetail
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Product is required")]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public virtual Products Product { get; set; }

        [StringLength(100, ErrorMessage = "Serial No cannot exceed 100 characters")]
        [Display(Name = "Serial No")]
        public string? SerialNo { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Net Unit Cost must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Net Unit Cost")]
        public decimal NetUnitCost { get; set; }

        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        [Display(Name = "Quantity")]
        public decimal Quantity { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Discount")]
        public decimal Discount { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Tax must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Tax")]
        public decimal Tax { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Subtotal must be a valid number")]
        [Column(TypeName = "decimal(18, 6)")]
        [Display(Name = "Subtotal")]
        public decimal Subtotal { get; set; }


        [Required(ErrorMessage = "Purchase order ID is required")]
        [Display(Name = "Purchase Order")]
        public int PurchaseOrderId { get; set; }

        [ForeignKey("PurchaseOrderId")]
        public virtual PurchaseOrder PurchaseOrder { get; set; }
    }
}
