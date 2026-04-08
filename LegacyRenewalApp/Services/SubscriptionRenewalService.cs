using System;
using System.Collections.Generic;

namespace LegacyRenewalApp;

public class SubscriptionRenewalService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ISubscriptionPlanRepository _planRepository;
    private readonly IBillingService _billingService;
    private readonly ITaxProvider _taxProvider;
    private readonly IPaymentFeeCalculator _paymentFeeCalculator;
    
    // pod ewentualne testy nie odpalajacy maili itd
    public SubscriptionRenewalService(
        ICustomerRepository customerRepository, 
        ISubscriptionPlanRepository planRepository, 
        IBillingService billingService,
        ITaxProvider taxProvider,
        IPaymentFeeCalculator paymentFeeCalculator)
    {
        _customerRepository = customerRepository;
        _planRepository = planRepository;
        _billingService = billingService;
        _taxProvider = taxProvider;
        _paymentFeeCalculator = paymentFeeCalculator;
    }

    //domyslny dzialajacy z program.cs
    public SubscriptionRenewalService() : this(
        new CustomerRepository(), 
        new SubscriptionPlanRepository(), 
        new LegacyBillingServiceAdapter(),
        new CountryTaxProvider(),
        new StandardPaymentFeeCalculator())
    {
    }

    public RenewalInvoice CreateRenewalInvoice(
        int customerId,
        string planCode,
        int seatCount,
        string paymentMethod,
        bool includePremiumSupport,
        bool useLoyaltyPoints)
    {
        ValidateInput(customerId, planCode, seatCount, paymentMethod);
        
        var customer = _customerRepository.GetById(customerId);
        var plan = _planRepository.GetByCode(planCode.Trim().ToUpperInvariant());

        if (!customer.IsActive)
            throw new InvalidOperationException("Inactive customers cannot renew subscriptions");

        decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
        
        var (discountAmount, discountNotes) = CalculateDiscounts(customer, plan, baseAmount, seatCount, useLoyaltyPoints);
        decimal subtotal = Math.Max(300m, baseAmount - discountAmount);
        
        decimal supportFee = CalculateSupportFee(plan.Code, includePremiumSupport);
        decimal paymentFee = _paymentFeeCalculator.CalculateFee(paymentMethod, subtotal + supportFee);
        
        decimal taxRate = _taxProvider.GetRate(customer.Country);
        decimal totalBeforeTax = subtotal + supportFee + paymentFee;
        decimal taxAmount = totalBeforeTax * taxRate;
        
        decimal finalAmount = Math.Max(500m, totalBeforeTax + taxAmount);

        string notes = BuildNotes(discountNotes, baseAmount - discountAmount < 300m, 
                                includePremiumSupport, paymentMethod, 
                                totalBeforeTax + taxAmount < 500m);

        var invoice = BuildInvoice(customer, plan.Code, paymentMethod, seatCount, baseAmount, 
                                 discountAmount, supportFee, paymentFee, taxAmount, finalAmount, notes);
        
        _billingService.SaveInvoice(invoice);
        Notify(customer, plan.Code, invoice.FinalAmount);

        return invoice;
    }

    private (decimal Amount, string Notes) CalculateDiscounts(Customer c, SubscriptionPlan p, decimal baseAmt, int seats, bool usePoints)
    {
        var rules = new List<IDiscountRule> {
            new SegmentDiscountRule(), new TenureDiscountRule(), 
            new TeamSizeDiscountRule(), new LoyaltyPointsDiscountRule(usePoints)
        };

        decimal total = 0; string notes = "";
        foreach (var rule in rules) {
            var res = rule.Calculate(c, p, baseAmt, seats);
            total += res.Amount; notes += res.Note;
        }
        return (total, notes);
    }

    private string BuildNotes(string discNotes, bool minSub, bool support, string method, bool minFinal)
    {
        string n = discNotes;
        if (minSub) n += "minimum discounted subtotal applied; ";
        if (support) n += "premium support included; ";
        n += _paymentFeeCalculator.GetNote(method);
        if (minFinal) n += "minimum invoice amount applied; ";
        return n.Trim();
    }

    private decimal CalculateSupportFee(string planCode, bool include) => 
        !include ? 0 : (planCode == "START" ? 250m : planCode == "PRO" ? 400m : 700m);

    private void ValidateInput(int id, string plan, int seats, string meth)
    {
        if (id <= 0) throw new ArgumentException("Customer id must be positive");
        if (string.IsNullOrWhiteSpace(plan)) throw new ArgumentException("Plan code is required");
        if (seats <= 0) throw new ArgumentException("Seat count must be positive");
        if (string.IsNullOrWhiteSpace(meth)) throw new ArgumentException("Payment method is required");
    }

    private void Notify(Customer c, string pCode, decimal amt)
    {
        if (string.IsNullOrWhiteSpace(c.Email)) return;
        _billingService.SendEmail(c.Email, "Subscription renewal invoice", 
            $"Hello {c.FullName}, your renewal for plan {pCode} has been prepared. Final amount: {amt:F2}.");
    }

    private RenewalInvoice BuildInvoice(Customer c, string pCode, string m, int s, decimal b, decimal d, decimal sup, decimal pay, decimal tax, decimal f, string n)
    {
        return new RenewalInvoice {
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{c.Id}-{pCode}",
            CustomerName = c.FullName, PlanCode = pCode, PaymentMethod = m.ToUpper(), SeatCount = s,
            BaseAmount = Math.Round(b, 2, MidpointRounding.AwayFromZero),
            DiscountAmount = Math.Round(d, 2, MidpointRounding.AwayFromZero),
            SupportFee = Math.Round(sup, 2, MidpointRounding.AwayFromZero),
            PaymentFee = Math.Round(pay, 2, MidpointRounding.AwayFromZero),
            TaxAmount = Math.Round(tax, 2, MidpointRounding.AwayFromZero),
            FinalAmount = Math.Round(f, 2, MidpointRounding.AwayFromZero),
            Notes = n, GeneratedAt = DateTime.UtcNow
        };
    }
}
