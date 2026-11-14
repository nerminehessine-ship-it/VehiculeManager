namespace VehicleDocuments.Api.Dtos;

public record VehiculeRequest(string Marque, string Modele, string Matricule);
public record VehiculeResponse(int Id, string Marque, string Modele, string Matricule);