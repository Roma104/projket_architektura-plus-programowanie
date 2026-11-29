using System.Text.RegularExpressions;

namespace EShop.Application.Services;

public class CreditCardService
{
    public bool ValidateCard(string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
            return false;

        // Usuwamy(w senie żeby jeśli się pojawią to je ignotowało) wyłącznie dozwolone separatory: spacje i myślniki
        string cleaned = cardNumber.Replace(" ", "").Replace("-", "");

        // Sprawdzamy, czy zostały same cyfry (brak liter i innych znaków)
        if (!cleaned.All(char.IsDigit))
            return false;

        // Standard ISO/IEC 7812: od 13 do 19 cyfr 
        if (cleaned.Length < 13 || cleaned.Length > 19)
            return false;

        return IsValidLuhn(cleaned);
    }

    public string GetCardType(string? cardNumber)
    {
        if (!ValidateCard(cardNumber))
            return "Unknown";

        string cleaned = cardNumber!.Replace(" ", "").Replace("-", "");

        // Visa: zaczyna się od 4, długość 13, 16 lub 19
        if (cleaned.StartsWith("4") && (cleaned.Length == 13 || cleaned.Length == 16 || cleaned.Length == 19))
            return "Visa";

        // American Express: zaczyna się od 34 lub 37, długość 15
        if ((cleaned.StartsWith("34") || cleaned.StartsWith("37")) && cleaned.Length == 15)
            return "American Express";

        // MasterCard: prefiks 51-55 lub 2221-2720, długość 16
        if (cleaned.Length == 16)
        {
            if (Regex.IsMatch(cleaned, @"^5[1-5]") ||
                (int.TryParse(cleaned[..4], out int prefix4) && prefix4 >= 2221 && prefix4 <= 2720))
            {
                return "MasterCard";
            }
        }

        return "Unknown";
    }

    private static bool IsValidLuhn(string digits)
    {
        int sum = 0;
        bool doubleDigit = false;

        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int digit = digits[i] - '0';

            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9)
                    digit -= 9;
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }
}