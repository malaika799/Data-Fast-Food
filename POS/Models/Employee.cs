using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents an employee within the organization.
/// </summary>
public class Employee
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; }

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; }

    [Phone(ErrorMessage = "Invalid phone number.")]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Hire date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Hire Date")]
    public DateTime? HireDate { get; set; }

    [StringLength(100, ErrorMessage = "Position cannot exceed 100 characters.")]
    public string Position { get; set; }

    [StringLength(100, ErrorMessage = "Department name cannot exceed 100 characters.")]
    public string Department { get; set; }

    // Example of a navigation property if using Entity Framework
    // public int DepartmentId { get; set; }
    // public virtual Department Department { get; set; }
}