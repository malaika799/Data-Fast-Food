using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Supplier
    {
        [Key] // Primary Key for the supplier table
        public int Id { get; set; }

        [Display(Name = "Name")]
        [Required(ErrorMessage = "Supplier Name is required")]
        public string Name { get; set; }

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }

        [Display(Name = "Phone Number")]
        [Required(ErrorMessage = "Phone Number is required")]
        [Phone(ErrorMessage = "Invalid Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "Opening Balance")]
        [Required(ErrorMessage = "Opening Balance is required")]
        public decimal OpeningBalance { get; set; } = 0;

        [Display(Name = "Country")]
        public string? Country { get; set; }

        [Display(Name = "City")]
        public string? City { get; set; }

        [Display(Name = "Address")]
        [Required(ErrorMessage = "Address is required")]
        public string Address { get; set; }

        [Display(Name = "Bank Name")]
        [Required(ErrorMessage = "Bank Name is required")]
        public string BankName { get; set; }

        [Display(Name = "Account No")]
        [Required(ErrorMessage = "Account Number is required")]
        public string AccountNo { get; set; }

        [Display(Name = "Owner Name")]
        [Required(ErrorMessage = "Account Name is required")]
        public string AccountName { get; set; }

        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
