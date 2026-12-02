using FlowOps.Domain.Entities;
using FlowOps.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlowOps.Infrastructure.Persistence;

public class FlowOpsDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public FlowOpsDbContext(
        DbContextOptions<FlowOpsDbContext> options)
        : base(options)
    {
    }

    public DbSet<WorkItem> WorkItems => Set<WorkItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(x => x.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.CreatedAt)
                .IsRequired();
        });

        modelBuilder.Entity<WorkItem>(entity =>
        {
            entity.ToTable("WorkItems");

            entity.HasKey(x => x.Id);

            entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);

            entity.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

            entity.Property(x => x.Description)
            .HasMaxLength(2000);

            entity.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

            entity.Property(x => x.Priority)
            .HasConversion<int>()
            .IsRequired();

            entity.Property(x => x.CreatedAt)
            .IsRequired();

            entity.Property(x => x.UpdatedAt)
            .IsRequired(false);
        });
    }
}
