using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VehicleRental.Domain.Entities;

namespace VehicleRental.Infrastructure.Context.Configurations;

internal sealed class VehiclePhotoConfiguration : IEntityTypeConfiguration<VehiclePhoto>
{
    public void Configure(EntityTypeBuilder<VehiclePhoto> builder)
    {
        builder.ToTable("VehiclePhotos");
        builder.ConfigureBaseEntity();
        builder.Property(p => p.FileReference).HasMaxLength(VehiclePhoto.FileReferenceMaxLength).IsRequired();

        builder.HasOne(p => p.Vehicle)
            .WithMany(v => v.Photos)
            .HasForeignKey(p => p.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.VehicleId, p.SortOrder });
    }
}

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews", table => table.HasCheckConstraint(
            "CK_Reviews_Rating", $"\"Rating\" BETWEEN {Review.MinRating} AND {Review.MaxRating}"));
        builder.ConfigureBaseEntity();
        builder.Property(r => r.Type).AsText();
        builder.Property(r => r.Comment).HasMaxLength(Review.CommentMaxLength);

        builder.HasOne(r => r.Reservation)
            .WithMany()
            .HasForeignKey(r => r.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Vehicle)
            .WithMany()
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Author)
            .WithMany()
            .HasForeignKey(r => r.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.SubjectUser)
            .WithMany()
            .HasForeignKey(r => r.SubjectUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.ReservationId, r.Type }).IsUnique();
        builder.HasIndex(r => new { r.VehicleId, r.Type });
        builder.HasIndex(r => r.SubjectUserId);
    }
}

internal sealed class TermsAcceptanceConfiguration : IEntityTypeConfiguration<TermsAcceptance>
{
    public void Configure(EntityTypeBuilder<TermsAcceptance> builder)
    {
        builder.ToTable("TermsAcceptances");
        builder.ConfigureBaseEntity();
        builder.Property(t => t.TermsVersion).HasMaxLength(TermsAcceptance.VersionMaxLength).IsRequired();
        builder.Property(t => t.PrivacyVersion).HasMaxLength(TermsAcceptance.VersionMaxLength).IsRequired();
        builder.Property(t => t.IpAddress).HasMaxLength(TermsAcceptance.IpAddressMaxLength);
        builder.Property(t => t.UserAgent).HasMaxLength(TermsAcceptance.UserAgentMaxLength);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.UserId, t.AcceptedAt });
    }
}

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> builder)
    {
        builder.ToTable("UserTokens");
        builder.ConfigureBaseEntity();
        builder.Property(t => t.Purpose).AsText();
        builder.Property(t => t.CodeHash).HasMaxLength(UserToken.HashMaxLength).IsRequired();

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => new { t.UserId, t.Purpose });
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.ConfigureBaseEntity();
        builder.Property(t => t.TokenHash).HasMaxLength(RefreshToken.HashMaxLength).IsRequired();
        builder.Property(t => t.ReplacedByHash).HasMaxLength(RefreshToken.HashMaxLength);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.UserId);
    }
}

internal sealed class ReservationMessageConfiguration : IEntityTypeConfiguration<ReservationMessage>
{
    public void Configure(EntityTypeBuilder<ReservationMessage> builder)
    {
        builder.ToTable("ReservationMessages");
        builder.ConfigureBaseEntity();
        builder.Property(m => m.Body).HasMaxLength(ReservationMessage.BodyMaxLength).IsRequired();

        builder.HasOne(m => m.Reservation)
            .WithMany()
            .HasForeignKey(m => m.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.ReservationId, m.SentAt });
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.ConfigureBaseEntity();
        builder.Property(n => n.Title).HasMaxLength(Notification.TitleMaxLength).IsRequired();
        builder.Property(n => n.Body).HasMaxLength(Notification.BodyMaxLength).IsRequired();
        builder.Property(n => n.Link).HasMaxLength(Notification.LinkMaxLength);

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => new { n.UserId, n.ReadAt });
    }
}

internal sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.ToTable("Favorites");
        builder.ConfigureBaseEntity();

        builder.HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(f => f.Vehicle)
            .WithMany()
            .HasForeignKey(f => f.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(f => new { f.UserId, f.VehicleId }).IsUnique();
    }
}

internal sealed class ProviderMemberConfiguration : IEntityTypeConfiguration<ProviderMember>
{
    public void Configure(EntityTypeBuilder<ProviderMember> builder)
    {
        builder.ToTable("ProviderMembers");
        builder.ConfigureBaseEntity();

        builder.HasOne(m => m.Provider)
            .WithMany()
            .HasForeignKey(m => m.ProviderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Una persona administra como máximo una flota.
        builder.HasIndex(m => m.UserId).IsUnique();
        builder.HasIndex(m => m.ProviderId);
    }
}
