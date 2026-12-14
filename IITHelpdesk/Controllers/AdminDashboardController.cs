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

        private static readonly HashSet<string> AllowedAdminStatuses = new(StringComparer.OrdinalIgnoreCase)
        {
            "Assigned",
            "Pending",
            "Resolved"
        };

        private static int GetStatusRank(string? status) => status switch
        {
            "New" => 0,
            "Assigned" => 1,
            "Pending" => 2,
            "Investigating" => 2,
            "Resolved" => 3,
            "Closed" => 4,
            _ => 0
        };

        private async Task AutoCloseResolvedTicketsAsync()
        {
            var cutoff = DateTime.Now.AddDays(-3);
            var toClose = await _context.Incidents
                .Where(x => x.Status == "Resolved" && x.StatusChangedAt <= cutoff)
                .ToListAsync();

            if (toClose.Count > 0)
            {
                var now = DateTime.Now;
                foreach (var ticket in toClose)
                {
                    ticket.Status = "Closed";
                    ticket.StatusChangedAt = now;
                }
                await _context.SaveChangesAsync();
            }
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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateIncidentStatus(string id, string status, string? assignedTo, string? comments)
        {
            await AutoCloseResolvedTicketsAsync();

            var incident = await _context.Incidents.FirstOrDefaultAsync(x => x.Id == id);
            if (incident == null) return NotFound();

            if (string.Equals(incident.Status, "Closed", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Closed tickets cannot be modified.";
                return RedirectToAction(nameof(AdminDashboard));
            }

            if (!AllowedAdminStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid status selected. Only Assigned, Pending, or Resolved are allowed.";
                return RedirectToAction(nameof(AdminDashboard));
            }

            var currentRank = GetStatusRank(incident.Status);
            var nextRank = GetStatusRank(status);

            if (nextRank < currentRank)
            {
                TempData["Error"] = $"Cannot change status backward from {incident.Status} to {status}.";
                return RedirectToAction(nameof(AdminDashboard));
            }

            var statusChanged = !string.Equals(incident.Status, status, StringComparison.OrdinalIgnoreCase);

            incident.Status = status;
            incident.AssignedTo = assignedTo?.Trim() ?? string.Empty;
            incident.AdminComments = comments ?? string.Empty;

            if (statusChanged)
            {
                var now = DateTime.Now;
                incident.StatusChangedAt = now;

                var normalizedStatus = status.Trim().ToLowerInvariant();

                // Rekod timestamp stage semasa & isi stage sebelumnya jika dilangkau
                if (normalizedStatus == "assigned" || nextRank >= GetStatusRank("Assigned"))
                {
                    incident.AssignedAt ??= now;
                }

                if (normalizedStatus == "pending" || nextRank >= GetStatusRank("Pending"))
                {
                    incident.PendingAt ??= now;
                }

                if (normalizedStatus == "resolved" || nextRank >= GetStatusRank("Resolved"))
                {
                    incident.ResolvedAt ??= now;
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(AdminDashboard));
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

            return RedirectToAction("AdminDashboard", new { tab = "mis-requests" });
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