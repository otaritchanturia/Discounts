using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    public class GlobalSettingsController : Controller
    {
        private readonly IGlobalSettingsService _globalSettingsService;

        public GlobalSettingsController(IGlobalSettingsService globalSettingsService)
        {
            _globalSettingsService = globalSettingsService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Settings(CancellationToken cancellationToken)
        {
            var offers = await _globalSettingsService.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return View(offers);
        }

        [HttpPost]
        public async Task<IActionResult> EditSettings(int id, string value, CancellationToken cancellationToken)
        {
            try
            {
                await _globalSettingsService.UpdateAsync(id, value, cancellationToken).ConfigureAwait(false);
                return RedirectToAction(nameof(Settings));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Settings));

            }
        }
    }
}
