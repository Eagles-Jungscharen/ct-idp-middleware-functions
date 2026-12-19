namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Models.Dtos;

public record MeDto(
    string UserId,
    string DisplayName,
    bool IsAdmin,
    List<string> Roles,
    ICollection<GroupDto> Groups,
    string FirstName,
    string LastName,
    string? EMail,
    int? ChurchToolsPersonId);
