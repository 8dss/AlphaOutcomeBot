namespace AlphaOutcomeBot.Core.AMM;

public static class AMMEngine
{
    private const decimal FeeRate = 0.001m;

    public static decimal GetYesPrice(decimal sharesYes, decimal sharesNo, decimal b)
    {
        var expYes = Math.Exp((double)(sharesYes / b));
        var expNo = Math.Exp((double)(sharesNo / b));
        return (decimal)(expYes / (expYes + expNo));
    }

    public static decimal GetNoPrice(decimal sharesYes, decimal sharesNo, decimal b)
    {
        return 1m - GetYesPrice(sharesYes, sharesNo, b);
    }

    public static decimal GetCostToBuy(decimal currentSharesOutcome, decimal currentSharesOther, decimal b, decimal sharesToBuy)
    {
        var sumBefore = Math.Exp((double)(currentSharesOutcome / b)) + Math.Exp((double)(currentSharesOther / b));
        var sumAfter = Math.Exp((double)((currentSharesOutcome + sharesToBuy) / b)) + Math.Exp((double)(currentSharesOther / b));
        return b * (decimal)(Math.Log(sumAfter) - Math.Log(sumBefore));
    }

    public static decimal GetProceedsFromSell(decimal currentSharesOutcome, decimal currentSharesOther, decimal b, decimal sharesToSell)
    {
        var sumBefore = Math.Exp((double)(currentSharesOutcome / b)) + Math.Exp((double)(currentSharesOther / b));
        var sumAfter = Math.Exp((double)((currentSharesOutcome - sharesToSell) / b)) + Math.Exp((double)(currentSharesOther / b));
        return b * (decimal)(Math.Log(sumBefore) - Math.Log(sumAfter));
    }

    public static decimal GetMaxSharesForCostNewton(decimal sharesYes, decimal sharesNo, decimal b, decimal maxCost)
    {
        var expYes = Math.Exp((double)(sharesYes / b));
        var expNo = Math.Exp((double)(sharesNo / b));
        var sum0 = expYes + expNo;

        var s = 0m;
        for (var i = 0; i < 100; i++)
        {
            var newExp = Math.Exp((double)((sharesYes + s) / b));
            var costAtS = b * (decimal)(Math.Log(newExp + expNo) - Math.Log(sum0));
            var diff = maxCost - costAtS;

            if (Math.Abs((double)diff) < 1e-12)
                break;

            var deriv = newExp / (newExp + expNo);
            if (deriv <= 0 || double.IsNaN(deriv) || double.IsInfinity(deriv))
                break;

            s += diff / (decimal)deriv;
            if (s < 0) { s = 0; break; }
        }

        return s;
    }

    public static decimal ApplyFee(decimal amount)
    {
        return amount * (1m - FeeRate);
    }

    public static decimal CalculateFee(decimal amount)
    {
        return amount * FeeRate;
    }
}
