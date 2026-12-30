using ItHelpdesk.Models;
using Microsoft.EntityFrameworkCore;

namespace ItHelpdesk.Data
{
    public class HelpdeskDbContext : DbContext
    {
        public HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options)
            : base(options)
        {
        }

        public DbSet<IncidentReportViewModel> Incidents { get; set; }
        public DbSet<MisRequestViewModel> MisRequests { get; set; }
        public DbSet<IncidentActionLog> IncidentActionLogs { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<SupportFormField> SupportFormFields { get; set; }
        public DbSet<RequestFormField> RequestFormFields { get; set; }
        public DbSet<IncidentFieldAnswer> IncidentFieldAnswers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<IncidentReportViewModel>()
                .HasMany(i => i.ActionLogs)
                .WithOne()
                .HasForeignKey(l => l.IncidentId)
                .OnDelete(DeleteBehavior.Cascade);

            var initialIncidents = DataStore.Incidents
                .Select(i => new IncidentReportViewModel
                {
                    Id = i.Id,
                    EmployeeId = i.EmployeeId,
                    AssetName = i.AssetName,
                    Department = i.Department,
                    Section = i.Section,
                    Area = i.Area,
                    Category = i.Category,
                    IsUrgent = i.IsUrgent,
                    ProblemDescription = i.ProblemDescription,
                    Status = i.Status,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified),
                    StatusChangedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified),
                    AdminComments = i.AdminComments
                })
                .ToArray();

            modelBuilder.Entity<IncidentReportViewModel>().HasData(initialIncidents);

            var initialMis = DataStore.MisRequests
                .Select(m => new MisRequestViewModel
                {
                    Id = m.Id,
                    RequesterEmployeeId = m.RequesterEmployeeId,
                    Department = m.Department,
                    RequestType = m.RequestType,
                    NewHireName = m.NewHireName,
                    NeededDate = m.NeededDate,
                    Status = m.Status
                })
                .ToArray();

            modelBuilder.Entity<MisRequestViewModel>().HasData(initialMis);
        }
    }
}