using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class LeaveRequestController : Controller
    {
        private readonly AppDbContext _context;

        public LeaveRequestController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var requests = await _context.LeaveRequests.Include(l => l.Employee).ToListAsync();
            return View(requests);
        }

        public IActionResult Create()
        {
            ViewBag.Employees = new SelectList(_context.Employees.Include(e => e.User),
                                               "Id", "User.FullName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveRequest leaveRequest)
        {
            if (ModelState.IsValid)
            {
                // Find the logged-in employee
                var userEmail = User.Identity?.Name;
                var employee = await _context.Employees
                                             .Include(e => e.User)
                                             .FirstOrDefaultAsync(e => e.User.Email == userEmail);

                if (employee == null)
                {
                    ModelState.AddModelError("", "Employee record not found.");
                    return View(leaveRequest);
                }

                leaveRequest.EmployeeId = employee.Id;
                leaveRequest.Status = "Pending";

                _context.Add(leaveRequest);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(leaveRequest);
        }

        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.LeaveRequests.FindAsync(id);
            if (request == null) return NotFound();

            request.Status = "Approved";
            _context.Update(request);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.LeaveRequests.FindAsync(id);
            if (request == null) return NotFound();

            request.Status = "Rejected";
            _context.Update(request);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var request = await _context.LeaveRequests
                                        .Include(l => l.Employee)
                                        .ThenInclude(e => e.User) // join to AppUser for FullName
                                        .FirstOrDefaultAsync(l => l.Id == id);

            if (request == null) return NotFound();

            return View(request);
        }
    }
}
