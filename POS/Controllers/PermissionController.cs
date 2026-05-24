using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    [Authorize(Roles = "Admin")] // Only Admin can manage permissions
    public class PermissionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PermissionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Permission/Index
        // Lists all existing permissions
        public IActionResult Index()
        {
            var permissions = _context.Permissions.ToList();
            return View(permissions);
        }

        // GET: /Permission/Create
        // Show form to create a new permission
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Permission/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PermissionCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1) Check if permission already exists
            bool exists = _context.Permissions.Any(p => p.Name == model.Name);
            if (exists)
            {
                ModelState.AddModelError("", "A permission with this Name already exists.");
                return View(model);
            }

            // 2) Create and save
            var permission = new Permission
            {
                Name = model.Name,
                DisplayName = model.DisplayName
            };
            _context.Permissions.Add(permission);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Permission '{model.Name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
