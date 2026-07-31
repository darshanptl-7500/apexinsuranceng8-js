using System.Data.Entity;
using Apex.Repositories.Entities;

namespace Apex.Repositories
{
    public class ApexDbContext : DbContext
    {
        public ApexDbContext()
            : base("name=ApexDb")
        {
            // TODO(2017): disable initializer in prod - migrations are manual
            Database.SetInitializer<ApexDbContext>(null);
        }

        public ApexDbContext(string connectionString)
            : base(connectionString)
        {
            Database.SetInitializer<ApexDbContext>(null);
        }

        public virtual DbSet<User> Users { get; set; }
        public virtual DbSet<Role> Roles { get; set; }
        public virtual DbSet<Permission> Permissions { get; set; }
        public virtual DbSet<Customer> Customers { get; set; }
        public virtual DbSet<Broker> Brokers { get; set; }
        public virtual DbSet<Policy> Policies { get; set; }
        public virtual DbSet<PolicyVersion> PolicyVersions { get; set; }
        public virtual DbSet<Claim> Claims { get; set; }
        public virtual DbSet<ClaimPayment> ClaimPayments { get; set; }
        public virtual DbSet<Product> Products { get; set; }
        public virtual DbSet<Coverage> Coverages { get; set; }
        public virtual DbSet<Risk> Risks { get; set; }
        public virtual DbSet<Premium> Premiums { get; set; }
        public virtual DbSet<Invoice> Invoices { get; set; }
        public virtual DbSet<Payment> Payments { get; set; }
        public virtual DbSet<Document> Documents { get; set; }
        public virtual DbSet<WorkflowTask> WorkflowTasks { get; set; }
        public virtual DbSet<AuditLog> AuditLogs { get; set; }
        public virtual DbSet<Notification> Notifications { get; set; }
        public virtual DbSet<ReferenceData> ReferenceData { get; set; }
        public virtual DbSet<FeatureFlag> FeatureFlags { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Soft delete filter - inconsistent application across repos (FIXME)
            modelBuilder.Entity<User>().Ignore(u => u.Roles);
            modelBuilder.Entity<Role>().Ignore(r => r.Users);
            modelBuilder.Entity<Role>().Ignore(r => r.Permissions);

            modelBuilder.Entity<Customer>().HasOptional(c => c.Broker).WithMany(b => b.Customers).HasForeignKey(c => c.BrokerId);
            modelBuilder.Entity<Policy>().HasRequired(p => p.Customer).WithMany(c => c.Policies).HasForeignKey(p => p.CustomerId);
            modelBuilder.Entity<Policy>().HasOptional(p => p.Broker).WithMany(b => b.Policies).HasForeignKey(p => p.BrokerId);
            modelBuilder.Entity<Claim>().HasRequired(c => c.Policy).WithMany(p => p.Claims).HasForeignKey(c => c.PolicyId);

            modelBuilder.Entity<Policy>().Property(p => p.TotalPremium).HasPrecision(18, 2);
            modelBuilder.Entity<Claim>().Property(c => c.ReserveAmount).HasPrecision(18, 2);
            modelBuilder.Entity<Claim>().Property(c => c.PaidAmount).HasPrecision(18, 2);
        }

        public override int SaveChanges()
        {
            // Audit hook stub - real implementation in Business layer (maybe)
            return base.SaveChanges();
        }
    }
}
