using ItHelpdesk.Models;
using ITHelpdesk.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ItHelpdesk.Controllers
{
    public class AdminDashboardController : Controller
    {
        public IActionResult AdminDashboard()
        {
            ViewBag.IncidentTotal = DataStore.Incidents.Count;
            ViewBag.IncidentNew = DataStore.Incidents.Count(i => i.Status == "New");
            ViewBag.IncidentPending = DataStore.Incidents.Count(i => i.Status == "Pending");
            ViewBag.IncidentAssigned = DataStore.Incidents.Count(i => i.Status == "Assigned");
            ViewBag.IncidentInvestigating = DataStore.Incidents.Count(i => i.Status == "Investigating");
            ViewBag.IncidentResolved = DataStore.Incidents.Count(i => i.Status == "Resolved");
            ViewBag.IncidentClosed = DataStore.Incidents.Count(i => i.Status == "Closed");

            ViewBag.MisTotal = DataStore.MisRequests.Count;
            ViewBag.MisPending = DataStore.MisRequests.Count(m => m.Status == "Pending");
            ViewBag.MisInProgress = DataStore.MisRequests.Count(m => m.Status == "In Progress");
            ViewBag.MisApproved = DataStore.MisRequests.Count(m => m.Status == "Approved");

            ViewBag.LatestAnnouncement = DataStore.Announcements
                .Where(a => a.IsActive)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefault();

            var model = new AdminDashboardTuple
            {
                Incidents = DataStore.Incidents,
                MisRequests = DataStore.MisRequests,
            };

            return View("~/Views/Helpdesk/AdminDashboard.cshtml", model);
        }

        [HttpPost]
        public IActionResult UpdateIncidentStatus(string id, string status, string comments)
        {
            var incident = DataStore.Incidents.FirstOrDefault(i => i.Id == id);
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
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Accept"].ToString().Contains("json"))
            {
                return Ok();
            }

            return RedirectToAction("AdminDashboard", new { id = id });
        }

        [HttpPost]
        public IActionResult UpdateMisStatus(string id, string status)
        {
            var mis = DataStore.MisRequests.FirstOrDefault(m => m.Id == id);
            if (mis != null)
            {
                mis.Status = status;
            }
            return RedirectToAction("AdminDashboard");
        }

        [HttpPost]
        public IActionResult AddActionLog(string incidentId, string staffName, string notes)
        {
            var newLog = new IncidentActionLog
            {
                IncidentId = incidentId,
                StaffName = staffName,
                ActionType = "General Action",
                Notes = notes,
                Timestamp = DateTime.Now
            };

            var incident = DataStore.Incidents.FirstOrDefault(i => i.Id == incidentId);
            if (incident != null)
            {
                incident.ActionLogs.Add(newLog);
            }

            return RedirectToAction("TicketDetails", new { id = incidentId, tab = "logs" });
        }

        [HttpGet]
        public IActionResult TicketDetails(string id)
        {
            var incident = DataStore.Incidents.FirstOrDefault(i => i.Id == id);
            if (incident == null)
            {
                return NotFound();
            }

            return View("~/Views/Helpdesk/TicketDetails.cshtml", incident);
        }

        [HttpPost]
        public IActionResult CreateAnnouncement(string title, string message, string type)
        {
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(message))
            {
                DataStore.Announcements.Insert(0, new Announcement
                {
                    Title = title,
                    Message = message,
                    Type = string.IsNullOrWhiteSpace(type) ? "Info" : type,
                    CreatedAt = DateTime.Now,
                    IsActive = true
                });
            }

            return RedirectToAction("AdminDashboard");
        }

        [HttpPost]
        public IActionResult DeleteAnnouncement(string id)
        {
            var item = DataStore.Announcements.FirstOrDefault(a => a.Id == id);
            if (item != null)
            {
                DataStore.Announcements.Remove(item);
            }
            return RedirectToAction("AdminDashboard");
        }
    }

    public class AdminDashboardTuple
    {
        public List<IncidentReportViewModel> Incidents { get; set; }
        public List<MisRequestViewModel> MisRequests { get; set; }
        public List<IncidentActionLog> ActionLogs { get; set; } = new List<IncidentActionLog>();
    }
}