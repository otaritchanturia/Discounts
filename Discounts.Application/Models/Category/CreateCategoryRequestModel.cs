using System.ComponentModel.DataAnnotations;

namespace Discounts.Application.Models.Category
{
    public class CreateCategoryRequestModel
    {
        [MaxLength(80)]
        public string Name { get; set; } = null!;
        public string? LogoUrl { get; set; }
    }
}
