using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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
        [Column("Area")]
        public string Area { get; set; } = string.Empty;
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
        public List<IncidentFieldAnswer> FieldAnswers { get; set; } = new List<IncidentFieldAnswer>();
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

    public class SupportFormField
    {
        public int Id { get; set; }
        [Required, MaxLength(80)]
        public string FieldKey { get; set; } = string.Empty; // cth: employee_id, department, requester_name
        [Required, MaxLength(120)]
        public string Label { get; set; } = string.Empty;
        [Required, MaxLength(30)]
        public string FieldType { get; set; } = "text"; // text, select, textarea, number
        [MaxLength(200)]
        public string? Placeholder { get; set; }
        public string? OptionsJson { get; set; } // cth: ["Laptop","Printer","Software / Access"]
        public bool IsRequired { get; set; } = true;
        public bool IsActive { get; set; } = true; // hide/soft-delete dari user portal
        public int SortOrder { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class SupportFormFieldInput
    {
        public int Id { get; set; }
        public string? FieldKey { get; set; }
        public string Label { get; set; } = string.Empty;
        public string FieldType { get; set; } = "text";
        public string? Placeholder { get; set; }
        public string? OptionsCsv { get; set; }
        public bool IsRequired { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; } = 0;
    }

    public class ReorderFieldItem
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
    }

    public class IncidentFieldAnswer
    {
        public int Id { get; set; }
        [Required]
        public string IncidentId { get; set; } = string.Empty; // sepadan dengan IncidentReportViewModel.Id (string)
        public int FieldId { get; set; }
        public string Value { get; set; } = string.Empty;
        public SupportFormField? Field { get; set; }
    }

    public class RequestFormField
    {
        public int Id { get; set; }

        [Required, MaxLength(40)]
        public string SectionCode { get; set; } = "APPLICATION_INFO";
        // Matches: APPLICATION_INFO, EMAIL, MCFRAME, ONLINE, USB,
        // INTERNET, PURCHASE, MOBILE, COPILOT, ASSET_RETURN_R03

        [Required, MaxLength(80)]
        public string FieldKey { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Label { get; set; } = string.Empty;

        [Required, MaxLength(30)]
        public string FieldType { get; set; } = "text"; // text, number, textarea, select, date, checkbox

        [MaxLength(200)]
        public string? Placeholder { get; set; }

        public string? OptionsJson { get; set; }

        public bool IsRequired { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class RequestFormFieldInput
    {
        public int Id { get; set; }
        public string SectionCode { get; set; } = "APPLICATION_INFO";
        public string? FieldKey { get; set; }
        public string Label { get; set; } = string.Empty;
        public string FieldType { get; set; } = "text";
        public string? Placeholder { get; set; }
        public string? OptionsCsv { get; set; }
        public bool IsRequired { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; } = 0;
    }

    public class MisRequestFieldAnswer
    {
        public int Id { get; set; }
        [Required]
        public string MisRequestId { get; set; } = string.Empty; // Matches MisRequestViewModel.Id (string)
        public int FieldId { get; set; }
        public string Value { get; set; } = string.Empty;
        public MisRequestViewModel? MisRequest { get; set; }
        public RequestFormField? Field { get; set; }
    }
}