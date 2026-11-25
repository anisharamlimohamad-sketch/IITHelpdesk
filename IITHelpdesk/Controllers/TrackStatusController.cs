using ItHelpdesk.Models;
using ITHelpdesk.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ItHelpdesk.Controllers
{
    public class TrackStatusController : Controller
    {
        public IActionResult TrackStatus(string searchQuery)
        {
            ViewData["Query"] = searchQuery;
            var results = string.IsNullOrEmpty(searchQuery)
                ? new List<IncidentReportViewModel>()
                : DataStore.Incidents.Where(i =>
                    (!string.IsNullOrEmpty(i.EmployeeId) && i.EmployeeId.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.AssetName) && i.AssetName.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.Department) && i.Department.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.Section) && i.Section.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(i.Area) && i.Area.Contains(searchQuery, StringComparison.OrdinalIgnoreCase))
                  ).ToList();

            // Guna path Views/Helpdesk
            return View("~/Views/Helpdesk/TrackStatus.cshtml", results);
        }
    }
}