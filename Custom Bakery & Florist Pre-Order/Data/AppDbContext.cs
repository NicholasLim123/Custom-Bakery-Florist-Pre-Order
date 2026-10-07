using Custom_Bakery___Florist_Pre_Order.Models;
using Microsoft.EntityFrameworkCore;

namespace Custom_Bakery___Florist_Pre_Order.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<PreOrder> PreOrders { get; set; }
        public DbSet<PreOrderItem> PreOrderItems { get; set; }
        public DbSet<PreOrderItemOption> PreOrderItemOptions { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductCategory> ProductCategories { get; set; }
        public DbSet<ProductOption> ProductOptions { get; set; }
        public DbSet<ProductOptionGroup> ProductOptionGroups { get; set; }
        public DbSet<SlotCapacityOverride> SlotCapacityOverrides { get; set; }
        public DbSet<TimeSlot> TimeSlots { get; set; }
        public DbSet<EmailLog> EmailLogs { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public async Task<bool> HandleSaveChangesAsync(bool ignoreErrLog=false)
        {
            try
            {
                await this.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException err)
            {
                if (!ignoreErrLog) Console.WriteLine(err);
                return false;
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<PreOrder>().HasIndex(x => x.SubmissionID).IsUnique();
            modelBuilder.Entity<PreOrder>().Property(x => x.SubmissionID).HasDefaultValueSql("NEWID()");
            modelBuilder.Entity<PreOrder>().HasIndex(x => new { x.DeliveryDate, x.TimeSlotID, x.Status });

            // =========================================================
            // ENUM CONVERSIONS
            // =========================================================

            modelBuilder.Entity<Customer>()
                .Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            modelBuilder.Entity<PreOrder>()
                .Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            // =========================================================
            // UNIQUE CONSTRAINTS
            // =========================================================

            // A time slot can only have one capacity override
            // for a particular date.
            modelBuilder.Entity<SlotCapacityOverride>()
                .HasIndex(x => new
                {
                    x.TimeSlotID,
                    x.Date
                })
                .IsUnique();

            // ALWAYS LAST (makes sure any conflicts when removing a related data will raise an exception)
            foreach (var foreignKey in modelBuilder.Model
                         .GetEntityTypes()
                         .SelectMany(e => e.GetForeignKeys()))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
            }
        }
    }
}
