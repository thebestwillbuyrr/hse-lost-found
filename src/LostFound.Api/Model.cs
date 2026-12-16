namespace LostFound.Api;

public enum Role { User, Staff, Responsible }

public enum ItemStatus { Stored, Issued }

public enum ClaimStatus { Pending, Approved, Rejected }

public class Account
{
    public required string Login { get; init; }
    public required Role Role { get; init; }
    public string PasswordHash { get; set; } = "";
}

// Находка. HiddenDetails — приметы, по которым ответственный проверяет заявку.
// Их нельзя показывать обычному пользователю, иначе любой опишет вещь «правильно».
public record FoundItem
{
    public int Id { get; set; }
    public required string Category { get; init; }
    public required string FoundPlace { get; init; }
    public DateOnly FoundOn { get; init; }
    public required string PublicDescription { get; init; }
    public required string HiddenDetails { get; init; }
    public required string RegisteredBy { get; init; }
    public ItemStatus Status { get; set; } = ItemStatus.Stored;
    public string? IssuedTo { get; set; }
    public string? IssuedBy { get; set; }
    public DateTimeOffset? IssuedAt { get; set; }
}

// Заявка пользователя: «эта вещь моя».
public record OwnershipClaim
{
    public int Id { get; set; }
    public int ItemId { get; init; }
    public required string Owner { get; init; }
    public required string Description { get; init; }
    public required string Contact { get; init; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;
    public string? DecisionBy { get; set; }
    public string? DecisionComment { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}

// Что приходит от клиента. Полей Owner, Status, RegisteredBy здесь нет:
// их сервер заполняет сам.
public record LoginRequest(string? Login, string? Password);
public record NewItemRequest(string? Category, string? FoundPlace, DateOnly? FoundOn,
    string? PublicDescription, string? HiddenDetails);
public record NewClaimRequest(int ItemId, string? Description, string? Contact);
public record DecisionRequest(string? Comment);

// Что уходит клиенту.
public record ItemPublicDto(int Id, string Category, string FoundPlace, DateOnly FoundOn,
    string PublicDescription, ItemStatus Status)
{
    public static ItemPublicDto From(FoundItem i) =>
        new(i.Id, i.Category, i.FoundPlace, i.FoundOn, i.PublicDescription, i.Status);
}

public record ItemStaffDto(int Id, string Category, string FoundPlace, DateOnly FoundOn,
    string PublicDescription, string HiddenDetails, ItemStatus Status, string RegisteredBy,
    string? IssuedTo, string? IssuedBy, DateTimeOffset? IssuedAt)
{
    public static ItemStaffDto From(FoundItem i) =>
        new(i.Id, i.Category, i.FoundPlace, i.FoundOn, i.PublicDescription, i.HiddenDetails,
            i.Status, i.RegisteredBy, i.IssuedTo, i.IssuedBy, i.IssuedAt);
}

public record ClaimDto(int Id, int ItemId, string Owner, string Description, string Contact,
    ClaimStatus Status, string? DecisionComment, DateTimeOffset CreatedAt)
{
    public static ClaimDto From(OwnershipClaim c) =>
        new(c.Id, c.ItemId, c.Owner, c.Description, c.Contact, c.Status, c.DecisionComment, c.CreatedAt);
}
