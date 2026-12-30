using System.Text.Json;
using System.Text.RegularExpressions;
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

        private static readonly Dictionary<string, string> RequestFormSections = new(StringComparer.OrdinalIgnoreCase)
        {
            ["APPLICATION_INFO"] = "Application Information",
            ["EMAIL"] = "Section 1: E-mail",
            ["MCFRAME"] = "Section 2: MC Frame",
            ["ONLINE"] = "Section 3: Online System Access",
            ["USB"] = "Section 4: USB Access",
            ["INTERNET"] = "Section 5: Internet Access",
            ["PURCHASE"] = "Section 6: MIS Purchase / Loan",
            ["MOBILE"] = "Section 7: Mobile Access",
            ["COPILOT"] = "Section 8: M365 Copilot",
            ["ASSET_RETURN_R03"] = "Section 9: Asset Return & Update (R03)"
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

        // ==========================================
        // MIS SUPPORT FORM FIELDS (EXISTING)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetSupportFormFields()
        {
            var fields = await _context.SupportFormFields
                .OrderBy(field => field.SortOrder)
                .ThenBy(field => field.Id)
                .ToListAsync();

            return Json(fields);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSupportFormField([FromForm] SupportFormFieldInput input)
        {
            if (string.IsNullOrWhiteSpace(input.Label))
            {
                return BadRequest(new { message = "Label is required." });
            }

            var candidateKey = await GenerateUniqueSupportFieldKeyAsync(input.FieldKey, input.Label);
            var maxOrder = await _context.SupportFormFields
                .Select(field => (int?)field.SortOrder)
                .MaxAsync() ?? 0;

            var field = new SupportFormField
            {
                FieldKey = candidateKey,
                Label = input.Label.Trim(),
                FieldType = NormalizeFieldType(input.FieldType),
                Placeholder = string.IsNullOrWhiteSpace(input.Placeholder) ? null : input.Placeholder.Trim(),
                OptionsJson = SerializeOptions(input.FieldType, input.OptionsCsv),
                IsRequired = input.IsRequired,
                IsActive = input.IsActive,
                SortOrder = input.SortOrder > 0 ? input.SortOrder : maxOrder + 1,
                CreatedAt = DateTime.Now
            };

            _context.SupportFormFields.Add(field);
            await _context.SaveChangesAsync();

            return Ok(field);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSupportFormField([FromForm] SupportFormFieldInput input)
        {
            var field = await _context.SupportFormFields.FindAsync(input.Id);
            if (field == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(input.Label))
            {
                field.Label = input.Label.Trim();
            }

            field.FieldType = NormalizeFieldType(input.FieldType);
            field.Placeholder = string.IsNullOrWhiteSpace(input.Placeholder) ? null : input.Placeholder.Trim();
            field.OptionsJson = SerializeOptions(input.FieldType, input.OptionsCsv);
            field.IsRequired = input.IsRequired;
            field.IsActive = input.IsActive;
            if (input.SortOrder > 0)
            {
                field.SortOrder = input.SortOrder;
            }

            await _context.SaveChangesAsync();
            return Ok(field);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSupportFormField(int id)
        {
            var field = await _context.SupportFormFields.FindAsync(id);
            if (field == null)
            {
                return NotFound();
            }

            field.IsActive = !field.IsActive;
            await _context.SaveChangesAsync();

            return Ok(new { id = field.Id, isActive = field.IsActive });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReorderSupportFormFields([FromBody] List<ReorderFieldItem> items)
        {
            if (items == null || items.Count == 0)
            {
                return BadRequest();
            }

            var ids = items.Select(item => item.Id).ToList();
            var fields = await _context.SupportFormFields
                .Where(field => ids.Contains(field.Id))
                .ToListAsync();

            foreach (var field in fields)
            {
                var match = items.FirstOrDefault(item => item.Id == field.Id);
                if (match != null)
                {
                    field.SortOrder = match.SortOrder;
                }
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSupportFormField(int id, bool hardDelete = false)
        {
            var field = await _context.SupportFormFields.FindAsync(id);
            if (field == null)
            {
                return NotFound();
            }

            var hasAnswers = await _context.IncidentFieldAnswers.AnyAsync(answer => answer.FieldId == id);
            if (!hardDelete || hasAnswers)
            {
                field.IsActive = false;
                await _context.SaveChangesAsync();
                return Ok(new { id = field.Id, deleted = false, isActive = false, reason = "soft_deleted" });
            }

            _context.SupportFormFields.Remove(field);
            await _context.SaveChangesAsync();
            return Ok(new { id = field.Id, deleted = true });
        }

        // ==========================================
        // MIS REQUEST FORM FIELDS (BY SECTION)
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetRequestFormFields(string? sectionCode = null)
        {
            var query = _context.RequestFormFields.AsQueryable();

            if (!string.IsNullOrWhiteSpace(sectionCode))
            {
                var normalized = NormalizeSectionCode(sectionCode);
                if (!RequestFormSections.ContainsKey(normalized))
                {
                    return BadRequest(new { message = "Invalid section code." });
                }
                query = query.Where(field => field.SectionCode == normalized);
            }

            var fields = await query
                .OrderBy(field => field.SectionCode)
                .ThenBy(field => field.SortOrder)
                .ThenBy(field => field.Id)
                .ToListAsync();

            var counts = await _context.RequestFormFields
                .Where(field => field.IsActive)
                .GroupBy(field => field.SectionCode)
                .Select(group => new { SectionCode = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.SectionCode, item => item.Count);

            return Json(new
            {
                sections = RequestFormSections,
                fields,
                counts
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRequestFormField([FromForm] RequestFormFieldInput input)
        {
            if (string.IsNullOrWhiteSpace(input.Label))
            {
                return BadRequest(new { message = "Label is required." });
            }

            var sectionCode = NormalizeSectionCode(input.SectionCode);
            if (!RequestFormSections.ContainsKey(sectionCode))
            {
                return BadRequest(new { message = "Invalid section selected." });
            }

            var candidateKey = await GenerateUniqueRequestFieldKeyAsync(sectionCode, input.FieldKey, input.Label);
            var maxOrder = await _context.RequestFormFields
                .Where(field => field.SectionCode == sectionCode)
                .Select(field => (int?)field.SortOrder)
                .MaxAsync() ?? 0;

            var normalizedType = NormalizeRequestFieldType(input.FieldType);

            var field = new RequestFormField
            {
                SectionCode = sectionCode,
                FieldKey = candidateKey,
                Label = input.Label.Trim(),
                FieldType = normalizedType,
                Placeholder = string.IsNullOrWhiteSpace(input.Placeholder) ? null : input.Placeholder.Trim(),
                OptionsJson = SerializeOptions(normalizedType, input.OptionsCsv),
                IsRequired = input.IsRequired,
                IsActive = input.IsActive,
                SortOrder = input.SortOrder > 0 ? input.SortOrder : maxOrder + 1,
                CreatedAt = DateTime.Now
            };

            _context.RequestFormFields.Add(field);
            await _context.SaveChangesAsync();

            return Ok(field);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRequestFormField([FromForm] RequestFormFieldInput input)
        {
            var field = await _context.RequestFormFields.FindAsync(input.Id);
            if (field == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(input.Label))
            {
                field.Label = input.Label.Trim();
            }

            if (!string.IsNullOrWhiteSpace(input.SectionCode))
            {
                var sectionCode = NormalizeSectionCode(input.SectionCode);
                if (!RequestFormSections.ContainsKey(sectionCode))
                {
                    return BadRequest(new { message = "Invalid section selected." });
                }
                field.SectionCode = sectionCode;
            }

            var normalizedType = NormalizeRequestFieldType(input.FieldType);
            field.FieldType = normalizedType;
            field.Placeholder = string.IsNullOrWhiteSpace(input.Placeholder) ? null : input.Placeholder.Trim();
            field.OptionsJson = SerializeOptions(normalizedType, input.OptionsCsv);
            field.IsRequired = input.IsRequired;
            field.IsActive = input.IsActive;

            if (input.SortOrder > 0)
            {
                field.SortOrder = input.SortOrder;
            }

            await _context.SaveChangesAsync();
            return Ok(field);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRequestFormField(int id)
        {
            var field = await _context.RequestFormFields.FindAsync(id);
            if (field == null)
            {
                return NotFound();
            }

            field.IsActive = !field.IsActive;
            await _context.SaveChangesAsync();

            return Ok(new { id = field.Id, sectionCode = field.SectionCode, isActive = field.IsActive });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReorderRequestFormFields([FromBody] List<ReorderFieldItem> items)
        {
            if (items == null || items.Count == 0)
            {
                return BadRequest();
            }

            var ids = items.Select(item => item.Id).ToList();
            var fields = await _context.RequestFormFields
                .Where(field => ids.Contains(field.Id))
                .ToListAsync();

            foreach (var field in fields)
            {
                var match = items.FirstOrDefault(item => item.Id == field.Id);
                if (match != null)
                {
                    field.SortOrder = match.SortOrder;
                }
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRequestFormField(int id, bool hardDelete = false)
        {
            var field = await _context.RequestFormFields.FindAsync(id);
            if (field == null)
            {
                return NotFound();
            }

            if (!hardDelete)
            {
                field.IsActive = false;
                await _context.SaveChangesAsync();
                return Ok(new { id = field.Id, deleted = false, isActive = false, reason = "soft_deleted" });
            }

            _context.RequestFormFields.Remove(field);
            await _context.SaveChangesAsync();
            return Ok(new { id = field.Id, deleted = true });
        }

        // ==========================================
        // HELPERS
        // ==========================================

        private static string NormalizeSectionCode(string? sectionCode)
            => string.IsNullOrWhiteSpace(sectionCode)
                ? "APPLICATION_INFO"
                : sectionCode.Trim().ToUpperInvariant();

        private async Task<string> GenerateUniqueSupportFieldKeyAsync(string? rawKey, string label)
        {
            var source = string.IsNullOrWhiteSpace(rawKey) ? label : rawKey;
            var baseKey = Regex.Replace(source.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
            if (string.IsNullOrEmpty(baseKey))
            {
                baseKey = "custom_field";
            }

            var candidateKey = baseKey;
            var suffix = 1;
            while (await _context.SupportFormFields.AnyAsync(field => field.FieldKey == candidateKey))
            {
                candidateKey = $"{baseKey}_{suffix++}";
            }

            return candidateKey;
        }

        private async Task<string> GenerateUniqueRequestFieldKeyAsync(string sectionCode, string? rawKey, string label)
        {
            var source = string.IsNullOrWhiteSpace(rawKey) ? label : rawKey;
            var baseKey = Regex.Replace(source.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
            if (string.IsNullOrEmpty(baseKey))
            {
                baseKey = "custom_field";
            }

            var prefix = $"{sectionCode.ToLowerInvariant()}_";
            var scopedKey = baseKey.StartsWith(prefix, StringComparison.Ordinal) ? baseKey : $"{prefix}{baseKey}";
            var candidateKey = scopedKey;
            var suffix = 1;

            while (await _context.RequestFormFields.AnyAsync(field => field.SectionCode == sectionCode && field.FieldKey == candidateKey))
            {
                candidateKey = $"{scopedKey}_{suffix++}";
            }

            return candidateKey;
        }

        private static string NormalizeFieldType(string? type) => (type ?? "text").Trim().ToLowerInvariant() switch
        {
            "select" => "select",
            "textarea" => "textarea",
            "number" => "number",
            _ => "text"
        };

        private static string NormalizeRequestFieldType(string? type) => (type ?? "text").Trim().ToLowerInvariant() switch
        {
            "select" => "select",
            "textarea" => "textarea",
            "number" => "number",
            "date" => "date",
            "checkbox" => "checkbox",
            _ => "text"
        };

        private static string? SerializeOptions(string? fieldType, string? optionsCsv)
        {
            if (!string.Equals(fieldType, "select", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var options = (optionsCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToList();

            return options.Count > 0 ? JsonSerializer.Serialize(options) : "[]";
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
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var incident = await _context.Incidents
                .AsNoTracking()
                .Include(i => i.ActionLogs)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (incident == null)
                return NotFound();

            var answers = await _context.IncidentFieldAnswers
                .AsNoTracking()
                .Where(a => a.IncidentId == id)
                .ToListAsync();

            var formFields = await _context.SupportFormFields
                .AsNoTracking()
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Id)
                .ToListAsync();

            ViewBag.IncidentFieldAnswers = answers;
            ViewBag.SupportFormFields = formFields;
            ViewBag.SupportFormFieldsMap = formFields
                .GroupBy(f => f.Id)
                .ToDictionary(g => g.Key, g => g.First());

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