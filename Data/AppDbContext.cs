using Microsoft.EntityFrameworkCore;

namespace MatheeBookingSystem.Data;

public class AppDbContext : DbContext
{
    private const string ConnectionString = "Host=localhost;Port=5432;Database=mathee_booking_db;Username=postgres;Password=123";

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Master> Masters => Set<Master>();
    public DbSet<ServiceMaster> ServiceMasters => Set<ServiceMaster>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<TopUpTransaction> TopUpTransactions => Set<TopUpTransaction>();
    public DbSet<QualificationRequest> QualificationRequests => Set<QualificationRequest>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseNpgsql(ConnectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.FullName).HasColumnName("fullname").HasMaxLength(150).IsRequired();
            entity.Property(x => x.Login).HasColumnName("login").HasMaxLength(80).IsRequired();
            entity.Property(x => x.Password).HasColumnName("password").HasMaxLength(120).IsRequired();
            entity.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(120);
            entity.Property(x => x.Balance).HasColumnName("balance").HasPrecision(12, 2);
            entity.Property(x => x.RoleId).HasColumnName("roleid");
            entity.HasIndex(x => x.Login).IsUnique();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasOne(x => x.Role)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Collection>(entity =>
        {
            entity.ToTable("collections");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        });

        modelBuilder.Entity<ServiceCategory>(entity =>
        {
            entity.ToTable("servicecategories");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.ToTable("services");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000);
            entity.Property(x => x.Price).HasColumnName("price").HasPrecision(12, 2);
            entity.Property(x => x.DurationMinutes).HasColumnName("durationminutes");
            entity.Property(x => x.CategoryId).HasColumnName("categoryid");
            entity.Property(x => x.CollectionId).HasColumnName("collectionid");
            entity.Property(x => x.ImagePath).HasColumnName("imagepath").HasMaxLength(500);
            entity.Property(x => x.LastModifiedAt).HasColumnName("lastmodifiedat");
            entity.HasOne(x => x.Category)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Collection)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.CollectionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Master>(entity =>
        {
            entity.ToTable("masters");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("userid");
            entity.Property(x => x.QualificationLevel).HasColumnName("qualificationlevel").HasMaxLength(100);
            entity.Property(x => x.ExperienceYears).HasColumnName("experienceyears");
            entity.Property(x => x.Specialty).HasColumnName("specialty").HasMaxLength(200);
            entity.HasOne(x => x.User)
                .WithOne(x => x.MasterProfile)
                .HasForeignKey<Master>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ServiceMaster>(entity =>
        {
            entity.ToTable("servicemasters");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ServiceId).HasColumnName("serviceid");
            entity.Property(x => x.MasterId).HasColumnName("masterid");
            entity.HasIndex(x => new { x.ServiceId, x.MasterId }).IsUnique();
            entity.HasOne(x => x.Service)
                .WithMany(x => x.ServiceMasters)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Master)
                .WithMany(x => x.ServiceMasters)
                .HasForeignKey(x => x.MasterId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("userid");
            entity.Property(x => x.ServiceId).HasColumnName("serviceid");
            entity.Property(x => x.MasterId).HasColumnName("masterid");
            entity.Property(x => x.AppointmentDate).HasColumnName("appointmentdate");
            entity.Property(x => x.QueueNumber).HasColumnName("queuenumber");
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(60);
            entity.Property(x => x.CreatedAt).HasColumnName("createdat");
            entity.HasOne(x => x.User).WithMany(x => x.Appointments).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service).WithMany(x => x.Appointments).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Master).WithMany(x => x.Appointments).HasForeignKey(x => x.MasterId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("reviews");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("userid");
            entity.Property(x => x.ServiceId).HasColumnName("serviceid");
            entity.Property(x => x.MasterId).HasColumnName("masterid");
            entity.Property(x => x.Rating).HasColumnName("rating");
            entity.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(1000);
            entity.Property(x => x.CreatedAt).HasColumnName("createdat");
            entity.HasOne(x => x.User).WithMany(x => x.Reviews).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service).WithMany(x => x.Reviews).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Master).WithMany(x => x.Reviews).HasForeignKey(x => x.MasterId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TopUpTransaction>(entity =>
        {
            entity.ToTable("topuptransactions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.UserId).HasColumnName("userid");
            entity.Property(x => x.Amount).HasColumnName("amount").HasPrecision(12, 2);
            entity.Property(x => x.CardMask).HasColumnName("cardmask").HasMaxLength(30);
            entity.Property(x => x.CreatedAt).HasColumnName("createdat");
            entity.HasOne(x => x.User).WithMany(x => x.TopUpTransactions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QualificationRequest>(entity =>
        {
            entity.ToTable("qualificationrequests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.MasterId).HasColumnName("masterid");
            entity.Property(x => x.RequestText).HasColumnName("requesttext").HasMaxLength(2000);
            entity.Property(x => x.Status).HasColumnName("status").HasMaxLength(60);
            entity.Property(x => x.CreatedAt).HasColumnName("createdat");
            entity.HasOne(x => x.Master)
                .WithMany(x => x.QualificationRequests)
                .HasForeignKey(x => x.MasterId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}


