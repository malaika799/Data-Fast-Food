using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using POS.Data;

namespace POS.Services
{
    public class DropdownService
    {
        private readonly ApplicationDbContext _context;

        public DropdownService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<object> GetDropdownDataAsync<TEntity>(
            string searchTerm,
            int page,
            int pageSize,
            Expression<Func<TEntity, bool>> searchExpression,
            Expression<Func<TEntity, object>> orderExpression,
            Expression<Func<TEntity, object>> selectExpression
        ) where TEntity : class
        {
            var query = _context.Set<TEntity>().AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm) && searchExpression != null)
            {
                query = query.Where(searchExpression);
            }

            int skip = (page - 1) * pageSize;
            var items = await query
                .OrderBy(orderExpression)
                .Skip(skip)
                .Take(pageSize)
                .Select(selectExpression)
                .ToListAsync();

            bool hasMore = await query.Skip(skip + pageSize).AnyAsync();

            return new { items, hasMore };
        }
    }
}
