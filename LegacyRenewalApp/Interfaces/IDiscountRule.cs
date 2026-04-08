
namespace LegacyRenewalApp;


public interface IDiscountRule
{
    (decimal Amount, string Note) Calculate(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount);
}