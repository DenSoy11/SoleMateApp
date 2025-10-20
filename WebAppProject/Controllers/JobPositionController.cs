using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebAppProject.Data;
using WebAppProject.Models;

namespace WebAppProject.Controllers
{
    [Authorize]
    public class JobPositionController : Controller
    {
        private readonly AppDbContext _context;

        public JobPositionController(AppDbContext context)
        {
            _context = context;
        }

        
        public async Task<IActionResult> Index() =>
            View(await _context.JobPositions.ToListAsync());

       
        public async Task<IActionResult> Details(int id)
        {
            var position = await _context.JobPositions.FindAsync(id);
            if (position == null) return NotFound();
            return View(position);
        }

        // Create GET
        public IActionResult Create() => View();

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JobPosition jobPosition)
        {
            if (ModelState.IsValid)
            {
                _context.Add(jobPosition);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(jobPosition);
        }

       
        public async Task<IActionResult> Edit(int id)
        {
            var position = await _context.JobPositions.FindAsync(id);
            if (position == null) return NotFound();
            return View(position);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, JobPosition jobPosition)
        {
            if (id != jobPosition.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(jobPosition);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.JobPositions.Any(e => e.Id == jobPosition.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(jobPosition);
        }


        public async Task<IActionResult> Delete(int id)
        {
            var position = await _context.JobPositions
                .FirstOrDefaultAsync(m => m.Id == id);

            if (position == null)
                return NotFound();

            return View(position); // this shows your Delete.cshtml
        }

        // POST: JobPosition/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var position = await _context.JobPositions.FindAsync(id);
            if (position == null)
                return NotFound();

            _context.JobPositions.Remove(position);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
