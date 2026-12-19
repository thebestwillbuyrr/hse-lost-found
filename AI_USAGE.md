# Использование ИИ

Основной код приложения написала команда. В исходной версии Claude помогал с черновиками API, тестов, CI и документации. Ниже указаны зоны ответственности по проекту и конкретные изменения с помощью ChatGPT.

| Участник | Задача и результат | Как проверить |
|---|---|---|
| M1 | В [Store.CheckPassword](src/LostFound.Api/Store.cs) добавлен выбор фиктивной записи. В [Program.cs](src/LostFound.Api/Program.cs) настроен лимит входа. Уточнены SR-08 и D-05. | [PasswordTests](tests/LostFound.Tests/PasswordTests.cs) считает проверки хеша. [SmokeTests](tests/LostFound.Tests/SmokeTests.cs) сравнивает ответы 401 и проверяет шестой запрос. |
| M2 | В [обработчиках API](src/LostFound.Api/Program.cs) доработано создание заявки и ограничен доступ к карточке после выдачи. В D-01 и D-02 уточнены проверки ролей. | [ClaimAccessTests](tests/LostFound.Tests/ClaimAccessTests.cs) проверяет владельца, [IssueRulesTests](tests/LostFound.Tests/IssueRulesTests.cs) проверяет доступ после выдачи. |
| M3 | Доработаны [сценарий выдачи](scripts/demo.py) и Dockerfile. Для ЭК1 добавлен [тест подачи при одобрении](tests/LostFound.Tests/IssueRulesTests.cs), разобраны оба допустимых исхода в [D-04](docs/design-decisions.md#d04). | Сопоставить статусы обеих заявок, получателя и ответы 200, 404, 409 в журнале. |

В исходном проекте ChatGPT также помог с GitHub Actions, разбором отчётов и оформлением документов. При подготовке ЭК1 ChatGPT обновил паспорт, связи угроз с требованиями, сравнение решений, инструкцию и [проверку запуска](.github/workflows/ci.yml).

**Проверка человеком.** В [исходной записи команды](https://github.com/thebestwillbuyrr/hse-lost-found/blob/716f3af/AI_USAGE.md) отмечена локальная проверка ответа /health на Mac. Исполнитель по коду участника не указан. Для новых изменений личная сверка M1–M3 пока не зафиксирована. [Прогон CI](https://github.com/thebestwillbuyrr/hse-lost-found/actions/runs/50475868018) подтверждает автоматические проверки. Каждый участник отдельно сверяет свой раздел с указанным кодом и объясняет ограничения решения.
