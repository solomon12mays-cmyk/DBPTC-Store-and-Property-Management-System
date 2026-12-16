namespace DbptcSpms.Api.Configuration;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public bool AutoMigrate { get; set; }
    public string AdminUsername { get; set; } = "sysadmin";
    public string AdminEmail { get; set; } = "sysadmin@dbptc.edu.et";
    public string AdminPassword { get; set; } = string.Empty;
    public string AdminFullName { get; set; } = "System Administrator";
    public string AdminFatherName { get; set; } = "DBPTC";
}
