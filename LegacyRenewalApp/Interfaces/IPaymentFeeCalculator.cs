namespace LegacyRenewalApp;


public interface IPaymentFeeCalculator
{
    decimal CalculateFee(string method, decimal amount);
    string GetNote(string method);
    
}