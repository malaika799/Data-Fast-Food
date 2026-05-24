using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class Sale
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Sale Date")]
        [Required(ErrorMessage = "Sale date is required")]
        [DataType(DataType.Date)]
        public DateTime SaleDate { get; set; }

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

        [Display(Name = "Restaurant Table")]
        [Required(ErrorMessage = "Restaurant TableTable is required")]
        public int? RestaurantTableId { get; set; }

        [ForeignKey("RestaurantTableId")]
        public virtual RestaurantTable? RestaurantTable { get; set; }

        [Display(Name = "Order Tax")]
        [Range(0, double.MaxValue, ErrorMessage = "Order tax must be a valid number")]
        public decimal OrderTax { get; set; }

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

        [Display(Name = "Paid Amount")]
        [Range(0, double.MaxValue, ErrorMessage = "Paid Amount must be a valid number")]
        [Required(ErrorMessage = "Paid Amount is required")]
        public decimal PaidAmount { get; set; }

        [Display(Name = "Balance")]
        [Range(0, double.MaxValue, ErrorMessage = "Balance must be a valid number")]
        [Required(ErrorMessage = "Balance Amount is required")]
        public decimal Balance { get; set; }

        [Display(Name = "Status")]
        [Required(ErrorMessage = "Sale status is required")]
        public string Status { get; set; } // Example: Completed, Pending, etc.

        [Display(Name = "Payment Status")]
        [Required(ErrorMessage = "Payment status is required")]
        public string PaymentStatus { get; set; } // Example: Paid, Unpaid, etc.

        [Display(Name = "Payment Type")]
        [Required(ErrorMessage = "Payment Type is required")]
        public string PaymentType { get; set; } // Example: Cash, Card, etc.

        [Display(Name = "Note")]
        [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters")]
        public string? Note { get; set; }

        [Display(Name = "Is Return")]
        [Required(ErrorMessage = "IsReturn field is required")]
        public bool IsReturn { get; set; } = false; // Default is false

        // Navigation Property for SaleDetails (Items in the sale)
        public virtual ICollection<SaleDetail> SaleDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    public class SaleDetail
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
        [Range(0, double.MaxValue, ErrorMessage = "Net Unit Price must be a valid number")]
        public decimal NetUnitPrice { get; set; }

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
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

        [Display(Name = "Sale")]
        public int SaleId { get; set; }

        [ForeignKey("SaleId")]
        public virtual Sale Sale { get; set; }
    }
}

public class SalesOverviewViewModel
{
    public string FormattedTodaySales { get; set; }
    public decimal Performance { get; set; }
    public string MonthlySales { get; set; }
    public string MonthlyPurchases { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalSuppliers { get; set; }
    public decimal TotalPurchases { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalSaleReturns { get; set; }
    public decimal TotalPurchaseReturns { get; set; }
    public int ActiveSubscriptions { get; set; }

    // New Property for Top 5 Customers
    public List<TopCustomerViewModel> TopCustomers { get; set; }
    public List<TopProductViewModel> TopProducts { get; set; }
    public List<RecentSaleViewModel> RecentSales { get; set; }
    public List<StockAlertViewModel> StockAlerts { get; set; }
}
public class TopCustomerViewModel
{
    public string CustomerName { get; set; }
    public decimal TotalAmount { get; set; }
}
public class TopProductViewModel
{
    public string ProductName { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal TotalAmount { get; set; }
}
public class RecentSaleViewModel
{
    public DateTime OrderDate { get; set; }
    public string CustomerName { get; set; }
    public string StoreName { get; set; }
    public string Status { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public string PaymentStatus { get; set; }
}

public class StockAlertViewModel
{
    public string ProductName { get; set; }
    public string ProductCode { get; set; }
    public string CategoryName { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public string Unit { get; set; } // e.g., "pcs", "kg", "liters"
}





