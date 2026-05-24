using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Currency
    {
        [Key] // Primary Key for the currency table
        public int Id { get; set; }

        [Display(Name = "Name")]
        [Required(ErrorMessage = "Currency Name is required")]
        public string Name { get; set; }

        [Display(Name = "Code")]
        [Required(ErrorMessage = "Currency Code is required")]
        public string Code { get; set; }

        [Display(Name = "Symbol")]
        [Required(ErrorMessage = "Currency Symbol is required")]
        public string Symbol { get; set; }

        [Display(Name = "Exchange Rate (USD TO)")]
        [Required(ErrorMessage = "Exchange Rate is required")]
        public decimal ExchangeRate { get; set; }

        [Display(Name = "Added Date")]
        [Required] // Make this field required
        public DateTime AddedDateTime { get; set; } = DateTime.Now; 

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; } 
    }
}
