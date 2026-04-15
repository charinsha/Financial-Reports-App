using FinancialReportsApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FinancialReportsApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Category> Categories { get; set; }
        public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();
        public DbSet<Expense> Expenses => Set<Expense>();
        protected override void OnModelCreating(ModelBuilder modelBuilder) 
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Expense>().Property(t => t.Amount).HasPrecision(18, 2);
        }
    }
}
