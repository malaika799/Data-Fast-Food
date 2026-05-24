using System;
using System.ComponentModel.DataAnnotations;

namespace POS.Models
{
    public class RestaurantTable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        [Display(Name = "Table No.")]
        public string TableNumber { get; set; }      // e.g. "T1", "A-05"

        [Required]
        [Display(Name = "Capacity")]
        public int Capacity { get; set; }            // How many seats

        [Required]
        [Display(Name = "Status")]
        public string Status { get; set; }

        [Required]
        [Display(Name = "Added Date")]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
