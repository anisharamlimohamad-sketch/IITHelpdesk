using ItHelpdesk.Data;
using ItHelpdesk.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ItHelpdesk.Controllers
{
    public class UserPortalController : Controller
    {
        private readonly HelpdeskDbContext _context;

        public UserPortalController(HelpdeskDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> UserPortal()
        {
            var latestAnnouncement = await _context.Announcements
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            if (latestAnnouncement != null)
            {
                ViewBag.AnnouncementTitle = latestAnnouncement.Title;
                ViewBag.AnnouncementContent = latestAnnouncement.Message;
                ViewBag.AnnouncementDate = latestAnnouncement.CreatedAt.ToString("dd MMM yyyy, HH:mm");
                ViewBag.AnnouncementType = latestAnnouncement.Type;
            }

            return View("~/Views/Helpdesk/UserPortal.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> SubmitIncident(IncidentReportViewModel model)
        {
            string currentDate = DateTime.Now.ToString("yyyyMMdd");
            int todayCount = await _context.Incidents
                .CountAsync(i => i.Id.StartsWith(currentDate));

            int nextNumber = todayCount + 1;
            string formattedNumber = nextNumber.ToString("D2");

            model.Id = $"{currentDate}-{formattedNumber}";

            if (string.IsNullOrWhiteSpace(model.Status))
            {
                model.Status = "New";
            }

            model.AdminComments ??= "";
            model.ActionLogs = new List<IncidentActionLog>();

            _context.Incidents.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Success! Support ticket {model.Id} submitted for Employee ID: {model.EmployeeId}.";

            return RedirectToAction("UserPortal");
        }

        [HttpPost]
        public async Task<IActionResult> SubmitMis(MisRequestViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(model.Id))
                {
                    model.Id = "NGK-" + new Random().Next(1000, 9999);
                }

                _context.MisRequests.Add(model);
                await _context.SaveChangesAsync();

                TempData["MisSuccess"] = $"Request logged successfully! Requester ID: {model.RequesterEmployeeId}.";
            }

            return RedirectToAction("UserPortal");
        }
    }
}