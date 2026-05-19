using Microsoft.EntityFrameworkCore;
using NexusBank.Data.Context;
using NexusBank.Domain.Entities;

namespace NexusBank.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync(@"
            ALTER TABLE IF EXISTS ""Loans""
            ADD COLUMN IF NOT EXISTS ""CardId"" integer REFERENCES ""Cards""(""Id"") ON DELETE SET NULL;
        ");

        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS ""Users"" (
                ""Id"" serial PRIMARY KEY,
                ""FullName"" text NOT NULL,
                ""Phone"" text NOT NULL UNIQUE,
                ""Email"" text NOT NULL UNIQUE,
                ""PasswordHash"" text NOT NULL,
                ""Role"" text NOT NULL DEFAULT 'Client',
                ""IsBlocked"" boolean NOT NULL DEFAULT false,
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now(),
                ""LastLoginAt"" timestamptz NOT NULL DEFAULT now(),
                ""AvatarColor"" text NOT NULL DEFAULT '#2563eb'
            );
            CREATE TABLE IF NOT EXISTS ""Cards"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""Number"" text NOT NULL UNIQUE,
                ""Holder"" text NOT NULL,
                ""ExpiryMonth"" integer NOT NULL,
                ""ExpiryYear"" integer NOT NULL,
                ""Cvv"" text NOT NULL,
                ""Type"" text NOT NULL DEFAULT 'Debit',
                ""Balance"" numeric(18,2) NOT NULL DEFAULT 0,
                ""Currency"" text NOT NULL DEFAULT 'RUB',
                ""Status"" text NOT NULL DEFAULT 'Active',
                ""GradientFrom"" text NOT NULL DEFAULT '#1e3a5f',
                ""GradientTo"" text NOT NULL DEFAULT '#2563eb',
                ""CreditLimit"" numeric(18,2) NOT NULL DEFAULT 0,
                ""IsDefault"" boolean NOT NULL DEFAULT false,
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now()
            );
            CREATE TABLE IF NOT EXISTS ""Transactions"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""FromCardId"" integer REFERENCES ""Cards""(""Id"") ON DELETE SET NULL,
                ""ToCardId"" integer REFERENCES ""Cards""(""Id"") ON DELETE SET NULL,
                ""ToPhone"" text NOT NULL DEFAULT '',
                ""ToCardNumber"" text NOT NULL DEFAULT '',
                ""Amount"" numeric(18,2) NOT NULL,
                ""Currency"" text NOT NULL DEFAULT 'RUB',
                ""Type"" text NOT NULL,
                ""Description"" text NOT NULL DEFAULT '',
                ""Status"" text NOT NULL DEFAULT 'Completed',
                ""TxRef"" text NOT NULL DEFAULT '',
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now()
            );
            CREATE TABLE IF NOT EXISTS ""Loans"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""Type"" text NOT NULL DEFAULT 'Consumer',
                ""Amount"" numeric(18,2) NOT NULL,
                ""InterestRate"" numeric(5,2) NOT NULL,
                ""TermMonths"" integer NOT NULL,
                ""MonthlyPayment"" numeric(18,2) NOT NULL,
                ""PaidAmount"" numeric(18,2) NOT NULL DEFAULT 0,
                ""RemainingAmount"" numeric(18,2) NOT NULL,
                ""Status"" text NOT NULL DEFAULT 'Pending',
                ""Purpose"" text NOT NULL DEFAULT '',
                ""CardId"" integer REFERENCES ""Cards""(""Id"") ON DELETE SET NULL,
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now(),
                ""NextPaymentDate"" timestamptz,
                ""ApprovedAt"" timestamptz,
                ""ApprovedByUserId"" integer
            );
            CREATE TABLE IF NOT EXISTS ""Deposits"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""Name"" text NOT NULL DEFAULT '',
                ""Amount"" numeric(18,2) NOT NULL,
                ""InterestRate"" numeric(5,2) NOT NULL,
                ""TermMonths"" integer NOT NULL,
                ""CurrentAmount"" numeric(18,2) NOT NULL,
                ""Status"" text NOT NULL DEFAULT 'Active',
                ""AutoRenew"" boolean NOT NULL DEFAULT false,
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now(),
                ""ExpiryDate"" timestamptz NOT NULL
            );
            CREATE TABLE IF NOT EXISTS ""Investments"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""Symbol"" text NOT NULL,
                ""Name"" text NOT NULL,
                ""Type"" text NOT NULL DEFAULT 'Stock',
                ""Quantity"" numeric(18,6) NOT NULL DEFAULT 0,
                ""AvgPrice"" numeric(18,4) NOT NULL DEFAULT 0,
                ""CurrentPrice"" numeric(18,4) NOT NULL DEFAULT 0,
                ""LogoUrl"" text NOT NULL DEFAULT '',
                ""UpdatedAt"" timestamptz NOT NULL DEFAULT now()
            );
            CREATE TABLE IF NOT EXISTS ""InvestmentTransactions"" (
                ""Id"" serial PRIMARY KEY,
                ""InvestmentId"" integer NOT NULL REFERENCES ""Investments""(""Id"") ON DELETE CASCADE,
                ""UserId"" integer NOT NULL,
                ""Type"" text NOT NULL DEFAULT 'Buy',
                ""Quantity"" numeric(18,6) NOT NULL,
                ""Price"" numeric(18,4) NOT NULL,
                ""Total"" numeric(18,2) NOT NULL,
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now()
            );
            CREATE TABLE IF NOT EXISTS ""SupportTickets"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""BankerId"" integer,
                ""Title"" text NOT NULL,
                ""Message"" text NOT NULL,
                ""Reply"" text NOT NULL DEFAULT '',
                ""Status"" text NOT NULL DEFAULT 'Open',
                ""Category"" text NOT NULL DEFAULT 'General',
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now(),
                ""ClosedAt"" timestamptz
            );
            CREATE TABLE IF NOT EXISTS ""Notifications"" (
                ""Id"" serial PRIMARY KEY,
                ""UserId"" integer NOT NULL REFERENCES ""Users""(""Id"") ON DELETE CASCADE,
                ""Title"" text NOT NULL,
                ""Body"" text NOT NULL DEFAULT '',
                ""Type"" text NOT NULL DEFAULT 'Info',
                ""IsRead"" boolean NOT NULL DEFAULT false,
                ""Link"" text NOT NULL DEFAULT '',
                ""CreatedAt"" timestamptz NOT NULL DEFAULT now()
            );
        ");

        if (await db.Users.AnyAsync()) return;

        var colors = new[] { "#2563eb", "#7c3aed", "#059669", "#dc2626", "#d97706" };

        var testUsers = new[]
        {
            new { FullName="Алексей Петров", Phone="+79161234567", Email="alex@test.com", Pass="Test1234!", Role="Client",
                  CardType="Debit", Balance=85000m, GradFrom="#1e3a5f", GradTo="#2563eb", Color="#2563eb" },
            new { FullName="Мария Иванова", Phone="+79262345678", Email="maria@test.com", Pass="Test1234!", Role="Client",
                  CardType="Credit", Balance=120000m, GradFrom="#4c1d95", GradTo="#7c3aed", Color="#7c3aed" },
            new { FullName="Дмитрий Сидоров", Phone="+79363456789", Email="dmitry@test.com", Pass="Test1234!", Role="Client",
                  CardType="Debit", Balance=32500m, GradFrom="#064e3b", GradTo="#059669", Color="#059669" },
            new { FullName="Иван Банкиров", Phone="+79464567890", Email="banker@nexusbank.ru", Pass="Banker1234!", Role="Banker",
                  CardType="Debit", Balance=250000m, GradFrom="#1e1e2e", GradTo="#374151", Color="#374151" },
            new { FullName="Администратор", Phone="+79565678901", Email="admin@nexusbank.ru", Pass="Admin1234!", Role="Admin",
                  CardType="Debit", Balance=999999m, GradFrom="#1a1a2e", GradTo="#16213e", Color="#1e293b" },
        };

        foreach (var u in testUsers)
        {
            var user = new User
            {
                FullName     = u.FullName,
                Phone        = u.Phone,
                Email        = u.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(u.Pass),
                Role         = u.Role,
                AvatarColor  = u.Color,
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var cardNumber = GenerateCardNumber();
            var card = new BankCard
            {
                UserId       = user.Id,
                Number       = cardNumber,
                Holder       = u.FullName.ToUpper(),
                ExpiryMonth  = 12,
                ExpiryYear   = 2028,
                Cvv          = "***",
                Type         = u.CardType,
                Balance      = u.Balance,
                GradientFrom = u.GradFrom,
                GradientTo   = u.GradTo,
                IsDefault    = true,
                CreditLimit  = u.CardType == "Credit" ? 200000m : 0m,
            };
            db.Cards.Add(card);
            await db.SaveChangesAsync();

            if (u.Role == "Client")
            {
                db.Transactions.Add(new Transaction {
                    UserId = user.Id, ToCardId = card.Id, Amount = u.Balance,
                    Type = "Deposit", Description = "Открытие счёта", Currency = "RUB"
                });

                if (u.Balance > 50000)
                {
                    db.Loans.Add(new Loan {
                        UserId = user.Id, Type = "Consumer", Amount = 150000m, InterestRate = 12.5m,
                        TermMonths = 24, MonthlyPayment = 7100m, RemainingAmount = 150000m,
                        Status = "Active", Purpose = "Ремонт квартиры",
                        NextPaymentDate = DateTime.UtcNow.AddDays(15),
                        ApprovedAt = DateTime.UtcNow.AddDays(-30),
                    });

                    db.Deposits.Add(new Deposit {
                        UserId = user.Id, Name = "Накопительный", Amount = 50000m,
                        InterestRate = 8.5m, TermMonths = 12, CurrentAmount = 53500m,
                        Status = "Active", ExpiryDate = DateTime.UtcNow.AddMonths(6), AutoRenew = true,
                    });
                }

                await db.SaveChangesAsync();
            }
        }
    }

    static string GenerateCardNumber()
    {
        var r = new Random();
        return $"4{r.Next(100,999)} {r.Next(1000,9999)} {r.Next(1000,9999)} {r.Next(1000,9999)}";
    }
}
