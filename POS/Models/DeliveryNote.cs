using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    public class DeliveryNote
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        public virtual Customer Customer { get; set; }


        [Display(Name = "Delivery Location")]
        [Required(ErrorMessage = "Delivery location is required")]
        public string DeliveryLocation { get; set; }

        [Display(Name = "Delivery Charge")]
        [Range(0, double.MaxValue, ErrorMessage = "Delivery charge must be a valid number")]
        public decimal DeliveryCharge { get; set; }

        [Display(Name = "Additional Charges")]
        [Range(0, double.MaxValue, ErrorMessage = "Additional charges must be a valid number")]
        public decimal AdditionalCharges { get; set; } = 0;

        [Display(Name = "Handling Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Handling cost must be a valid number")]
        public decimal HandlingCost { get; set; }

        [Display(Name = "Total Amount")]
        [Range(0, double.MaxValue, ErrorMessage = "Total amount must be a valid number")]
        [Required(ErrorMessage = "Total amount is required")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Delivery Status")]
        [Required(ErrorMessage = "Delivery status is required")]
        public string DeliveryStatus { get; set; } // Example: Pending, Delivered, Cancelled, etc.

        [Display(Name = "Expected Delivery Date")]
        [DataType(DataType.Date)]
        public DateTime? ExpectedDeliveryDate { get; set; }

        [Display(Name = "Payment Method")]
        public string? PaymentMethod { get; set; } // Example: Cash on Delivery, Card, etc.

        [Display(Name = "Rider Name")]
        public string? RiderName { get; set; }

        [Display(Name = "Remarks")]
        [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters")]
        public string? Remarks { get; set; }

        // Navigation Property for DeliveryNoteDetails (Items in the delivery note)
        public virtual ICollection<DeliveryNoteDetail> DeliveryNoteDetails { get; set; }

        [Display(Name = "Created Date")]
        [Required]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Last Updated Date")]
        public DateTime? LastUpdatedDate { get; set; }
    }

    public class DeliveryNoteDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Item Name")]
        public string ItemName { get; set; }

        [Display(Name = "Serial")]
        public string? SerialNo { get; set; }

        [Display(Name = "Unit Price")]
        [Range(0, double.MaxValue, ErrorMessage = "Unit Price must be a valid number")]
        public decimal UnitPrice { get; set; }

        [Display(Name = "Quantity")]
        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1")]
        public int Quantity { get; set; }

        [Display(Name = "Discount")]
        [Range(0, double.MaxValue, ErrorMessage = "Discount must be a valid number")]
        public decimal Discount { get; set; }

        [Display(Name = "Tax %")]
        [Range(0, double.MaxValue, ErrorMessage = "Tax amount must be a valid number")]
        public decimal Tax { get; set; }

        [Display(Name = "Total")]
        [Range(0, double.MaxValue, ErrorMessage = "Total must be a valid number")]
        public decimal Subtotal { get; set; }

        [Display(Name = "Delivery Note")]
        public int DeliveryNoteId { get; set; }

        [ForeignKey("DeliveryNoteId")]
        public virtual DeliveryNote DeliveryNote { get; set; }
    }
}
