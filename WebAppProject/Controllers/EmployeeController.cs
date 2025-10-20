using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;
using WebAppProject.ViewModels;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<EmployeeController> _logger;

        public EmployeeController(AppDbContext context,
                                  UserManager<AppUser> userManager,
                                  RoleManager<IdentityRole> roleManager,
                                  ILogger<EmployeeController> logger) // 👈 add this
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger; // 👈 store logger
        }


        // ✅ List all employees
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                                          .Include(e => e.User)
                                          .ToListAsync();

            var viewModels = new List<EmployeeViewModel>();
            foreach (var emp in employees)
            {
                var roles = await _userManager.GetRolesAsync(emp.User);

                viewModels.Add(new EmployeeViewModel
                {
                    Id = emp.Id,
                    UserId = emp.UserId,
                    FullName = emp.User?.FullName,
                    Email = emp.User?.Email,
                    Role = roles.FirstOrDefault() ?? "No Role",
                    DateHired = emp.DateHired,
                    IsActive = emp.IsActive,
                    ContactNumber = emp.ContactNumber
                });
            }

            return View(viewModels);
        }

        // ✅ View details
        public async Task<IActionResult> Details(int id)
        {
            var employee = await _context.Employees
                                         .Include(e => e.User)
                                         .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(employee.User);

            var vm = new EmployeeViewModel
            {
                Id = employee.Id,
                UserId = employee.UserId,
                FullName = employee.User?.FullName,
                Email = employee.User?.Email,
                Role = roles.FirstOrDefault(),
                DateHired = employee.DateHired,
                IsActive = employee.IsActive,
                ContactNumber = employee.ContactNumber
            };

            return View(vm);
        }

        // ✅ Approve pending account
        [HttpPost]
        public async Task<IActionResult> Approve(int pendingAccountId, int jobPositionId)
        {
            var pending = await _context.PendingAccounts.FindAsync(pendingAccountId);
            if (pending == null)
                return NotFound();

            var user = new AppUser
            {
                UserName = pending.Email, // safer than pending.Username
                Email = pending.Email,
                FullName = pending.FullName
            };

            var result = await _userManager.CreateAsync(user, pending.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return RedirectToAction("Index", "PendingAccounts");
            }

            // ✅ Role from JobPosition
            var jobPosition = await _context.JobPositions.FindAsync(jobPositionId);
            var role = jobPosition?.Title ?? "Employee";

            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new IdentityRole(role));

            await _userManager.AddToRoleAsync(user, role);

            // ✅ Create linked Employee
            var employee = new Employee
            {
                UserId = user.Id,
                ContactNumber = "",
                IsActive = true,
                DateHired = DateTime.Now
            };

            _context.Employees.Add(employee);
            _context.PendingAccounts.Remove(pending);

            await _context.SaveChangesAsync();

            // ✅ Logging
            _logger.LogInformation("Approved PendingAccount {PendingId} -> User {UserId} with role {Role}",
                                   pendingAccountId, user.Id, role);

            return RedirectToAction("Index");
        }

        // ✅ Edit (GET)
        public async Task<IActionResult> Edit(int id)
        {
            var emp = await _context.Employees
                                    .Include(e => e.User)
                                    .FirstOrDefaultAsync(e => e.Id == id);
            if (emp == null) return NotFound();

            var roles = await _roleManager.Roles.ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(emp.User);

            var vm = new EmployeeViewModel
            {
                Id = emp.Id,
                UserId = emp.UserId,
                FullName = emp.User?.FullName,
                Email = emp.User?.Email,
                Role = userRoles.FirstOrDefault(),
                DateHired = emp.DateHired,
                IsActive = emp.IsActive,
                ContactNumber = emp.ContactNumber
            };

            ViewBag.Roles = new SelectList(roles, "Name", "Name", vm.Role);
            return View(vm);
        }

        // ✅ Edit (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmployeeViewModel model)
        {
            // 🔥 Debug log — check what role actually comes from the form
            _logger.LogWarning("DEBUG >> Role from form: '{Role}'", model.Role ?? "NULL");

            // ✅ Remove unused fields from validation (since not posted from form)
            ModelState.Remove("FullName");
            ModelState.Remove("Email");

            if (!ModelState.IsValid)
            {
                foreach (var state in ModelState)
                {
                    foreach (var error in state.Value.Errors)
                    {
                        _logger.LogError("ModelState Error in {Field}: {Error}", state.Key, error.ErrorMessage);
                    }
                }

                ViewBag.Roles = new SelectList(await _roleManager.Roles.ToListAsync(), "Name", "Name", model.Role);
                return View(model);
            }

            var employee = await _context.Employees
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == model.Id);

            if (employee == null) return NotFound();

            // ✅ Update Employee info
            employee.ContactNumber = model.ContactNumber;
            employee.IsActive = model.IsActive;

            // ✅ Update AppUser info
            if (employee.User != null)
            {
                // Keep current FullName/Email if not provided in form
                if (!string.IsNullOrEmpty(model.FullName))
                    employee.User.FullName = model.FullName;

                if (!string.IsNullOrEmpty(model.Email))
                {
                    employee.User.Email = model.Email;
                    employee.User.UserName = model.Email;
                }

                var updateUserResult = await _userManager.UpdateAsync(employee.User);
                if (!updateUserResult.Succeeded)
                {
                    foreach (var err in updateUserResult.Errors)
                        _logger.LogError("Update User failed: {Error}", err.Description);
                }

                // 🔥 Debug log — show current roles before update
                var currentRoles = await _userManager.GetRolesAsync(employee.User);
                _logger.LogWarning("DEBUG >> Current Roles: {Roles}", string.Join(", ", currentRoles));

                if (currentRoles.Any())
                    await _userManager.RemoveFromRolesAsync(employee.User, currentRoles);

                if (!string.IsNullOrEmpty(model.Role))
                {
                    if (!await _roleManager.RoleExistsAsync(model.Role))
                        await _roleManager.CreateAsync(new IdentityRole(model.Role));

                    var roleResult = await _userManager.AddToRoleAsync(employee.User, model.Role);
                    if (!roleResult.Succeeded)
                    {
                        foreach (var err in roleResult.Errors)
                            _logger.LogError("Add Role failed: {Error}", err.Description);
                    }
                    else
                    {
                        _logger.LogWarning("✅ Role '{Role}' assigned successfully to User {UserId}", model.Role, employee.User.Id);
                    }
                }
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }



        // ✅ Deactivate employee
        [HttpPost]
        public async Task<IActionResult> Deactivate(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null)
                return NotFound();

            emp.IsActive = false;
            _context.Update(emp);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}
