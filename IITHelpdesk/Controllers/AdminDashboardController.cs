using ItHelpdesk.Data;
using ItHelpdesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ItHelpdesk.Controllers
{
    public class AdminDashboardController : Controller
    {
        private readonly HelpdeskDbContext _context;

        public AdminDashboardController(HelpdeskDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> AdminDashboard()
        {
            var incidents = await _context.Incidents.ToListAsync();
            var misRequests = await _context.MisRequests.ToListAsync();

            ViewBag.IncidentTotal = incidents.Count;
            ViewBag.IncidentNew = incidents.Count(i => i.Status == "New");
            ViewBag.IncidentPending = incidents.Count(i => i.Status == "Pending");
            ViewBag.IncidentAssigned = incidents.Count(i => i.Status == "Assigned");
            ViewBag.IncidentInvestigating = incidents.Count(i => i.Status == "Investigating");
            ViewBag.IncidentResolved = incidents.Count(i => i.Status == "Resolved");
            ViewBag.IncidentClosed = incidents.Count(i => i.Status == "Closed");

            ViewBag.MisTotal = misRequests.Count;
            ViewBag.MisPending = misRequests.Count(m => m.Status == "Pending");
            ViewBag.MisInProgress = misRequests.Count(m => m.Status == "In Progress");
            ViewBag.MisApproved = misRequests.Count(m => m.Status == "Approved");

            ViewBag.LatestAnnouncement = await _context.Announcements
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            var model = new AdminDashboardTuple
            {
                Incidents = incidents,
                MisRequests = misRequests
            };

            return View("~/Views/Helpdesk/AdminDashboard.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateIncidentStatus(string id, string status, string comments)
        {
            var incident = await _context.Incidents.FirstOrDefaultAsync(i => i.Id == id);
            if (incident != null)
            {
                if (!string.IsNullOrWhiteSpace(comments))
                {
                    incident.AdminComments = comments;
                }

                if (!string.IsNullOrWhiteSpace(status))
                {
                    incident.Status = status;
                }

                await _context.SaveChangesAsync();
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Accept"].ToString().Contains("json"))
            {
                return Ok();
            }

            return RedirectToAction("AdminDashboard", new { id = id });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateMisStatus(string id, string status)
        {
            var mis = await _context.MisRequests.FirstOrDefaultAsync(m => m.Id == id);
            if (mis != null)
            {
                mis.Status = status;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("AdminDashboard");
        }

        [HttpPost]
        public async Task<IActionResult> AddActionLog(string incidentId, string staffName, string notes)
        {
            var incidentExists = await _context.Incidents.AnyAsync(i => i.Id == incidentId);
            if (incidentExists)
            {
                var newLog = new IncidentActionLog
                {
                    IncidentId = incidentId,
                    StaffName = staffName,
                    ActionType = "General Action",
                    Notes = notes,
                    Timestamp = DateTime.Now
                };

                _context.IncidentActionLogs.Add(newLog);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("TicketDetails", new { id = incidentId, tab = "logs" });
        }

        [HttpGet]
        public async Task<IActionResult> TicketDetails(string id)
        {
            var incident = await _context.Incidents
                .Include(i => i.ActionLogs)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (incident == null)
            {
                return NotFound();
            }

            return View("~/Views/Helpdesk/TicketDetails.cshtml", incident);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAnnouncement(string title, string message, string type)
        {
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(message))
            {
                _context.Announcements.Add(new Announcement
                {
                    Title = title,
                    Message = message,
                    Type = string.IsNullOrWhiteSpace(type) ? "Info" : type,
                    CreatedAt = DateTime.Now,
                    IsActive = true
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("AdminDashboard");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAnnouncement(string id)
        {
            var item = await _context.Announcements.FirstOrDefaultAsync(a => a.Id == id);
            if (item != null)
            {
                _context.Announcements.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("AdminDashboard");
        }
    }

    public class AdminDashboardTuple
    {
        public List<IncidentReportViewModel> Incidents { get; set; } = new List<IncidentReportViewModel>();
        public List<MisRequestViewModel> MisRequests { get; set; } = new List<MisRequestViewModel>();
        public List<IncidentActionLog> ActionLogs { get; set; } = new List<IncidentActionLog>();
    }
}