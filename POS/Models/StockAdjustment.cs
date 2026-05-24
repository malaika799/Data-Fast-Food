using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class StockAdjustment
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Adjustment Date")]
        [Required(ErrorMessage = "Adjustment date is required")]
        [DataType(DataType.Date)]
        public DateTime AdjustmentDate { get; set; } = DateTime.Now;

        [Display(Name = "Location Type")]
        [Required(ErrorMessage = "Location type is required")]
        public string LocationType { get; set; } // Warehouse or Store

        [Display(Name = "Location")]
        [Required(ErrorMessage = "Location is required")]
        public int LocationId { get; set; } // WarehouseId or StoreId

        [Display(Name = "Reason")]
        [Required(ErrorMessage = "Reason is required")]
        [StringLength(250, ErrorMessage = "Reason cannot exceed 250 characters")]
        public string Reason { get; set; } // e.g., Damaged, Expired, Theft

        [Display(Name = "Notes")]
        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        public string? Notes { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }

        // Navigation Property for StockAdjustmentDetails
        public virtual ICollection<StockAdjustmentDetail> AdjustmentDetails { get; set; }
    }

    public class StockAdjustmentDetail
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

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Display(Name = "Cost per Unit")]
        [Range(0, double.MaxValue, ErrorMessage = "Cost per Unit must be a valid number")]
        public decimal CostPerUnit { get; set; }

        [Display(Name = "Total Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Total Cost must be a valid number")]
        public decimal TotalCost { get; set; }

        [Display(Name = "Adjustment Type")]
        [Required(ErrorMessage = "Adjustment type is required")]
        public string AdjustmentType { get; set; } // Increase or Decrease

        [Display(Name = "Stock Adjustment")]
        public int StockAdjustmentId { get; set; }

        [ForeignKey("StockAdjustmentId")]
        public virtual StockAdjustment StockAdjustment { get; set; }
    }
}
