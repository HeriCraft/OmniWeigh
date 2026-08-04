using Microsoft.EntityFrameworkCore;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Core.Data
{
    public class OmniDbContext : DbContext
    {
        public DbSet<Company> Companies { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<WeighingSession> WeighingSessions { get; set; }
        public DbSet<WeighingHistory> WeighingHistories { get; set; }
        public DbSet<SequenceTracker> SequenceTrackers { get; set; }
        public DbSet<AppSetting> AppSettings { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<UserPermission> UserPermissions { get; set; }
        public DbSet<ModuleState> ModuleStates { get; set; }
        public DbSet<InstalledModule> InstalledModules { get; set; }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // On isole la base de données dans le dossier LocalApplicationData de la machine
            string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string omniWeighFolderPath = Path.Combine(appDataFolder, "OmniWeigh");

            // Crée le dossier s'il n'existe pas encore sur le PC du client
            Directory.CreateDirectory(omniWeighFolderPath);

            string databasePath = Path.Combine(omniWeighFolderPath, "omniweigh.db");

            // Trace the actual DB file used so it's easy to debug mismatches with external tools
            System.Diagnostics.Debug.WriteLine($"OmniDbContext: using database at {databasePath}");

            // Connexion native à SQLite
            optionsBuilder.UseSqlite($"Data Source={databasePath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration de WeighingHistory
            modelBuilder.Entity<WeighingHistory>(entity =>
            {
                entity.ToTable("WeighingHistory");
                
                entity.HasOne(w => w.Product)
                      .WithMany(p => p.WeighingHistories)
                      .HasForeignKey(w => w.ProductId)
                      .OnDelete(DeleteBehavior.Restrict); // Empêche de supprimer un produit s'il a des pesées associées
                      
                entity.HasOne(w => w.Session)
                      .WithMany(s => s.HistoryRecords)
                      .HasForeignKey(w => w.SessionId)
                      .OnDelete(DeleteBehavior.Cascade);
                      
                entity.HasOne(w => w.User)
                      .WithMany()
                      .HasForeignKey(w => w.UserId)
                      .OnDelete(DeleteBehavior.SetNull); // Garder l'historique si l'utilisateur est supprimé
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Username).IsUnique();
                entity.Property(u => u.Username).IsRequired().HasMaxLength(50);
                
                entity.HasData(new User
                {
                    Id = 1,
                    Username = "SIMEX",
                    PasswordHash = "cG0ObkAG7gyLOVMxlcuxS27sWku7N3p7yf3cvwmHoxc=",
                    Salt = "yldRmqUR/Idb+jiBZ4CIWg==",
                    Role = UserRole.SUPER_ADMIN,
                    IsSuspended = false,
                    MustChangePassword = false,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)
                });
            });

            modelBuilder.Entity<Permission>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();
                entity.Property(p => p.Code).IsRequired().HasMaxLength(50);
            });

            modelBuilder.Entity<UserPermission>(entity =>
            {
                entity.HasKey(up => new { up.UserId, up.PermissionId });
                entity.HasOne(up => up.User)
                      .WithMany(u => u.UserPermissions)
                      .HasForeignKey(up => up.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(up => up.Permission)
                      .WithMany(p => p.UserPermissions)
                      .HasForeignKey(up => up.PermissionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configuration de Document
            modelBuilder.Entity<Document>()
                .HasOne(d => d.Client)
                .WithMany(c => c.Documents)
                .HasForeignKey(d => d.ClientId)
                .OnDelete(DeleteBehavior.Restrict); // Empêche de supprimer un client s'il a des documents associés

            // Configuration de SequenceTracker
            modelBuilder.Entity<SequenceTracker>(entity =>
            {
                entity.HasIndex(e => e.EntityType).IsUnique();
            });

            modelBuilder.Entity<Vehicle>(entity =>
            {
                entity.HasKey(v => v.Id);
                entity.Property(v => v.Registration).IsRequired();
                entity.Property(v => v.Type).IsRequired();
            });

            // Configuration de Product
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => p.ReferenceCode);
                entity.HasIndex(p => p.Name);
            });

            // Configuration de InstalledModule
            modelBuilder.Entity<InstalledModule>(entity =>
            {
                entity.HasIndex(im => im.ModuleKey).IsUnique();
                entity.Property(im => im.ModuleKey).IsRequired().HasMaxLength(100);
            });
        }
    }
}
