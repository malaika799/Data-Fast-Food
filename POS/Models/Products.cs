using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class Products
    {
        [Key]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Product Name")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Code")]
        public string Code { get; set; }


        // Foreign Key to Category
        [Required]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public Category Category { get; set; }

        [Display(Name = "Sub Category")]
        public string? SubCategory { get; set; }

        // Foreign Key to Brand
        [Required]
        [Display(Name = "Brand")]
        public int BrandId { get; set; }

        [ForeignKey("BrandId")]
        public Brand Brand { get; set; }

        // Foreign Key to Unit
        [Required]
        [Display(Name = "Unit")]
        public int UnitId { get; set; }

        [ForeignKey("UnitId")]
        public Unit Unit { get; set; }

        [Display(Name = "Barcode Symbology")]
        public string? BarcodeSymbology { get; set; }

        [MaxLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Product Price")]
        [Range(0, double.MaxValue, ErrorMessage = "Please enter a valid Price")]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal ProductPrice { get; set; } = 0;

        [Display(Name = "Product Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Please enter a valid cost")]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal ProductCost { get; set; } = 0;

        [Display(Name = "Tax Type")]
        public string? TaxType { get; set; }

        [Display(Name = "Discount Type")]
        public string? DiscountType { get; set; }
        
        [Display(Name = "Discount Value")]
        public decimal DiscountValue { get; set; } = 0;

        [Display(Name = "Tax %")]
        public decimal TaxValue { get; set; } = 0;

        [Display(Name = "Quantity Alert")]
        [Range(0, 9999999, ErrorMessage = "Please enter a valid quantity")]
        public decimal QuantityAlert { get; set; } = 0;

        [Display(Name = "In Stock")]
        public decimal AvailableQuantity { get; set; } = 0;

        [Display(Name = "Added Date Time")]
        [Required] // Make this field required
        public DateTime AddedDateTime { get; set; } = DateTime.Now; // Set default value as current date and time

        [Display(Name = "Updated Date Time")]
        public DateTime? UpdatedDateTime { get; set; } // Optional field, no [Required] attribute

        [Display(Name = "Images")]
        [MaxLength(250)]
        public string? ImageUrl { get; set; }
    }
}
