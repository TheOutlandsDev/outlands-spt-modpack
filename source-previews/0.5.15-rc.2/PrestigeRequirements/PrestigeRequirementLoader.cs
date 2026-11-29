using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;

namespace Codex.PrestigeRequirements;

[Injectable(TypePriority = OnLoadOrder.PostSptModLoader + 1000)]
public sealed class PrestigeRequirementLoader(
    DatabaseService databaseService,
    ProfileHelper profiles,
    PrestigeController controller,
    HttpResponseUtil responses,
    ISptLogger<PrestigeRequirementLoader> logger) : IOnLoad
{
    public Task OnLoad()
    {
        var prestige = databaseService.GetTemplates().Prestige
            ?? throw new InvalidOperationException("The SPT prestige table was not loaded.");
        var patch = new PrestigeEligibilityPatch(profiles, controller, responses);
        patch.Enable();
        if (!patch.IsActive)
        {
            throw new InvalidOperationException("Prestige eligibility hook did not activate.");
        }
        try
        {
            PrestigeRequirementTransformer.Configure(prestige);
        }
        catch
        {
            patch.Disable();
            throw;
        }
        logger.Success(
            "[Codex.PrestigeRequirements] Active: PMC levels 20/30/40/40/40/40 and " +
            "stash balances RUB 1/2/3/4/5/6 billion; obtain requests checked against the saved profile.");

        return Task.CompletedTask;
    }
}
