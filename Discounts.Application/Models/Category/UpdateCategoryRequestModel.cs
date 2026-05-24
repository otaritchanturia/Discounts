namespace Discounts.Application.Models.Category
{
    public class UpdateCategoryRequestModel
    {
        public string Name { get; set; } = null!;
        public string? LogoUrl { get; set; }
    }
}
