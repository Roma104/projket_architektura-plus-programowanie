using EShop.Application.Services;

namespace EShop.Application.Tests;

public class CreditCardServiceTests
{
    private readonly CreditCardService _service = new();

    [Fact]
    public void ValidateCard_ValidVisaNumber_ReturnsTrue()
    {
        // Arrange
        string cardNumber = "4532015112830366";

        // Act
        bool result = _service.ValidateCard(cardNumber);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData("4000000000006")]                    // Min długość: 13 cyfr (Visa)
    [InlineData("4000000000000000006")]              // Max długość: 19 cyfr (Visa)
    [InlineData("4532 0151 1283 0366")]              // Separatory: spacje
    [InlineData("4532-0151-1283-0366")]              // Separatory: myślniki
    [InlineData("5100 0000-0000 0008")]              // Mieszane separatory (MasterCard)
    [InlineData("340000000000009")]                  // 15 cyfr (American Express)
    public void ValidateCard_ValidNumbersAndSeparators_ReturnsTrue(string cardNumber)
    {
        // Arrange & Act
        bool result = _service.ValidateCard(cardNumber);

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData("")]                                 // Pusty ciąg
    [InlineData("   ")]                              // Same spacje
    [InlineData(null)]                               // Null
    [InlineData("4532015112830367")]                 // Błędna suma kontrolna Luhna
    [InlineData("400000000002")]                     // Za krótki (12 cyfr)
    [InlineData("40000000000000000002")]             // Za długi (20 cyfr)
    [InlineData("453201511283036a")]                 // Znaki alfabetyczne
    [InlineData("4532_0151_1283_0366")]              // Niedozwolony separator
    public void ValidateCard_InvalidNumbers_ReturnsFalse(string? cardNumber)
    {
        // Arrange & Act
        bool result = _service.ValidateCard(cardNumber);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData("4532015112830366", "Visa")]
    [InlineData("4000000000006", "Visa")]
    [InlineData("5100000000000008", "MasterCard")]
    [InlineData("2221000000000009", "MasterCard")]
    [InlineData("340000000000009", "American Express")]
    [InlineData("370000000000002", "American Express")]
    [InlineData("4532-0151-1283-0366", "Visa")]
    public void GetCardType_ValidCardNumbers_ReturnsExpectedIssuer(string cardNumber, string expectedIssuer)
    {
        // Arrange & Act
        string result = _service.GetCardType(cardNumber);

        // Assert
        Assert.Equal(expectedIssuer, result);
    }

    [Fact]
    public void GetCardType_InvalidCardNumber_ReturnsUnknown()
    {
        // Arrange
        string invalidCard = "1234567890123456";

        // Act
        string result = _service.GetCardType(invalidCard);

        // Assert
        Assert.Equal("Unknown", result);
    }
}