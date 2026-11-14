namespace VehicleDocuments.Api.Models;

public class Document
{
    public int Id { get; set; }
    public TypeDocument Type { get; set; }
    public DateOnly DateExpiration { get; set; }

    // Dernier palier de rappel envoyé (30, 7 ou 1 jours avant). null = aucun rappel envoyé.
    public int? DernierRappel { get; set; }

    public int VehiculeId { get; set; }
    public Vehicule? Vehicule { get; set; }

    public int JoursRestants() =>
        DateExpiration.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;

    public string GetStatut()
    {
        var jours = JoursRestants();
        if (jours < 0) return "Expiré";
        if (jours <= 30) return "Bientôt expiré";
        return "Valide";
    }
}