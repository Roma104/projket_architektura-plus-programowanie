# Maszyna stanów, niezmienniki biznesowe i wzorce – Agregat `WritingGoal` („a pen”)

## 1. Maszyna stanów cyklu życia agregatu `WritingGoal`

```mermaid
stateDiagram-v2
    [*] --> Active : SetGoal(authorId, targetWords, period)\n[targetWords > 0 && deadline > now]

    Active --> Active : RecordProgress(deltaWords)\n[currentWords + deltaWords < targetWords]
    Active --> Completed : CompleteGoal(policy)\n[policy.IsSatisfiedBy(...) && now <= deadline]
    Active --> CancelledEarlier : CancelGoalEarlier()\n[decyzja Autora]
    Active --> Expired : MarkAsExpired(now)\n[now > deadline && currentWords < targetWords]

    Completed --> [*]
    CancelledEarlier --> [*]
    Expired --> [*]

    note right of Completed
        Zakazane w stanie Completed:
        CancelGoalEarlier() / RecordProgress()
        -> InvalidGoalStateTransitionException
    end note

    note right of Expired
        Zakazane w stanie Expired:
        CompleteGoal() / CancelGoalEarlier()
        -> InvalidGoalStateTransitionException
    end note
```

---

## 2. Katalog niezmienników biznesowych

Poniższa tabela zestawia twarde reguły biznesowe (niezmienniki) wyprowadzone z tablicy Event Stormingu aplikacji „a pen”, których weryfikacja wymaga znajomości bieżącego stanu agregatu.

| Domena / Agregat | Reguła biznesowa (Niezmiennik) | Reakcja na naruszenie (Wyjątek domenowy) |
| :--- | :--- | :--- |
| **Cele i statystyki / `WritingGoal`** | Cel może przejść w stan `Completed` wyłącznie wtedy, gdy aktualna liczba napisanych słów (`currentWords`) osiągnie próg docelowy przed upływem `Deadline`. | `GoalTargetNotReachedException` |
| **Cele i statystyki / `WritingGoal`** | Cel w stanie końcowym (`Completed`, `CancelledEarlier`, `Expired`) jest zablokowany – nie można go ponownie ukończyć, anulować ani dopisać do niego postępu. | `InvalidGoalStateTransitionException` |
| **Płatności i portfel / `Wallet`** | Kwota wypłaty z portfela lub wysłanego napiwku na kawkę (`Money`) nie może przekroczyć aktualnie dostępnego salda w portfelu użytkownika. | `InsufficientWalletFundsException` |
| **Bitwy / `WritingBattle`** | Autor nie może rozpocząć nowej bitwy pisarskiej, jeśli bierze już udział w innej aktywnej bitwie w tym samym czasie. | `ActiveBattleAlreadyExistsException` |
| **Społeczność / `Chat`** | Autor może wysłać wiadomość wyłącznie do użytkownika, z którym posiada zaakceptowaną relację znajomości (`Dodano do znajomych`). | `RecipientNotInFriendsListException` |

---

## 3. Specyfikacja scenariuszy brzegowych (Given–When–Then pod TDD)

### Scenariusz pozytywny 1 (automatyczne ukończenie celu przez politykę):
* **Given (Zakładając, że):** Cel `goal-01` znajduje się w stanie `Active`, ma próg `1000` słów, aktualny postęp `800` słów oraz `Deadline` ustawiony na jutro.
* **When (Kiedy):** Po zapisaniu rozdziału przeliczane są statystyki (`+250` słów) i wywoływana jest komenda `CompleteGoal` z polityką `WordCountGoalCompletionPolicy`.
* **Then (Wtedy):** Agregat aktualizuje postęp do `1050` słów, zmienia stan na `Completed` i emituje zdarzenie `GoalCompleted` (`Ukończono cel`).

### Scenariusz pozytywny 2 (ręczne zakończenie celu przed czasem):
* **Given (Zakładając, że):** Cel `goal-02` znajduje się w stanie `Active` z postępem `300` / `1000` słów.
* **When (Kiedy):** Autor wywołuje komendę `CancelGoalEarlier` (`Zakończ cel wcześniej`) z poziomu kalendarza.
* **Then (Wtedy):** Agregat zmienia stan na `CancelledEarlier` i emituje zdarzenie `GoalCancelledEarlier` (`Zakończono cel wcześniej`).

### Scenariusz negatywny 1 (próba przerwania już ukończonego celu):
* **Given (Zakładając, że):** Cel `goal-01` znajduje się już w stanie końcowym `Completed`.
* **When (Kiedy):** Autor próbuje wywołać komendę `CancelGoalEarlier`.
* **Then (Wtedy):** Agregat odrzuca operację wyjątkiem `InvalidGoalStateTransitionException`, a stan `Completed` pozostaje niezmieniony.

### Scenariusz negatywny 2 (próba ukończenia celu po upływie deadline'u):
* **Given (Zakładając, że):** Cel `goal-03` przekroczył `Deadline` w kalendarzu i znajduje się w stanie `Expired`.
* **When (Kiedy):** Wywołana zostaje komenda `CompleteGoal` po dopisaniu kolejnych słów w projekcie.
* **Then (Wtedy):** Agregat odrzuca nielegalne przejście wyjątkiem `InvalidGoalStateTransitionException`, a cel pozostaje w stanie `Expired`.

---

## 4. Dobór wzorców projektowych GoF w domenie: Factory Method + Strategy (Policy)

Wewnątrz agregatu `WritingGoal` zastosowano dwa wzorce wspierające model domenowy:
* **Factory Method (`SetGoal`)** – ukrywa bezparametrowy konstruktor techniczny (wymagany przez EF Core) i gwarantuje utworzenie poprawnego, aktywnego celu z zwalidowanymi Obiektami Wartości (`currentWords`, `GoalPeriod`).
* **Strategy / Policy (`IGoalCompletionPolicy`)** – enkapsuluje zmienne reguły weryfikacji ukończenia celu (np. cel na liczbę słów vs cel na liczbę rozdziałów lub serię dni pisania) zgodnie z zasadą Open/Closed. Korzeń Agregatu nadal pełni rolę strażnika niezmienników stanu.

### Kontrakt domenowy (C#)

```csharp
namespace APen.Goals.Domain.Aggregates;

public interface IGoalCompletionPolicy
{
    bool IsSatisfiedBy(WritingGoal goal, DateTime currentTime);
}

public class WritingGoal
{
    public GoalId Id { get; private set; }
    public AccountId AuthorId { get; private set; }
    public GoalStatus Status { get; private set; }
    public WordCount TargetWords { get; private set; } = default!;
    public WordCount CurrentWords { get; private set; } = default!;
    public GoalPeriod Period { get; private set; } = default!;

    private WritingGoal() { } // Konstruktor ukryty (na potrzeby EF Core)

    // Wzorzec Factory Method
    public static WritingGoal SetGoal(AccountId authorId, WordCount targetWords, GoalPeriod period)
    {
        if (targetWords.Value <= 0)
            throw new InvalidGoalTargetException(targetWords.Value);

        return new WritingGoal
        {
            Id = GoalId.New(),
            AuthorId = authorId,
            Status = GoalStatus.Active,
            TargetWords = targetWords,
            CurrentWords = WordCount.Zero(),
            Period = period
        };
    }

    // Wzorzec Strategy (Polityka domenowa) + ochrona niezmiennika stanu
    public void Complete(IGoalCompletionPolicy policy, DateTime currentTime)
    {
        if (Status != GoalStatus.Active)
            throw new InvalidGoalStateTransitionException(Id, Status, GoalStatus.Completed);

        if (!policy.IsSatisfiedBy(this, currentTime))
            throw new GoalTargetNotReachedException(Id, CurrentWords.Value, TargetWords.Value);

        Status = GoalStatus.Completed;
    }
}
```
````