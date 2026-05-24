using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using SixLabors.ImageSharp.Formats;
using System;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Drawing.Imaging;
using SkiaSharp;
using ZXing.Common;
using ZXing;
using System.Text;

namespace POS.Controllers
{
    public class POSController : Controller
    {
        private readonly ApplicationDbContext _context;

        public POSController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> SearchProducts(string term, int storeId)
        {
            if (string.IsNullOrWhiteSpace(term) || storeId <= 0)
                return Json(new List<object>()); // Return an empty list if term or storeId is invalid

            // Query the database for matching products within the selected store
            var results = await _context.Products
                .Where(p => (p.Name.Contains(term) || p.Code.Contains(term)))
                .OrderBy(p => p.Name)
                .Take(15)
                .Select(p => new
                {
                    id = p.ProductId,
                    label = p.Name,
                    code = p.Code,
                })
                .ToListAsync();

            return Json(results);
        }


        [HttpGet]
        public async Task<IActionResult> SearchProductByBarcode(string barcode, int storeId)
        {
            if (string.IsNullOrEmpty(barcode))
            {
                return BadRequest(new { error = "Barcode cannot be empty" });
            }

            if (storeId <= 0)
            {
                return BadRequest(new { error = "Store ID is invalid" });
            }

            // Query the database for the product within the selected store
            var product = await _context.Products
                .Where(p => p.Code.Contains(barcode))
                .Select(p => new
                {
                    id = p.ProductId,
                    label = p.Name,
                    code = p.Code,
                })
                .ToListAsync();

            if (product != null && product.Any())
            {
                return Json(product); // Return the product if found
            }

            return NotFound(new { error = "Product not found in the selected store" });
        }

        public IActionResult Index()
        {
            HttpContext.Session.Remove("CartItems");

            // Prepare the view model
            var model = new POSViewModel
            {
                Categories = _context.Category.Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.CategoryName
                }).ToList(),
            };

            return View(model); // Pass the populated view model to the view
        }

        [HttpGet]
        [Route("api/customers")]
        public IActionResult GetCustomers(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<Customer> query = _context.Customer;

            if (top && string.IsNullOrEmpty(q))
            {
                query = query.Where(c => c.Name.Contains(q))
                             .OrderByDescending(c => c.AddedDateTime)
                             .Take(5);
            }
            else
            {
                // Standard search with pagination
                query = query.Where(c => c.Name.Contains(q))
                             .OrderBy(c => c.Name)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var customers = query
                .Select(c => new
                {
                    Id = c.Id,
                    name = $"{c.Name} ({c.PhoneNumber})"
                })
                .ToList();


            return Ok(new
            {
                items = customers,
                hasMore = !top && customers.Count == pageSize
            });
        }

        [HttpGet]
        [Route("api/stores")]
        public IActionResult GetStores(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<Store> query = _context.Store;

            if (top && string.IsNullOrEmpty(q))
            {
                query = query.Where(c => c.StoreName.Contains(q))
                             .OrderByDescending(c => c.AddedDateTime)
                             .Take(5);
            }
            else
            {
                // Standard search with pagination
                query = query.Where(c => c.StoreName.Contains(q))
                             .OrderBy(c => c.StoreName)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var stores = query
                .Select(c => new { id = c.Id, name = c.StoreName })
                .ToList();

            return Ok(new
            {
                items = stores,
                hasMore = !top && stores.Count == pageSize
            });
        }

        [HttpGet]
        [Route("api/products")]
        public IActionResult GetProducts(int storeId, int categoryId = 0, int page = 1, int pageSize = 50)
        {
            // Base query to fetch products
            var query = _context.Products.AsQueryable();

            //// Filter by storeId
            //if (storeId > 0)
            //{
            //    query = query.Where(p => _context.Stocks
            //        .Where(s => s.StoreId == storeId)
            //        .Select(s => s.ProductId)
            //        .Contains(p.ProductId));
            //}

            // Filter by categoryId (if provided)
            if (categoryId > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            // Retrieve the products
            var products = query
                .Select(p => new
                {
                    id = p.ProductId,
                    name = p.Name,
                    code = p.Code,
                    imageUrl = p.ImageUrl,
                    cost = p.ProductCost,
                    price = p.ProductPrice,
                    unit = p.Unit.UnitName,
                    stock = 0
                })
                //.Where(p => p.stock > 0) // Only include products with stock > 0
                .OrderBy(p => p.name) // Sort products alphabetically
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Return products and pagination information
            return Ok(new
            {
                items = products,
                hasMore = products.Count == pageSize // Indicates if more products are available
            });
        }


        [HttpGet]
        [Route("api/restaurantTables")]
        public IActionResult GetRestaurantTables(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<RestaurantTable> query = _context.RestaurantTables;

            /* ---------- Search filtering ---------- */
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(t =>
                    t.TableNumber.Contains(q) ||
                    t.Status.Contains(q));
            }

            /* ---------- Top-5 quick list ---------- */
            if (top && string.IsNullOrEmpty(q))
            {
                query = query.OrderByDescending(t => t.AddedDateTime)
                             .Take(5);
            }
            else
            {
                query = query.OrderBy(t => t.TableNumber)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var tables = query.Select(t => new
            {
                id = t.Id,
                tableNumber = t.TableNumber,
                capacity = t.Capacity,
                status = t.Status
            })
                           .ToList();

            return Ok(new
            {
                items = tables,
                hasMore = !top && tables.Count == pageSize
            });
        }



        [HttpPost]
        public IActionResult SetSelectedStore(int storeId)
        {
            // Store the selected store ID in session
            HttpContext.Session.SetInt32("SelectedStoreId", storeId);

            return Json(new { success = true });
        }



        [HttpPost]
        public IActionResult AddToCart(int productId)
        {
            // 1) Determine which store is selected
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected. Please select a store first." });
            }

            // 2) Fetch the product and ensure it exists
            var product = _context.Products.Find(productId);
            if (product == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Product not found." });
            }

            //// 3) Check current stock in that store
            //var totalStock = _context.Stocks
            //    .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
            //    .Sum(s => (decimal?)s.Quantity) ?? 0m;

            //// If there's no record OR zero stock, user can't add
            //if (totalStock <= 0)
            //{
            //    return Json(new { success = false, stockError = true, errorMessage = "This item is out of stock in the selected store." });
            //}

            // 4) Get the current cart from session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();

            // 5) Check if this product is already in the cart
            var existingItem = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (existingItem != null)
            {
                // The new quantity if we add 1 more
                var newQuantity = existingItem.Quantity + 1;

                //// Compare to the stock
                //if (newQuantity > totalStock)
                //{
                //    return Json(new
                //    {
                //        success = false,
                //        stockError = true,
                //        errorMessage = $"Not enough stock. Available: {totalStock}."
                //    });
                //}

                // It's safe: update cart
                existingItem.Quantity = newQuantity;
                existingItem.SubTotal = existingItem.Quantity * existingItem.Price;
            }
            else
            {
                //// For a brand-new entry, we add quantity=1
                //if (1 > totalStock)
                //{
                //    // This means stock is 0 or negative
                //    return Json(new
                //    {
                //        success = false,
                //        stockError = true,
                //        errorMessage = $"No stock available for {product.Name}."
                //    });
                //}

                cartItems.Add(new CartItemViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    SerialNumber = "",
                    Code = product.Code,
                    Quantity = 1,
                    Price = product.ProductPrice,
                    Cost = product.ProductCost,
                    Discount = 0,
                    Tax = 0,
                    SubTotal = product.ProductPrice
                });
            }

            // 6) Save updated cart to session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // 7) Return success
            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int productId, decimal change)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected." });
            }

            // 2) Get the cart items from session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();

            // 3) Find the cart item
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (item == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Cart item not found." });
            }

            // 4) Compute new quantity
            decimal newQuantity = item.Quantity + change;

            // If they drop below 1, block or remove item
            if (newQuantity < 1)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = "Quantity cannot be less than 1."
                });
            }

            //// 5) Check if enough stock in DB

            //var totalStock = _context.Stocks
            //    .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
            //    .Sum(s => (decimal?)s.Quantity) ?? 0m;

            //if (newQuantity > totalStock)
            //{
            //    return Json(new
            //    {
            //        success = false,
            //        stockError = true,
            //        errorMessage = $"Insufficient stock. Available: {totalStock}."
            //    });
            //}

            // 6) Update in cart
            item.Quantity = newQuantity;
            item.SubTotal = item.Quantity * item.Price;

            // 7) Save session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantityDirectly(int productId, decimal quantity)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
            }

            // 2) Validate the requested quantity
            if (quantity < 1)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = "Quantity cannot be less than 1."
                });
            }

            // 3) Get cart
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (item == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Cart item not found." });
            }

            //// 4) Check the store's stock
            //var totalStock = _context.Stocks
            //    .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
            //    .Sum(s => (decimal?)s.Quantity) ?? 0m;

            //if (totalStock < quantity)
            //{
            //    return Json(new
            //    {
            //        success = false,
            //        stockError = true,
            //        errorMessage = $"Insufficient stock. Available: {totalStock}."
            //    });
            //}

            // 5) Update the cart item
            item.Quantity = quantity;
            item.SubTotal = item.Quantity * item.Price;

            // If they typed 0 or negative, you could remove it instead, but we already blocked that above.

            // 6) Save session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // 7) Return success
            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }


        [HttpPost]
        public IActionResult UpdateCartItem(int productId, decimal quantity, decimal price, decimal discount, decimal tax, string serialNumber)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected." });
            }

            //// 3) Check current stock in that store
            //var totalStock = _context.Stocks
            //    .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
            //    .Sum(s => (decimal?)s.Quantity) ?? 0m;

            //if (quantity > totalStock)
            //{
            //    return Json(new
            //    {
            //        success = false,
            //        stockError = true,
            //        errorMessage = "Quantity cannot exceed available stock."
            //    });
            //}



            // Retrieve the cart items from the session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (item != null)
            {
                // Update all fields for the cart item
                item.Quantity = quantity;
                item.Price = price;
                item.Discount = discount; // Assuming CartItemViewModel has a Discount field
                item.Tax = tax; // Assuming CartItemViewModel has a Tax field
                item.SerialNumber = serialNumber; // Update the serial number

                if (item.Quantity <= 0)
                {
                    // Remove item if quantity is zero or less
                    cartItems.Remove(item);
                }
                else
                {
                    // Recalculate the subtotal
                    var taxableAmount = item.Quantity * item.Price;
                    item.SubTotal = (taxableAmount - item.Discount) + (item.Tax / 100) * taxableAmount;
                }
            }

            // Save the updated cart items back to the session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // Return the updated cart as JSON
            return Json(new { success = true, cartItems, total = cartItems.Sum(ci => ci.SubTotal) });
        }

        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (item != null)
            {
                cartItems.Remove(item);
            }

            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);
            return Json(new { success = true, cartItems, total = cartItems.Sum(ci => ci.SubTotal) });
        }


        // POST: /POS/HoldInvoice
        [HttpPost]
        [Route("POS/HoldInvoice")]
        public async Task<IActionResult> HoldInvoiceAsync(int storeId, int customerId, int tableId)
        {
            // 1. Cart from session --------------------------------------------------
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems")
                            ?? new List<CartItemViewModel>();

            if (!cartItems.Any())
                return Json(new { success = false, message = "No items in the cart to hold." });

            if (customerId <= 0)
                return Json(new { success = false, message = "Please select a valid customer." });

            if (tableId <= 0)
                return Json(new { success = false, message = "Please select a Table Number." });

            // 2. Transactional save -------------------------------------------------
            using var dbTx = _context.Database.BeginTransaction();
            try
            {
                // ── 2-a  Insert Sale ----------------------------------------------
                var grandTotal = cartItems.Sum(i => i.SubTotal);

                var sale = new Sale
                {
                    SaleDate = DateTime.Now,
                    CustomerId = customerId,
                    StoreId = storeId,
                    RestaurantTableId = tableId,
                    OrderTax = 0m,                  // adjust if needed
                    Discount = 0m,
                    TotalCost = grandTotal,
                    PaidAmount = 0m,
                    Balance = grandTotal,
                    Status = "Processing",        // <─ held
                    PaymentStatus = "Unpaid",            // <─ held
                    PaymentType = "Cash",
                    AddedDateTime = DateTime.Now
                };

                _context.Sales.Add(sale);
                _context.SaveChanges();                 // gets Sale.Id

                // ── 2-b  Insert SaleDetails ----------------------------------------
                foreach (var line in cartItems)
                {
                    var detail = new SaleDetail
                    {
                        SaleId = sale.Id,
                        ProductId = line.ProductId,
                        SerialNo = line.SerialNumber,
                        NetUnitPrice = line.Price,
                        Quantity = line.Quantity,
                        Discount = line.Discount,
                        Tax = line.Tax,
                        Subtotal = line.SubTotal
                    };
                    _context.SaleDetails.Add(detail);
                }

                // ── 2-c  Reserve the table ----------------------------------------
                var table = await _context.RestaurantTables.FindAsync(tableId);
                if (table != null)
                {
                    table.Status = "Reserved";
                    table.UpdatedDateTime = DateTime.Now;
                    _context.RestaurantTables.Update(table);
                }

                _context.SaveChanges();
                dbTx.Commit();

                // 3. Clear cart & return result ------------------------------------
                HttpContext.Session.Remove("CartItems");

                int holdCount = _context.Sales.Count(s => s.Status == "Processing");

                return Json(new { success = true, saleId = sale.Id, holdCount });
            }
            catch (Exception ex)
            {
                dbTx.Rollback();
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }

        // POST: /POS/UpdateHeldInvoice
        [HttpPost]
        public async Task<IActionResult> UpdateHeldInvoice(
            int saleId,
            int storeId,
            int customerId,
            int? tableId)
        {
            /* ---------- 0. basic validation ------------------------------ */
            if (saleId <= 0)
                return Json(new { success = false, message = "Invalid sale ID." });

            /* ---------- 1. load sale (must still be Processing) ---------- */
            var sale = await _context.Sales
                .Include(s => s.SaleDetails)      // Load SaleDetails (line items)
                .ThenInclude(sd => sd.Product)    // Load Product details
                .FirstOrDefaultAsync(s => s.Id == saleId && s.Status == "Processing");

            if (sale == null)
                return Json(new { success = false, message = "Sale not found or already closed." });

            /* ---------- 2. begin TX -------------------------------------- */
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                /* ---- a) release previous table if it changed ------------- */
                if (sale.RestaurantTableId != tableId)
                {
                    if (sale.RestaurantTableId.HasValue)
                    {
                        var oldTbl = await _context.RestaurantTables.FindAsync(sale.RestaurantTableId.Value);
                        if (oldTbl != null)
                        {
                            oldTbl.Status = "Available";
                            oldTbl.UpdatedDateTime = DateTime.Now;
                            _context.RestaurantTables.Update(oldTbl);
                        }
                    }

                    if (tableId.HasValue)
                    {
                        var newTbl = await _context.RestaurantTables.FindAsync(tableId.Value);
                        if (newTbl != null)
                        {
                            newTbl.Status = "Reserved";
                            newTbl.UpdatedDateTime = DateTime.Now;
                            _context.RestaurantTables.Update(newTbl);
                        }
                    }
                }

                /* ---- b) update header ------------------------------------ */
                sale.StoreId = storeId;
                sale.CustomerId = customerId;
                sale.RestaurantTableId = tableId;
                sale.UpdatedDateTime = DateTime.Now;

                decimal total = 0;

                // Process the cart items and update or add them
                var existingSaleItems = sale.SaleDetails.ToDictionary(s => s.ProductId);

                foreach (var line in HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems"))
                {
                    if (existingSaleItems.TryGetValue(line.ProductId, out var existingItem))
                    {
                        // Update existing line if quantity has changed
                        if (existingItem.Quantity != line.Quantity)
                        {
                            existingItem.Quantity = line.Quantity;
                            existingItem.NetUnitPrice = line.Price;
                            existingItem.Discount = line.Discount;
                            existingItem.Tax = line.Tax;
                            existingItem.Subtotal = line.SubTotal;
                        }

                        existingSaleItems.Remove(line.ProductId);   // Processed item
                    }
                    else
                    {
                        // Add new item if not found in existing sale
                        var newSaleDetail = new SaleDetail
                        {
                            SaleId = saleId,
                            ProductId = line.ProductId,
                            SerialNo = line.SerialNumber,
                            Quantity = line.Quantity,
                            NetUnitPrice = line.Price,
                            Discount = line.Discount,
                            Tax = line.Tax,
                            Subtotal = line.SubTotal
                        };
                        sale.SaleDetails.Add(newSaleDetail);
                    }

                    total += line.SubTotal;
                }

                // 3. Remove items that are no longer in the cart (deleted by the user)
                if (existingSaleItems.Any())
                {
                    foreach (var item in existingSaleItems.Values)
                    {
                        _context.SaleDetails.Remove(item);
                    }
                }

                // Update total cost
                sale.TotalCost = total;
                sale.PaidAmount = 0;  // Adjust as needed if payment is handled elsewhere
                sale.Balance = total;

                /* ---------- 3. Commit Changes ----------------------------- */
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                /* ---------- 4. Return success response -------------------- */
                int holdCount = await _context.Sales.CountAsync(s => s.Status == "Processing");

                HttpContext.Session.Remove("CartItems");   // Clear session cart after successful operation

                return Json(new { success = true, saleId = sale.Id, holdCount });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return Json(new { success = false, message = ex.Message });
            }
        }


        // GET: /POS/GetHeldInvoices
        [HttpGet]
        public IActionResult GetHeldInvoices()
        {
            var processing = _context.Sales
                .AsNoTracking()
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.RestaurantTable)
                .Where(s => s.Status == "Processing")
                .OrderByDescending(s => s.AddedDateTime)
                .Select(s => new
                {
                    saleId = s.Id,
                    saleDate = s.SaleDate,
                    customerName = s.Customer != null ? s.Customer.Name : "Walk-in",
                    storeName = s.Store != null ? s.Store.StoreName : "N/A",
                    tableNumber = s.RestaurantTable != null ? s.RestaurantTable.TableNumber : null,
                    itemCount = s.SaleDetails.Count,
                    total = s.TotalCost,
                    status = s.Status                     //  ➜ “Processing”
                })
                .ToList();

            return Json(new { success = true, heldInvoices = processing });
        }

        // GET: /POS/LoadSaleForEdit/{id}
        [HttpGet]
        public IActionResult LoadSaleForEdit(int id)
        {
            var sale = _context.Sales
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)        // ensure Product is loaded
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Include(s => s.RestaurantTable)          // or .Include(s => s.Table) if named that way
                .FirstOrDefault(s => s.Id == id && s.Status == "Processing");

            if (sale == null)
                return Json(new { success = false, message = "Order not found." });

            /* ---- cart lines --------------------------------------------------- */
            var cartItems = sale.SaleDetails.Select(d => new CartItemViewModel
            {
                ProductId = d.ProductId,
                ProductName = d.Product?.Name ?? "—",
                Code = d.Product.Code,
                SerialNumber = d.SerialNo,
                Price = d.NetUnitPrice,
                Quantity = d.Quantity,
                Discount = d.Discount,
                Tax = d.Tax,
                SubTotal = d.Subtotal
            }).ToList();

            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            /* ---- dropdown defaults ------------------------------------------- */
            var storeVm = new
            {
                storeId = sale.StoreId,
                storeName = sale.Store?.StoreName ?? "—"
            };
            var custVm = new
            {
                customerId = sale.CustomerId,
                customerName = sale.Customer?.Name ?? "—"
            };
            var tableVm = new
            {
                tableId = sale.RestaurantTableId,
                tableNumber = sale.RestaurantTable?.TableNumber
            };

            return Json(new
            {
                success = true,
                saleId = sale.Id,
                cartItems,
                storeVm,
                custVm,
                tableVm,
                total = sale.TotalCost
            });
        }


        // POST: /POS/UpdateSale
        [HttpPost]
        public async Task<IActionResult> CompleteSale(
            int saleId,
            int storeId,
            int customerId,
            int? tableId,
            decimal orderTax,
            decimal discount,
            decimal paidAmount)
        {
            /* -----------------------------------------------------------
             * 0. Session cart
             * --------------------------------------------------------- */
            var cart = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems");
            if (cart is null || cart.Count == 0)
                return Json(new { success = false, message = "Cart is empty." });

            /* -----------------------------------------------------------
             * 1. Load sale (must still be Processing)
             * --------------------------------------------------------- */
            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)      //  <-- add this
                .FirstOrDefaultAsync(s => s.Id == saleId && s.Status == "Processing");


            if (sale is null)
                return Json(new { success = false, message = "Sale not found or no longer editable." });

            /* -----------------------------------------------------------
             * 2. Begin transaction
             * --------------------------------------------------------- */
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                /* ------------ 2-A  Header fields ---------------------- */
                sale.StoreId = storeId;
                sale.CustomerId = customerId;
                sale.RestaurantTableId = tableId;          // rename to your actual field
                sale.OrderTax = orderTax;
                sale.Discount = discount;

                sale.TotalCost = cart.Sum(c => c.SubTotal);
                sale.PaidAmount = paidAmount;
                sale.Balance = sale.TotalCost - paidAmount;
                sale.UpdatedDateTime = DateTime.Now;

                sale.Status = "Completed";
                sale.PaymentStatus = "Paid";

                /* ------------ 2-B  Detail lines diff ------------------ */
                var oldLines = sale.SaleDetails.ToDictionary(l => l.ProductId);
                foreach (var line in cart)
                {
                    if (oldLines.TryGetValue(line.ProductId, out var existing))
                    {
                        /* update line */
                        existing.Quantity = line.Quantity;
                        existing.NetUnitPrice = line.Price;
                        existing.SerialNo = line.SerialNumber;
                        existing.Discount = line.Discount;
                        existing.Tax = line.Tax;
                        existing.Subtotal = line.SubTotal;

                        oldLines.Remove(line.ProductId);   // processed
                    }
                    else
                    {
                        /* add new line */
                        sale.SaleDetails.Add(new SaleDetail
                        {
                            SaleId = saleId,
                            ProductId = line.ProductId,
                            SerialNo = line.SerialNumber,
                            Quantity = line.Quantity,
                            NetUnitPrice = line.Price,
                            Discount = line.Discount,
                            Tax = line.Tax,
                            Subtotal = line.SubTotal
                        });
                    }
                }

                /* any leftover oldLines were removed by the user */
                if (oldLines.Any())
                    _context.SaleDetails.RemoveRange(oldLines.Values);

                /* 2-C. Release the table --------------------------------------- */
                if (tableId.HasValue)
                {
                    var table = await _context.RestaurantTables.FindAsync(tableId.Value);
                    if (table != null)
                    {
                        table.Status = "Available";      // it was "Reserved"; now free
                        table.UpdatedDateTime = DateTime.Now;
                        _context.RestaurantTables.Update(table);
                    }
                }

                /* ------------ 2-D  Commit ----------------------------- */
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                CreatePaymentTransaction(sale);

                int holdCount = _context.Sales.Count(s => s.Status == "Processing");
                /* clear cart session */
                HttpContext.Session.Remove("CartItems");

                return Json(new
                {
                    success = true,
                    id = sale.Id,
                    holdCount
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return Json(new { success = false, message = ex.Message });
            }
        }


        private void CreatePaymentTransaction(Sale sale)
        {
            var paymentTransaction = new CustomerAccount
            {
                CustomerId = sale.CustomerId,
                ReferenceNo = $"SO-{sale.Id}",
                TransactionType = "Credit", // Payment decreases the customer's balance
                Amount = sale.PaidAmount,
                TransactionDate = DateTime.Now,
                PaymentType = sale.PaymentType,
                Remarks = $"Payment for Sale #{sale.Id}"
            };

            _context.CustomerAccounts.Add(paymentTransaction);
            _context.SaveChanges();
        }

        // GET: /api/recent-sales
        [HttpGet]
        [Route("api/recent-sales")]
        public IActionResult GetRecentSales()
        {
            var recentSales = _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .Where(s => s.Status == "Completed")
                .OrderByDescending(s => s.SaleDate)
                .Take(10)
                .Select(s => new
                {
                    Id = s.Id,
                    SaleDate = s.SaleDate.ToString("yyyy-MM-dd"),
                    CustomerName = $"{s.Customer.Name} ({s.Customer.PhoneNumber})",
                    StoreName = s.Store.StoreName,
                    TotalCost = s.TotalCost,
                    Status = s.Status,
                    PaymentStatus = s.PaymentStatus
                })
                .ToList();

            return Json(new { success = true, sales = recentSales });
        }

        public IActionResult Print(int id)
        {
            // Fetch the sale and its details
            var sale = _context.Sales
                .Include(s => s.SaleDetails)
                .ThenInclude(sd => sd.Product)
                .Include(s => s.Customer)
                .Include(s => s.RestaurantTable)
                .FirstOrDefault(s => s.Id == id);

            if (sale == null)
            {
                return NotFound("Sale not found.");
            }

            // Handle potential null references in related entities
            var customerName = sale.Customer?.Name ?? "Unknown Customer";
            var customerPhone = sale.Customer?.PhoneNumber ?? "N/A";
            var customerAddress = sale.Customer?.Address ?? "N/A";
            var tableNumber = sale.RestaurantTable?.TableNumber ?? "N/A";

            // Map sale details to the ViewModel
            var viewModel = new ThermalInvoiceViewModel
            {
                SaleID = sale.Id,
                CustomerName = customerName,
                PhoneNumber = customerPhone,
                Address = customerAddress,
                TableNumber = tableNumber,
                SaleDate = sale.SaleDate,
                CartItems = sale.SaleDetails.Select(sd => new CartItemViewModel
                {
                    ProductId = sd.ProductId,
                    ProductName = sd.Product?.Name ?? "Unknown Product",
                    SerialNumber = sd.SerialNo ?? "N/A",
                    Code = sd.Product?.Code ?? "N/A",
                    Quantity = sd.Quantity,
                    Price = sd.NetUnitPrice,
                    Discount = sd.Discount,
                    Tax = sd.Tax,
                    SubTotal = sd.Quantity * sd.NetUnitPrice
                }).ToList(),
                Subtotal = sale.TotalCost - sale.OrderTax - sale.Discount,
                Tax = sale.OrderTax,
                Discount = sale.Discount,
                Total = sale.TotalCost
            };


            return View(viewModel);
        }

        [HttpGet("Barcode")]
        public IActionResult Barcode(string text, int h = 40)
        {
            if (string.IsNullOrWhiteSpace(text))
                return BadRequest("text query-string required");

            var writer = new BarcodeWriterSvg
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Height = h,          // width auto-flows from content
                    Margin = 0
                }
            };

            // SVG as a string
            string svg = writer.Write(text).Content;

            // return as image/svg+xml
            return File(Encoding.UTF8.GetBytes(svg), "image/svg+xml");
        }





        // POST: /POS/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            // wrap in transaction for safety
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = await _context.Sales
                    .Include(s => s.SaleDetails)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (sale == null)
                    return Json(new { success = false, message = "Sale order not found." });

                // Remove related stock entries
                var referenceNo = $"SO-{id}";

                // Remove related customer account transactions
                var transactions = await _context.CustomerAccounts
                    .Where(t => t.ReferenceNo.Contains(referenceNo))
                    .ToListAsync();

                if (transactions.Any())
                    _context.CustomerAccounts.RemoveRange(transactions);

                // Finally remove the sale itself
                _context.Sales.Remove(sale);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Json(new
                {
                    success = true,
                    message = $"Sale ID: POS-{id} and all related records have been deleted."
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                // Log the exception (not shown)
                return Json(new
                {
                    success = false,
                    message = "An error occurred while deleting the sale. Please try again."
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> PrintKitchenInvoice(int saleId)
        {
            if (saleId <= 0)
            {
                return BadRequest("Invalid Sale ID.");
            }

            // Retrieve the sale and related details (SaleDetails), their products, and RestaurantTable
            var order = await _context.Sales
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)  // Ensure you load the related Product information
                .Include(s => s.Customer)  // Load the Customer information
                .Include(s => s.RestaurantTable)  // Include RestaurantTable to access TableNumber
                .FirstOrDefaultAsync(s => s.Id == saleId && s.Status == "Processing");

            if (order == null)
            {
                return NotFound("Order not found.");
            }


            // Prepare the model for the view with the order data
            var model = new KitchenOrderView
            {
                OrderID = order.Id,
                OrderTime = order.AddedDateTime,
                TableNumber = order.RestaurantTable.TableNumber, // Safely handle TableNumber
                CustomerName = order.Customer.Name,
                PhoneNumber = order.Customer.PhoneNumber,
                Address = order.Customer.Address,
                Status = order.Status,
                Items = order.SaleDetails.Select(i => new OrderItemViewModel
                {
                    ItemName = i.Product.Name,
                    Quantity = i.Quantity
                }).ToList(),
                SpecialInstructions = order.Note // Assuming 'Note' is the special instructions
            };

            return View(model);
        }


    }
}
