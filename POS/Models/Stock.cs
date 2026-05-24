using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Stock
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Reference No")]
        public string? ReferenceNo { get; set; } // "SaleID", "PurchaseID"

        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }
        [ForeignKey("ProductId")]
        public virtual Products Product { get; set; }

        [Display(Name = "Warehouse")]
        public int? WarehouseId { get; set; } // Null if stock is in a store.
        [ForeignKey("WarehouseId")]
        public virtual Warehouse? Warehouse { get; set; }

        [Display(Name = "Store")]
        public int? StoreId { get; set; } // Null if stock is in a warehouse.
        [ForeignKey("StoreId")]
        public virtual Store? Store { get; set; }

        [Required]
        [Display(Name = "Stock Quantity")]
        public decimal Quantity { get; set; }

        [Required]
        [Display(Name = "Stock Type")]
        public string StockType { get; set; } // E.g., "Purchase", "Transfer", "Sale"

        [Display(Name = "Transaction Date")]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Display(Name = "Remarks")]
        public string? Remarks { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;
    }
}
