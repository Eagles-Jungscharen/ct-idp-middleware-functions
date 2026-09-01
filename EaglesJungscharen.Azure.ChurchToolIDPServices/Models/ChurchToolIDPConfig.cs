namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Models;

public class ChurchToolIDPConfig
{
    public required string ChurchToolUrl { get; set; }
    public required string OidcAuthorityUrl { get; set; }
    public List<string>? AdminGroups { get; set; }
    public Dictionary<string, string>? GroupIdRoleMapping { get; set; }
}
