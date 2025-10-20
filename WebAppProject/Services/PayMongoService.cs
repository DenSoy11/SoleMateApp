using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace WebAppProject.Services
{
    public class PayMongoService
    {
        private readonly HttpClient _http;
        private readonly string _secretKey;

        public PayMongoService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _secretKey = config["PayMongo:SecretKey"] ?? throw new Exception("PayMongo secret key missing!");

            // Basic Auth header for all requests
            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_secretKey}:"));
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
        }

        /// <summary>
        /// Creates a PayMongo Checkout Session and returns both Checkout URL and Reference ID
        /// </summary>
        public async Task<(string CheckoutUrl, string Reference)> CreateCheckoutSession(decimal amount, string email, string successUrl, string cancelUrl)
        {
            var payload = new
            {
                data = new
                {
                    attributes = new
                    {
                        billing = new
                        {
                            email = email
                        },
                        line_items = new[]
                        {
                            new {
                                name = "POS Store Order",
                                currency = "PHP",
                                amount = (int)(amount * 100), // centavos
                                quantity = 1
                            }
                        },
                        payment_method_types = new[] { "card", "gcash", "paymaya" },
                        success_url = successUrl,
                        cancel_url = cancelUrl
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync("https://api.paymongo.com/v1/checkout_sessions", content);

            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"PayMongo API Error: {response.StatusCode} - {responseJson}");
            }

            using var doc = JsonDocument.Parse(responseJson);
            var data = doc.RootElement.GetProperty("data");
            var attributes = data.GetProperty("attributes");

            string checkoutUrl = attributes.GetProperty("checkout_url").GetString();
            string reference = data.GetProperty("id").GetString(); // ✅ PayMongo session ID as reference

            return (checkoutUrl, reference);
        }
    }
}
