namespace Discounts.Application.Models.GlobalSettings
{
    public class GlobalSettingsDto
    {
        public int Id { get; set; }
        public string Key { get; set; } = null!;
        public string Value { get; set; } = null!;
    }
}
