using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Areas.Identity.Pages.Account
{
    public class RegisterListModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RegisterListModel(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult OnGet()
        {
            return Page();
        }

        public async Task<IActionResult> OnPostGetUserListAsync()
        {
            try
            {
                // Get parameters sent by DataTables
                var draw = Request.Form["draw"].FirstOrDefault();
                var start = Request.Form["start"].FirstOrDefault();
                var length = Request.Form["length"].FirstOrDefault();
                var sortColumnIndex = Request.Form["order[0][column]"].FirstOrDefault();
                var sortColumnDirection = Request.Form["order[0][dir]"].FirstOrDefault();
                var searchValue = Request.Form["search[value]"].FirstOrDefault();

                // Convert parameters
                int pageSize = length != null ? int.Parse(length) : 0;
                int skip = start != null ? int.Parse(start) : 0;
                int recordsTotal = 0;

                // Fetch data from the database
                var query = _context.Users.AsQueryable();

                // Search
                if (!string.IsNullOrEmpty(searchValue))
                {
                    query = query.Where(u => u.FirstName.Contains(searchValue) ||
                                             u.LastName.Contains(searchValue) ||
                                             u.Email.Contains(searchValue) ||
                                             u.MobileNumber.Contains(searchValue));
                }

                // Sorting
                if (sortColumnDirection == "asc")
                {
                    query = query.OrderBy(u => EF.Property<object>(u, GetColumnName(sortColumnIndex)));
                }
                else
                {
                    query = query.OrderByDescending(u => EF.Property<object>(u, GetColumnName(sortColumnIndex)));
                }

                // Total number of records (after filtering)
                recordsTotal = await query.CountAsync();

                // Pagination
                var data = await query.Skip(skip).Take(pageSize).ToListAsync();

                // Return data in the format expected by DataTables
                return new JsonResult(new { draw, recordsFiltered = recordsTotal, recordsTotal, data });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        private string GetColumnName(string columnIndex)
        {
            return columnIndex switch
            {
                "0" => "FirstName",
                "1" => "LastName",
                "2" => "Email",
                "3" => "MobileNumber",
                _ => "FirstName"
            };
        }

        public async Task<IActionResult> OnPostDeleteUserAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new JsonResult(new { success = false, message = "Invalid user ID." });
            }

            // Get the user to delete
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return new JsonResult(new { success = false, message = "User not found." });
            }

            // Check if the logged-in user is trying to delete their own account
            var currentUserId = _userManager.GetUserId(User);
            if (currentUserId == userId)
            {
                return new JsonResult(new { success = false, message = "You cannot delete your own account." });
            }

            // Delete the user
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                return new JsonResult(new { success = true });
            }

            // Handle any errors during the deletion process
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return new JsonResult(new { success = false, message = $"Error deleting user: {errors}" });
        }
    }
}
