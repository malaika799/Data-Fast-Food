namespace POS.Models
{
    public class Permission
    {
        public int Id { get; set; }

        // E.g., "CanViewProducts", "CanEditSales", "CanDeleteUsers", etc.
        public string Name { get; set; }

        // Optional: A friendlier name for the UI, e.g. "View Products"
        public string DisplayName { get; set; }
    }
}
