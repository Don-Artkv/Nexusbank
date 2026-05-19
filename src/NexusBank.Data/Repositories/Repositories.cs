using Microsoft.EntityFrameworkCore;
using NexusBank.Data.Context;
using NexusBank.Domain.Entities;

namespace NexusBank.Data.Repositories;

public interface IUserRepository
{
    Task<User?> GetByPhoneAsync(string phone);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int id);
    Task<List<User>> GetAllAsync();
    Task<User> CreateAsync(User user);
    Task UpdateAsync(User user);
}

public interface ICardRepository
{
    Task<List<BankCard>> GetUserCardsAsync(int userId);
    Task<BankCard?> GetByIdAsync(int id);
    Task<BankCard?> GetByNumberAsync(string number);
    Task<BankCard> CreateAsync(BankCard card);
    Task UpdateAsync(BankCard card);
    Task DeleteAsync(int id);
}

public interface ITransactionRepository
{
    Task<List<Transaction>> GetUserTransactionsAsync(int userId, int skip = 0, int take = 30);
    Task<List<Transaction>> GetAllAsync(int skip = 0, int take = 100);
    Task<Transaction> CreateAsync(Transaction tx);
    Task<int> CountAsync(int userId);
}

public interface ILoanRepository
{
    Task<List<Loan>> GetUserLoansAsync(int userId);
    Task<List<Loan>> GetPendingAsync();
    Task<List<Loan>> GetAllAsync();
    Task<Loan?> GetByIdAsync(int id);
    Task<Loan> CreateAsync(Loan loan);
    Task UpdateAsync(Loan loan);
}

public interface IDepositRepository
{
    Task<List<Deposit>> GetUserDepositsAsync(int userId);
    Task<Deposit?> GetByIdAsync(int id);
    Task<Deposit> CreateAsync(Deposit deposit);
    Task UpdateAsync(Deposit deposit);
}

public interface IInvestmentRepository
{
    Task<List<Investment>> GetUserInvestmentsAsync(int userId);
    Task<Investment?> GetByIdAsync(int id);
    Task<Investment?> GetBySymbolAsync(int userId, string symbol);
    Task<Investment> CreateAsync(Investment inv);
    Task UpdateAsync(Investment inv);
    Task DeleteAsync(int id);
    Task<InvestmentTransaction> AddTransactionAsync(InvestmentTransaction tx);
    Task<List<InvestmentTransaction>> GetUserInvTransactionsAsync(int userId, int take = 20);
}

public interface ITicketRepository
{
    Task<List<SupportTicket>> GetUserTicketsAsync(int userId);
    Task<List<SupportTicket>> GetAllAsync();
    Task<SupportTicket?> GetByIdAsync(int id);
    Task<SupportTicket> CreateAsync(SupportTicket ticket);
    Task UpdateAsync(SupportTicket ticket);
}

public interface INotificationRepository
{
    Task<List<Notification>> GetUserNotificationsAsync(int userId, int take = 20);
    Task<int> GetUnreadCountAsync(int userId);
    Task<Notification> CreateAsync(Notification notif);
    Task MarkAllReadAsync(int userId);
    Task DeleteAllAsync(int userId);
}

public class UserRepository(IDbContextFactory<AppDbContext> f) : IUserRepository
{
    public async Task<User?> GetByPhoneAsync(string phone)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
    }
    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
    }
    public async Task<User?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Users.FirstOrDefaultAsync(u => u.Id == id);
    }
    public async Task<List<User>> GetAllAsync()
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Users.Include(u => u.Cards).OrderByDescending(u => u.CreatedAt).ToListAsync();
    }
    public async Task<User> CreateAsync(User user)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
    public async Task UpdateAsync(User user)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Users.Update(user);
        await db.SaveChangesAsync();
    }
}

public class CardRepository(IDbContextFactory<AppDbContext> f) : ICardRepository
{
    public async Task<List<BankCard>> GetUserCardsAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Cards.Where(c => c.UserId == userId).OrderByDescending(c => c.IsDefault).ThenBy(c => c.CreatedAt).ToListAsync();
    }
    public async Task<BankCard?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Cards.FindAsync(id);
    }
    public async Task<BankCard?> GetByNumberAsync(string number)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Cards.FirstOrDefaultAsync(c => c.Number == number);
    }
    public async Task<BankCard> CreateAsync(BankCard card)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return card;
    }
    public async Task UpdateAsync(BankCard card)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Cards.Update(card);
        await db.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        var c = await db.Cards.FindAsync(id);
        if (c != null) { db.Cards.Remove(c); await db.SaveChangesAsync(); }
    }
}

public class TransactionRepository(IDbContextFactory<AppDbContext> f) : ITransactionRepository
{
    public async Task<List<Transaction>> GetUserTransactionsAsync(int userId, int skip = 0, int take = 30)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Transactions
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip).Take(take).ToListAsync();
    }
    public async Task<List<Transaction>> GetAllAsync(int skip = 0, int take = 100)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Transactions
            .Include(t => t.User)
            .Include(t => t.FromCard)
            .Include(t => t.ToCard)
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip).Take(take).ToListAsync();
    }
    public async Task<Transaction> CreateAsync(Transaction tx)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Transactions.Add(tx);
        await db.SaveChangesAsync();
        return tx;
    }
    public async Task<int> CountAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Transactions.CountAsync(t => t.UserId == userId);
    }
}

public class LoanRepository(IDbContextFactory<AppDbContext> f) : ILoanRepository
{
    public async Task<List<Loan>> GetUserLoansAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Loans.Where(l => l.UserId == userId).OrderByDescending(l => l.CreatedAt).ToListAsync();
    }
    public async Task<List<Loan>> GetPendingAsync()
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Loans.Include(l => l.User).Where(l => l.Status == "Pending").OrderBy(l => l.CreatedAt).ToListAsync();
    }
    public async Task<List<Loan>> GetAllAsync()
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Loans.Include(l => l.User).OrderByDescending(l => l.CreatedAt).ToListAsync();
    }
    public async Task<Loan?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Loans.Include(l => l.User).FirstOrDefaultAsync(l => l.Id == id);
    }
    public async Task<Loan> CreateAsync(Loan loan)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        return loan;
    }
    public async Task UpdateAsync(Loan loan)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Loans.Update(loan);
        await db.SaveChangesAsync();
    }
}

public class DepositRepository(IDbContextFactory<AppDbContext> f) : IDepositRepository
{
    public async Task<List<Deposit>> GetUserDepositsAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Deposits.Where(d => d.UserId == userId).OrderByDescending(d => d.CreatedAt).ToListAsync();
    }
    public async Task<Deposit?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Deposits.FindAsync(id);
    }
    public async Task<Deposit> CreateAsync(Deposit deposit)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Deposits.Add(deposit);
        await db.SaveChangesAsync();
        return deposit;
    }
    public async Task UpdateAsync(Deposit deposit)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Deposits.Update(deposit);
        await db.SaveChangesAsync();
    }
}

public class InvestmentRepository(IDbContextFactory<AppDbContext> f) : IInvestmentRepository
{
    public async Task<List<Investment>> GetUserInvestmentsAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Investments.Where(i => i.UserId == userId).OrderBy(i => i.Symbol).ToListAsync();
    }
    public async Task<Investment?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Investments.FindAsync(id);
    }
    public async Task<Investment?> GetBySymbolAsync(int userId, string symbol)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Investments.FirstOrDefaultAsync(i => i.UserId == userId && i.Symbol == symbol);
    }
    public async Task<Investment> CreateAsync(Investment inv)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Investments.Add(inv);
        await db.SaveChangesAsync();
        return inv;
    }
    public async Task UpdateAsync(Investment inv)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Investments.Update(inv);
        await db.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        var inv = await db.Investments.FindAsync(id);
        if (inv != null) { db.Investments.Remove(inv); await db.SaveChangesAsync(); }
    }
    public async Task<InvestmentTransaction> AddTransactionAsync(InvestmentTransaction tx)
    {
        await using var db = await f.CreateDbContextAsync();
        db.InvestmentTransactions.Add(tx);
        await db.SaveChangesAsync();
        return tx;
    }
    public async Task<List<InvestmentTransaction>> GetUserInvTransactionsAsync(int userId, int take = 20)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.InvestmentTransactions
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(take).ToListAsync();
    }
}

public class TicketRepository(IDbContextFactory<AppDbContext> f) : ITicketRepository
{
    public async Task<List<SupportTicket>> GetUserTicketsAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.SupportTickets.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).ToListAsync();
    }
    public async Task<List<SupportTicket>> GetAllAsync()
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.SupportTickets.Include(t => t.User).OrderByDescending(t => t.CreatedAt).ToListAsync();
    }
    public async Task<SupportTicket?> GetByIdAsync(int id)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.SupportTickets.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
    }
    public async Task<SupportTicket> CreateAsync(SupportTicket ticket)
    {
        await using var db = await f.CreateDbContextAsync();
        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket;
    }
    public async Task UpdateAsync(SupportTicket ticket)
    {
        await using var db = await f.CreateDbContextAsync();
        db.SupportTickets.Update(ticket);
        await db.SaveChangesAsync();
    }
}

public class NotificationRepository(IDbContextFactory<AppDbContext> f) : INotificationRepository
{
    public async Task<List<Notification>> GetUserNotificationsAsync(int userId, int take = 20)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).Take(take).ToListAsync();
    }
    public async Task<int> GetUnreadCountAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        return await db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
    }
    public async Task<Notification> CreateAsync(Notification notif)
    {
        await using var db = await f.CreateDbContextAsync();
        db.Notifications.Add(notif);
        await db.SaveChangesAsync();
        return notif;
    }
    public async Task MarkAllReadAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        await db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task DeleteAllAsync(int userId)
    {
        await using var db = await f.CreateDbContextAsync();
        await db.Notifications.Where(n => n.UserId == userId)
            .ExecuteDeleteAsync();
    }
}
