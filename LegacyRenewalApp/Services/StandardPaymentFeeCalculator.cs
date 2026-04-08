using System;

namespace LegacyRenewalApp;


public class StandardPaymentFeeCalculator : IPaymentFeeCalculator
{
    public decimal CalculateFee(string method, decimal amount) => method.ToUpper() switch
    {
        "CARD" => amount * 0.02m,
        "BANK_TRANSFER" => amount * 0.01m,
        "PAYPAL" => amount * 0.035m,
        "INVOICE" => 0m,
        _ => throw new ArgumentException("Unsupported payment method")
    };

    public string GetNote(string method) => method.ToUpper() switch
    {
        "CARD" => "card payment fee; ",
        "BANK_TRANSFER" => "bank transfer fee; ",
        "PAYPAL" => "paypal fee; ",
        _ => "invoice payment; "
    };
}
