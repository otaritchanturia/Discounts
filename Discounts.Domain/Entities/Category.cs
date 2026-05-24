namespace Discounts.Domain.Entities
{
    public class Category
    {
        public int Id { get; set; }
        public string? LogoUrl { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<Offer> Offers { get; set; } = new List<Offer>();
    }
}
