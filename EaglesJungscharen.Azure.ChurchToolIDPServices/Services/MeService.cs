using System.Security.Claims;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Models;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Models.Dtos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Services;

public class MeService(
    ChurchToolsClientFactory clientFactory,
    ILogger<MeService> logger,
    IOptions<ChurchToolIDPConfig> options) : IMeService
{
    private readonly ChurchToolsClientFactory _clientFactory = clientFactory;
    private readonly ILogger<MeService> _logger = logger;
    private readonly ChurchToolIDPConfig _config = options.Value;

    public async Task<MeDto> GetMeDtoAsync(ClaimsPrincipal user, string userId)
    {
        var claimFirstName = user.FindFirstValue("given_name");
        var claimLastName = user.FindFirstValue("family_name");
        _logger.LogInformation("User Claims: UserId={UserId}, FirstName={FirstName}, LastName={LastName}",
            userId, claimFirstName, claimLastName);

        var ctClient = _clientFactory.Create();
        var whoamiResponse = await ctClient.Whoami.GetAsWhoamiGetResponseAsync();
        var whoami = whoamiResponse?.Data;
        _logger.LogInformation("CHURCHTOOL WhoAmI: UserId={UserId}, DisplayName={DisplayName}",
            whoami?.Id, whoami != null ? whoami.FirstName + " " + whoami.LastName : "N/A");

        var whoamiFirstName = whoami?.FirstName;
        var whoamiLastName = whoami?.LastName;
        var firstName = !string.IsNullOrWhiteSpace(whoamiFirstName)
            ? whoamiFirstName
            : !string.IsNullOrWhiteSpace(claimFirstName)
                ? claimFirstName
                : userId;
        var lastName = !string.IsNullOrWhiteSpace(whoamiLastName)
            ? whoamiLastName
            : (claimLastName ?? string.Empty);
        var displayName = $"{firstName} {lastName}".Trim();
        var email = ExtractWhoamiEmail(whoami)
            ?? user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue("email")
            ?? user.FindFirstValue("preferred_username");

        var myGroups = await ctClient.Persons[whoami?.Id ?? 0].Groups.GetAsGroupsGetResponseAsync();
        var groups = myGroups?.Data
            ?.Where(g => !string.IsNullOrEmpty(g.Group?.DomainIdentifier))
            .Select(g => new GroupDto(g.Group!.DomainIdentifier!, g.Group.Title ?? string.Empty))
            .ToList() ?? [];

        groups.ForEach(g => _logger.LogInformation("CHURCHTOOL Group: Id={GroupId}, Name={GroupName}", g.Id, g.Title));

        var isAdmin = IsUserInAdminGroup(groups);
        var roles = FindAllRoles(groups);

        return new MeDto(userId, displayName, isAdmin, roles, groups, firstName, lastName, email, whoami?.Id);
    }

    private static string? ExtractWhoamiEmail(object? whoami)
    {
        if (whoami is null)
        {
            return null;
        }

        foreach (var propertyName in new[] { "Email", "EMail", "Mail" })
        {
            var value = whoami.GetType().GetProperty(propertyName)?.GetValue(whoami) as string;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private bool IsUserInAdminGroup(IEnumerable<GroupDto> groups)
    {
        if (_config.AdminGroups == null || _config.AdminGroups.Count == 0) {
            return false;
        }
        return groups.Any(g =>  _config.AdminGroups.Contains(g.Id));
    }
    private List<string> FindAllRoles(IEnumerable<GroupDto> groups)
    {
        if (_config.GroupIdRoleMapping == null || _config.GroupIdRoleMapping.Count == 0) {
            return [];
        }
        return [.. groups
            .Where(g => _config.GroupIdRoleMapping.ContainsKey(g.Id))
            .Select(g => _config.GroupIdRoleMapping[g.Id])];
    }
}
