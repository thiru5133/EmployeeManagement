using EmployeeManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Employee> Employees { get; set; } = null!;
        public DbSet<EmployeeDetails> EmployeeDetails { get; set; } = null!;
        public DbSet<Department> Departments { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ── Employee → Department (1-to-many) ───────────────────────────────
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.DepartmentEntity)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            // ── Employee → EmployeeDetails (1-to-1, shared PK) ─────────────────
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Details)
                .WithOne(d => d.Employee)
                .HasForeignKey<EmployeeDetails>(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── Phase 3 (Task 16): Unique indexes ──────────────────────────────
            // Filtered unique index allows re-using an email after soft deletion.
            modelBuilder.Entity<Employee>()
                .HasIndex(e => e.Email)
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // ── Phase 3 (Task 19): Global query filters for soft delete ────────
            modelBuilder.Entity<Employee>()
                .HasQueryFilter(e => !e.IsDeleted);

            // Matching filter avoids EF Core warning EF10622 on required 1-to-1 dependent
            modelBuilder.Entity<EmployeeDetails>()
                .HasQueryFilter(d => !d.Employee.IsDeleted);

            // ── Phase 3 (Task 18): Optimistic concurrency token ────────────────
            modelBuilder.Entity<Employee>()
                .Property(e => e.RowVersion)
                .IsRowVersion();

            // Seed initial departments
            modelBuilder.Entity<Department>().HasData(
                new Department { Id = 1, Name = "Engineering", Description = "Software and Platform Engineering" },
                new Department { Id = 2, Name = "Human Resources", Description = "People Operations and Recruitment" },
                new Department { Id = 3, Name = "Finance", Description = "Financial Planning and Accounting" }
            );
        }
    }
}
