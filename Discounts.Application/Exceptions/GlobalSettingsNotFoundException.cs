namespace Discounts.Application.Exceptions
{
    public class GlobalSettingsNotFoundException : Exception
    {
        public readonly string Code = "GlobalSettingsNotFound";
        public GlobalSettingsNotFoundException(int id) : base($"Global Settings with id: {id} not found")
        {

        }
    }
}
