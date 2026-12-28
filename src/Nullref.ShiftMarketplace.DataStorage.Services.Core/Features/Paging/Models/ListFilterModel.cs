using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.Paging.Models;

/// <summary>
/// The paging criteria every list endpoint takes (standards: paging pipeline). The default page is 25 rows and a page never exceeds
/// <see cref="MaxPageSize"/>, so a list cannot be silently truncated by a hidden service cap: the caller sees <c>TotalItems</c> and pages.
/// </summary>
public class ListFilterModel : PagingCriteriaModel, IValidatableObject
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 500;

    public ListFilterModel()
    {
        _pageSize = DefaultPageSize;
    }

    [Required]
    [DefaultValue(DefaultPageSize)]
    [Range(1, MaxPageSize)]
    public override int PageSize
    {
        get => base.PageSize;
        set => base.PageSize = value;
    }

    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext) => [];
}
