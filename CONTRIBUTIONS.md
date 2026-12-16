# Вклад команды «Чемпионы»

## Распределение ответственности

| Участник | Разработка | Тесты | Проверки безопасности |
| --- | --- | --- | --- |
| M1 | Вход, проверка пароля, JWT и ограничение попыток входа | SmokeTests, PasswordTests | Анализ кода в Semgrep и проверка истории Git в Gitleaks |
| M2 | Каталог, карточки находок, скрытые приметы и доступ к заявкам | ItemVisibilityTests, ClaimAccessTests | Проверка API в OWASP ZAP без входа и с авторизацией |
| M3 | Одобрение заявок, защита от повторной выдачи и обработка одновременных запросов | IssueRulesTests и сквозной сценарий выдачи | Проверка зависимостей и Docker-образа в Trivy, анализ состава образа (SBOM) |

Каждый участник отвечает за свою часть документации, проверяет результаты своего этапа в GitHub Actions и показывает на защите один сценарий с успешным действием и один с отказом.

## Материалы для разбора

| Участник | Свойство | Автоматическая проверка |
| --- | --- | --- |
| M1 | [SR-08 и проверка хеша](tests/LostFound.Tests/PasswordTests.cs) | [Semgrep](docs/checks/rc3/sast/semgrep.json) и [Gitleaks](docs/checks/rc3/secrets/gitleaks-history.json) |
| M2 | [Видимость примет](tests/LostFound.Tests/ItemVisibilityTests.cs) и [заявок](tests/LostFound.Tests/ClaimAccessTests.cs) | [План ZAP](zap/plan-auth.yaml) и [результат](docs/checks/rc3/dast-candidate/auth.json) |
| M3 | [Однократная выдача](tests/LostFound.Tests/IssueRulesTests.cs) и [демонстрация](docs/checks/rc3/sca-sbom-image/demo.txt) | [Состав образа](docs/checks/rc3/sca-sbom-image/image.cdx.json) и [сканирование](docs/checks/rc3/sca-sbom-image/image-scan.json) |

[Общие результаты](docs/evidence-index.md) · [Решение о выпуске](docs/release-decision.md)
