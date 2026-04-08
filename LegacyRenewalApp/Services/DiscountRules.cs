using System;

namespace LegacyRenewalApp;


public class SegmentDiscountRule : IDiscountRule
{
    public (decimal Amount, string Note) Calculate(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount)
    {
        if (customer.Segment == "Silver") return (baseAmount * 0.05m, "silver discount; ");
        if (customer.Segment == "Gold") return (baseAmount * 0.10m, "gold discount; ");
        if (customer.Segment == "Platinum") return (baseAmount * 0.15m, "platinum discount; ");
        if (customer.Segment == "Education" && plan.IsEducationEligible) return (baseAmount * 0.20m, "education discount; ");
        return (0, "");
    }
}

public class TenureDiscountRule : IDiscountRule
{
    public (decimal Amount, string Note) Calculate(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount)
    {
        if (customer.YearsWithCompany >= 5) return (baseAmount * 0.07m, "long-term loyalty discount; ");
        if (customer.YearsWithCompany >= 2) return (baseAmount * 0.03m, "basic loyalty discount; ");
        return (0, "");
    }
}

public class TeamSizeDiscountRule : IDiscountRule
{
    public (decimal Amount, string Note) Calculate(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount)
    {
        if (seatCount >= 50) return (baseAmount * 0.12m, "large team discount; ");
        if (seatCount >= 20) return (baseAmount * 0.08m, "medium team discount; ");
        if (seatCount >= 10) return (baseAmount * 0.04m, "small team discount; ");
        return (0, "");
    }
}

public class LoyaltyPointsDiscountRule : IDiscountRule
{
    private readonly bool _usePoints;
    public LoyaltyPointsDiscountRule(bool usePoints) => _usePoints = usePoints;

    public (decimal Amount, string Note) Calculate(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount)
    {
        if (_usePoints && customer.LoyaltyPoints > 0)
        {
            int pointsToUse = Math.Min(customer.LoyaltyPoints, 200);
            return (pointsToUse, $"loyalty points used: {pointsToUse}; ");
        }
        return (0, "");
    }
}
