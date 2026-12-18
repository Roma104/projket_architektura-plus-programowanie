# Strategiczny projekt domeny – Mapa Kontekstów i ACL („a pen”)

## Etap 1: Klasyfikacja poddomen i Bounded Context Canvas

### 1.1. Klasyfikacja poddomen (Bounded Contexts)

| Kontekst | Klasyfikacja (Core / Supporting / Generic) | Główne agregaty (z Lab 2) | Uzasadnienie biznesowe | Mikroarchitektura wewnątrz modułu |
| :--- | :--- | :--- | :--- | :--- |
| **Projekty i pisanie** | **Core** | `Project` (z encją `Chapter`) | Główna przewaga rynkowa „a pen”: architektura *Local-First* (teksty bezpiecznie na urządzeniu autora), zarządzanie rozdziałami, import historii oraz eksport do PDF bez uzależnienia od chmury. | **Rich Domain Model + Clean Architecture** – pozwala odizolować logikę zarządzania strukturą projektów od technicznych szczegółów lokalnego zapisu plików i generatora PDF. |
| **Cele i statystyki** | **Core** | `WritingGoal`, `Statistics` | Kluczowy wyróżnik motywacyjny aplikacji: kalendarz deadline'ów, automatyczne przeliczanie postępów po zapisaniu rozdziału i wymienne polityki ukończenia celów. | **Rich Domain Model + Clean Architecture** – niezbędne do bezpiecznego utrzymania maszyny stanów celu, niezmienników oraz wzorca Strategy/Policy. |
| **Bitwy** | **Core** | `WritingBattle` | Unikalna grywalizacja wyróżniająca „a pen” na tle zwykłych edytorów tekstu(chociaż są podobne serwisy) – rywalizacja autorów na liczbę napisanych słów w ograniczonym oknie czasowym. | **Rich Domain Model + Clean Architecture** – złożone reguły biznesowe (blokada równoległych bitew, limity czasu `BattleDuration`, rozstrzyganie remisów i wygranych). |
| **Społeczność** | **Supporting** | `Chat`, `Friendship` | Wspiera retencję użytkowników (zaproszenia do znajomych, obserwowanie historii, czat), ale samo w sobie nie stanowi głównego powodu wyboru aplikacji. | **Transaction Script / Active Record** – przeważają proste operacje CRUD na relacjach i wiadomościach z niewielką liczbą reguł domenowych. |
| **Konta i profile** | **Generic** | `Account` | Standardowy problem rejestracji, logowania i zarządzania profilem, rozwiązywany identycznie w większości systemów webowych. | **Transaction Script / Active Record** – prosta obsługa danych konta, najlepiej oparta o gotowy mechanizm uwierzytelniania (np. ASP.NET Core Identity). |
| **Płatności i portfel** | **Generic** | `Wallet` | Obsługa napiwków „na kawkę”, podpinania kart i wypłat to typowy problem domenowy, w którym krytyczne procesowanie pieniędzy delegowane jest do zewnętrznej bramki płatniczej. | **Rich Domain Model + Heksagon (Porty i Adaptery)** – prosta domena portfela z jednym krytycznym niezmiennikiem salda (`Money`), silnie izolowana od zewnętrznej bramki przez ACL. |

---

### 1.2. Bounded Context Canvas – `Cele i statystyki` (Core Domain)

| Element karty | Specyfikacja dla kontekstu `Cele i statystyki` |
| :--- | :--- |
| **Nazwa i cel biznesowy** | **Cele i statystyki** – motywowanie autorów do regularnego pisania poprzez planowanie celów słownych w kalendarzu, śledzenie deadlinów oraz automatyczne przeliczanie statystyk postępu. |
| **Klasyfikacja strategiczna** | **Core Domain** (kluczowy wyróżnik produktu). |
| **Słownik (Ubiquitous Language)** | 1. **`WritingGoal` (Cel pisarski)** – zobowiązanie autora do napisania określonej liczby słów w zadanym przedziale czasu.<br>2. **`CurrentWords`** – liczba słów napisanych wyłącznie w ramach bieżącego celu (niezależna od historycznej puli słów na koncie).<br>3. **`GoalPeriod` (Okres celu)** – niemutowalny przedział czasu wyznaczony przez `StartDate` i `Deadline` w kalendarzu.<br>4. **`WordCount`** – nieujemna liczba słów będąca podstawową jednostką miary postępu.<br>5. **`GoalCompletionPolicy` (Polityka ukończenia celu)** – wymienna reguła biznesowa decydująca, czy cel można uznać za zrealizowany. |
| **Reguły biznesowe** | • Cel przechodzi w `Completed` wyłącznie, gdy `CurrentWords >= TargetWords` przed upływem `Deadline` (`GoalTargetNotReachedException`).<br>• Cel w stanie końcowym (`Completed`, `CancelledEarlier`, `Expired`) jest zablokowany przed dalszymi zmianami (`InvalidGoalStateTransitionException`).<br>• `Deadline` musi być późniejszy niż `StartDate` i nie może leżeć w przeszłości przy tworzeniu celu. |
| **Komendy i zapytania przychodzące** | **Komendy:** `SetGoal` (Wyznacz cel), `SetDeadline` (Wyznacz deadline), `RecalculateStatistics` (Przelicz statystyki), `CompleteGoal` (Ukończ cel), `CancelGoalEarlier` (Zakończ cel wcześniej).<br>**Zapytania (Read Models):** `GetAuthorCalendarView`, `GetActiveGoalProgress`, `GetWritingStatisticsSummary`. |
| **Zdarzenia wychodzące** | `GoalSet` (Wyznaczono cel), `DeadlineSet` (Wyznaczono deadline), `StatisticsRecalculated` (Przeliczono statystyki), `GoalCompleted` (Ukończono cel), `GoalCancelledEarlier` (Zakończono cel wcześniej). |
| **Zależności** | **Konteksty:** *Projekty i pisanie* (nasłuchiwanie zdarzenia `ChapterSaved` w celu aktualizacji statystyk), *Konta i profile* (identyfikacja autora przez `AccountId`), *Bitwy* (współdzielenie typu `WordCount` przez Shared Kernel).<br>**Systemy zewnętrzne:** brak bezpośrednich zależności. |

---

## Etap 2: Diagram Context Map

```mermaid
flowchart LR
    Konta["Konta i profile\n(Generic)"]
    Projekty["Projekty i pisanie\n(Core)"]
    Cele["Cele i statystyki\n(Core)"]
    Bitwy["Bitwy\n(Core)"]
    Spolecznosc["Społeczność\n(Supporting)"]
    Platnosci["Płatności i portfel\n(Generic)"]
    Bramka(["Bramka płatnicza\n(System zewnętrzny)"])

    Projekty -- "[U] -> [D]\nOpen Host Service +\nPublished Language" --> Cele
    Konta -- "[U] -> [D]\nConformist" --> Spolecznosc
    Spolecznosc -- "[U] -> [D]\nCustomer–Supplier" --> Bitwy
    Cele <-- "Shared Kernel\n(WordCount, AccountId)" --> Bitwy
    Bramka -- "[U] -> [D]\nAnti-Corruption Layer" --> Platnosci
    Projekty -. "Separate Ways\n(brak zależności)" .- Platnosci
```

### Zawartość `Shared Kernel`
Współdzielony kod między kontekstami **Cele i statystyki** oraz **Bitwy** ograniczony jest wyłącznie do małych, stabilnych i niemutowalnych typów (brak encji i agregatów):
* Obiekt Wartości `WordCount`,
* Silnie typowany identyfikator `AccountId`.

### Tabela uzasadnień relacji

| Relacja (`[U]` -> `[D]`) | Wzorzec relacji | Kto dyktuje model? | Uzasadnienie wyboru wzorca | Główne ryzyko |
| :--- | :--- | :--- | :--- | :--- |
| **Projekty i pisanie** `[U]` -> **Cele i statystyki** `[D]` | **Open Host Service + Published Language** | *Projekty i pisanie* (poprzez jawny kontrakt zdarzeń) | Moduł pisania (Local-First) publikuje ustandaryzowane zdarzenie `ChapterSaved` zawierające jedynie metadane (`ProjectId`, `deltaWords`), dzięki czemu *Cele i statystyki* nie znają wewnętrznej struktury tekstu. | Konieczność wersjonowania schematu zdarzeń przy zmianie formatu metadanych. |
| **Konta i profile** `[U]` -> **Społeczność** `[D]` | **Conformist** | *Konta i profile* | *Konta i profile* to prosta poddomena Generic. *Społeczność* przyjmuje gotowy model identyfikacji użytkownika (`AccountId`, podstawowy profil) bez budowania kosztownej warstwy tłumaczącej. | Zmiany w modelu profilu w *Kontach* mogą wymusić dostosowania w *Społeczności*. |
| **Społeczność** `[U]` -> **Bitwy** `[D]` | **Customer–Supplier** | Wspólnie (*Społeczność* dostarcza API pod potrzeby *Bitew*) | *Bitwy* (Core) potrzebują sprawdzać relacje znajomości i zapraszać przeciwników – zespół *Społeczności* traktuje *Bitwy* jako klienta i dostarcza dedykowany kontrakt zapytań. | Opóźnienia w rozwoju *Bitew*, jeśli zespół *Społeczności* nie dostarczy na czas zmian w API. |
| **Cele i statystyki** <-> **Bitwy** | **Shared Kernel** | Oba konteksty wspólnie | Oba konteksty rdzeniowe operują na dokładnie tej samej definicji `WordCount` i `AccountId` – współdzielenie tych dwóch małych typów eliminuje duplikację logiki walidacji słów. | Sprzężenie wydań (każda zmiana w `WordCount` wymaga przebudowania i przetestowania obu modułów). |
| **Bramka płatnicza** `[U]` -> **Płatności i portfel** `[D]` | **Anti-Corruption Layer (ACL)** | *Bramka płatnicza* (zewnętrzny dostawca) | Zewnętrzne API płatnicze używa własnego żargonu (grosze jako `int`, techniczne kody błędów, webhooki). ACL chroni domenę portfela i obiekt `Money` przed skażeniem obcym modelem. | Dodatkowy koszt implementacji i utrzymania warstwy tłumaczącej (Translator + Adapter). |
| **Projekty i pisanie** <-> **Płatności i portfel** | **Separate Ways** | Brak zależności | Proces pisania tekstów lokalnie i proces przesyłania napiwków „na kawkę” są biznesowo niezależne – brak integracji upraszcza architekturę. | Ewentualna minimalna duplikacja informacji o autorze w widokach UI. |

---

## Etap 3: Specyfikacja Anti-Corruption Layer (`Płatności i portfel` <-> `Bramka płatnicza`)

### 3.1. Diagram przepływu (z uwzględnieniem ścieżki błędu)

```mermaid
sequenceDiagram
    participant App as WalletService (Domena)
    participant Port as IPaymentGatewayPort (Port domenowy)
    participant Trans as PaymentGatewayTranslator (Translator ACL)
    participant Adapter as PaymentGatewayHttpAdapter (Adapter)
    participant Ext as Bramka płatnicza (System zewnętrzny)

    App->>Port: TransferTipAsync(walletId, recipientId, Money)
    Port->>Trans: Przetłumacz żądanie na kontrakt zewnętrzny
    Trans->>Adapter: SendChargeRequest(amountMinorUnits, currencyCode)
    Adapter->>Ext: POST /v1/charges

    alt Transakcja zaakceptowana
        Ext-->>Adapter: 200 OK { "tx_id": "ch_991", "status": "SUCCEEDED" }
        Adapter-->>Trans: ExternalChargeResponse
        Trans-->>Port: PaymentReceipt (ExternalTransactionId)
        Port-->>App: Sukces -> Zdarzenie: Otrzymano napiwek na kawkę
    else Transakcja odrzucona (ścieżka błędu)
        Ext-->>Adapter: 402 Payment Required { "error_code": "CARD_DECLINED" }
        Adapter-->>Trans: ExternalErrorResponse
        Trans-->>Port: Mapuj błąd na wyjątek domenowy
        Port-->>App: throw PaymentRejectedException -> Zdarzenie: Transakcja została odrzucona
    end
```

---

### 3.2. Port domenowy w C# (`IPaymentGatewayPort`)

Interfejs zdefiniowany w warstwie domenowej/aplikacyjnej kontekstu *Płatności i portfel* – operuje wyłącznie na języku Ubiquitous Language i typach z Lab 2 (`Money`, `WalletId`, `AccountId`):

```csharp
namespace APen.Payments.Domain.Ports;

public interface IPaymentGatewayPort
{
    Task<ExternalTransactionId> ChargeTipAsync(
        WalletId senderWalletId,
        AccountId recipientId,
        Money tipAmount,
        CancellationToken cancellationToken = default);

    Task<ExternalTransactionId> RequestPayoutAsync(
        WalletId walletId,
        Money payoutAmount,
        CancellationToken cancellationToken = default);

    Task AttachPaymentCardAsync(
        WalletId walletId,
        string tokenizedCardReference,
        CancellationToken cancellationToken = default);
}
```

---

### 3.3. Tabela mapowania (Obcy model -> Model domenowy „a pen”)

| Obcy element z Bramki płatniczej | Odpowiednik w modelu domenowym „a pen” | Rola Translator'a ACL |
| :--- | :--- | :--- |
| `amount_minor_units` (`long`, np. `1500` groszy) + `currency_code` (`string`, np. `"pln"`) | **`Money`** (Value Object z Lab 2, np. `Money.Of(15.00m, "PLN")`) | Przelicza jednostki najmniejsze na `decimal` (dzielenie przez 100), normalizuje kod waluty do wielkich liter ISO 4217 i uruchamia samowalidację `Money`. |
| `error_code: "CARD_DECLINED"` / `"INSUFFICIENT_FUNDS"` | **`PaymentRejectedException`** | Tłumaczy techniczny kod błędu HTTP 402 na wyjątek domenowy prowadzący do zdarzenia `Transakcja została odrzucona`. |
| `status: "EXPIRED_TIMEOUT"` / `"ABORTED"` | **`PaymentInterruptedException`** | Tłumaczy przerwanie sesji w bramce na wyjątek domenowy uruchamiający ścieżkę `Transakcja została przerwana` i zwolnienie blokady środków. |
| `tx_id` (`string`, np. `"ch_3Q9x..."`) | **`ExternalTransactionId`** (silnie typowany wrapper) | Izoluje format tekstowy identyfikatora dostawcy od wewnętrznych identyfikatorów portfela (`WalletId`). |
