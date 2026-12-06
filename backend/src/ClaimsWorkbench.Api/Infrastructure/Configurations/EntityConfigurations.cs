using ClaimsWorkbench.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsWorkbench.Api.Infrastructure.Configurations;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        // text[] of market codes; lets "adjuster covers market X" translate to an array contains.
        b.PrimitiveCollection(u => u.Markets).ElementType().HasConversion<string>();
    }
}

internal sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> b)
    {
        b.ToTable("Policies");
        b.HasIndex(p => p.PolicyNumber).IsUnique();
        b.Property(p => p.PolicyNumber).HasMaxLength(40).IsRequired();
        b.Property(p => p.HolderName).HasMaxLength(200).IsRequired();
        b.Property(p => p.Product).HasMaxLength(100).IsRequired();
        b.Property(p => p.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
    }
}

internal sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> b)
    {
        b.ToTable("Claims");
        b.HasIndex(c => c.ClaimNumber).IsUnique();
        b.HasIndex(c => new { c.AssignedAdjusterId, c.Status });   // caseload query
        b.HasIndex(c => c.SlaDueDate);                              // default sort

        b.Property(c => c.ClaimNumber).HasMaxLength(40).IsRequired();
        b.Property(c => c.ClaimantName).HasMaxLength(200).IsRequired();
        b.Property(c => c.ClaimantEmail).HasMaxLength(254);
        b.Property(c => c.ClaimantPhone).HasMaxLength(40);
        b.Property(c => c.LossLocation).HasMaxLength(300).IsRequired();
        b.Property(c => c.LossDescription).HasMaxLength(4000).IsRequired();
        b.Property(c => c.VehicleRegistration).HasMaxLength(20);
        b.Property(c => c.PropertyAddress).HasMaxLength(300);
        b.Property(c => c.Currency).HasMaxLength(3).IsFixedLength().IsRequired();

        // Optimistic concurrency on PostgreSQL's xmin system column (CLAUDE.md §6).
        b.Property(c => c.Version).IsRowVersion();

        b.HasOne(c => c.Policy).WithMany().HasForeignKey(c => c.PolicyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(c => c.AssignedAdjuster).WithMany().HasForeignKey(c => c.AssignedAdjusterId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(c => c.Activities).WithOne().HasForeignKey(a => a.ClaimId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(c => c.Documents).WithOne().HasForeignKey(d => d.ClaimId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(c => c.Messages).WithOne().HasForeignKey(m => m.ClaimId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClaimActivityConfiguration : IEntityTypeConfiguration<ClaimActivity>
{
    public void Configure(EntityTypeBuilder<ClaimActivity> b)
    {
        b.ToTable("ClaimActivities");
        b.HasIndex(a => new { a.ClaimId, a.CreatedAt });
        b.Property(a => a.Summary).HasMaxLength(500).IsRequired();
        b.Property(a => a.DataJson).HasColumnName("Data").HasColumnType("jsonb").IsRequired();
        b.HasOne(a => a.CreatedBy).WithMany().HasForeignKey(a => a.CreatedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClaimDocumentConfiguration : IEntityTypeConfiguration<ClaimDocument>
{
    public void Configure(EntityTypeBuilder<ClaimDocument> b)
    {
        b.ToTable("ClaimDocuments");
        b.HasIndex(d => d.ClaimId);
        b.HasIndex(d => d.StoredName).IsUnique();
        b.Property(d => d.FileName).HasMaxLength(255).IsRequired();
        b.Property(d => d.StoredName).HasMaxLength(64).IsRequired();
        b.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
        b.HasOne(d => d.UploadedBy).WithMany().HasForeignKey(d => d.UploadedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RepairerConfiguration : IEntityTypeConfiguration<Repairer>
{
    public void Configure(EntityTypeBuilder<Repairer> b)
    {
        b.ToTable("Repairers");
        b.HasIndex(r => r.Market);
        b.Property(r => r.Name).HasMaxLength(200).IsRequired();
        b.Property(r => r.Email).HasMaxLength(254).IsRequired();
        b.Property(r => r.Phone).HasMaxLength(40).IsRequired();
    }
}

internal sealed class RepairerMessageConfiguration : IEntityTypeConfiguration<RepairerMessage>
{
    public void Configure(EntityTypeBuilder<RepairerMessage> b)
    {
        b.ToTable("RepairerMessages");
        b.HasIndex(m => new { m.ClaimId, m.SentAt });
        b.Property(m => m.Body).HasMaxLength(4000).IsRequired();
        b.HasOne(m => m.Repairer).WithMany().HasForeignKey(m => m.RepairerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.SentBy).WithMany().HasForeignKey(m => m.SentById).OnDelete(DeleteBehavior.Restrict);
    }
}
