using System;
using System.ComponentModel.DataAnnotations;

namespace POS.Models
{
    public class ExpenseCategory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Category Name")]
        public string CategoryName { get; set; }

        [Display(Name = "Description")]
        [MaxLength(500)]
        public string Description { get; set; }

        [Display(Name = "Added Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
