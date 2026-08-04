using Microsoft.EntityFrameworkCore;

namespace OmniWeigh.Sdk
{
    /// <summary>
    /// Implemented by modules that need to inject custom entities and DbSets into the OmniWeigh core database.
    /// </summary>
    public interface IModuleDbContext
    {
        /// <summary>
        /// Hook to configure additional entities when the Core's DbContext OnModelCreating is executed.
        /// </summary>
        /// <param name="modelBuilder">The EF Core ModelBuilder instance.</param>
        void OnModelCreating(ModelBuilder modelBuilder);
    }
}
