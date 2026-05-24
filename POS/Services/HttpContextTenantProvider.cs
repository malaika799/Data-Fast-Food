using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Services
{
    public class HttpContextTenantProvider : ITenantProvider
    {
        private readonly IHttpContextAccessor _ctx;
        private readonly MasterDbContext _master;
        private Tenant? _cached;

        public HttpContextTenantProvider(IHttpContextAccessor ctx, MasterDbContext master)
        {
            _ctx = ctx;
            _master = master;
        }

        public string? Slug => _ctx.HttpContext?.GetRouteValue("slug")?.ToString();

        public Tenant? Current
        {
            get
            {
                if (_cached != null) return _cached;
                if (Slug == null) return null;
                _cached = _master.Tenants.AsNoTracking()
                                         .SingleOrDefault(t => t.Slug == Slug);
                return _cached;
            }
        }
    }
}
