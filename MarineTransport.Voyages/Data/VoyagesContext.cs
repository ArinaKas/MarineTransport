using Microsoft.EntityFrameworkCore;
using MarineTransport.Voyages.Models;

namespace MarineTransport.Voyages.Data;

public class VoyagesContext : DbContext
{
    public VoyagesContext(
        DbContextOptions<VoyagesContext> options)
        : base(options)
    {
    }

    public DbSet<MarineTransport.Voyages.Models.Route> Routes { get; set; }

    public DbSet<Trip> Trips { get; set; }

    public DbSet<TransportOperation> TransportOperations { get; set; }
}