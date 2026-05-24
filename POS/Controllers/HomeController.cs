using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using System.Diagnostics;

namespace POS.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

            private readonly ApplicationDbContext _context;

            public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
            {
                _context = context;
                _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Dashboard()
        {
            var (formattedSales, performance) = GetSalesOverview();
            var (formattedMonthlySales, formattedMonthlyPurchases) = GetCurrentMonthEarnings();
            MonthlyEaring();

            var topProducts = await GetTop5SellingProductsAsync();
            var recentSales = await GetRecentSalesAsync();
            var stockAlerts = await GetStockAlertsAsync();

            // Fetch Top 5 Customers
            var topCustomers = await _context.Sales
                .GroupBy(s => s.Customer.Name)
                .Select(g => new TopCustomerViewModel
                {
                    CustomerName = g.Key,
                    TotalAmount = g.Sum(s => (decimal?)s.TotalCost) ?? 0
                })
                .OrderByDescending(g => g.TotalAmount)
                .Take(5)
                .ToListAsync();


            // Fetch the data dynamically (you can replace the logic below with your actual data fetching logic)
            var totalCustomers = await _context.Customer.CountAsync();
            var totalSuppliers = await _context.Supplier.CountAsync();
            var totalPurchases = await _context.PurchaseOrders.SumAsync(p => (decimal?)p.TotalCost) ?? 0;
            var totalSales = await _context.Sales.SumAsync(s => (decimal?)s.TotalCost) ?? 0;
            var totalExpenses = await _context.Expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
            var totalSaleReturns = await _context.SaleReturns.SumAsync(sr => (decimal?)sr.TotalRefund) ?? 0;
            var totalPurchaseReturns = await _context.PurchaseReturns.SumAsync(pr => (decimal?)pr.TotalCost) ?? 0;
            var activeSubscriptions = await _context.Users.CountAsync();

            // Populate the ViewModel
            var model = new SalesOverviewViewModel
            {
                FormattedTodaySales = formattedSales,
                Performance = performance,
                // Current month's sales and purchases
                MonthlySales = formattedMonthlySales,
                MonthlyPurchases = formattedMonthlyPurchases,
                TotalCustomers = totalCustomers,
                TotalSuppliers = totalSuppliers,
                TotalPurchases = totalPurchases,
                TotalSales = totalSales,
                TotalExpenses = totalExpenses,
                TotalSaleReturns = totalSaleReturns,
                TotalPurchaseReturns = totalPurchaseReturns,
                ActiveSubscriptions = activeSubscriptions,
                TopCustomers = topCustomers,
                TopProducts = topProducts,
                RecentSales = recentSales,
                StockAlerts = stockAlerts
            };

            // Pass the ViewModel to the view
            return View(model);
        }

        public async Task<List<RecentSaleViewModel>> GetRecentSalesAsync()
        {
            var recentSales = await _context.Sales
                .OrderByDescending(s => s.SaleDate)
                .Take(5)
                .Select(s => new RecentSaleViewModel
                {
                    OrderDate = s.SaleDate,
                    CustomerName = s.Customer.Name,
                    StoreName = s.Store.StoreName, // Assuming Store entity is related
                    Status = s.Status,        // e.g., "COMPLETED"
                    GrandTotal = s.TotalCost,
                    PaidAmount = s.PaidAmount, // Assuming PaidAmount field exists
                    PaymentStatus = s.PaymentStatus // e.g., "PAID"
                })
                .ToListAsync();

            return recentSales;
        }

        public async Task<List<StockAlertViewModel>> GetStockAlertsAsync()
        {
            var lowStockProducts = await _context.Products
                .Select(p => new
                {
                    p.ProductId,
                    p.Name,
                    p.Code,
                    CategoryName = p.Category.CategoryName,
                    ReorderLevel = p.QuantityAlert,
                    Unit = p.Unit.UnitName,
                    AvailableQuantity = _context.Stocks
                        .Where(s => s.ProductId == p.ProductId && s.StockType != "Transfer")
                        .Sum(s => (decimal?)s.Quantity) ?? 0
                })
                .Where(p => p.AvailableQuantity <= p.ReorderLevel) // Filter low stock products
                .OrderBy(p => p.AvailableQuantity) // Sort by lowest stock first
                .Take(5) // Get top 5 products
                .Select(p => new StockAlertViewModel
                {
                    ProductName = p.Name,
                    ProductCode = p.Code,
                    CategoryName = p.CategoryName,
                    StockQuantity = (int)p.AvailableQuantity, // Cast to int for display
                    ReorderLevel = p.ReorderLevel,
                    Unit = p.Unit
                })
                .ToListAsync();

            return lowStockProducts;
        }

        public async Task<List<TopProductViewModel>> GetTop5SellingProductsAsync()
        {
            var topProducts = await _context.SaleDetails
                .GroupBy(s => s.Product.Name) // Group sales by product name
                .Select(g => new TopProductViewModel
                {
                    ProductName = g.Key,
                    TotalQuantity = g.Sum(s => s.Quantity), // Sum the sold quantities
                    TotalAmount = g.Sum(s => (decimal?)s.Subtotal) ?? 0 // Sum the total amount
                })
                .OrderByDescending(g => g.TotalQuantity) // Sort by quantity sold
                .Take(5) // Get the top 5
                .ToListAsync();

            return topProducts;
        }


        public (string FormattedSales, string FormattedPurchases) GetCurrentMonthEarnings()
        {
            var today = DateTime.Today;
            var currentMonthStart = new DateTime(today.Year, today.Month, 1);

            // Current month's total sales
            decimal currentMonthSales = _context.Sales
                .Where(s => s.SaleDate.Date >= currentMonthStart && s.SaleDate.Date <= today)
                .Sum(s => (decimal?)s.TotalCost) ?? 0;

            // Current month's total purchases
            decimal currentMonthPurchases = _context.PurchaseOrders
                .Where(p => p.OrderDate.Date >= currentMonthStart && p.OrderDate.Date <= today)
                .Sum(p => (decimal?)p.TotalCost) ?? 0;

            // Format currency
            string formattedSales = FormatCurrency(currentMonthSales);
            string formattedPurchases = FormatCurrency(currentMonthPurchases);

            return (formattedSales, formattedPurchases);
        }

        public (string formattedSales, decimal performance) GetSalesOverview()
        {
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);

            // Calculate today's and yesterday's sales
            decimal todaySales = _context.Sales
                .Where(s => s.SaleDate.Date == today)
                .Sum(s => (decimal?)s.TotalCost) ?? 0;

            decimal yesterdaySales = _context.Sales
                .Where(s => s.SaleDate.Date == yesterday)
                .Sum(s => (decimal?)s.TotalCost) ?? 0;

            // Calculate performance (limit to 100%)
            decimal performance = yesterdaySales > 0
                ? Math.Min(((todaySales - yesterdaySales) / yesterdaySales) * 100, 100)
                : 0;

            // Format sales amount
            string formattedSales = FormatCurrency(todaySales);

            return (formattedSales, performance);
        }
        // Helper method for formatting numbers
        private string FormatCurrency(decimal amount)
        {
            if (amount >= 1_000_000_000)
                return $"{amount / 1_000_000_000:F1}B"; // Billions
            else if (amount >= 1_000_000)
                return $"{amount / 1_000_000:F1}M"; // Millions
            else if (amount >= 1_000)
                return $"{amount / 1_000:F1}k"; // Thousands
            else
                return $"{amount:F2}"; // Default format
        }

        private void MonthlyEaring()
        {
            var today = DateTime.Today;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);

            var daysInMonth = Enumerable.Range(1, DateTime.DaysInMonth(today.Year, today.Month));
            var dayLabels = daysInMonth.Select(day => $"Day {day}").ToList(); // "Day 1, Day 2, ..."

            var fullDates = daysInMonth.Select(day =>
            {
                var date = startOfMonth.AddDays(day - 1);
                return $"{date:dd/MM/yyyy} - {date:dddd}"; // Full date for tooltip
            }).ToList();

            var sales = daysInMonth.Select(day =>
                _context.Sales.Where(s => s.SaleDate.Date == startOfMonth.AddDays(day - 1))
                              .Sum(s => (decimal?)s.TotalCost) ?? 0).ToList();

            var purchases = daysInMonth.Select(day =>
                _context.PurchaseOrders.Where(p => p.OrderDate.Date == startOfMonth.AddDays(day - 1))
                                       .Sum(p => (decimal?)p.TotalCost) ?? 0).ToList();

            ViewBag.DayLabels = dayLabels;    // X-axis: Simplified "Day X"
            ViewBag.FullDates = fullDates;    // Tooltip: Full date with day name
            ViewBag.Sales = sales;
            ViewBag.Purchases = purchases;
        }




        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

    }
}