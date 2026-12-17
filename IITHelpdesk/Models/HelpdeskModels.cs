using System.ComponentModel.DataAnnotations;

namespace ItHelpdesk.Models
{
    public class IncidentReportViewModel
    {
        [Key]
        public string Id { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string AssetName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string UserCategory { get; set; } = string.Empty; // Officer or Production
        public string Category { get; set; } = "General";
        public bool IsUrgent { get; set; } = false;
        public string ProblemDescription { get; set; } = string.Empty;
        public string Status { get; set; } = "New";
        public DateTime StatusChangedAt { get; set; } = DateTime.Now;

        public DateTime? AssignedAt { get; set; }
        public DateTime? PendingAt { get; set; }
        public DateTime? ResolvedAt { get; set; }

        public string AssignedTo { get; set; } = string.Empty;
        public string AdminComments { get; set; } = "";

        public List<IncidentActionLog> ActionLogs { get; set; } = new List<IncidentActionLog>();
    }

    public class MisRequestViewModel
    {
        [Key]
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string RequesterEmployeeId { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string ContactNo { get; set; } = string.Empty;
        public string PcName { get; set; } = string.Empty;
        public string Company { get; set; } = string.Empty;
        public string SelectedSectionsJson { get; set; } = "[]";
        public string DynamicDetailsJson { get; set; } = "{}";
        public string RequestType { get; set; } = string.Empty;
        public string NewHireName { get; set; } = string.Empty;
        public DateTime NeededDate { get; set; } = DateTime.Today;
        public string Status { get; set; } = "New";
    }

    public class IncidentActionLog
    {
        public int Id { get; set; }
        public string IncidentId { get; set; } = string.Empty;
        public string StaffName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }

    public class Announcement
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..6].ToUpper();
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = "Info";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
    }
}