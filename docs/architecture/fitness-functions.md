# Architektoniczne funkcje przystosowania (Fitness Functions) – „a pen”

---

## Etap 1: Strażnicy statyczni wewnątrz mikroserwisu (FF-01..FF-04)

| ID | Nazwa strażnika | Zakres (Warstwa / Przestrzeń nazw) | Reguła weryfikowalna (Predykat techniczny) | Jaki błąd AI / programisty zatrzymuje? | Narzędzie weryfikacji |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **FF-01** | **Czystość technologiczna warstwy Domain** | `APen.Goals.Domain`, `APen.Payments.Domain`, `APen.Projects.Domain` | Projekty `*.Domain` **nie mogą** mieć żadnych referencji do `*.Application`, `*.Infrastructure`, `*.Presentation` ani do pakietów: `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `System.Net.Http`, `Confluent.Kafka`, `MassTransit`. | Zatrzymuje wrzucanie atrybutów EF Core (`[Table]`, `[Column]`), klientów HTTP lub brokera wiadomości bezpośrednio do agregatów `WritingGoal` i `Wallet`. | `NetArchTest.Rules` (`CleanArchitectureGuardTests`) |
| **FF-02** | **Enkapsulacja niezmienników w agregatach i Value Objects** | Encje, agregaty i Value Objects w `*.Domain` (`WritingGoal`, `Wallet`, `WritingBattle`, `Money`, `WordCount`, `GoalPeriod`) | Żadna właściwość (`PropertyInfo`) w agregatach i Value Objects **nie może** posiadać publicznego mutowalnego settera (`MethodAttributes.Public` na `SetMethod`, z wyłączeniem `init` w niemutowalnych rekordach). Zmiana stanu zachodzi wyłącznie przez metody domenowe (`SetGoal`, `Complete`, `CancelEarlier`). | Zatrzymuje obejście maszyny stanów i niezmienników z Lab 2 (np. ręczne `goal.Status = GoalStatus.Completed` bez sprawdzenia `IGoalCompletionPolicy` lub zmianę salda `Wallet` bez walidacji `InsufficientWalletFundsException`). | `NetArchTest.Rules` + refleksja w xUnit |
| **FF-03** | **Izolacja warstwy Application i hermetyzacja CQRS** | `APen.Goals.Application`, `APen.Payments.Application` | Projekty `*.Application` **nie mogą** zależeć od `*.Infrastructure` ani `*.Presentation`. Wszystkie klasy o nazwach kończących się na `CommandHandler` lub `QueryHandler` (np. `SetGoalCommandHandler`, `RecordGoalProgressCommandHandler`) muszą być `internal sealed`. | Zatrzymuje wyciek szczegółów bazy danych do przypadków użycia oraz bezpośrednie wywoływanie handlerów CQRS z kontrolerów z pominięciem mediatora i pipeline'u walidacji. | `NetArchTest.Rules` (`CleanArchitectureGuardTests`) |
| **FF-04** | **Szczelność granicy Anti-Corruption Layer (ACL)** | `APen.Payments.Infrastructure.Acl` oraz `APen.Payments.Domain.Ports` | Wszystkie typy integracyjne zewnętrznej bramki płatniczej (`ExternalChargeResponse`, `ExternalErrorResponse`, `PaymentGatewayTranslator`, `PaymentGatewayHttpAdapter`) muszą być `internal` i znajdować się wyłącznie w `APen.Payments.Infrastructure.Acl`. Żaden typ z `*.Domain` ani `*.Application` (w tym `IPaymentGatewayPort`) nie może się do nich odwoływać. | Zatrzymuje skażenie języka domenowego „a pen” obcymi typami bramki płatniczej (np. wyciek `amount_minor_units` lub `error_code` zamiast Value Object `Money` i wyjątku `PaymentRejectedException`). | `NetArchTest.Rules` (`CleanArchitectureGuardTests`) |

---

## Etap 2: Autonomia między mikroserwisami i funkcje dynamiczne (FF-05..FF-07)

### 2.1. Strażnik izolacji między mikroserwisami (FF-05)

| ID | Nazwa strażnika | Zakres (Warstwa / Przestrzeń nazw) | Reguła weryfikowalna (Predykat techniczny) | Jaki błąd AI / programisty zatrzymuje? | Narzędzie weryfikacji |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **FF-05** | **Izolacja między mikroserwisami w kodzie i bazie danych** | `src/Services/Goals/*`, `src/Services/Projects/*`, `src/Services/Payments/*` oraz schematy baz danych (`goals.*`, `projects.*`, `payments.*`) | **Kod:** Projekty `APen.Goals.*` nie mogą mieć referencji `<ProjectReference>` ani `using` do `APen.Projects.*` lub `APen.Payments.*` (jedyny jawny wyjątek to `APen.SharedKernel` z `WordCount` i `AccountId`).<br>**Baza danych:** Każdy mikroserwis ma własną bazę/schemat; zakaz kluczy obcych (`sys.foreign_keys = 0` między schematami) oraz zapytań `JOIN` przekraczających granice mikroserwisów. | Zatrzymuje sklejenie mikroserwisów w rozproszony monolit w jednym repozytorium (np. bezpośredni `<ProjectReference>` z `Projects` do `Goals.Domain` lub `JOIN` między tabelami `projects.Chapters` i `goals.WritingGoals`). | `NetArchTest.Rules` + skrypt kontrolny SQL (`sys.foreign_keys`) w CI |

---

### 2.2. Dynamiczne i kontraktowe funkcje przystosowania (FF-06..FF-07)

| ID | Nazwa strażnika | Klasyfikacja (3 osie) | Mierzalny próg (SLO) / Warunek zaliczenia | Kiedy się uruchamia i co robi przy naruszeniu? | Narzędzie weryfikacji |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **FF-06** | **Zgodność kontraktu HTTP z OpenAPI 3.1** | Atomowa + Dynamiczna + Wyzwalana | **100% zgodności** statusów HTTP, nagłówków (`application/problem+json`), schematów JSON i ograniczeń Value Objects odpowiedzi `/api/v1/goals/*` z plikiem `docs/contracts/openapi-goals.yaml`. | Uruchamiana w potoku CI podczas testów kontraktowych. Naruszenie przerywa build i blokuje publikację obrazu Docker. | `Testcontainers` + `WebApplicationFactory` / `Spectral` |
| **FF-07** | **Budżet wydajności, niezawodności i idempotentności** | Holistyczna + Dynamiczna + Ciągła | Dla `POST /api/v1/goals/{goalId}/progress` i `POST /api/v1/goals`: czas odpowiedzi **p95 < 400 ms**, odsetek błędów **HTTP 5xx < 0,5%** w oknie 5-minutowym oraz **0 duplikatów** przy ponowieniu żądania z tym samym `Idempotency-Key`. | Monitorowana ciągle na produkcji oraz weryfikowana w testach obciążeniowych i integracyjnych. Przekroczenie progu wyzwala alert SLO i bezpiecznik (*Circuit Breaker*). | `OpenTelemetry` / `Prometheus` + `k6` + `Testcontainers` |

---

### 2.3. Rozmieszczenie strażników na granicach mikroserwisów

```mermaid
flowchart TB
    subgraph ProjectsService["Mikroserwis: APen.Projects (Projekty i pisanie)"]
        direction TB
        P_App["APen.Projects.Application\n(HttpGoalsAdapter)"]
        P_Dom["APen.Projects.Domain\n[FF-01: zero EF/HTTP]\n[FF-02: zero public set]"]
        P_DB[("projects_db\n(schemat projects.*)")]
        P_App --> P_Dom
        P_App --> P_DB
    end

    subgraph GoalsService["Autonomiczny Mikroserwis: APen.Goals (Cele i statystyki)"]
        direction TB
        G_Pres["APen.Goals.Presentation\n(Kontrakt OpenAPI 3.1: /api/v1/goals/*)\n[FF-06: 100% zgodności z openapi-goals.yaml]\n[FF-07: p95 < 400 ms, 5xx < 0,5%, 0 duplikatów]"]
        G_App["APen.Goals.Application\n(CQRS Handlers)\n[FF-03: internal sealed, brak ref. do Infra/Pres]"]
        G_Dom["APen.Goals.Domain\n(WritingGoal, WordCount, GoalPeriod)\n[FF-01: zero EF/HTTP]\n[FF-02: zero public set]"]
        G_Infra["APen.Goals.Infrastructure\n(GoalsDbContext)"]
        G_DB[("goals_db\n(schemat goals.*)")]

        G_Pres --> G_App
        G_App --> G_Dom
        G_Infra --> G_App
        G_Infra --> G_DB
    end

    subgraph PaymentsAcl["Granica ACL: APen.Payments"]
        direction TB
        Pay_Port["IPaymentGatewayPort\n(Domain)"]
        Pay_Acl["APen.Payments.Infrastructure.Acl\n[FF-04: internal DTO & Adapter]"]
        Ext(["Bramka płatnicza"])
        Pay_Port -.-> Pay_Acl --> Ext
    end

    P_App == "DOZWOLONE (FF-05, FF-06, FF-07):\nHTTP POST /api/v1/goals/{goalId}/progress\n(kontrakt OpenAPI + Idempotency-Key)" ==> G_Pres
    P_DB -. "ZABRONIONE (FF-05):\nzero <ProjectReference> w kodzie\noraz zero FK/JOIN między bazami" .-x G_DB
```
