namespace VehicleDocuments.Api.Dtos;

public record RegisterRequest(string Nom, string Email, string MotDePasse);
public record LoginRequest(string Email, string MotDePasse);
public record ProfilRequest(string Nom, string Email);
public record MotDePasseRequest(string AncienMotDePasse, string NouveauMotDePasse);