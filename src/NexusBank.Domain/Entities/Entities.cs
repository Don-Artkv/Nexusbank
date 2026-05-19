namespace NexusBank.Domain.Entities;

public class User
{
    public int      Id           { get; set; }
    public string   FullName     { get; set; } = "";
    public string   Phone        { get; set; } = "";
    public string   Email        { get; set; } = "";
    public string   PasswordHash { get; set; } = "";
    public string   Role         { get; set; } = "Client";
    public bool     IsBlocked    { get; set; }
    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;
    public DateTime LastLoginAt  { get; set; } = DateTime.UtcNow;
    public string   AvatarColor  { get; set; } = "#2563eb";

    public List<BankCard>   Cards        { get; set; } = new();
    public List<Transaction> Transactions { get; set; } = new();
    public List<Loan>        Loans        { get; set; } = new();
    public List<Deposit>     Deposits     { get; set; } = new();
    public List<Investment>  Investments  { get; set; } = new();
}

public class BankCard
{
    public int      Id          { get; set; }
    public int      UserId      { get; set; }
    public string   Number      { get; set; } = "";
    public string   Holder      { get; set; } = "";
    public int      ExpiryMonth { get; set; }
    public int      ExpiryYear  { get; set; }
    public string   Cvv         { get; set; } = "";
    public string   Type        { get; set; } = "Debit";
    public decimal  Balance     { get; set; }
    public string   Currency    { get; set; } = "RUB";
    public string   Status      { get; set; } = "Active";
    public string   GradientFrom{ get; set; } = "#1e3a5f";
    public string   GradientTo  { get; set; } = "#2563eb";
    public decimal  CreditLimit { get; set; }
    public bool     IsDefault   { get; set; }
    public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public List<Transaction> TransactionsFrom { get; set; } = new();
    public List<Transaction> TransactionsTo   { get; set; } = new();
}

public class Transaction
{
    public int      Id           { get; set; }
    public int      UserId       { get; set; }
    public int?     FromCardId   { get; set; }
    public int?     ToCardId     { get; set; }
    public string   ToPhone      { get; set; } = "";
    public string   ToCardNumber { get; set; } = "";
    public decimal  Amount       { get; set; }
    public string   Currency     { get; set; } = "RUB";
    public string   Type         { get; set; } = "";
    public string   Description  { get; set; } = "";
    public string   Status       { get; set; } = "Completed";
    public string   TxRef        { get; set; } = Guid.NewGuid().ToString("N")[..12].ToUpper();
    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;

    public User      User     { get; set; } = null!;
    public BankCard? FromCard { get; set; }
    public BankCard? ToCard   { get; set; }
}

public class Loan
{
    public int      Id              { get; set; }
    public int      UserId          { get; set; }
    public string   Type            { get; set; } = "Consumer";
    public decimal  Amount          { get; set; }
    public decimal  InterestRate    { get; set; }
    public int      TermMonths      { get; set; }
    public decimal  MonthlyPayment  { get; set; }
    public decimal  PaidAmount      { get; set; }
    public decimal  RemainingAmount { get; set; }
    public string   Status          { get; set; } = "Pending";
    public string   Purpose         { get; set; } = "";
    public int?     CardId          { get; set; }
    public DateTime CreatedAt       { get; set; } = DateTime.UtcNow;
    public DateTime? NextPaymentDate{ get; set; }
    public DateTime? ApprovedAt     { get; set; }
    public int?     ApprovedByUserId{ get; set; }

    public User User { get; set; } = null!;
}

public class Deposit
{
    public int      Id           { get; set; }
    public int      UserId       { get; set; }
    public string   Name         { get; set; } = "";
    public decimal  Amount       { get; set; }
    public decimal  InterestRate { get; set; }
    public int      TermMonths   { get; set; }
    public decimal  CurrentAmount{ get; set; }
    public string   Status       { get; set; } = "Active";
    public bool     AutoRenew    { get; set; }
    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;
    public DateTime ExpiryDate   { get; set; }

    public User User { get; set; } = null!;
}

public class Investment
{
    public int      Id            { get; set; }
    public int      UserId        { get; set; }
    public string   Symbol        { get; set; } = "";
    public string   Name          { get; set; } = "";
    public string   Type          { get; set; } = "Stock";
    public decimal  Quantity      { get; set; }
    public decimal  AvgPrice      { get; set; }
    public decimal  CurrentPrice  { get; set; }
    public string   LogoUrl       { get; set; } = "";
    public DateTime UpdatedAt     { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public List<InvestmentTransaction> Transactions { get; set; } = new();
}

public class InvestmentTransaction
{
    public int      Id           { get; set; }
    public int      InvestmentId { get; set; }
    public int      UserId       { get; set; }
    public string   Type         { get; set; } = "Buy";
    public decimal  Quantity     { get; set; }
    public decimal  Price        { get; set; }
    public decimal  Total        { get; set; }
    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;

    public Investment Investment { get; set; } = null!;
}

public class SupportTicket
{
    public int      Id        { get; set; }
    public int      UserId    { get; set; }
    public int?     BankerId  { get; set; }
    public string   Title     { get; set; } = "";
    public string   Message   { get; set; } = "";
    public string   Reply     { get; set; } = "";
    public string   Status    { get; set; } = "Open";
    public string   Category  { get; set; } = "General";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }

    public User User { get; set; } = null!;
}

public class Notification
{
    public int      Id        { get; set; }
    public int      UserId    { get; set; }
    public string   Title     { get; set; } = "";
    public string   Body      { get; set; } = "";
    public string   Type      { get; set; } = "Info";
    public bool     IsRead    { get; set; }
    public string   Link      { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
