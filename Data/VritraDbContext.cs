using Microsoft.EntityFrameworkCore;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Data;

public class VritraDbContext : DbContext
{
    public VritraDbContext(DbContextOptions<VritraDbContext> options) : base(options) { }

    public DbSet<TelemetryPacket> TelemetryPackets => Set<TelemetryPacket>();
    public DbSet<UplinkCommand> UplinkCommands => Set<UplinkCommand>();
    public DbSet<AlarmEvent> AlarmEvents => Set<AlarmEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TelemetryPacket>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Pkt);
            entity.Property(e => e.TeamId).IsRequired().HasMaxLength(64);
        });

        modelBuilder.Entity<UplinkCommand>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CommandCode).IsRequired().HasMaxLength(40);
        });

        modelBuilder.Entity<AlarmEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ParameterName).IsRequired().HasMaxLength(32);
        });
    }
}
