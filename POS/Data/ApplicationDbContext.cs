using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using POS.Models;

namespace POS.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }
        public DbSet<Products> Products { get; set; }
        public DbSet<Category>? Category { get; set; }
        public DbSet<Brand>? Brand { get; set; }
        public DbSet<Unit>? Unit { get; set; }
        public DbSet<Customer> Customer { get; set; } 
        public DbSet<Supplier> Supplier { get; set; }
        public DbSet<Currency> Currency { get; set; } // For currency management
        public DbSet<DefaultSetting> DefaultSettings { get; set; } // For system settings
        public DbSet<Warehouse> Warehouse { get; set; } // For warehouse management
        public DbSet<Store> Store { get; set; } // For warehouse management
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderDetail> PurchaseOrderDetails { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleDetail> SaleDetails { get; set; }
        public DbSet<Quotation> Quotations { get; set; }
        public DbSet<QuotationDetail> QuotationDetails { get; set; }
        public DbSet<DeliveryNote> DeliveryNotes { get; set; }
        public DbSet<DeliveryNoteDetail> DeliveryNoteDetails { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<CustomerAccount> CustomerAccounts { get; set; }
        public DbSet<SupplierAccount> SupplierAccounts { get; set; }
        public DbSet<BankAccount> BankAccounts { get; set; }
        public DbSet<StockAdjustment> StockAdjustments { get; set; }
        public DbSet<StockAdjustmentDetail> StockAdjustmentDetails { get; set; }
        public DbSet<StockTransfer> StockTransfers { get; set; }
        public DbSet<StockTransferDetail> StockTransferDetails { get; set; }
        public DbSet<PurchaseReturn> PurchaseReturns { get; set; }
        public DbSet<PurchaseReturnDetail> PurchaseReturnDetails { get; set; }
        public DbSet<SaleReturn> SaleReturns { get; set; }
        public DbSet<SaleReturnDetail> SaleReturnDetails { get; set; }
        public DbSet<ExpenseCategory> ExpenseCategories { get; set; }
        public DbSet<Expense> Expenses { get; set; }

        public DbSet<Employee> Employees { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<RestaurantTable> RestaurantTables { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Optional: set up relationships or constraints
            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany()
                .HasForeignKey(rp => rp.RoleId);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany()
                .HasForeignKey(rp => rp.PermissionId);

            // Indexing Name fields for performance optimization
            modelBuilder.Entity<Products>().HasIndex(p => p.Name);
            modelBuilder.Entity<Category>().HasIndex(c => c.CategoryName);
            modelBuilder.Entity<Brand>().HasIndex(b => b.BrandName);
            modelBuilder.Entity<Unit>().HasIndex(u => u.UnitName);
            modelBuilder.Entity<Customer>().HasIndex(c => c.Name);
            modelBuilder.Entity<Supplier>().HasIndex(s => s.Name);
            modelBuilder.Entity<Currency>().HasIndex(c => c.Name);
            modelBuilder.Entity<Store>().HasIndex(s => s.StoreName);
            modelBuilder.Entity<Warehouse>().HasIndex(c => c.Name);

            // Seed data for Currency
            modelBuilder.Entity<Currency>().HasData(new Currency
            {
                Id = 1,
                Name = "US Dollar",
                Code = "USD",
                Symbol = "$",
                ExchangeRate = 1,
                AddedDateTime = DateTime.Now
            });

            // Seed data for Customer
            modelBuilder.Entity<Customer>().HasData(new Customer
            {
                Id = 1,
                Name = "Walk-in-Customer",
                Email = "customer@example.com",
                PhoneNumber = "+1234567890",
                OpeningBalance = 0,
                Country = "USA",
                City = "New York",
                Address = "123 Customer Street",
                AddedDateTime = DateTime.Now
            });

            // Seed data for DefaultSetting, referencing Currency and Customer
            modelBuilder.Entity<DefaultSetting>().HasData(new DefaultSetting
            {
                Id = 1,
                CurrencyId = 1, // References the seeded Currency with Id = 1
                IsCurrencyIconRightSide = true,
                LogoPath = "~/img/stocksavi.png",
                CompanyName = "DYNSOF",
                DefaultEmail = "info@dynsof.com",
                CompanyPhone = "+923254159372",
                Footer = "© 2024 DYNSOF. All Rights Reserved.",
                DefaultWarehouse = "Main Warehouse",
                DevelopedBy = "DynSof",
                CustomerId = 1,  // References the seeded Customer with Id = 1
                Country = "USA",
                State = "California",
                City = "Los Angeles",
                PostalCode = "90001",
                Address = "123 Your Street",
                DateFormat = "MM/dd/yyyy",
                AddedDateTime = DateTime.Now
            });

            // Seed the Permissions table with default permissions
            modelBuilder.Entity<Permission>().HasData(
                // SALES
                new Permission { Id = 1, Name = "CanViewSales", DisplayName = "Sales" },
                new Permission { Id = 2, Name = "CanViewPOS", DisplayName = "POS" },
                new Permission { Id = 3, Name = "CanViewSaleReturn", DisplayName = "Sale Return" },
                new Permission { Id = 4, Name = "CanViewQuotation", DisplayName = "Quotation" },
                new Permission { Id = 5, Name = "CanViewDeliveryNote", DisplayName = "Delivery Note" },

                // INVENTORY
                new Permission { Id = 6, Name = "CanViewProducts", DisplayName = "Products" },
                new Permission { Id = 7, Name = "CanViewCategories", DisplayName = "Categories" },
                new Permission { Id = 8, Name = "CanViewBrands", DisplayName = "Brands" },
                new Permission { Id = 9, Name = "CanViewUnits", DisplayName = "Units" },
                new Permission { Id = 10, Name = "CanViewBarcode", DisplayName = "Barcode" },

                // PURCHASES
                new Permission { Id = 11, Name = "CanViewPurchases", DisplayName = "Purchases" },
                new Permission { Id = 12, Name = "CanViewPurchaseReturn", DisplayName = "Purchase Return" },

                // MANAGE STOCK
                new Permission { Id = 13, Name = "CanViewStockAdjustment", DisplayName = "Stock Adjustment" },
                new Permission { Id = 14, Name = "CanViewStockTransfer", DisplayName = "Stock Transfer" },

                // FINANCE & ACCOUNTS
                new Permission { Id = 15, Name = "CanViewExpenses", DisplayName = "Expenses" },
                new Permission { Id = 16, Name = "CanViewExpCategory", DisplayName = "Expense Category" },

                // PEOPLES
                new Permission { Id = 17, Name = "CanViewCustomers", DisplayName = "Customers" },
                new Permission { Id = 18, Name = "CanViewSuppliers", DisplayName = "Suppliers" },

                // USERS
                new Permission { Id = 19, Name = "CanViewUsers", DisplayName = "Users" },

                // REPORTS: Stock & Inventory
                new Permission { Id = 20, Name = "CanViewStockSummary", DisplayName = "Stock Summary" },
                new Permission { Id = 21, Name = "CanViewWarehouseSummary", DisplayName = "Warehouse Summary" },
                new Permission { Id = 22, Name = "CanViewStoreSummary", DisplayName = "Store Summary" },
                new Permission { Id = 23, Name = "CanViewLowStock", DisplayName = "Low Stock" },
                new Permission { Id = 24, Name = "CanViewStockMovement", DisplayName = "Stock Movement" },

                // REPORTS: Sales & Customer
                new Permission { Id = 25, Name = "CanViewSaleReport", DisplayName = "Sale Report" },
                new Permission { Id = 26, Name = "CanViewTopSelling", DisplayName = "Top Selling" },
                new Permission { Id = 27, Name = "CanViewTopSellingCategory", DisplayName = "Top Selling Category" },
                new Permission { Id = 28, Name = "CanViewTopSellingBrands", DisplayName = "Top Selling Brands" },
                new Permission { Id = 29, Name = "CanViewSaleReturnReport", DisplayName = "Sale Return Report" },
                new Permission { Id = 30, Name = "CanViewCustomerAccount", DisplayName = "Customer Account" },

                // REPORTS: Purchase & Supplier
                new Permission { Id = 31, Name = "CanViewPurchaseReport", DisplayName = "Purchase Report" },
                new Permission { Id = 32, Name = "CanViewPurchaseReturnReport", DisplayName = "Purchase Return Report" },
                new Permission { Id = 33, Name = "CanViewSupplierAccount", DisplayName = "Supplier Account" },

                // REPORTS: Profit & Financial
                new Permission { Id = 34, Name = "CanViewProfitLoss", DisplayName = "Profit & Loss" },
                new Permission { Id = 35, Name = "CanViewExpenseReport", DisplayName = "Expense Report" },
                new Permission { Id = 36, Name = "CanViewAccountSummary", DisplayName = "Account Summary" },

                // SETTINGS
                new Permission { Id = 37, Name = "CanViewStore", DisplayName = "Store" },
                new Permission { Id = 38, Name = "CanViewWarehouse", DisplayName = "Warehouse" },
                new Permission { Id = 39, Name = "CanViewCurrency", DisplayName = "Currency" },
                new Permission { Id = 40, Name = "CanViewBankAccounts", DisplayName = "Bank Accounts" },
                new Permission { Id = 41, Name = "CanViewDefaultSetting", DisplayName = "Default Setting" },

                // Dashborad
                new Permission { Id = 42, Name = "CanViewDashboard", DisplayName = "Dashborad" },

                // RestaurantTables
                new Permission { Id = 43, Name = "CanViewRestaurantTables", DisplayName = "RestaurantTables" },
                new Permission { Id = 44, Name = "CanViewEmployees", DisplayName = "Employees" }
            );

        }

        internal async Task<string?> GetEmployeeById(int id)
        {
            throw new NotImplementedException();
        }
    }
}
