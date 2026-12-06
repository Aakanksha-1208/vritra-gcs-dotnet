using System.ComponentModel.DataAnnotations;

namespace VritraGcsWeb.Models;

public class AlarmEvent
{
    public int Id { get; set; }
    public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;

    [Required]
    [StringLength(32)]
    public string ParameterName { get; set; } = string.Empty;

    [Required]
    [StringLength(24)]
    public string Severity { get; set; } = "WARNING";

    public double MeasuredValue { get; set; }

    [StringLength(160)]
    public string Message { get; set; } = string.Empty;
}
