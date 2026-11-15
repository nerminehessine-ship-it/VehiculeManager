using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Dtos;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<Utilisateur> _hasher = new();

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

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

        return Ok(new { user.Id, user.Nom, user.Email, token = CreerToken(user) });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        id = User.FindFirst("sub")?.Value,
        email = User.FindFirst("email")?.Value,
        nom = User.FindFirst("name")?.Value
    });
        [Authorize]
    [HttpPut("profil")]
    public async Task<IActionResult> ModifierProfil(ProfilRequest request)
    {
        var user = await UtilisateurCourant();
        if (user is null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Nom) || !request.Email.Contains('@'))
            return BadRequest("Nom et email valide obligatoires.");

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Utilisateurs.AnyAsync(u => u.Email == email && u.Id != user.Id))
            return Conflict("Cet email est déjà utilisé.");

        user.Nom = request.Nom.Trim();
        user.Email = email;
        await _db.SaveChangesAsync();

        // Nouveau token : l'ancien contient encore l'ancien nom et l'ancien email
        return Ok(new { user.Id, user.Nom, user.Email, token = CreerToken(user) });
    }

    [Authorize]
    [HttpPut("mot-de-passe")]
    public async Task<IActionResult> ChangerMotDePasse(MotDePasseRequest request)
    {
        var user = await UtilisateurCourant();
        if (user is null) return Unauthorized();

        if (request.NouveauMotDePasse.Length < 8)
            return BadRequest("Le nouveau mot de passe doit contenir au moins 8 caractères.");

        var result = _hasher.VerifyHashedPassword(user, user.MotDePasseHash, request.AncienMotDePasse);
        if (result == PasswordVerificationResult.Failed)
            return BadRequest("Ancien mot de passe incorrect.");

        user.MotDePasseHash = _hasher.HashPassword(user, request.NouveauMotDePasse);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private async Task<Utilisateur?> UtilisateurCourant()
    {
        var sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out var id) ? await _db.Utilisateurs.FindAsync(id) : null;
    }
    private string CreerToken(Utilisateur user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["email"] = user.Email,
                ["name"] = user.Nom
            },
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddHours(2),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
