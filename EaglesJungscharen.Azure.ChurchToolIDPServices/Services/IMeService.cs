using System.Security.Claims;
using EaglesJungscharen.Azure.ChurchToolIDPServices.Models.Dtos;

namespace EaglesJungscharen.Azure.ChurchToolIDPServices.Services;

public interface IMeService
{
    Task<MeDto> GetMeDtoAsync(ClaimsPrincipal user, string userId);
}
