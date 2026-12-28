using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.ShortLink.Models;

/// <summary>Where a short link in a message leads.</summary>
[ReadOnly(true)]
public class ShortLinkTargetModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid ShiftId { get; internal set; }
}
