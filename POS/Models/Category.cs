using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Category Name")]
        public string CategoryName { get; set; }

        [Required]
        [Display(Name = "Product Count")]
        public int Count { get; set; } = 0;

        [Display(Name = "Added Date")]
        [Required] // Make this field required
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
