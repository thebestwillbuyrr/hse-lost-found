namespace LostFound.Api;

// Демонстрационные данные для локального запуска, тестов и стенда DAST.
// Заполняются, только если задана настройка DemoSeed:Password.
// Все пользователи и вещи вымышленные.
public static class Seed
{
    public static void Fill(Store store, string password)
    {
        store.AddAccount("user1", Role.User, password);
        store.AddAccount("user2", Role.User, password);
        store.AddAccount("staff1", Role.Staff, password);
        store.AddAccount("resp1", Role.Responsible, password);

        store.AddItem(new FoundItem
        {
            Category = "Наушники",
            FoundPlace = "Аудитория 402",
            FoundOn = new DateOnly(2026, 12, 1),
            PublicDescription = "Беспроводные наушники в чёрном футляре",
            HiddenDetails = "На футляре наклейка с котом, левый наушник поцарапан",
            RegisteredBy = "staff1"
        });
        store.AddItem(new FoundItem
        {
            Category = "Студенческий билет",
            FoundPlace = "Столовая, 1 этаж",
            FoundOn = new DateOnly(2026, 12, 3),
            PublicDescription = "Студенческий билет в синей обложке",
            HiddenDetails = "Фамилия на букву К, номер заканчивается на 17",
            RegisteredBy = "staff1"
        });
        store.AddItem(new FoundItem
        {
            Category = "Зонт",
            FoundPlace = "Гардероб",
            FoundOn = new DateOnly(2026, 12, 4),
            PublicDescription = "Складной зонт",
            HiddenDetails = "Зелёный в белую клетку, сломана одна спица",
            RegisteredBy = "staff1"
        });

        store.TryAddClaim(new OwnershipClaim
        {
            ItemId = 1,
            Owner = "user1",
            Description = "Мои наушники, на футляре наклейка с котом",
            Contact = "user1@example.org",
            CreatedAt = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero)
        });
    }
}
