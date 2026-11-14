using Microsoft.EntityFrameworkCore;
using VehicleDocuments.Api.Data;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Services;

public class RappelService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RappelService> _logger;

    public RappelService(IServiceScopeFactory scopeFactory, ILogger<RappelService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Une vérification au démarrage, puis toutes les heures.
        // Chaque document ne reçoit qu'un email par palier (30, 7 et 1 jours).
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            do
            {
                try
                {
                    await VerifierAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Erreur pendant la vérification des rappels.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // arrêt normal du serveur
        }
    }

    private async Task VerifierAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var documents = await db.Documents
            .Include(d => d.Vehicule).ThenInclude(v => v!.Utilisateur)
            .Where(d => d.DernierRappel == null || d.DernierRappel > 1)
            .ToListAsync(ct);

        foreach (var d in documents)
        {
            var jours = d.JoursRestants();
            var palier = PalierPour(jours);

            if (palier is null) continue;                                         // trop tôt ou déjà expiré
            if (d.DernierRappel is not null && palier >= d.DernierRappel) continue; // palier déjà envoyé

            var vehicule = d.Vehicule!;
            var utilisateur = vehicule.Utilisateur!;

            var quand = jours switch
            {
                0 => "aujourd'hui",
                1 => "demain",
                _ => $"dans {jours} jours"
            };
            var nomDoc = Libelle(d.Type);

            var sujet = $"Rappel : {nomDoc} de votre {vehicule.Marque} {vehicule.Modele} expire {quand}";
            var corps =
                $"Bonjour {utilisateur.Nom},\n\n" +
                $"Votre document « {nomDoc} » pour le véhicule {vehicule.Marque} {vehicule.Modele} ({vehicule.Matricule}) " +
                $"expire {quand}, le {d.DateExpiration:dd/MM/yyyy}.\n\n" +
                "Pensez à le renouveler à temps.\n\n" +
                "Vehicle Documents Manager";

            try
            {
                await email.EnvoyerAsync(utilisateur.Email, sujet, corps, ct);
                d.DernierRappel = palier;
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("Rappel ({Palier} j) envoyé à {Email} pour le document {Id}.",
                    palier, utilisateur.Email, d.Id);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Échec de l'envoi du rappel pour le document {Id}.", d.Id);
            }
        }
    }

    private static int? PalierPour(int jours) => jours switch
    {
        < 0 => null,
        <= 1 => 1,
        <= 7 => 7,
        <= 30 => 30,
        _ => null
    };

    private static string Libelle(TypeDocument type) => type switch
    {
        TypeDocument.VisiteTechnique => "Visite technique",
        TypeDocument.CarteGrise => "Carte grise",
        _ => type.ToString()
    };
}