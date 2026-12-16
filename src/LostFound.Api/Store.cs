using Microsoft.AspNetCore.Identity;

namespace LostFound.Api;

public enum AddClaimResult { Ok, ItemNotFound, ItemIssued, Duplicate }

public enum ApproveResult { Ok, ClaimNotFound, ClaimNotPending, ItemAlreadyIssued }

// Данные хранятся в памяти. Все изменения идут под одним lock,
// чтобы две одновременные выдачи не отдали одну вещь двум людям.
public class Store
{
    private readonly object _lock = new();
    private readonly List<Account> _accounts = new();
    private readonly List<FoundItem> _items = new();
    private readonly List<OwnershipClaim> _claims = new();
    private readonly IPasswordHasher<Account> _hasher;
    private readonly Account _dummy = new() { Login = "", Role = Role.User };

    public Store(IPasswordHasher<Account>? hasher = null)
    {
        _hasher = hasher ?? new PasswordHasher<Account>();
        _dummy.PasswordHash = _hasher.HashPassword(_dummy, Guid.NewGuid().ToString("N"));
    }

    private int _nextItemId = 1;
    private int _nextClaimId = 1;

    public void AddAccount(string login, Role role, string password)
    {
        var account = new Account { Login = login, Role = role };
        account.PasswordHash = _hasher.HashPassword(account, password);
        lock (_lock) _accounts.Add(account);
    }

    // Для неизвестного логина и для неверного пароля ответ одинаковый: null.
    public Account? CheckPassword(string login, string password)
    {
        Account? account;
        lock (_lock) account = _accounts.FirstOrDefault(a => a.Login == login);
        // Одна проверка хеша в обеих ветках. Фиктивная запись не участвует во входе.
        var candidate = account ?? _dummy;
        var result = _hasher.VerifyHashedPassword(candidate, candidate.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : account;
    }

    public FoundItem AddItem(FoundItem item)
    {
        lock (_lock)
        {
            item.Id = _nextItemId++;
            _items.Add(item with { });
            return item;
        }
    }

    public FoundItem? FindItem(int id)
    {
        lock (_lock) return _items.FirstOrDefault(i => i.Id == id) is { } item ? item with { } : null;
    }

    public List<FoundItem> Items()
    {
        lock (_lock) return _items.Select(i => i with { }).ToList();
    }

    public AddClaimResult TryAddClaim(OwnershipClaim claim)
    {
        lock (_lock)
        {
            var item = _items.FirstOrDefault(i => i.Id == claim.ItemId);
            if (item is null) return AddClaimResult.ItemNotFound;
            if (item.Status != ItemStatus.Stored) return AddClaimResult.ItemIssued;
            if (_claims.Any(c => c.Owner == claim.Owner && c.ItemId == item.Id && c.Status == ClaimStatus.Pending))
                return AddClaimResult.Duplicate;

            claim.Id = _nextClaimId++;
            _claims.Add(claim with { });
            return AddClaimResult.Ok;
        }
    }

    public OwnershipClaim? FindClaim(int id)
    {
        lock (_lock) return _claims.FirstOrDefault(c => c.Id == id) is { } claim ? claim with { } : null;
    }

    public List<OwnershipClaim> ClaimsOf(string owner)
    {
        lock (_lock) return _claims.Where(c => c.Owner == owner).Select(c => c with { }).ToList();
    }

    public List<OwnershipClaim> ClaimsForItem(int itemId)
    {
        lock (_lock) return _claims.Where(c => c.ItemId == itemId).Select(c => c with { }).ToList();
    }

    // Одобрение заявки = выдача вещи. Проверка статусов и изменение
    // выполняются под одним lock.
    public ApproveResult Approve(int claimId, string responsible, string? comment)
    {
        lock (_lock)
        {
            var claim = _claims.FirstOrDefault(c => c.Id == claimId);
            if (claim is null) return ApproveResult.ClaimNotFound;
            if (claim.Status != ClaimStatus.Pending) return ApproveResult.ClaimNotPending;

            var item = _items.First(i => i.Id == claim.ItemId);
            if (item.Status != ItemStatus.Stored) return ApproveResult.ItemAlreadyIssued;

            claim.Status = ClaimStatus.Approved;
            claim.DecisionBy = responsible;
            claim.DecisionComment = comment;

            item.Status = ItemStatus.Issued;
            item.IssuedTo = claim.Owner;
            item.IssuedBy = responsible;
            item.IssuedAt = DateTimeOffset.UtcNow;

            // Остальные заявки на эту вещь закрываются.
            foreach (var other in _claims.Where(c => c.ItemId == item.Id && c.Status == ClaimStatus.Pending))
            {
                other.Status = ClaimStatus.Rejected;
                other.DecisionBy = responsible;
                other.DecisionComment = "Вещь выдана по другой заявке";
            }
            return ApproveResult.Ok;
        }
    }

    public bool Reject(int claimId, string responsible, string comment)
    {
        lock (_lock)
        {
            var claim = _claims.FirstOrDefault(c => c.Id == claimId);
            if (claim is null || claim.Status != ClaimStatus.Pending) return false;

            claim.Status = ClaimStatus.Rejected;
            claim.DecisionBy = responsible;
            claim.DecisionComment = comment;
            return true;
        }
    }
}
