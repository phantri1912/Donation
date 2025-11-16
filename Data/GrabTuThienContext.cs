using System;
using System.Collections.Generic;
using Donation.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
namespace Donation.Data;

public partial class GrabTuThienContext : DbContext
{
    public GrabTuThienContext()
    {
    }

    public GrabTuThienContext(DbContextOptions<GrabTuThienContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Conversation> Conversations { get; set; }

    public virtual DbSet<Data.Models.Donation> Donations { get; set; }

    public virtual DbSet<Data.Models.DonationMoney> DonationMoneys { get; set; }

    public virtual DbSet<Feedback> Feedbacks { get; set; }

    public virtual DbSet<Guest> Guests { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<Organization> Organizations { get; set; }

    public DbSet<PaymentOrder> PaymentOrders { get; set; }

    public virtual DbSet<Payout> Payouts { get; set; }

    public virtual DbSet<OrganizationBankAccount> OrganizationBankAccounts { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<ProjectStatus> ProjectStatuses { get; set; }

    public virtual DbSet<ProjectType> ProjectTypes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Transaction> Transactions { get; set; }

    public virtual DbSet<TransactionProof> TransactionProofs { get; set; }

    public virtual DbSet<Deposit> Deposits { get; set; } 
    public virtual DbSet<UserAccount> UserAccounts { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }


    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // Đọc chuỗi kết nối từ appsettings.json
            var config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();

            var connectionString = config.GetConnectionString("DefaultConnection");
            optionsBuilder.UseSqlServer(connectionString);
        }
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ===== Conversation =====
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(e => e.ConversationId).HasName("PK__Conversa__C050D897BE7E1109");

            entity.ToTable("Conversation");

            entity.HasIndex(e => new { e.User1Id, e.User2Id }, "UQ_Conversation_Pair").IsUnique();

            entity.Property(e => e.ConversationId).HasColumnName("ConversationID");
            entity.Property(e => e.StartedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.User1Id).HasColumnName("User1ID");
            entity.Property(e => e.User2Id).HasColumnName("User2ID");

            entity.HasOne(d => d.User1).WithMany(p => p.ConversationUser1s)
                .HasForeignKey(d => d.User1Id)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversation_User1");

            entity.HasOne(d => d.User2).WithMany(p => p.ConversationUser2s)
                .HasForeignKey(d => d.User2Id)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Conversation_User2");
        });

        // ===== Donation =====
        modelBuilder.Entity<Models.Donation>(entity =>
        {
            entity.HasKey(e => e.DonationId).HasName("PK__Donation__C5082EDB5BE3B317");

            entity.ToTable("Donation");

            entity.HasIndex(e => e.ProjectId, "IX_Donation_Project");

            entity.Property(e => e.DonationId).HasColumnName("DonationID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.GuestId).HasColumnName("GuestID");
            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Guest).WithMany(p => p.Donations)
                .HasForeignKey(d => d.GuestId)
                .HasConstraintName("FK_Donation_Guest");

            entity.HasOne(d => d.Project).WithMany(p => p.Donations)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Donation_Project");

            entity.HasOne(d => d.User).WithMany(p => p.Donations)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Donation_User");
        });

        // ===== Deposit =====
        modelBuilder.Entity<Deposit>(entity =>
        {
            entity.HasKey(e => e.DepositId).HasName("PK_Deposit");
            entity.ToTable("Deposit");

            entity.Property(e => e.DepositId).HasColumnName("DepositID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PayPalTransactionId).HasMaxLength(100).HasColumnName("PayPalTransactionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User)
                .WithMany(p => p.Deposits)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Deposit_User");
        });

        // ===== DonationMoney =====
        modelBuilder.Entity<DonationMoney>(entity =>
        {
            entity.HasKey(e => e.DonationId).HasName("PK_DonationMoney");
            entity.ToTable("DonationMoney");

            entity.Property(e => e.DonationId).HasColumnName("DonationID");
            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PayPalTransactionId).HasMaxLength(100).HasColumnName("PayPalTransactionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Project)
                .WithMany(p => p.DonationMoneys)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DonationMoney_Project");

            entity.HasOne(d => d.User)
                .WithMany(p => p.DonationMoneys)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DonationMoney_User");
        });

        // ===== Feedback =====
        modelBuilder.Entity<Feedback>(entity =>
        {
            entity.HasKey(e => e.FeedbackId).HasName("PK__Feedback__6A4BEDF6BC7375AF");

            entity.ToTable("Feedback");

            entity.Property(e => e.FeedbackId).HasColumnName("FeedbackID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.FromUserId).HasColumnName("FromUserID");
            entity.Property(e => e.ToUserId).HasColumnName("ToUserID");
            entity.Property(e => e.TransactionId).HasColumnName("TransactionID");

            entity.HasOne(d => d.FromUser).WithMany(p => p.FeedbackFromUsers)
                .HasForeignKey(d => d.FromUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Feedback_FromUser");

            entity.HasOne(d => d.ToUser).WithMany(p => p.FeedbackToUsers)
                .HasForeignKey(d => d.ToUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Feedback_ToUser");

            entity.HasOne(d => d.Transaction).WithMany(p => p.Feedbacks)
                .HasForeignKey(d => d.TransactionId)
                .HasConstraintName("FK_Feedback_Transaction");
        });
        modelBuilder.Entity<Payout>(entity =>
        {
            entity.HasKey(e => e.PayoutId).HasName("PK_Payout");

            entity.ToTable("Payout");

            entity.Property(e => e.PayoutId).HasColumnName("PayoutID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ReceiverEmail).HasMaxLength(200);
            entity.Property(e => e.PayPalPayoutId).HasMaxLength(100);
            entity.Property(e => e.CreatedAtUtc)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("CreatedAtUtc");

            // FK User
            entity.HasOne(d => d.User)
                .WithMany(p => p.Payouts)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payout_User");

            // FK Project
            entity.HasOne(d => d.Project)
                .WithMany(p => p.Payouts)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payout_Project");
        });

        // ===== Guest =====
        modelBuilder.Entity<Guest>(entity =>
        {
            entity.HasKey(e => e.GuestId).HasName("PK__Guest__0C423C3285E6D4C4");

            entity.ToTable("Guest");

            entity.Property(e => e.GuestId).HasColumnName("GuestID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.FullName).HasMaxLength(100);
        });

        // ===== Message =====
        modelBuilder.Entity<Message>(entity =>
        {
            entity.HasKey(e => e.MessageId).HasName("PK__Message__C87C037C3184E379");

            entity.ToTable("Message");

            entity.HasIndex(e => new { e.ConversationId, e.SentAt }, "IX_Message_Conversation");

            entity.Property(e => e.MessageId).HasColumnName("MessageID");
            entity.Property(e => e.ConversationId).HasColumnName("ConversationID");
            entity.Property(e => e.MessageType).HasMaxLength(50);
            entity.Property(e => e.SenderId).HasColumnName("SenderID");
            entity.Property(e => e.SentAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Conversation).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Message_Conversation");

            entity.HasOne(d => d.Sender).WithMany(p => p.Messages)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Message_Sender");
        });

        // ===== Organization =====
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.HasKey(e => e.OrganizationId).HasName("PK__Organiza__CADB0B7202E579AC");

            entity.ToTable("Organization");

            entity.HasIndex(e => e.Email, "UX_Org_Email")
                .IsUnique()
                .HasFilter("([Email] IS NOT NULL)");

            entity.HasIndex(e => e.Phone, "UX_Org_Phone")
                .IsUnique()
                .HasFilter("([Phone] IS NOT NULL)");

            entity.Property(e => e.OrganizationId).HasColumnName("OrganizationID");
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(50);
        });

        // ===== OrganizationBankAccount =====
        modelBuilder.Entity<OrganizationBankAccount>(entity =>
        {
            entity.HasKey(e => e.OrgBankAccountId).HasName("PK__Organiza__0DAFB86FA842F020");

            entity.ToTable("OrganizationBankAccount");

            entity.Property(e => e.OrgBankAccountId).HasColumnName("OrgBankAccountID");
            entity.Property(e => e.AccountHolder).HasMaxLength(200);
            entity.Property(e => e.AccountNumber).HasMaxLength(100);
            entity.Property(e => e.BankName).HasMaxLength(200);
            entity.Property(e => e.OrganizationId).HasColumnName("OrganizationID");

            entity.HasOne(d => d.Organization).WithMany(p => p.OrganizationBankAccounts)
                .HasForeignKey(d => d.OrganizationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrgBank_Organization");
        });

        // ===== Project =====
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("PK__Project__761ABED04C111E05");

            entity.ToTable("Project");

            entity.HasIndex(e => e.OrganizationId, "IX_Project_Organization");
            entity.HasIndex(e => e.UserId, "IX_Project_User"); 

            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Fund).HasColumnType("decimal(20, 2)");
            entity.Property(e => e.OrganizationId).HasColumnName("OrganizationID");
            entity.Property(e => e.ProjectName).HasMaxLength(250);
            entity.Property(e => e.ProjectStatusId)
                .HasDefaultValue(1)
                .HasColumnName("ProjectStatusID");
            entity.Property(e => e.ProjectTypeId).HasColumnName("ProjectTypeID");
            entity.Property(e => e.UserId).HasColumnName("UserID"); // 🔹 Thêm cột mới

            entity.HasOne(d => d.Organization).WithMany(p => p.Projects)
                .HasForeignKey(d => d.OrganizationId)
                .HasConstraintName("FK_Project_Organization");

            entity.HasOne(d => d.ProjectStatus).WithMany(p => p.Projects)
                .HasForeignKey(d => d.ProjectStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Project_Status");

            entity.HasOne(d => d.ProjectType).WithMany(p => p.Projects)
                .HasForeignKey(d => d.ProjectTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Project_Type");

            entity.HasOne(d => d.User).WithMany(p => p.Projects) // 🔹 Quan hệ với UserAccount
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Project_UserAccount");
        });


        // ===== ProjectStatus =====
        modelBuilder.Entity<ProjectStatus>(entity =>
        {
            entity.HasKey(e => e.ProjectStatusId).HasName("PK__ProjectS__F3B67D2DD3052952");

            entity.ToTable("ProjectStatus");

            entity.HasIndex(e => e.StatusName, "UQ__ProjectS__05E7698A84E469D3").IsUnique();

            entity.Property(e => e.ProjectStatusId).HasColumnName("ProjectStatusID");
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        // ===== ProjectType =====
        modelBuilder.Entity<ProjectType>(entity =>
        {
            entity.HasKey(e => e.ProjectTypeId).HasName("PK__ProjectT__6F245E43FFD69C84");

            entity.ToTable("ProjectType");

            entity.HasIndex(e => e.TypeName, "UQ__ProjectT__D4E7DFA88ADDBDE5").IsUnique();

            entity.Property(e => e.ProjectTypeId).HasColumnName("ProjectTypeID");
            entity.Property(e => e.TypeName).HasMaxLength(100);
        });
        // ===== PaymentOrder =====
        modelBuilder.Entity<PaymentOrder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_PaymentOrder");
            entity.ToTable("PaymentOrder");

            entity.Property(e => e.Id).HasColumnName("PaymentOrderID");
            entity.Property(e => e.PayPalOrderId)
                .HasMaxLength(100)
                .HasColumnName("PayPalOrderID");
            entity.Property(e => e.PayPalCaptureId)
                .HasMaxLength(100)
                .HasColumnName("PayPalCaptureID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.AmountVND).HasColumnType("decimal(18,2)");
            entity.Property(e => e.AmountUSD).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Purpose).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50);
            entity.Property(e => e.CreatedAtUtc)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("CreatedAtUtc");
            entity.Property(e => e.CompletedAtUtc).HasColumnName("CompletedAtUtc");

            entity.HasOne<UserAccount>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .HasConstraintName("FK_PaymentOrder_User");

            entity.HasOne<Project>()
                .WithMany()
                .HasForeignKey(e => e.ProjectId)
                .HasConstraintName("FK_PaymentOrder_Project");
        });

        // ===== Role =====
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Role__8AFACE3AA45D555B");

            entity.ToTable("Role");

            entity.HasIndex(e => e.RoleName, "UQ__Role__8A2B6160D36CDD7A").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.RoleName).HasMaxLength(50);
            entity.HasData(
                new Role { RoleId = 1, RoleName = "User" },
                new Role { RoleId = 2, RoleName = "Admin" }
            );
        });

        // ===== Transaction =====
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId).HasName("PK__Transact__55433A4B3EA3368F");

            entity.ToTable("Transaction");

            entity.HasIndex(e => e.ProjectId, "IX_Transaction_Project");

            entity.Property(e => e.TransactionId).HasColumnName("TransactionID");
            entity.Property(e => e.ConfirmCode).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ProjectId).HasColumnName("ProjectID");
            entity.Property(e => e.TransactionStatusId)
                .HasDefaultValue(1)
                .HasColumnName("TransactionStatusID");

            entity.HasOne(d => d.Project).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Transaction_Project");

            entity.HasOne(d => d.TransactionStatus).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.TransactionStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Transaction_Status");
        });

        // ===== TransactionProof =====
        modelBuilder.Entity<TransactionProof>(entity =>
        {
            entity.HasKey(e => e.ProofId).HasName("PK__Transact__E33C702C99336279");

            entity.ToTable("TransactionProof");

            entity.Property(e => e.ProofId).HasColumnName("ProofID");
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.Property(e => e.TransactionId).HasColumnName("TransactionID");
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.Transaction).WithMany(p => p.TransactionProofs)
                .HasForeignKey(d => d.TransactionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Proof_Transaction");
        });

        // ===== TransactionStatus =====
        modelBuilder.Entity<TransactionStatus>(entity =>
        {
            entity.HasKey(e => e.TransactionStatusId).HasName("PK__Transact__57B5E1A31F5ECD8F");

            entity.ToTable("TransactionStatus");

            entity.HasIndex(e => e.StatusName, "UQ__Transact__05E7698AE2148EE5").IsUnique();

            entity.Property(e => e.TransactionStatusId).HasColumnName("TransactionStatusID");
            entity.Property(e => e.StatusName).HasMaxLength(50);
        });

        // ===== UserAccount =====
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__UserAcco__1788CCAC33FF96FF");

            entity.ToTable("UserAccount");

            entity.HasIndex(e => e.Email, "UQ__UserAcco__A9D10534A4D06BFD").IsUnique();

            entity.HasIndex(e => e.Phone, "UX_User_Phone")
                .IsUnique()
                .HasFilter("([Phone] IS NOT NULL)");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(50);
        });

        // ===== UserRole =====
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId }).HasName("PK__UserRole__AF27604F5817D919");

            entity.ToTable("UserRole");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.RoleId).HasColumnName("RoleID");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserRole_Role");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserRole_User");
        });

        
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
