using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class BankAccount
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Bank Name is required")]
        [Display(Name = "Bank Name")]
        [StringLength(100, ErrorMessage = "Bank Name cannot exceed 100 characters.")]
        public string Name { get; set; }

        [Display(Name = "Branch Name")]
        [StringLength(100, ErrorMessage = "Branch Name cannot exceed 100 characters.")]
        public string? BranchName { get; set; }

        [Required(ErrorMessage = "Account Number is required")]
        [Display(Name = "Account Number")]
        [StringLength(50, ErrorMessage = "Account Number cannot exceed 50 characters.")]
        public string AccountNumber { get; set; }

        [Display(Name = "IFSC Code")]
        [StringLength(20, ErrorMessage = "IFSC Code cannot exceed 20 characters.")]
        public string? IFSCCode { get; set; }

        [Required(ErrorMessage = "Account Holder Name is required")]
        [Display(Name = "Account Holder Name")]
        [StringLength(100, ErrorMessage = "Account Holder Name cannot exceed 100 characters.")]
        public string AccountHolderName { get; set; }

        // Foreign Key to Currency
        [Required(ErrorMessage = "Default Currency is required")]
        [Display(Name = "Currency")]
        public int CurrencyId { get; set; } = 1;

        [ForeignKey("CurrencyId")]
        public Currency Currency { get; set; }

        [Display(Name = "Remarks")]
        [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
        public string? Remarks { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }
    }
}
public class BankViewModel
{
    public int Id { get; set; }
    public string DisplayName { get; set; }
}

