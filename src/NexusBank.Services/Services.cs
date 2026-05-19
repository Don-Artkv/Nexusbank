using NexusBank.Data.Repositories;
using NexusBank.Domain.Entities;

namespace NexusBank.Services;

public class AuthService(IUserRepository userRepo)
{
    public async Task<(User? user, string? error)> LoginAsync(string login, string password)
    {
        var user = login.Contains('@')
            ? await userRepo.GetByEmailAsync(login)
            : await userRepo.GetByPhoneAsync(login);

        if (user == null)              return (null, "Пользователь не найден");
        if (user.IsBlocked)            return (null, "Аккаунт заблокирован");
        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                                       return (null, "Неверный пароль");

        user.LastLoginAt = DateTime.UtcNow;
        await userRepo.UpdateAsync(user);
        return (user, null);
    }

    public async Task<(User? user, string? error)> RegisterAsync(string fullName, string phone, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return (null, "Введите полное имя");
        if (string.IsNullOrWhiteSpace(phone))    return (null, "Введите номер телефона");
        if (string.IsNullOrWhiteSpace(email))    return (null, "Введите email");
        if (password.Length < 8)                 return (null, "Пароль минимум 8 символов");

        if (await userRepo.GetByPhoneAsync(phone) != null) return (null, "Телефон уже используется");
        if (await userRepo.GetByEmailAsync(email) != null) return (null, "Email уже используется");

        var colors = new[] { "#2563eb", "#7c3aed", "#059669", "#dc2626", "#d97706", "#0891b2" };
        var user = new User
        {
            FullName     = fullName.Trim(),
            Phone        = phone.Trim(),
            Email        = email.Trim().ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            AvatarColor  = colors[new Random().Next(colors.Length)],
        };

        await userRepo.CreateAsync(user);
        return (user, null);
    }
}

public class CardService(ICardRepository cardRepo, ITransactionRepository txRepo, INotificationRepository notifRepo)
{
    public async Task<BankCard> CreateCardAsync(int userId, string fullName, string type = "Debit")
    {
        var gradients = new[]
        {
            ("#1e3a5f","#2563eb"),
            ("#4c1d95","#7c3aed"),
            ("#064e3b","#059669"),
            ("#7f1d1d","#dc2626"),
            ("#78350f","#d97706"),
            ("#1e1b4b","#4338ca"),
        };
        var g = gradients[new Random().Next(gradients.Length)];
        var card = new BankCard
        {
            UserId       = userId,
            Number       = GenerateCardNumber(),
            Holder       = fullName.ToUpper(),
            ExpiryMonth  = DateTime.UtcNow.Month,
            ExpiryYear   = DateTime.UtcNow.Year + 4,
            Cvv          = "***",
            Type         = type,
            Balance      = 0,
            GradientFrom = g.Item1,
            GradientTo   = g.Item2,
            CreditLimit  = type == "Credit" ? 100000m : 0m,
        };
        await cardRepo.CreateAsync(card);

        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = $"Карта {(type == "Credit" ? "кредитная" : "дебетовая")} выпущена",
            Body   = $"Ваша новая карта **** {card.Number[^4..]} успешно открыта.",
            Type   = "Card",
            Link   = "/dashboard",
        });

        return card;
    }

    public async Task<(bool ok, string? error)> TransferAsync(
        int userId, int fromCardId, string toIdentifier, decimal amount, string description)
    {
        if (amount <= 0)      return (false, "Сумма должна быть больше 0");
        if (amount > 1000000) return (false, "Максимальная сумма перевода: 1 000 000 ₽");

        var fromCard = await cardRepo.GetByIdAsync(fromCardId);
        if (fromCard == null || fromCard.UserId != userId) return (false, "Карта не найдена");
        if (fromCard.Status != "Active")                   return (false, "Карта заблокирована");
        if (fromCard.Balance < amount)                     return (false, "Недостаточно средств");

        // Normalize: strip spaces, then format as XXXX XXXX XXXX XXXX
        var normalized = toIdentifier.Replace(" ", "").Replace("-", "").Trim();
        if (normalized.Length == 16)
            normalized = $"{normalized[..4]} {normalized[4..8]} {normalized[8..12]} {normalized[12..]}";

        // Validate recipient card exists in the system
        var toCard = await cardRepo.GetByNumberAsync(normalized);
        if (toCard == null)
            return (false, $"Карта {normalized} не найдена в системе NexusBank");
        if (toCard.Id == fromCardId)
            return (false, "Нельзя переводить на ту же карту");

        fromCard.Balance -= amount;
        toCard.Balance   += amount;

        await cardRepo.UpdateAsync(fromCard);
        await cardRepo.UpdateAsync(toCard);

        await txRepo.CreateAsync(new Transaction
        {
            UserId       = userId,
            FromCardId   = fromCardId,
            ToCardId     = toCard.Id,
            ToCardNumber = toCard.Number,
            Amount       = amount,
            Type         = "Transfer",
            Description  = string.IsNullOrEmpty(description) ? "Перевод" : description,
        });

        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = $"Перевод {amount:N0} ₽",
            Body   = $"Перевод с карты **** {fromCard.Number[^4..]} выполнен.",
            Type   = "Transfer",
            Link   = "/dashboard",
        });

        return (true, null);
    }

    public async Task<(bool ok, string? error)> DepositAsync(int userId, int cardId, decimal amount)
    {
        if (amount <= 0) return (false, "Введите сумму");
        var card = await cardRepo.GetByIdAsync(cardId);
        if (card == null || card.UserId != userId) return (false, "Карта не найдена");

        card.Balance += amount;
        await cardRepo.UpdateAsync(card);
        await txRepo.CreateAsync(new Transaction
        {
            UserId      = userId,
            ToCardId    = cardId,
            Amount      = amount,
            Type        = "Deposit",
            Description = "Пополнение счёта",
        });

        return (true, null);
    }

    public async Task<(bool ok, string? error)> FreezeCardAsync(int userId, int cardId)
    {
        var card = await cardRepo.GetByIdAsync(cardId);
        if (card == null || card.UserId != userId) return (false, "Карта не найдена");
        card.Status = card.Status == "Frozen" ? "Active" : "Frozen";
        await cardRepo.UpdateAsync(card);
        return (true, null);
    }

    static string GenerateCardNumber()
    {
        var r = new Random();
        return $"4{r.Next(100,999)} {r.Next(1000,9999)} {r.Next(1000,9999)} {r.Next(1000,9999)}";
    }
}

public class LoanService(ILoanRepository loanRepo, ICardRepository cardRepo,
    ITransactionRepository txRepo, INotificationRepository notifRepo)
{
    public static readonly Dictionary<string, (string Name, decimal MinRate, decimal MaxRate, int MinTerm, int MaxTerm, decimal MinAmount, decimal MaxAmount)> LoanTypes = new()
    {
        ["Consumer"] = ("Потребительский", 9.9m,  19.9m,  6,  60,  30000m,  3000000m),
        ["Mortgage"]  = ("Ипотека",         5.5m,  12.5m,  60, 360, 500000m, 30000000m),
        ["Auto"]      = ("Автокредит",      7.9m,  15.9m,  12, 84,  100000m, 5000000m),
        ["Micro"]     = ("Микрозайм",       19.9m, 29.9m,  1,  12,  5000m,   100000m),
    };

    public static decimal CalcMonthly(decimal amount, decimal rate, int months)
    {
        var r = rate / 100 / 12;
        if (r == 0) return amount / months;
        return amount * r * (decimal)Math.Pow((double)(1 + r), months)
               / ((decimal)Math.Pow((double)(1 + r), months) - 1);
    }

    public async Task<(Loan? loan, string? error)> ApplyAsync(int userId, string type, decimal amount, int months, string purpose, int cardId = 0)
    {
        if (!LoanTypes.TryGetValue(type, out var meta)) return (null, "Неверный тип кредита");
        if (amount < meta.MinAmount || amount > meta.MaxAmount)
            return (null, $"Сумма от {meta.MinAmount:N0} до {meta.MaxAmount:N0} ₽");
        if (months < meta.MinTerm || months > meta.MaxTerm)
            return (null, $"Срок от {meta.MinTerm} до {meta.MaxTerm} месяцев");

        var activeLoans = await loanRepo.GetUserLoansAsync(userId);
        if (activeLoans.Count(l => l.Status == "Active") >= 3)
            return (null, "Максимум 3 активных кредита");

        var rate    = meta.MinRate + (meta.MaxRate - meta.MinRate) * 0.4m;
        var monthly = CalcMonthly(amount, rate, months);

        var loan = new Loan
        {
            UserId          = userId,
            Type            = type,
            Amount          = amount,
            InterestRate    = rate,
            TermMonths      = months,
            MonthlyPayment  = Math.Round(monthly, 2),
            RemainingAmount = amount,
            Status          = "Pending",
            Purpose         = purpose,
            CardId          = cardId > 0 ? cardId : null,
        };

        await loanRepo.CreateAsync(loan);
        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = "Заявка на кредит принята",
            Body   = $"{meta.Name} на {amount:N0} ₽ · Рассмотрение до 3 рабочих дней",
            Type   = "Loan",
            Link   = "/loans",
        });

        return (loan, null);
    }

    public async Task<(bool ok, string? error)> ApproveLoanAsync(int bankerId, int loanId, int toCardId)
    {
        var loan = await loanRepo.GetByIdAsync(loanId);
        if (loan == null)              return (false, "Заявка не найдена");
        if (loan.Status != "Pending")  return (false, "Заявка уже обработана");

        var card = await cardRepo.GetByIdAsync(toCardId);
        if (card == null || card.UserId != loan.UserId) return (false, "Карта не найдена");

        loan.Status           = "Active";
        loan.ApprovedAt       = DateTime.UtcNow;
        loan.ApprovedByUserId = bankerId;
        loan.NextPaymentDate  = DateTime.UtcNow.AddMonths(1);
        loan.CardId           = toCardId;
        await loanRepo.UpdateAsync(loan);

        card.Balance += loan.Amount;
        await cardRepo.UpdateAsync(card);

        await txRepo.CreateAsync(new Transaction
        {
            UserId      = loan.UserId,
            ToCardId    = toCardId,
            Amount      = loan.Amount,
            Type        = "Loan",
            Description = $"Выдача кредита: {LoanTypes[loan.Type].Name}",
        });

        await notifRepo.CreateAsync(new Notification
        {
            UserId = loan.UserId,
            Title  = "Кредит одобрен!",
            Body   = $"{LoanTypes[loan.Type].Name} {loan.Amount:N0} ₽ зачислен на карту.",
            Type   = "Loan",
            Link   = "/loans",
        });

        return (true, null);
    }


    public async Task<(bool ok, string? error)> RepayAsync(int userId, int loanId, decimal amount)
    {
        var loan = await loanRepo.GetByIdAsync(loanId);
        if (loan == null || loan.UserId != userId) return (false, "Кредит не найден");
        if (loan.Status != "Active")               return (false, "Кредит не активен");
        if (amount <= 0)                           return (false, "Введите сумму");
        if (amount > loan.RemainingAmount)          amount = loan.RemainingAmount;

        if (loan.CardId == null) return (false, "Карта кредита не найдена");
        var card = await cardRepo.GetByIdAsync(loan.CardId.Value);
        if (card == null || card.Balance < amount) return (false, "Недостаточно средств на карте");

        card.Balance        -= amount;
        loan.PaidAmount     += amount;
        loan.RemainingAmount -= amount;

        if (loan.RemainingAmount <= 0)
        {
            loan.RemainingAmount = 0;
            loan.Status          = "Paid";
            loan.NextPaymentDate = null;
        }
        else
        {
            loan.NextPaymentDate = DateTime.UtcNow.AddMonths(1);
        }

        await cardRepo.UpdateAsync(card);
        await loanRepo.UpdateAsync(loan);

        await txRepo.CreateAsync(new Transaction
        {
            UserId      = userId,
            FromCardId  = loan.CardId,
            Amount      = amount,
            Type        = "Loan",
            Description = $"Платёж по кредиту: {LoanTypes[loan.Type].Name}",
        });

        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = $"Платёж {amount:N0} ₽ принят",
            Body   = loan.Status == "Paid"
                ? "Кредит полностью погашен!"
                : $"Остаток: {loan.RemainingAmount:N0} ₽",
            Type   = "Loan",
            Link   = "/loans",
        });

        return (true, null);
    }

    public async Task RejectLoanAsync(int loanId)
    {
        var loan = await loanRepo.GetByIdAsync(loanId);
        if (loan == null) return;
        loan.Status = "Rejected";
        await loanRepo.UpdateAsync(loan);
        await notifRepo.CreateAsync(new Notification
        {
            UserId = loan.UserId,
            Title  = "Кредит отклонён",
            Body   = "К сожалению, ваша заявка не была одобрена.",
            Type   = "Loan",
            Link   = "/loans",
        });
    }
}

public class DepositService(IDepositRepository depositRepo, ICardRepository cardRepo,
    ITransactionRepository txRepo, INotificationRepository notifRepo)
{
    public static readonly Dictionary<string, (string Name, decimal Rate, int Term, decimal Min, decimal Max, string Description)> Plans = new()
    {
        ["Standard"] = ("Стандартный", 7.5m,  12, 10000m,  5000000m, "Ежемесячная выплата процентов"),
        ["Premium"]  = ("Премиум",     9.0m,  24, 100000m, 10000000m, "Максимальная доходность"),
        ["Flexible"] = ("Гибкий",      5.5m,  6,  5000m,   1000000m,  "Пополнение и частичное снятие"),
        ["Savings"]  = ("Накопительный",8.0m, 12, 1000m,   500000m,  "Ежемесячное пополнение"),
    };

    public async Task<(Deposit? deposit, string? error)> OpenAsync(int userId, int fromCardId, string planKey, decimal amount, bool autoRenew)
    {
        if (!Plans.TryGetValue(planKey, out var plan)) return (null, "Неверный тип вклада");
        if (amount < plan.Min) return (null, $"Минимальная сумма: {plan.Min:N0} ₽");
        if (amount > plan.Max) return (null, $"Максимальная сумма: {plan.Max:N0} ₽");

        var card = await cardRepo.GetByIdAsync(fromCardId);
        if (card == null || card.UserId != userId) return (null, "Карта не найдена");
        if (card.Balance < amount) return (null, "Недостаточно средств на карте");

        card.Balance -= amount;
        await cardRepo.UpdateAsync(card);

        var deposit = new Deposit
        {
            UserId       = userId,
            Name         = plan.Name,
            Amount       = amount,
            InterestRate = plan.Rate,
            TermMonths   = plan.Term,
            CurrentAmount= amount,
            AutoRenew    = autoRenew,
            ExpiryDate   = DateTime.UtcNow.AddMonths(plan.Term),
        };
        await depositRepo.CreateAsync(deposit);

        await txRepo.CreateAsync(new Transaction
        {
            UserId      = userId,
            FromCardId  = fromCardId,
            Amount      = amount,
            Type        = "Deposit",
            Description = $"Открытие вклада «{plan.Name}»",
        });

        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = $"Вклад «{plan.Name}» открыт",
            Body   = $"{amount:N0} ₽ · {plan.Rate}% · {plan.Term} мес.",
            Type   = "Deposit",
            Link   = "/deposits",
        });

        return (deposit, null);
    }
}

public class InvestmentService(IInvestmentRepository invRepo, ICardRepository cardRepo,
    ITransactionRepository txRepo, INotificationRepository notifRepo)
{
    public static readonly List<(string Symbol, string Name, string Type, decimal Price, decimal Change, string Logo)> Market = new()
    {
        ("SBER",  "Сбербанк",       "Stock", 285.50m,  2.1m,  ""),
        ("GAZP",  "Газпром",        "Stock", 165.30m, -0.8m,  ""),
        ("LKOH",  "Лукойл",         "Stock", 7240.0m,  1.3m,  ""),
        ("YNDX",  "Яндекс",         "Stock", 3820.0m,  3.5m,  ""),
        ("ROSN",  "Роснефть",       "Stock", 582.10m,  0.9m,  ""),
        ("MGNT",  "Магнит",         "Stock", 6120.0m, -1.2m,  ""),
        ("GMKN",  "Норильский Никель","Stock",16540m,  0.4m,  ""),
        ("VTBR",  "ВТБ",            "Stock", 2.85m,   -0.3m,  ""),
        ("BTC",   "Bitcoin",        "Crypto", 67204m,  1.2m,  ""),
        ("ETH",   "Ethereum",       "Crypto", 3481m,  -0.5m,  ""),
        ("FXUS",  "FXUS ETF",       "ETF",   93.40m,   0.7m,  ""),
        ("FXGD",  "FXGD Gold ETF",  "ETF",   1051m,    0.3m,  ""),
    };

    public async Task<(bool ok, string? error)> BuyAsync(int userId, int cardId, string symbol, decimal quantity)
    {
        var asset = Market.FirstOrDefault(m => m.Symbol == symbol);
        if (asset == default) return (false, "Инструмент не найден");

        var total = asset.Price * quantity;
        var card  = await cardRepo.GetByIdAsync(cardId);
        if (card == null || card.UserId != userId) return (false, "Карта не найдена");
        if (card.Balance < total) return (false, "Недостаточно средств");

        card.Balance -= total;
        await cardRepo.UpdateAsync(card);

        var inv = await invRepo.GetBySymbolAsync(userId, symbol);
        if (inv == null)
        {
            inv = new Investment
            {
                UserId       = userId,
                Symbol       = symbol,
                Name         = asset.Name,
                Type         = asset.Type,
                Quantity     = quantity,
                AvgPrice     = asset.Price,
                CurrentPrice = asset.Price,
                LogoUrl      = asset.Logo,
            };
            await invRepo.CreateAsync(inv);
        }
        else
        {
            inv.AvgPrice     = (inv.AvgPrice * inv.Quantity + asset.Price * quantity) / (inv.Quantity + quantity);
            inv.Quantity    += quantity;
            inv.CurrentPrice = asset.Price;
            await invRepo.UpdateAsync(inv);
        }

        await invRepo.AddTransactionAsync(new InvestmentTransaction
        {
            InvestmentId = inv.Id,
            UserId       = userId,
            Type         = "Buy",
            Quantity     = quantity,
            Price        = asset.Price,
            Total        = total,
        });

        await txRepo.CreateAsync(new Transaction
        {
            UserId      = userId,
            FromCardId  = cardId,
            Amount      = total,
            Type        = "Investment",
            Description = $"Покупка {symbol} x{quantity}",
        });

        await notifRepo.CreateAsync(new Notification
        {
            UserId = userId,
            Title  = $"Куплено {symbol} × {quantity}",
            Body   = $"{asset.Name} — {total:N0} ₽",
            Type   = "Investment",
            Link   = "/investments",
        });

        return (true, null);
    }

    public async Task<(bool ok, string? error)> SellAsync(int userId, int cardId, string symbol, decimal quantity)
    {
        var asset = Market.FirstOrDefault(m => m.Symbol == symbol);
        if (asset == default) return (false, "Инструмент не найден");

        var inv = await invRepo.GetBySymbolAsync(userId, symbol);
        if (inv == null || inv.Quantity < quantity) return (false, "Недостаточно активов");

        var total = asset.Price * quantity;
        var card  = await cardRepo.GetByIdAsync(cardId);
        if (card == null || card.UserId != userId) return (false, "Карта не найдена");

        card.Balance += total;
        await cardRepo.UpdateAsync(card);

        inv.Quantity -= quantity;

        // Save transaction BEFORE potentially deleting the investment (FK constraint)
        await invRepo.AddTransactionAsync(new InvestmentTransaction
        {
            InvestmentId = inv.Id,
            UserId       = userId,
            Type         = "Sell",
            Quantity     = quantity,
            Price        = asset.Price,
            Total        = total,
        });

        if (inv.Quantity <= 0)
            await invRepo.DeleteAsync(inv.Id);
        else
        {
            inv.CurrentPrice = asset.Price;
            await invRepo.UpdateAsync(inv);
        }

        await txRepo.CreateAsync(new Transaction
        {
            UserId      = userId,
            ToCardId    = cardId,
            Amount      = total,
            Type        = "Investment",
            Description = $"Продажа {symbol} x{quantity}",
        });

        return (true, null);
    }
}
