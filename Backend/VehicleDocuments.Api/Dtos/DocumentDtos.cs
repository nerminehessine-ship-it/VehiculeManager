using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Dtos;

public record DocumentRequest(TypeDocument Type, DateOnly DateExpiration);

public record DocumentResponse(
    int Id,
    int VehiculeId,
    string Type,
    DateOnly DateExpiration,
    int JoursRestants,
    string Statut);