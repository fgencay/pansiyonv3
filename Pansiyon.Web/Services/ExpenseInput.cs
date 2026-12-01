using System.ComponentModel.DataAnnotations;
using Pansiyon.Web.Data;
namespace Pansiyon.Web.Services;
public class ExpenseInput : IValidatableObject
{
    [EnumDataType(typeof(ExpenseCategory))] public ExpenseCategory Category { get; set; }
    [Range(typeof(decimal), "0.01", "100000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Tutar sıfırdan büyük ve en fazla 100.000.000 olmalıdır.")] public decimal Amount { get; set; }
    [DataType(DataType.Date)] public DateOnly Date { get; set; } = BusinessDate.Today;
    [Required(ErrorMessage = "Açıklama girin."), StringLength(300)] public string Description { get; set; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (decimal.Round(Amount, 2) != Amount) yield return new("Tutar en fazla iki ondalık basamak içerebilir.", [nameof(Amount)]);
    }
}
public static class Labels
{
    public static string Category(ExpenseCategory category) => category switch
    {
        ExpenseCategory.Food => "Gıda", ExpenseCategory.Beverage => "İçecek", ExpenseCategory.Snacks => "Atıştırmalık",
        ExpenseCategory.Electricity => "Elektrik", ExpenseCategory.Water => "Su", ExpenseCategory.Internet => "İnternet",
        ExpenseCategory.Salary => "Personel maaşı", _ => "Diğer"
    };
}
