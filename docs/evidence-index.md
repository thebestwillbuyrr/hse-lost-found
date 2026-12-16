# Индекс проверок

## LF-RC3

Исходная сборка RC3 — `d9059bb01d88d431c564eea7d31d185ba1bd8bc0`. В публичную копию перенесены файлы из запусков №49803939132 и №49803939114. [Параметры запуска](checks/rc3/tests/run-info.txt) и отчёты ниже доступны без доступа к исходному репозиторию. Снимок для сдачи определяется полным SHA при передаче преподавателю.

При переносе изменились документация, отчёты и идентификаторы коммитов. Все файлы [манифеста](../SOURCE-SHA256.txt) совпали с проверенной версией побайтно. Проверка из корня проекта — `shasum -a 256 -c SOURCE-SHA256.txt`. Новый образ может получить другой ID из-за метки ревизии. Для нового запуска сверяйте ID внутри одного запуска, а проверку истории Git повторяйте после изменения истории.

| Проверка | Результат |
| --- | --- |
| Build and test | [34 из 34 тестов прошли](checks/rc3/tests/tests.trx), пропусков нет. [SDK 10.0.405](checks/rc3/tests/run-info.txt). |
| Security checks | [Демонстрация](checks/rc3/sca-sbom-image/demo.txt) прошла. После выдачи пользователь получил 404, сотрудник 200, повторная выдача вернула 409. |
| SR-08 | [Тест](../tests/LostFound.Tests/PasswordTests.cs) подтвердил одну проверку хеша и для неизвестного логина, и для неверного пароля. |
| Gitleaks | Для исходной сборки находок нет в [истории Git](checks/rc3/secrets/gitleaks-history.json) и [рабочем дереве](checks/rc3/secrets/gitleaks-tree.json). |
| [Semgrep 1.189.0](checks/rc3/sast/semgrep.json) | 0 находок, 0 ошибок анализа. |
| Зависимости | [NuGet](checks/rc3/sca-sbom-image/dotnet-vulnerable.json) и [Trivy для исходников](checks/rc3/sca-sbom-image/sca-fs.json) не выявили уязвимых зависимостей. |
| [Образ](checks/rc3/sca-sbom-image/identity.txt) и [SBOM](checks/rc3/sca-sbom-image/image.cdx.json) | [Trivy](checks/rc3/sca-sbom-image/image-scan.json) выявил 23 записи Medium, 0 High и 0 Critical. |
| ZAP | [Без входа](checks/rc3/dast-candidate/anon.json) и [с авторизацией](checks/rc3/dast-candidate/auth.json) получено по одному информационному уведомлению об операции входа. |

ID образа совпал в Trivy, [демонстрации](checks/rc3/sca-sbom-image/demo-image.txt) и [DAST](checks/rc3/dast-candidate/identity.txt). [Контрольные суммы исходников](../SOURCE-SHA256.txt) можно проверить командой `shasum -a 256 -c SOURCE-SHA256.txt`.

### Связь требований с тестами RC3

Для всех строк результаты по именам тестов находятся в [tests.trx](checks/rc3/tests/tests.trx).

| Требования | Угрозы и решения | Что проверялось |
| --- | --- | --- |
| SR-01, SR-02 | T-01, T-10, D-01, D-03 | [ItemVisibilityTests](../tests/LostFound.Tests/ItemVisibilityTests.cs) — скрытые приметы и права регистрации |
| SR-03, SR-04 | T-02, T-03, D-02 | [ClaimAccessTests](../tests/LostFound.Tests/ClaimAccessTests.cs) — чужая заявка и подмена владельца |
| SR-05, SR-06, SR-09 | T-04, T-05, T-09, D-03, D-04 | [IssueRulesTests](../tests/LostFound.Tests/IssueRulesTests.cs) — запрет повторной выдачи, конкурирующие заявки, запись получателя |
| SR-07, SR-08, SR-10 | T-06, T-08, T-07, D-03, D-05 | [SmokeTests](../tests/LostFound.Tests/SmokeTests.cs) и [PasswordTests](../tests/LostFound.Tests/PasswordTests.cs) — подпись, код ответа, хеш и шестая попытка входа |

## LF-RC2

[Манифест исходников](checks/rc2/source.sha256), [образ](checks/rc2/identity.txt), [SBOM](checks/rc2/image.cdx.json), [Trivy](checks/rc2/image-scan.json), [анонимный DAST](checks/rc2/dast/anon.json), [DAST user1](checks/rc2/dast/auth.json), [ID образа DAST](checks/rc2/dast/identity.txt). Решение относится к конкретному образу arm64.

## LF-RC1

[Состав версии](checks/container/RC1-source.sha256)

| Требование / угроза / решение | Фактическая проверка | Вывод и первичный результат |
| --- | --- | --- |
| SR-01, SR-02 / T-01, T-10 / D-01, D-03 | ItemVisibilityTests: просмотр каталога и карточки под разными ролями, регистрация находки | Код роли выбирает модель ответа. У пользователя отсутствует поле примет, персонал видит описание. [Тесты](../tests/LostFound.Tests/ItemVisibilityTests.cs), [результаты по именам](checks/tests.trx) |
| SR-03, SR-04 / T-02, T-03 / D-02 | ClaimAccessTests: владелец, другой пользователь, ответственный; игнорирование клиентского владельца и статуса | Тесты подтвердили разграничение для этих ролей. [Исходники](../tests/LostFound.Tests/ClaimAccessTests.cs), [TRX](checks/tests.trx) |
| SR-05, SR-06, SR-09 / T-04, T-05, T-09 / D-03, D-04 | IssueRulesTests: роль принимающего решение, две заявки, конкурентные запросы, запись выдачи | В наблюдаемых сценариях один победитель. Его логин записан у вещи. [Тесты](../tests/LostFound.Tests/IssueRulesTests.cs), [TRX](checks/tests.trx), [сквозная демонстрация](checks/demo.txt) |
| SR-07, SR-08, SR-10 / T-06, T-07, T-08 / D-03, D-05 | SmokeTests: отсутствие токена, подпись, успешный и неуспешный вход, шестая попытка | Нужные запреты и коды ответа проверены. [Исходники](../tests/LostFound.Tests/SmokeTests.cs), [TRX](checks/tests.trx) |
| Автоматические тесты | Linux x64, SDK 10.0.100, Release, xUnit | 33 из 33 прошли, пропущенных нет. [TRX](checks/tests.trx) |
| Сквозной сценарий | [demo.py](../scripts/demo.py) на запущенном Kestrel, отдельный процесс, localhost | Сотрудник зарегистрировал вещь, user2 подал заявку, ответственный выдал вещь. HTTP 409 при повторной выдаче. [Вывод](checks/demo.txt) |
| SAST | Semgrep 1.189.0, набор p/csharp (SHA-256 конфигурации 112d3c3fd64f58b3cff14e4863e900dca6cfa43784f92411d1c93a25f7b62c93), 27 правил, 5 файлов API | 0 результатов и 0 ошибок анализа. Бизнес-правила дополнительно проверены тестами. [JSON](checks/semgrep.json) |
| Секреты | Gitleaks 8.30.1, режим dir, поставляемое дерево файлов | [Результат проверки](checks/gitleaks-tree.json). |
| Зависимости и состав / T-12 | NuGet package list --vulnerable --include-transitive для проекта API. Syft 1.57.2 по каталогу публикации Release | NuGet не перечислил уязвимые пакеты. SBOM публикации содержит 19 записей о компонентах и файлах; базовый образ в эту область не входит. [NuGet](checks/nuget-vulnerable.json), [CycloneDX](checks/app.cdx.json) |
| Пассивный DAST | ZAP 2.17.1, два прохода: анонимный и user1. Свежий процесс API с демоданными перед каждым проходом. Планы из zap/ с локальным адресом 127.0.0.1:38083 и локальными путями вместо тома Docker | Обе программы проверок завершились успешно. Осталось информационное уведомление о запросе входа. [Анонимный отчёт](checks/anon.json), [журнал](checks/anon.log), [отчёт user1](checks/auth.json), [журнал](checks/auth.log). До/после — в [реестре](findings-register.md). |

Linux/arm64, revision=archive. ID образа в Trivy, записи сборки и DAST совпал. [ID сборки](checks/container/identity.txt), [ID DAST](checks/container/dast/identity.txt), [SBOM](checks/container/image.cdx.json), [Trivy](checks/container/image-scan.json), [ZAP без входа](checks/container/dast/anon.json), [ZAP с входом](checks/container/dast/auth.json). Оба плана завершились успешно по журналу команды. В обоих JSON остался только информационный сигнал об операции входа.
