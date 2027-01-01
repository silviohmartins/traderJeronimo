using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using System.Reflection;
using Path = System.IO.Path;

namespace traderJeronimo;

/// <summary>
/// Loads right after TraderRegistration so the trader exists before profiles are validated.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class AddTraderJeronimo(
    ModHelper modHelper,
    ImageRouter imageRouter,
    TraderConfig traderConfig,
    RagfairConfig ragfairConfig,
    TimeUtil timeUtil,
    AddCustomTraderHelper addCustomTraderHelper,
    DynamicAssortBuilder dynamicAssortBuilder,
    JeronimoQuestService jeronimoQuestService
)
    : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var config = modHelper.GetJsonDataFromFile<ModConfig>(pathToMod, "data/config.json");

        var traderImagePath = Path.Combine(pathToMod, "data", "jeronimo.jpg");
        var traderBase = modHelper.GetJsonDataFromFile<TraderBase>(pathToMod, "data/base.json");

        if (config.TraderBuyPriceCoef is >= 0 and <= 100 && traderBase.LoyaltyLevels is not null)
        {
            foreach (var loyaltyLevel in traderBase.LoyaltyLevels)
            {
                loyaltyLevel.BuyPriceCoefficient = config.TraderBuyPriceCoef.Value;
            }
        }

        if (!config.EnableQuests && traderBase.LoyaltyLevels is not null)
        {
            // Standing is only earned through this mod's quests, so without them LL2+ would be unreachable
            foreach (var loyaltyLevel in traderBase.LoyaltyLevels)
            {
                loyaltyLevel.MinStanding = 0;
            }
        }

        if (!string.IsNullOrEmpty(traderBase.Avatar))
        {
            imageRouter.AddRoute(traderBase.Avatar.Replace(".jpg", ""), traderImagePath);
        }

        addCustomTraderHelper.SetTraderUpdateTime(traderConfig, traderBase, timeUtil.GetHoursAsSeconds(1), timeUtil.GetHoursAsSeconds(2));

        ragfairConfig.Traders.TryAdd(traderBase.Id, true);

        addCustomTraderHelper.AddTraderWithEmptyAssortToDb(traderBase);
        addCustomTraderHelper.AddTraderToLocales(
            traderBase,
            "Jeronimo",
            "A builder from Motuca, a small town in the Brazilian countryside. He came to Tushonka on a contract to put up industrial sheds and was still on site when the roads closed. With no way home, he turned his workshop into a supply point for hideout materials and, later, into the most careful reloading bench in the region.",
            "Construtor de Motuca, cidade pequena do interior de São Paulo. Veio a Tushonka com contrato para erguer galpões industriais e ainda estava na obra quando as estradas fecharam. Sem ter como voltar, transformou a oficina em ponto de venda de material para esconderijos e, depois, na bancada de recarga mais caprichosa da região.");

        if (config.RemoveHideoutFirRequirement)
        {
            dynamicAssortBuilder.RemoveHideoutFirRequirements();
        }

        var assort = dynamicAssortBuilder.BuildAssort(config);
        addCustomTraderHelper.OverwriteTraderAssort(traderBase.Id, assort);

        if (config.EnableQuests)
        {
            jeronimoQuestService.RegisterQuests(traderBase.Id, Path.Combine(pathToMod, "data"));
        }

        return Task.CompletedTask;
    }
}
