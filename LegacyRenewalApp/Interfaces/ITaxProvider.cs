namespace LegacyRenewalApp;

public interface ITaxProvider
{
    decimal GetRate(string country);
    
}