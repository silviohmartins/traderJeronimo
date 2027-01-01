using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils.Cloners;

namespace traderJeronimo;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class AddCustomTraderHelper(
    ISptLogger<AddCustomTraderHelper> logger,
    ICloner cloner,
    TradersTable tradersTable,
    LocaleTable localeTable)
{
    public void SetTraderUpdateTime(TraderConfig traderConfig, TraderBase baseJson, int refreshTimeSecondsMin, int refreshTimeSecondsMax)
    {
        var traderRefreshRecord = new UpdateTime
        {
            TraderId = baseJson.Id,
            Seconds = new MinMax<int>(refreshTimeSecondsMin, refreshTimeSecondsMax)
        };

        traderConfig.UpdateTime.Add(traderRefreshRecord);
    }

    public void AddTraderWithEmptyAssortToDb(TraderBase traderDetailsToAdd)
    {
        var emptyTraderItemAssortObject = new TraderAssort
        {
            Items = [],
            BarterScheme = new Dictionary<MongoId, List<List<BarterScheme>>>(),
            LoyalLevelItems = new Dictionary<MongoId, int>()
        };

        var traderDataToAdd = new Trader
        {
            Assort = emptyTraderItemAssortObject,
            Base = cloner.Clone(traderDetailsToAdd)!,
            // The server looks these keys up in lowercase; any other casing is silently ignored
            QuestAssort = new()
            {
                { "started", new() },
                { "success", new() },
                { "fail", new() }
            },
            Dialogue = []
        };

        if (!tradersTable.TryAdd(traderDetailsToAdd.Id, traderDataToAdd))
        {
            logger.Warning($"Unable to add trader: {traderDetailsToAdd.Id}, it already exists on the server");
        }
    }

    public void AddTraderToLocales(TraderBase baseJson, string firstName, string description, string portugueseDescription)
    {
        var locales = localeTable.Global;
        var newTraderId = baseJson.Id;
        var fullName = baseJson.Name ?? string.Empty;
        var nickName = baseJson.Nickname ?? string.Empty;
        var location = baseJson.Location ?? string.Empty;

        foreach (var (localeKey, localeKvP) in locales)
        {
            var localizedDescription = localeKey == "po" ? portugueseDescription : description;

            localeKvP.AddTransformer(lazyloadedLocaleData =>
            {
                if (lazyloadedLocaleData is null)
                {
                    return lazyloadedLocaleData;
                }

                lazyloadedLocaleData[$"{newTraderId} FullName"] = fullName;
                lazyloadedLocaleData[$"{newTraderId} FirstName"] = firstName;
                lazyloadedLocaleData[$"{newTraderId} Nickname"] = nickName;
                lazyloadedLocaleData[$"{newTraderId} Location"] = location;
                lazyloadedLocaleData[$"{newTraderId} Description"] = localizedDescription;
                return lazyloadedLocaleData;
            });
        }
    }

    public void OverwriteTraderAssort(string traderId, TraderAssort newAssorts)
    {
        if (!tradersTable.TryGetValue(traderId, out var traderToEdit))
        {
            logger.Warning($"Unable to update assorts for trader: {traderId}, they couldn't be found on the server");
            return;
        }

        traderToEdit.Assort = newAssorts;
    }
}
