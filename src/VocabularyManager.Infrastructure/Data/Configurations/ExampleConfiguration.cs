using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabularyManager.Core.Entities;

namespace VocabularyManager.Infrastructure.Data.Configurations
{
    public class ExampleConfiguration : IEntityTypeConfiguration<Example>
    {
        public void Configure(EntityTypeBuilder<Example> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Id)
                .HasIdentityOptions(startValue: 1);

            builder.Property(e => e.Sentence)
                .IsRequired()
                .HasMaxLength(2000);

            builder.HasOne(e => e.Meaning)
                .WithMany(m => m.Examples)
                .HasForeignKey(e => e.MeaningId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
