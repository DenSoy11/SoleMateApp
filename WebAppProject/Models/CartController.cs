using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace WebAppProject.Models
{
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart); // show the cart items
        }

        [HttpPost]
        public IActionResult Add(int productId, int quantity = 1)
        {
            var cart = GetCart();

            var existingItem = cart.FirstOrDefault(x => x.ProductId == productId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem { ProductId = productId, Quantity = quantity });
            }

            SaveCart(cart);

            return RedirectToAction("Index");
        }

        private List<CartItem> GetCart()
        {
            var cartData = HttpContext.Session.GetString("Cart");
            return string.IsNullOrEmpty(cartData)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(cartData);
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
        }

    }
}
