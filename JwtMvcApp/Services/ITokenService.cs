using JwtMvcApp.Models;

namespace JwtMvcApp.Services;

public interface ITokenService
{
    
    string CreateToken(User user);
}
