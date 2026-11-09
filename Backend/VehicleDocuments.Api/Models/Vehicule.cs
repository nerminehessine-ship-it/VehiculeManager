namespace VehicleDocuments.Api.Models;

public class Vehicule
{
    public int Id { get; set; }
    public string Marque { get; set; } = string.Empty;
    public string Modele { get; set; } = string.Empty;
    public string Matricule { get; set; } = string.Empty;

    public int UtilisateurId { get; set; }
    public Utilisateur? Utilisateur { get; set; }

    public List<Document> Documents { get; set; } = new();
}