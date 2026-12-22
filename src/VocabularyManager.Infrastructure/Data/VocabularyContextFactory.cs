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
                ?? throw new InvalidOperationException(
                    "Set the VocabularyDbConnection environment variable before running EF migrations.");

            DbContextOptionsBuilder<VocabularyContext> optionsBuilder = new DbContextOptionsBuilder<VocabularyContext>();
            optionsBuilder.UseNpgsql(connectionString);
            return new VocabularyContext(optionsBuilder.Options);
        }
    }
}
