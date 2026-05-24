using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class StockTransfer
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Transfer Type")]
        public string? TransferType { get; set; } // Example: "WarehouseToWarehouse", "WarehouseToStore"

        [Display(Name = "From Warehouse")]
        public int? FromWarehouseId { get; set; }

        [ForeignKey("FromWarehouseId")]
        public virtual Warehouse? FromWarehouse { get; set; } // Optional for "WarehouseToStore" transfer

        [Display(Name = "To Warehouse")]
        public int? ToWarehouseId { get; set; }

        [ForeignKey("ToWarehouseId")]
        public virtual Warehouse? ToWarehouse { get; set; } // Optional for "WarehouseToStore" transfer

        [Display(Name = "To Store")]
        public int? ToStoreId { get; set; }

        [ForeignKey("ToStoreId")]
        public virtual Store? ToStore { get; set; } // Store for "WarehouseToStore" transfer

        [Display(Name = "Transfer Date")]
        [Required(ErrorMessage = "Transfer date is required")]
        [DataType(DataType.Date)]
        public DateTime TransferDate { get; set; }

        [Display(Name = "Status")]
        [Required(ErrorMessage = "Transfer status is required")]
        public string Status { get; set; } // Example: "Pending", "Completed"

        [Display(Name = "Note")]
        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        // Navigation Property for Transfer Details (Items being transferred)
        public virtual ICollection<StockTransferDetail> TransferDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class StockTransferDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public virtual Products Product { get; set; }

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Display(Name = "Unit Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Unit Cost must be a valid number")]
        public decimal UnitCost { get; set; }

        [Display(Name = "Subtotal")]
        [Range(0, double.MaxValue, ErrorMessage = "Subtotal must be a valid number")]
        public decimal Subtotal { get; set; }

        [Display(Name = "Stock Transfer")]
        public int StockTransferId { get; set; }

        [ForeignKey("StockTransferId")]
        public virtual StockTransfer StockTransfer { get; set; }
    }
}
