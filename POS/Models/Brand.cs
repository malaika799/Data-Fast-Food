using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Brand
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Brand Name")]
        public string BrandName { get; set; }

        [Required]
        [Display(Name = "Product Count")]
        public int Count { get; set; } = 0;

        [Display(Name = "Added Date")]
        [Required] // Make this field required
        public DateTime AddedDateTime { get; set; } = DateTime.Now; // Set default value as current date and time

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; } // Optional field, no [Required] attribute
    }
}
