using Microsoft.EntityFrameworkCore;
using MarineTransport.ReferenceData.Models;

namespace MarineTransport.ReferenceData.Data;

public class ReferenceDataContext : DbContext
{
    public ReferenceDataContext(
        DbContextOptions<ReferenceDataContext> options)
        : base(options)
    {
    }

    public DbSet<Ship> Ships { get; set; }

    public DbSet<Port> Ports { get; set; }

    public DbSet<CrewMember> CrewMembers { get; set; }
}