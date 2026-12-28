using Microsoft.EntityFrameworkCore;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Swap.Services;

/// <summary>Closes any swap in flight on a booking that is no longer the clinician's to give (cancelled, checked in). Internal to the service layer, so it is not a <c>*Service</c>.</summary>
public interface ISwapCloser
{
    Task CloseOpenSwaps(Guid bookingId);
}

[ScopedLifetime]
public class SwapCloser : ServiceBase, ISwapCloser
{
    public SwapCloser(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration)
    {
    }

    public async Task CloseOpenSwaps(Guid bookingId)
    {
        var swaps = await _context.ShiftSwap.Where(x => x.BookingId == bookingId && (x.Status == SwapStatusConstants.Open || x.Status == SwapStatusConstants.PendingApproval)).ToListAsync();
        foreach (var swap in swaps)
        {
            swap.Status = SwapStatusConstants.Cancelled;
            swap.DecidedTimestamp = _dateService.CurrentDate;
        }

        if (swaps.Count > 0)
            await _context.SaveChangesAsync();
    }
}
