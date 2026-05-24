using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Warehouse
    {
        [Key] 
        public int Id { get; set; }

        [Display(Name = "Name")]
        [Required(ErrorMessage = "Warehouse Name is required")]
        public string Name { get; set; }

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }

        [Display(Name = "Phone Number")]
        [Required(ErrorMessage = "Phone Number is required")]
        [Phone(ErrorMessage = "Invalid Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "Country")]
        public string? Country { get; set; }

        [Display(Name = "City")]
        public string? City { get; set; }

        [Display(Name = "Zip Code")]
        public string? ZipCode { get; set; }

        [Display(Name = "Added Date")]
        [Required] 
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
