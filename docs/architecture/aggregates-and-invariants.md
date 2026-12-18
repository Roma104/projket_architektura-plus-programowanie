# Obiekty Wartości (Value Objects) i silnie typowane identyfikatory – „a pen”(nazwa robocza)

## 1. Specyfikacja Obiektów Wartości (Value Objects)

Poniższa tabela eliminuje zjawisko *Primitive Obsession* w kluczowych obszarach domeny aplikacji „a pen” (Portfel i płatności, Cele i statystyki, Projekty i pisanie, Bitwy).

| Nazwa(Ubiquitous Language) | Składowe atrybuty i typy | Twarde reguły samowalidacji (przy tworzeniu) | Przykładowa operacja domenowa (niemutowalność) |
| :--- | :--- | :--- | :--- |
| **`Money`** | `decimal Amount`<br>`string Currency` | • `Amount < 0` ➔ odrzucane (saldo i kwota napiwku nie mogą być ujemne).<br>• `Currency` puste, null lub inne niż 3-znakowy kod ISO 4217 (np. `"PLN"`, `"EUR"`, `"USD"`) ➔ odrzucane.<br>• Więcej niż 2 miejsca po przecinku ➔ odrzucane. | `Add(Money other)` – sprawdza zgodność walut i zwraca **nową** instancję `Money` ze zsumowaną kwotą (np. księgowanie napiwku na kawkę w portfelu). |
| **`WordCount`** | `int Value` | • `Value < 0` ➔ odrzucane (liczba napisanych słów w rozdziale, celu lub bitwie nie może być ujemna). | `Add(WordCount delta)` – zwraca **nową** instancję `WordCount` powiększoną o słowa z zapisanego rozdziału (wykorzystywane przy przeliczaniu statystyk). |
| **`GoalPeriod`** | `DateTime StartDate`<br>`DateTime Deadline` | • `Deadline <= StartDate` ➔ odrzucane (termin realizacji celu w kalendarzu musi być późniejszy niż data jego rozpoczęcia).<br>• `Deadline` w przeszłości względem chwili utworzenia celu ➔ odrzucane. | `ExtendDeadline(TimeSpan extension)` – zwraca **nową** instancję `GoalPeriod` z przesuniętym terminem końcowym (bez modyfikacji starego obiektu). |
| **`BattleDuration`** | `TimeSpan Duration` | • `Duration < TimeSpan.FromMinutes(5)` ➔ odrzucane (bitwa pisarzy nie może trwać krócej niż 5 minut).<br>• `Duration > TimeSpan.FromHours(24)` ➔ odrzucane (maksymalny czas trwania pojedynczej bitwy to 24 godziny). | `ExtendBy(TimeSpan extraTime)` – zwraca **nową** instancję `BattleDuration` po walidacji, czy nowy czas nadal mieści się w limicie 24h. |
| **`EmailAddress`** | `string Value` | • Wartość pusta, `null` lub same białe znaki ➔ odrzucane.<br>• Brak poprawnego formatu adresu e-mail (brak `@` lub domeny) oraz długość > 254 znaków ➔ odrzucane. | `Normalize()` – zwraca **nową** instancję `EmailAddress` z adresem zamienionym na małe litery i usuniętymi spacjami na brzegach. |

---

## 2. Silnie typowane identyfikatory (Strongly-Typed IDs)

* **`AccountId`** – identyfikator agregatu `Konto` (kontekst: *Konta i profile*).
* **`WalletId`** – identyfikator agregatu `Portfel użytkownika` (kontekst: *Płatności i portfel*).
* **`ProjectId`** – identyfikator agregatu `Projekt` / `Historia` (kontekst: *Projekty i pisanie*).
* **`ChapterId`** – identyfikator encji `Rozdział` wewnątrz projektu (kontekst: *Projekty i pisanie*).
* **`GoalId`** – identyfikator agregatu `Cel` (kontekst: *Cele i statystyki*).
* **`BattleId`** – identyfikator agregatu `Bitwa` (kontekst: *Bitwy*).
* **`ChatId`** – identyfikator agregatu `Czat` (kontekst: *Społeczność*).
* **`FriendshipId`** – identyfikator relacji znajomości / zaproszenia (kontekst: *Społeczność*).
