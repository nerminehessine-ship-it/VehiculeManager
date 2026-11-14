using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Dtos;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/vehicules")]
public class VehiculesController : ControllerBase
{
    private readonly AppDbContext _db;

    public VehiculesController(AppDbContext db) => _db = db;

    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    private static VehiculeResponse ToResponse(Vehicule v) =>
        new(v.Id, v.Marque, v.Modele, v.Matricule);

    private static bool EstValide(VehiculeRequest r) =>
        !string.IsNullOrWhiteSpace(r.Marque) &&
        !string.IsNullOrWhiteSpace(r.Modele) &&
        !string.IsNullOrWhiteSpace(r.Matricule);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var uid = UserId;
        var vehicules = await _db.Vehicules
            .Where(v => v.UtilisateurId == uid)
            .OrderBy(v => v.Id)
            .ToListAsync();
        return Ok(vehicules.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var uid = UserId;
        var v = await _db.Vehicules.FirstOrDefaultAsync(x => x.Id == id && x.UtilisateurId == uid);
        return v is null ? NotFound() : Ok(ToResponse(v));
    }

    [HttpPost]
    public async Task<IActionResult> Create(VehiculeRequest request)
    {
        if (!EstValide(request))
            return BadRequest("Marque, modèle et matricule sont obligatoires.");

        var uid = UserId;
        var matricule = request.Matricule.Trim();

        if (await _db.Vehicules.AnyAsync(v => v.UtilisateurId == uid && v.Matricule == matricule))
            return Conflict("Ce matricule existe déjà dans vos véhicules.");

        var v = new Vehicule
        {
            Marque = request.Marque.Trim(),
            Modele = request.Modele.Trim(),
            Matricule = matricule,
            UtilisateurId = uid
        };

        _db.Vehicules.Add(v);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOne), new { id = v.Id }, ToResponse(v));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, VehiculeRequest request)
    {
        if (!EstValide(request))
            return BadRequest("Marque, modèle et matricule sont obligatoires.");

        var uid = UserId;
        var v = await _db.Vehicules.FirstOrDefaultAsync(x => x.Id == id && x.UtilisateurId == uid);
        if (v is null) return NotFound();

        var matricule = request.Matricule.Trim();
        if (await _db.Vehicules.AnyAsync(x => x.UtilisateurId == uid && x.Matricule == matricule && x.Id != id))
            return Conflict("Ce matricule existe déjà dans vos véhicules.");

        v.Marque = request.Marque.Trim();
        v.Modele = request.Modele.Trim();
        v.Matricule = matricule;
        await _db.SaveChangesAsync();

        return Ok(ToResponse(v));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = UserId;
        var v = await _db.Vehicules.FirstOrDefaultAsync(x => x.Id == id && x.UtilisateurId == uid);
        if (v is null) return NotFound();

        _db.Vehicules.Remove(v);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}