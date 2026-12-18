using System.Text.Json;
using ItHelpdesk.Models;
using Microsoft.EntityFrameworkCore;

namespace ItHelpdesk.Data;

public static class SupportFormFieldSeeder
{
    public static async Task SeedSupportFormFieldsAsync(HelpdeskDbContext context)
    {
        if (await context.SupportFormFields.AnyAsync())
        {
            return;
        }

        var defaultFields = new List<SupportFormField>
        {
            new()
            {
                FieldKey = "employee_id",
                Label = "Employee ID",
                FieldType = "text",
                Placeholder = "E.g., MW12345",
                IsRequired = true,
                IsActive = true,
                SortOrder = 1
            },
            new()
            {
                FieldKey = "requester_name",
                Label = "Full Name",
                FieldType = "text",
                Placeholder = "E.g., Nur Anisha",
                IsRequired = false,
                IsActive = false,
                SortOrder = 2
            },
            new()
            {
                FieldKey = "asset_name",
                Label = "Asset Name",
                FieldType = "text",
                Placeholder = "E.g., NGKPC000",
                IsRequired = true,
                IsActive = true,
                SortOrder = 3
            },
            new()
            {
                FieldKey = "department",
                Label = "Department",
                FieldType = "text",
                Placeholder = "E.g., HR, Finance, Production",
                IsRequired = true,
                IsActive = true,
                SortOrder = 4
            },
            new()
            {
                FieldKey = "user_category",
                Label = "Category",
                FieldType = "select",
                Placeholder = "Select Officer or Production",
                OptionsJson = JsonSerializer.Serialize(new[] { "Officer", "Production" }),
                IsRequired = true,
                IsActive = true,
                SortOrder = 5
            },
            new()
            {
                FieldKey = "category",
                Label = "Issue Category",
                FieldType = "select",
                Placeholder = "Select an issue category",
                OptionsJson = JsonSerializer.Serialize(new[]
                {
                    "Laptop",
                    "Internet / Network",
                    "Printer",
                    "Software / Access"
                }),
                IsRequired = true,
                IsActive = true,
                SortOrder = 6
            },
            new()
            {
                FieldKey = "problem_description",
                Label = "Problem Description",
                FieldType = "textarea",
                Placeholder = "Describe the issue in detail...",
                IsRequired = true,
                IsActive = true,
                SortOrder = 7
            }
        };

        context.SupportFormFields.AddRange(defaultFields);
        await context.SaveChangesAsync();
    }
}
