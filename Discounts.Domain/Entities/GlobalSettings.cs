namespace Discounts.Domain.Entities
{
    public class GlobalSettings
    {
        public int Id { get; set; }
        public string Key { get; set; } = null!;
        public string Value { get; set; } = null!;
    }
}