using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class Expense
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Expense Title")]
        public string ExpenseTitle { get; set; }

        [Required]
        [Display(Name = "Amount")]
        [Range(0.01, 999999999999999999.999999999999999, ErrorMessage = "Amount must be greater than zero.")]
        [Column(TypeName = "decimal(38,18)")] // Precision: 38, Scale: 18
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "Expense Date")]
        public DateTime ExpenseDate { get; set; } = DateTime.Now;

        [Display(Name = "Category")]
        public int ExpCategoryId { get; set; } // Nullable for cash transactions

        [ForeignKey("ExpCategoryId")]
        public virtual ExpenseCategory ExpCategory { get; set; } // Navigation property for Expense Category

        [Display(Name = "Store")]
        public int StoreId { get; set; }

        [ForeignKey("StoreId")]
        public virtual Store Store { get; set; } // Navigation property for Store

        [Display(Name = "Description")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        [MaxLength(20)]
        public string PaymentMethod { get; set; } // e.g., Cash, Card, Bank Transfer

        [Display(Name = "Bank")]
        public int? BankId { get; set; } // Nullable for cash transactions

        [ForeignKey("BankId")]
        public virtual BankAccount? Bank { get; set; } // Navigation property for Bank

        [Display(Name = "Reference Number")]
        [MaxLength(50)]
        public string? ReferenceNumber { get; set; } // Optional field for invoice or tracking number

        [Display(Name = "Attachment URL")]
        public string? AttachmentURL { get; set; } // URL or file path to attached receipt

        [Display(Name = "Added Date")]
        [Required]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; }

        // Link the Expense to an Employee
        [Required]
        [Display(Name = "Employee ID")]
        public int EmployeeId { get; set; } // Foreign key to Employee

        // Navigation property to Employee
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } // Navigation property for Employee
    }
}