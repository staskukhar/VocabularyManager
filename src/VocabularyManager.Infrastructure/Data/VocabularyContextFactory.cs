using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VocabularyManager.Infrastructure.Data
{
    public class VocabularyContextFactory : IDesignTimeDbContextFactory<VocabularyContext>
    {
        public VocabularyContext CreateDbContext(string[] args)
        {
            string connectionString =
                Environment.GetEnvironmentVariable("VocabularyDbConnection")
                ?? "Host=localhost;Database=design-time";

            DbContextOptionsBuilder<VocabularyContext> optionsBuilder = new DbContextOptionsBuilder<VocabularyContext>();
            optionsBuilder.UseNpgsql(connectionString);
            return new VocabularyContext(optionsBuilder.Options);
        }
    }
}
