namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Earnings.Services;

/// <summary>The outcome of one payout.</summary>
public sealed record PayoutResult(bool Succeeded, string? Reference, string? Reason);

/// <summary>Sends an instant pay advance to the clinician's card.</summary>
public interface IPayoutProvider
{
    Task<PayoutResult> Send(Guid payAdvanceId, decimal netAmount, string destinationLabel);
}

/// <summary>
/// TODO(phase5-stub:PAYOUT-PROVIDER): pays every advance at once with a generated reference, except to a card ending 0000, which it refuses so the
/// failed path can be seen. The real provider needs a payout account, KYC for each clinician and card tokenisation (the card entry screen lives there).
/// </summary>
[ScopedLifetime]
public class PayoutProvider : IPayoutProvider
{
    public Task<PayoutResult> Send(Guid payAdvanceId, decimal netAmount, string destinationLabel)
        => Task.FromResult(destinationLabel.EndsWith("0000", StringComparison.Ordinal)
            ? new PayoutResult(false, null, "The card was declined")
            : new PayoutResult(true, $"po_{payAdvanceId:N}"[..20], null));
}
