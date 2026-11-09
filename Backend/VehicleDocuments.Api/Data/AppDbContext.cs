using Microsoft.EntityFrameworkCore;
using VehicleDocuments.Api.Models;

namespace VehicleDocuments.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Vehicule> Vehicules => Set<Vehicule>();
    public DbSet<Document> Documents => Set<Document>();
}