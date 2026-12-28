using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Compliance.Models;

/// <summary>A generated CSV download.</summary>
[ReadOnly(true)]
public class CsvFileModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(200)]
    public string FileName { get; internal set; } = string.Empty;

    [Required]
    public byte[] Content { get; internal set; } = [];
}
