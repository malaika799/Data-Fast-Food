using System.ComponentModel.DataAnnotations;

public class TenantRegistrationModel
{
    [Required, RegularExpression(@"^[a-zA-Z0-9\-]+$")]
    public string Slug { get; set; }

    public string PlanName { get; set; }
    public DateTime PlanStartDate { get; set; }
    public DateTime PlanEndDate { get; set; }
    public DateTime LastPaymentDate { get; set; }
    public int NumberofStores { get; set; }
    public int NumberofWarehouse { get; set; }
    public int Numberofusers { get; set; }
    public int Trialdays { get; set; }

    [Required, EmailAddress]
    public string AdminEmail { get; set; }

    [Required, DataType(DataType.Password)]
    public string AdminPassword { get; set; }
}
