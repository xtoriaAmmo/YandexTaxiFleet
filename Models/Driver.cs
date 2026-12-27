namespace TaxiFleet.Models;

public class Driver
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
    public bool PassportPhotoCheck { get; set; }
    public bool SnilsCheck { get; set; }
    public bool DriverLicensePhotoCheck { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}