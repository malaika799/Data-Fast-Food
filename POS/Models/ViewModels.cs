using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace POS.ViewModels
{

    public class AddEmployeePaymentViewModel
    {
        [Required]
        public int EmployeeId { get; set; }

        [Required(ErrorMessage = "Expense Title is required.")]
        [StringLength(100)]
        public string ExpenseTitle { get; set; }

        [Required(ErrorMessage = "Amount is required.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Expense category is required.")]
        public int ExpCategoryId { get; set; }

        [Required(ErrorMessage = "Payment Method is required.")]
        [StringLength(20)]
        public string PaymentMethod { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [Required(ErrorMessage = "Store Id is required.")]
        public int StoreId { get; set; }
    }

    public class KitchenOrderView
    {
        public int OrderID { get; set; }
        public DateTime OrderTime { get; set; }
        public string TableNumber { get; set; }
        public string CustomerName { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string Server { get; set; }
        public string Course { get; set; }
        public string Status { get; set; }  // e.g., "In Progress"
        public List<OrderItemViewModel> Items { get; set; }
        public string SpecialInstructions { get; set; }
    }

    public class OrderItemViewModel
    {
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
    }
    public class POSViewModel
    {
        public List<ProductViewModel> Products { get; set; }
        public List<CategoryViewModel> Categories { get; set; }
        public List<StoreViewModel> Stores { get; set; }
        public List<CartItemViewModel> CartItems { get; set; }

        public List<CustomersViewModel> Customers { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }

    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public decimal Stock { get; set; }
        public string Code { get; set; }
        public string Unit { get; set; }
    }

    public class CategoryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class StoreViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class CustomersViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string phone { get; set; }
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string SerialNumber { get; set; }
        public string Code { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class HeldInvoiceViewModel
    {
        public List<CartItemViewModel> CartItems { get; set; }
        public StoreDetailsViewModel StoreDetails { get; set; }
        public CustomerDetailsViewModel CustomerDetails { get; set; } // Added property
    }

    public class StoreDetailsViewModel
    {
        public string StoreId { get; set; }
        public string StoreName { get; set; }
    }


    public class ImportProductViewModel
    {
        [Required]
        public IFormFile CsvFile { get; set; }
    }

    public class SaleViewModel
    {
        public int CustomerId { get; set; }
        public int StoreId { get; set; }
        public decimal OrderTax { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalCost { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Balance { get; set; }
        public string PaymentType { get; set; }
        public string Note { get; set; }
    }

    public class CustomerDetailsViewModel
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
    }


    public class ThermalInvoiceViewModel
    {
        public int SaleID { get; set; }
        public string TableNumber { get; set; }
        public string CustomerName { get; set; }
        public string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string StoreName { get; set; }
        public DateTime SaleDate { get; set; }
        public List<CartItemViewModel> CartItems { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public string BarcodeImage { get; set; }   //  ⬅ Base-64 data-URI
    }

    public class StockReportPdfViewModel
    {
        public int StoreId { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public IEnumerable<StockReportItem> ReportData { get; set; }
    }

    public class StockReportItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Code { get; set; }
        public string Category { get; set; }
        public string Unit { get; set; }
        public decimal AvailableQuantity { get; set; }
        public string Location { get; set; }
    }

    public class ManageRolePermissionVM
    {
        public string RoleId { get; set; }
        public string RoleName { get; set; }
        public List<PermissionCheckboxItem> PermissionCheckboxes { get; set; }
    }

    public class PermissionCheckboxItem
    {
        public int PermissionId { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public bool IsAssigned { get; set; }
    }

    public class RoleCreateViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Role Name")]
        public string Name { get; set; }
    }

    public class PermissionCreateViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Permission Name (e.g. CanViewDashboard)")]
        public string Name { get; set; }

        [StringLength(200)]
        [Display(Name = "Display Name (Human-Readable)")]
        public string DisplayName { get; set; }
    }

    public class UserViewModel : IValidatableObject
    {
        public string? Id { get; set; }

        [Required, Display(Name = "First Name")]
        public string FirstName { get; set; } = "";

        [Required, Display(Name = "Last Name")]
        public string LastName { get; set; } = "";

        [Required, EmailAddress, Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required, Display(Name = "Mobile Number")]
        public string MobileNumber { get; set; } = "";

        [Required, Display(Name = "Guarantor Name")]
        public string GuarantorName { get; set; } = "";

        [Required, Display(Name = "Guarantor Phone Number")]
        public string GuarantorPhoneNumber { get; set; } = "";

        [Required, Display(Name = "Guarantor Address")]
        public string GuarantorAddress { get; set; } = "";

        [Required, Display(Name = "Guarantor ID Card")]
        public string GuarantorIDCARD { get; set; } = "";

        [Display(Name = "Profile Image URL")]
        public string ImageUrl { get; set; } = "~/images/products/default.jpg";

        [Display(Name = "ID Card Image URL")]
        public string IDCardUrl { get; set; } = "~/images/products/default.jpg";

        [Display(Name = "Upload Profile Image")]
        public IFormFile? ProfileImageFile { get; set; }

        [Display(Name = "Upload Guarantor ID Card Image")]
        public IFormFile? IDCardImageFile { get; set; }

        [StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
        public string? Password { get; set; }

        [DataType(DataType.Password),
         Compare("Password", ErrorMessage = "The password and confirmation do not match.")]
        public string? ConfirmPassword { get; set; }

        [Display(Name = "Role")]
        public string? SelectedRole { get; set; }

        public List<SelectListItem> AllRoles { get; set; } = new();

        /* ───── Conditional validation ───── */
        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            bool isNew = string.IsNullOrEmpty(Id);

            if (isNew)
            {
                if (ProfileImageFile == null)
                    yield return new ValidationResult("Profile image is required.",
                                                      new[] { nameof(ProfileImageFile) });

                if (IDCardImageFile == null)
                    yield return new ValidationResult("ID card image is required.",
                                                      new[] { nameof(IDCardImageFile) });

                if (string.IsNullOrWhiteSpace(Password))
                    yield return new ValidationResult("Password is required.",
                                                      new[] { nameof(Password) });
            }
        }

    }
}
