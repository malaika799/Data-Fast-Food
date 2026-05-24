using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;

namespace POS.Controllers
{
    public class GenBarcodeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public GenBarcodeController(ApplicationDbContext db)
        {
            _db = db;
        }
        public async Task<IActionResult> Index()
        {
            var productList = await _db.Products.ToListAsync();
            return View(productList);
        }
    }
}
