using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class PayrollController : Controller
    {
        private readonly AppDbContext _context;

        public PayrollController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Payroll list
        public async Task<IActionResult> Index()
        {
            var payrolls = await _context.Payrolls
                                         .Include(p => p.Employee)
                                         .OrderByDescending(p => p.PayDate)
                                         .ToListAsync();
            return View(payrolls);
        }

        // GET: Create Payroll
        public IActionResult Create()
        {
            PopulateEmployeesDropDown();
            return View();
        }

        // POST: Create Payroll
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Payroll payroll)
        {
            if (ModelState.IsValid)
            {
                // NetPay is computed automatically, no need to set it
                _context.Add(payroll);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateEmployeesDropDown(payroll.EmployeeId);
            return View(payroll);
        }

        // GET: Payroll Details
        public async Task<IActionResult> Details(int id)
        {
            var payroll = await _context.Payrolls
                                        .Include(p => p.Employee)
                                        .FirstOrDefaultAsync(p => p.Id == id);

            if (payroll == null)
                return NotFound();

            return View(payroll);
        }

        // Helper: Populate Employee dropdown safely
        private void PopulateEmployeesDropDown(object selectedEmployee = null)
        {
            var employees = _context.Employees
                        .Include(e => e.User)
                        .Select(e => new
                        {
                            e.Id,
                            Name = e.User.UserName
                        })
                        .ToList();

            ViewBag.Employees = new SelectList(employees, "Id", "Name", selectedEmployee);
        }
    }
}
