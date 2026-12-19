# Команда «Чемпионы» · ЭК1

Роли сохранены из [исходного распределения](https://github.com/thebestwillbuyrr/hse-lost-found/blob/716f3af/CONTRIBUTIONS.md). Каждая строка указывает предмет ответственности и способ проверить результат на защите.

| Участник | Результат | Где проверить |
|---|---|---|
| M1 | Разделение открытых и защищённых маршрутов, проверка роли в JWT | [D-03](docs/design-decisions.md#d03), [Tokens.cs](src/LostFound.Api/Tokens.cs), тест Forged_Token_Returns_401 |
| M1 | Одинаковый отказ для неизвестного логина и неверного пароля, ограничение частоты входа | [D-05](docs/design-decisions.md#d05), [счётчик вызовов](tests/LostFound.Tests/PasswordTests.cs), [граница 429](tests/LostFound.Tests/SmokeTests.cs) |
| M2 | Раздельные представления находки для посетителя и персонала | [D-01](docs/design-decisions.md#d01), [ItemPublicDto и ItemStaffDto](src/LostFound.Api/Model.cs), [проверки выдаваемых полей](tests/LostFound.Tests/ItemVisibilityTests.cs) |
| M2 | Владелец из токена и защита контактов при смене номера заявки | [D-02](docs/design-decisions.md#d02), [проверка чужой заявки и подставленного автора](tests/LostFound.Tests/ClaimAccessTests.cs) |
| M3 | Закрытие конкурирующих заявок и фиксация получателя | [D-04](docs/design-decisions.md#d04), [Store.Approve](src/LostFound.Api/Store.cs), [проверка одного победителя](tests/LostFound.Tests/IssueRulesTests.cs) |
| M3 | Проверка итогов выдачи с разными ролями | [Сквозной сценарий](scripts/demo.py), [проверка в CI](.github/workflows/ci.yml) |

Исходное приложение перенесено одним [коммитом](https://github.com/thebestwillbuyrr/hse-lost-found/commit/716f3af44ec518a0ea9a9a2ed24d2e95e2560bf4). Он сохраняет файлы, но по нему нельзя установить индивидуальное авторство строк. Новая ветка отражает подготовку к экзамену. [Дополнительный тест и запуск](https://github.com/thebestwillbuyrr/hse-lost-found/commit/2f4dfdda6c34ff79701a7d2369ad24f142368887), [уточнение требований](https://github.com/thebestwillbuyrr/hse-lost-found/commit/3988e88) и [сравнение решений](https://github.com/thebestwillbuyrr/hse-lost-found/commit/8729846) подготовлены с помощью ИИ. [Подробности проверки](AI_USAGE.md).
