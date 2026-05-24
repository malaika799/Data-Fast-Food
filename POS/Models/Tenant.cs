using System;

namespace POS.Models
{
    public class Tenant
    {
        public int Id { get; set; }
        public string Slug { get; set; }      // required, unique
        public string PlanName { get; set; }
        public DateTime PlanStartDate { get; set; }
        public DateTime PlanEndDate { get; set; }
        public DateTime LastPaymentDate { get; set; }
        public int NumberofStores  { get; set; }
        public int NumberofWarehouse { get; set; }
        public int Numberofusers { get; set; }
        public int Trialdays { get; set; }
        public string AdminEmail { get; set; }
        public string Password { get; set; }
        public string ConnectionString { get; set; }      // per-tenant DB
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
