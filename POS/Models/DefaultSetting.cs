using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Xml.Linq;

namespace POS.Models
{
    public class DefaultSetting
    {
        [Key] 
        public int Id { get; set; }

        // Foreign Key to Currency
        [Required(ErrorMessage = "Default Currency is required")]
        [Display(Name = "Currency")]
        public int CurrencyId { get; set; } = 1;

        [ForeignKey("CurrencyId")]
        public Currency Currency { get; set; }

        [Display(Name = "Currency Icon Right Side")]
        public bool IsCurrencyIconRightSide { get; set; }

        [Display(Name = "Change Logo")]
        public string? LogoPath { get; set; } 

        [Display(Name = "Company Name")]
        [Required(ErrorMessage = "Company Name is required")]
        public string CompanyName { get; set; }

        [Display(Name = "Default Email")]
        [Required(ErrorMessage = "Default Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string DefaultEmail { get; set; }

        [Display(Name = "Primary Phone")]
        [Required(ErrorMessage = "Primary phone number is required.")]
        [Phone(ErrorMessage = "Invalid phone number.")]
        public string CompanyPhone { get; set; }

        [Display(Name = "Secondary Phone")]
        public string? SecondaryPhone { get; set; }

        [Display(Name = "Alternate Contact")]
        public string? AlternatePhone { get; set; }


        [Display(Name = "Footer")]
        public string? Footer { get; set; } 

        [Display(Name = "Default Warehouse")]
        public string? DefaultWarehouse { get; set; }

        [Display(Name = "Developed By")]
        [Required(ErrorMessage = "Developed By is required")]
        public string DevelopedBy { get; set; }

        // Foreign Key to Customer
        [Required(ErrorMessage = "Default Customer is required")]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; } = 1;

        [ForeignKey("CustomerId")]
        public Customer Customer { get; set; }

        [Display(Name = "Country")]
        [Required(ErrorMessage = "Country is required")]
        public string Country { get; set; }

        [Display(Name = "State")]
        [Required(ErrorMessage = "State is required")]
        public string State { get; set; }

        [Display(Name = "City")]
        public string? City { get; set; }

        [Display(Name = "Postal Code")]
        [Required(ErrorMessage = "Postal Code is required")]
        public string PostalCode { get; set; }

        [Display(Name = "Address")]
        public string? Address { get; set; }

        [Display(Name = "Date Format")]
        //[Required(ErrorMessage = "Date Format is required")]
        public string? DateFormat { get; set; }

        [Display(Name = "Added Date")]
        [Required] // Make this field required
        public DateTime AddedDateTime { get; set; } = DateTime.Now; 

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; } 
    }
}
