using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Dtos;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Controllers;

[Authorize]
[ApiController]
[Route("api")]
public class DocumentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DocumentsController(AppDbContext db) => _db = db;

    private int UserId => int.Parse(User.FindFirst("sub")!.Value);

    private static DocumentResponse ToResponse(Document d) =>
        new(d.Id, d.VehiculeId, d.Type.ToString(), d.DateExpiration, d.JoursRestants(), d.GetStatut());

    // Tous les documents de l'utilisateur, les plus urgents en premier
    [HttpGet("documents")]
    public async Task<IActionResult> GetAll()
    {
        var uid = UserId;
        var docs = await _db.Documents
            .Where(d => d.Vehicule!.UtilisateurId == uid)
            .ToListAsync();
        return Ok(docs.OrderBy(d => d.DateExpiration).Select(ToResponse));
    }

    [HttpGet("vehicules/{vehiculeId:int}/documents")]
    public async Task<IActionResult> GetByVehicule(int vehiculeId)
    {
        var uid = UserId;
        if (!await _db.Vehicules.AnyAsync(v => v.Id == vehiculeId && v.UtilisateurId == uid))
            return NotFound();

        var docs = await _db.Documents.Where(d => d.VehiculeId == vehiculeId).ToListAsync();
        return Ok(docs.OrderBy(d => d.DateExpiration).Select(ToResponse));
    }

    [HttpGet("documents/{id:int}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var uid = UserId;
        var d = await _db.Documents
            .FirstOrDefaultAsync(x => x.Id == id && x.Vehicule!.UtilisateurId == uid);
        return d is null ? NotFound() : Ok(ToResponse(d));
    }

    [HttpPost("vehicules/{vehiculeId:int}/documents")]
    public async Task<IActionResult> Create(int vehiculeId, DocumentRequest request)
    {
        if (!Enum.IsDefined(request.Type))
            return BadRequest("Type de document invalide.");

        var uid = UserId;
        if (!await _db.Vehicules.AnyAsync(v => v.Id == vehiculeId && v.UtilisateurId == uid))
            return NotFound();

        if (await _db.Documents.AnyAsync(d => d.VehiculeId == vehiculeId && d.Type == request.Type))
            return Conflict("Ce véhicule a déjà un document de ce type. Modifiez-le au lieu d'en créer un autre.");

        var d = new Document
        {
            VehiculeId = vehiculeId,
            Type = request.Type,
            DateExpiration = request.DateExpiration
        };

        _db.Documents.Add(d);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOne), new { id = d.Id }, ToResponse(d));
    }


    [HttpPut("documents/{id:int}")]
    public async Task<IActionResult> Update(int id, DocumentRequest request)
    {
        if (!Enum.IsDefined(request.Type))
            return BadRequest("Type de document invalide.");

        var uid = UserId;

        var d = await _db.Documents
            .FirstOrDefaultAsync(x =>
                x.Id == id && x.Vehicule!.UtilisateurId == uid);

        if (d is null)
            return NotFound();

        if (await _db.Documents.AnyAsync(x =>
            x.VehiculeId == d.VehiculeId &&
            x.Type == request.Type &&
            x.Id != id))
        {
            return Conflict("Ce véhicule a déjà un document de ce type.");
        }

        d.Type = request.Type;
        d.DateExpiration = request.DateExpiration;

        // Réinitialiser le rappel après modification
        d.DernierRappel = null;

        await _db.SaveChangesAsync();

        return Ok(ToResponse(d));
    }


    [HttpDelete("documents/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var uid = UserId;

        var d = await _db.Documents
            .FirstOrDefaultAsync(x =>
                x.Id == id && x.Vehicule!.UtilisateurId == uid);

        if (d is null)
            return NotFound();

        _db.Documents.Remove(d);

        await _db.SaveChangesAsync();

        return NoContent();
    }

}