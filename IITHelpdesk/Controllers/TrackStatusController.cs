using ItHelpdesk.Data;
using ItHelpdesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ItHelpdesk.Controllers
{
    public class TrackStatusController : Controller
    {
        private readonly HelpdeskDbContext _context;

        public TrackStatusController(HelpdeskDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> TrackStatus(string? searchQuery, string? searchId, string? id, string? ticketId)
        {
            var query = (searchQuery ?? searchId ?? id ?? ticketId)?.Trim();
            ViewData["Query"] = query;

            if (string.IsNullOrWhiteSpace(query))
            {
                return View("~/Views/Helpdesk/TrackStatus.cshtml", new List<IncidentReportViewModel>());
            }

            var results = await _context.Incidents
                .Include(i => i.ActionLogs)
                .Where(i =>
                    i.Id == query ||
                    (!string.IsNullOrEmpty(i.EmployeeId) && i.EmployeeId.Contains(query)) ||
                    (!string.IsNullOrEmpty(i.AssetName) && i.AssetName.Contains(query)))
                .OrderByDescending(i => i.Id)
                .ToListAsync();

            return View("~/Views/Helpdesk/TrackStatus.cshtml", results);
        }
    }
}