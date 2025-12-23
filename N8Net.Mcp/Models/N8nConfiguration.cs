using System.ComponentModel.DataAnnotations;

namespace N8Net.Mcp.Models;

public class N8nConfiguration
{
    [Required(ErrorMessage = "N8n ServiceUrl is required")]
    [Url(ErrorMessage = "N8n ServiceUrl must be a valid URL")]
    public string ServiceUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "N8n ApiKey is required")]
    [MinLength(80, ErrorMessage = "N8n ApiKey must be at least 80 characters")]
    public string ApiKey { get; set; } = string.Empty;
}
