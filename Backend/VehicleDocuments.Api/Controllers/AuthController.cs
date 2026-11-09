using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Dtos;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<Utilisateur> _hasher = new();

    public AuthController(AppDbContext db) => _db = db;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Nom) ||
            !request.Email.Contains('@') ||
            request.MotDePasse.Length < 8)
        {
            return BadRequest("Nom, email valide et mot de passe (8 caractères minimum) obligatoires.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Utilisateurs.AnyAsync(u => u.Email == email))
            return Conflict("Cet email est déjà utilisé.");

        var user = new Utilisateur { Nom = request.Nom.Trim(), Email = email };
        user.MotDePasseHash = _hasher.HashPassword(user, request.MotDePasse);

        _db.Utilisateurs.Add(user);
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { user.Id, user.Nom, user.Email });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
            return Unauthorized("Email ou mot de passe incorrect.");

        var result = _hasher.VerifyHashedPassword(user, user.MotDePasseHash, request.MotDePasse);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("Email ou mot de passe incorrect.");

        return Ok(new { user.Id, user.Nom, user.Email, message = "Connexion réussie" });
    }
}