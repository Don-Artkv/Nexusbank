using Microsoft.EntityFrameworkCore;
using NexusBank.Domain.Entities;

namespace NexusBank.Data.Context;

public class AppDbContext(DbContextOptions<AppDbContext> opts) : DbContext(opts)
{
    public DbSet<User>                  Users                  => Set<User>();
    public DbSet<BankCard>              Cards                  => Set<BankCard>();
    public DbSet<Transaction>           Transactions           => Set<Transaction>();
    public DbSet<Loan>                  Loans                  => Set<Loan>();
    public DbSet<Deposit>               Deposits               => Set<Deposit>();
    public DbSet<Investment>            Investments            => Set<Investment>();
    public DbSet<InvestmentTransaction> InvestmentTransactions => Set<InvestmentTransaction>();
    public DbSet<SupportTicket>         SupportTickets         => Set<SupportTicket>();
    public DbSet<Notification>          Notifications          => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e => {
            e.HasIndex(u => u.Phone).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();
        });

        b.Entity<BankCard>(e => {
            e.HasIndex(c => c.Number).IsUnique();
            e.Property(c => c.Balance).HasPrecision(18, 2);
            e.Property(c => c.CreditLimit).HasPrecision(18, 2);
            e.HasOne(c => c.User).WithMany(u => u.Cards).HasForeignKey(c => c.UserId);
        });

        b.Entity<Transaction>(e => {
            e.Property(t => t.Amount).HasPrecision(18, 2);
            e.HasOne(t => t.User).WithMany(u => u.Transactions).HasForeignKey(t => t.UserId);
            e.HasOne(t => t.FromCard).WithMany(c => c.TransactionsFrom)
                .HasForeignKey(t => t.FromCardId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(t => t.ToCard).WithMany(c => c.TransactionsTo)
                .HasForeignKey(t => t.ToCardId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Loan>(e => {
            e.Property(l => l.Amount).HasPrecision(18, 2);
            e.Property(l => l.MonthlyPayment).HasPrecision(18, 2);
            e.Property(l => l.PaidAmount).HasPrecision(18, 2);
            e.Property(l => l.RemainingAmount).HasPrecision(18, 2);
            e.Property(l => l.InterestRate).HasPrecision(5, 2);
            e.HasOne(l => l.User).WithMany(u => u.Loans).HasForeignKey(l => l.UserId);
        });

        b.Entity<Deposit>(e => {
            e.Property(d => d.Amount).HasPrecision(18, 2);
            e.Property(d => d.CurrentAmount).HasPrecision(18, 2);
            e.Property(d => d.InterestRate).HasPrecision(5, 2);
            e.HasOne(d => d.User).WithMany(u => u.Deposits).HasForeignKey(d => d.UserId);
        });

        b.Entity<Investment>(e => {
            e.Property(i => i.Quantity).HasPrecision(18, 6);
            e.Property(i => i.AvgPrice).HasPrecision(18, 4);
            e.Property(i => i.CurrentPrice).HasPrecision(18, 4);
            e.HasOne(i => i.User).WithMany(u => u.Investments).HasForeignKey(i => i.UserId);
        });

        b.Entity<InvestmentTransaction>(e => {
            e.Property(t => t.Quantity).HasPrecision(18, 6);
            e.Property(t => t.Price).HasPrecision(18, 4);
            e.Property(t => t.Total).HasPrecision(18, 2);
            e.HasOne(t => t.Investment).WithMany(i => i.Transactions).HasForeignKey(t => t.InvestmentId);
        });

        b.Entity<SupportTicket>(e => {
            e.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId);
        });

        b.Entity<Notification>(e => {
            e.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId);
        });
    }
}
