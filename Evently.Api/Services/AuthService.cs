using Evently.Api.Data;
using Evently.Api.Data.Entities;
using Evently.Api.Models.Requests;
using Evently.Api.Models.Responses;
using Evently.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Evently.Api.Services;

public class AuthService(AppDbContext db, TokenService tokenService)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(u => u.Email == request.Email, ct))
            throw new BasicException("Email already in use.", StatusCodes.Status409Conflict);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            Role = UserRole.User
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return new AuthResponse(user.Id, user.Email, tokenService.GenerateToken(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email, ct)
                   ?? throw new BasicException("Invalid credentials.", StatusCodes.Status401Unauthorized);

        if (!PasswordHasher.Verify(request.Password, user.PasswordHash))
            throw new BasicException("Invalid credentials.", StatusCodes.Status401Unauthorized);

        return new AuthResponse(user.Id, user.Email, tokenService.GenerateToken(user));
    }
}