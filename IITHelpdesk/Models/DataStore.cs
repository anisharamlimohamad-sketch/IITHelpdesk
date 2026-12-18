using System;
using System.Collections.Generic;

namespace ItHelpdesk.Models
{
    public static class DataStore
    {
        public static List<IncidentReportViewModel> Incidents = new()
        {
            new IncidentReportViewModel
            {
                Id = "1",
                EmployeeId = "TW00446",
                AssetName = "NGKLT186",
                Department = "Admin",
                Section = "MIS",
                Location = "Common Office Level 2",
                Category = "Laptop",
                ProblemDescription = "Battery problem",
                Status = "New",
                AdminComments = ""
            }
        };

        public static List<MisRequestViewModel> MisRequests = new()
        {
            new MisRequestViewModel
            {
                Id = "1",
                RequesterEmployeeId = "TW00446",
                Department = "Admin",
                RequestType = "New Laptop",
                NewHireName = "Anisha",
                NeededDate = new DateTime(2026, 12, 10),
                Status = "Pending"
            }
        };

        public static List<Announcement> Announcements { get; set; } = new List<Announcement>();
    }
}