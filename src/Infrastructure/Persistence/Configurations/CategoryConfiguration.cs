using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnionArchitecture.Domain.Entities;

namespace OnionArchitecture.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(150);

        // CORRECTION : l'index unique portait sur TOUTES les lignes, y compris
        // celles supprimees logiquement. Impossible de recreer une categorie
        // portant le nom d'une categorie effacee. Index unique PARTIEL :
        // la contrainte ne s'applique qu'aux lignes vivantes.
        builder.HasIndex(c => c.Name)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");
    }
}
