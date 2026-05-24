using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models // Use your project's namespace
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string MobileNumber { get; set; }
        public string ImageUrl { get; set; }
        // New Guarantor fields
        [Required]
        [Display(Name = "Guarantor Name")]
        public string GuarantorName { get; set; }

        [Required]
        [Display(Name = "Guarantor Phone Number")]
        public string GuarantorPhoneNumber { get; set; }

        [Required]
        [Display(Name = "Guarantor Address")]
        public string GuarantorAddress { get; set; }

        [Required]
        [Display(Name = "Guarantor ID Card")]
        public string GuarantorIDCARD { get; set; }

        [Display(Name = "ID Card Image URL")]
        public string? IDCardUrl { get; set; } = "~/images/products/default.jpg";

        // Navigation property for user roles
        public virtual ICollection<IdentityUserRole<string>> UserRoles { get; set; } = new List<IdentityUserRole<string>>();
    }
}
