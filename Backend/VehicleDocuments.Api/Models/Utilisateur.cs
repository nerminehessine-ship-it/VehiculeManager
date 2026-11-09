namespace VehicleDocuments.Api.Models;

public class Utilisateur
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MotDePasseHash { get; set; } = string.Empty;

    public List<Vehicule> Vehicules { get; set; } = new();
}