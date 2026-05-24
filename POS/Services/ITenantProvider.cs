using POS.Models;

namespace POS.Services
{
    public interface ITenantProvider
    {
        string? Slug { get; }
        Tenant? Current { get; }
    }
}
