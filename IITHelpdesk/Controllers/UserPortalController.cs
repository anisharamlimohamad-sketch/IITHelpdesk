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

                ViewBag.SupportFormFields = await _context.SupportFormFields
                .Where(f => f.IsActive)
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Id)
                .ToListAsync();

            return View("~/Views/Helpdesk/UserPortal.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitIncident(IncidentReportViewModel model)
        {
            string currentDate = DateTime.Now.ToString("yyyyMMdd");
            var lastTicket = await _context.Incidents
                .Where(i => i.Id.StartsWith(currentDate + "-"))
                .OrderByDescending(i => i.Id)
                .FirstOrDefaultAsync();

            int nextNumber = 1;
            if (lastTicket != null && int.TryParse(lastTicket.Id.Split('-').Last(), out int lastNum))
            {
                nextNumber = lastNum + 1;
            }

            model.Id = $"{currentDate}-{nextNumber:D2}";
            model.Status = string.IsNullOrWhiteSpace(model.Status) ? "New" : model.Status;
            model.AdminComments ??= "";
            model.ActionLogs = new List<IncidentActionLog>();

            // Link dynamic FieldAnswers to the new ticket Id and skip blank optional entries
            model.FieldAnswers = (model.FieldAnswers ?? new List<IncidentFieldAnswer>())
                .Where(a => a.FieldId > 0 && !string.IsNullOrWhiteSpace(a.Value))
                .Select(a => new IncidentFieldAnswer
                {
                    IncidentId = model.Id,
                    FieldId = a.FieldId,
                    Value = a.Value.Trim()
                })
                .ToList();

            // Sync Area (Production / Officer) daripada model.Area, Request.Form, atau FieldAnswers
            model.Area = model.Area?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(model.Area))
            {
                var formRole = Request.Form["UserCategory"].FirstOrDefault()
                               ?? Request.Form["Area"].FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(formRole))
                {
                    model.Area = formRole.Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(model.Area) && model.FieldAnswers.Any())
            {
                var areaFieldIds = await _context.SupportFormFields
                    .Where(f =>
                        f.FieldKey == "user_category" ||
                        f.FieldKey == "category_user" ||
                        f.FieldKey == "area")
                    .Select(f => f.Id)
                    .ToListAsync();

                var answer = model.FieldAnswers.FirstOrDefault(a => areaFieldIds.Contains(a.FieldId));
                if (answer != null && !string.IsNullOrWhiteSpace(answer.Value))
                {
                    model.Area = answer.Value.Trim();
                }
            }

            // Fallback terakhir: jika masih kosong, kesan jawapan "Production" atau "Officer" secara langsung
            if (string.IsNullOrWhiteSpace(model.Area) && model.FieldAnswers.Any())
            {
                var roleAnswer = model.FieldAnswers.FirstOrDefault(a =>
                    string.Equals(a.Value, "Production", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.Value, "Officer", StringComparison.OrdinalIgnoreCase));

                if (roleAnswer != null)
                {
                    model.Area = roleAnswer.Value.Trim();
                }
            }

            _context.Incidents.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Success! Support ticket {model.Id} submitted for Employee ID: {model.EmployeeId}.";
            return RedirectToAction("UserPortal");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitMis(MisRequestViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(model.Id))
                {
                    model.Id = "NGK-" + new Random().Next(1000, 9999);
                }

                model.RequestType = model.SelectedSectionsJson;
                model.NewHireName = model.FullName;
                model.Status = string.IsNullOrWhiteSpace(model.Status) ? "New" : model.Status;

                _context.MisRequests.Add(model);
                await _context.SaveChangesAsync();

                TempData["MisSuccess"] = $"Request logged successfully! Requester ID: {model.RequesterEmployeeId}.";
            }

            return RedirectToAction("UserPortal");
        }
    }
}