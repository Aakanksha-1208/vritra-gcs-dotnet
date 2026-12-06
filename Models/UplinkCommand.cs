using System.ComponentModel.DataAnnotations;

namespace VritraGcsWeb.Models;

public class UplinkCommand
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Select a telecommand code.")]
    [StringLength(40)]
    public string CommandCode { get; set; } = "CMD_TX_ON";

    [StringLength(80)]
    public string? Argument { get; set; }

    [Required]
    [StringLength(64)]
    public string OperatorName { get; set; } = "operator";

    [StringLength(32)]
    public string Status { get; set; } = "QUEUED";

    public DateTime SentUtc { get; set; } = DateTime.UtcNow;
}
