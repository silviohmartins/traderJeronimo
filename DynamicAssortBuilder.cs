using System.Security.Cryptography;
using System.Text;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace traderJeronimo;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class DynamicAssortBuilder(
    TemplateTable templateTable,
    HideoutTable hideoutTable,
    ISptLogger<DynamicAssortBuilder> logger)
{
    private static readonly MongoId RoublesId = new("5449016a4bdc2d6f028b456f");

    private static readonly HashSet<MongoId> CurrencyIds =
    [
        RoublesId,
        new("5696686a4bdc2da3298b456a"), // USD
        new("569668774bdc2da2298b4568")  // EUR
    ];

    public void RemoveHideoutFirRequirements()
    {
        var updatedCount = 0;

        foreach (var (_, stage) in EnumerateHideoutStages())
        {
            if (stage.Requirements is not null)
            {
                foreach (var req in stage.Requirements)
                {
                    if (string.Equals(req.Type, "Item", StringComparison.OrdinalIgnoreCase)
                        && req.IsSpawnedInSession == true)
                    {
                        req.IsSpawnedInSession = false;
                        updatedCount++;
                    }
                }
            }

            if (stage.Improvements is not null)
            {
                foreach (var improvement in stage.Improvements)
                {
                    if (improvement.Requirements is null)
                    {
                        continue;
                    }

                    foreach (var req in improvement.Requirements)
                    {
                        if (string.Equals(req.Type, "Item", StringComparison.OrdinalIgnoreCase)
                            && req.IsSpawnedInSession)
                        {
                            req.IsSpawnedInSession = false;
                            updatedCount++;
                        }
                    }
                }
            }
        }

        logger.Info($"[Trader Jeronimo] Removed FiR requirement from {updatedCount} Hideout upgrade entries.");
    }

    public TraderAssort BuildAssort(ModConfig config)
    {
        var assort = new TraderAssort
        {
            Items = [],
            BarterScheme = new Dictionary<MongoId, List<List<BarterScheme>>>(),
            LoyalLevelItems = new Dictionary<MongoId, int>()
        };

        var handbookPrices = BuildHandbookPriceLookup();
        var addedTemplates = new HashSet<MongoId>();

        var hideoutCount = config.HideoutItems.Enabled
            ? AddHideoutUpgradeItems(assort, config.HideoutItems, handbookPrices, addedTemplates)
            : 0;

        var ammoBoxCount = config.AmmoBoxes.Enabled
            ? AddMetaAmmoBoxes(assort, config.AmmoBoxes, handbookPrices, addedTemplates)
            : 0;

        var llSummary = string.Join(", ",
            Enumerable.Range(1, 4).Select(ll => $"LL{ll}={assort.LoyalLevelItems.Values.Count(v => v == ll)}"));

        logger.Info($"[Trader Jeronimo] Dynamic assort built: {hideoutCount} Hideout items, {ammoBoxCount} meta ammo boxes ({assort.BarterScheme.Count} total: {llSummary}).");

        return assort;
    }

    private int AddHideoutUpgradeItems(
        TraderAssort assort,
        HideoutAssortConfig cfg,
        Dictionary<MongoId, double> handbookPrices,
        HashSet<MongoId> addedTemplates)
    {
        var excluded = new HashSet<string>(cfg.ExcludedItemIds, StringComparer.OrdinalIgnoreCase);
        var hideoutItemMinStages = new Dictionary<MongoId, int>();

        foreach (var (stageLevel, tplId) in EnumerateHideoutItemTemplateIds())
        {
            if (tplId.IsEmpty || CurrencyIds.Contains(tplId))
            {
                continue;
            }

            if (excluded.Contains(tplId.ToString()))
            {
                continue;
            }

            if (!templateTable.Items.ContainsKey(tplId))
            {
                continue;
            }

            if (!hideoutItemMinStages.TryGetValue(tplId, out var currentMin) || stageLevel < currentMin)
            {
                hideoutItemMinStages[tplId] = stageLevel;
            }
        }

        var added = 0;

        foreach (var (tplId, minStage) in hideoutItemMinStages.OrderBy(kv => kv.Key.ToString(), StringComparer.Ordinal))
        {
            if (!addedTemplates.Add(tplId))
            {
                continue;
            }

            var basePrice = ResolveBaseItemPrice(tplId, handbookPrices);
            var loyaltyLevel = cfg.UseDynamicLoyaltyLevels
                ? Math.Clamp(Math.Max(minStage, ResolveTierFromThresholds(basePrice, cfg.LoyaltyPriceThresholds)), 1, 4)
                : Math.Clamp(cfg.DefaultLoyaltyLevel, 1, 4);

            var llMultiplier = GetLoyaltyPriceMultiplier(cfg.PriceMultipliersByLoyalty, loyaltyLevel);
            var price = Math.Max(1, Math.Round(basePrice * cfg.PriceMultiplier * llMultiplier));
            var buyLimit = cfg.BuyLimitsByLoyalty.TryGetValue(loyaltyLevel, out var tierLimit)
                ? tierLimit
                : cfg.BuyLimit;
            var assortId = CreateDeterministicMongoId($"jero_hideout_{tplId}");

            assort.Items.Add(new Item
            {
                Id = assortId,
                Template = tplId,
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = CreateRootUpd(buyLimit)
            });

            assort.BarterScheme[assortId] =
            [
                [
                    new BarterScheme
                    {
                        Count = price,
                        Template = RoublesId
                    }
                ]
            ];
            assort.LoyalLevelItems[assortId] = loyaltyLevel;
            added++;
        }

        return added;
    }

    private int AddMetaAmmoBoxes(
        TraderAssort assort,
        AmmoBoxAssortConfig cfg,
        Dictionary<MongoId, double> handbookPrices,
        HashSet<MongoId> addedTemplates)
    {
        var excludedCalibers = new HashSet<string>(cfg.ExcludedCalibers, StringComparer.OrdinalIgnoreCase);
        var excludedBoxes = new HashSet<string>(cfg.ExcludedAmmoBoxIds, StringComparer.OrdinalIgnoreCase);
        var extraBoxes = new HashSet<string>(cfg.ExtraAmmoBoxIds, StringComparer.OrdinalIgnoreCase);

        var allBoxes = new List<AmmoBoxCandidate>();

        foreach (var (boxId, boxItem) in templateTable.Items)
        {
            if (boxItem.Parent != BaseClasses.AMMO_BOX)
            {
                continue;
            }

            if (!TryExtractAmmoBoxInfo(boxId, boxItem, out var candidate))
            {
                continue;
            }

            allBoxes.Add(candidate);
        }

        var selected = new List<AmmoBoxCandidate>();
        var selectedBoxIds = new HashSet<MongoId>();

        var topPerCaliber = Math.Max(0, cfg.TopPerCaliber);
        if (topPerCaliber > 0)
        {
            var byCaliber = allBoxes
                .Where(b => !excludedCalibers.Contains(b.Caliber) && !excludedBoxes.Contains(b.BoxId.ToString()))
                .GroupBy(b => b.Caliber, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var caliberGroup in byCaliber)
            {
                var distinctAmmos = caliberGroup
                    .GroupBy(b => b.AmmoId)
                    .Select(g => cfg.PreferLargestBox
                        ? g.OrderByDescending(b => b.AmmoCount).ThenBy(b => b.BoxId.ToString(), StringComparer.Ordinal).First()
                        : g.OrderBy(b => b.AmmoCount).ThenBy(b => b.BoxId.ToString(), StringComparer.Ordinal).First());

                var topBoxes = distinctAmmos
                    .OrderByDescending(b => b.Penetration)
                    .ThenByDescending(b => b.TotalDamage)
                    .ThenBy(b => b.AmmoId.ToString(), StringComparer.Ordinal)
                    .Take(topPerCaliber);

                foreach (var box in topBoxes)
                {
                    if (selectedBoxIds.Add(box.BoxId))
                    {
                        selected.Add(box);
                    }
                }
            }
        }

        foreach (var box in allBoxes)
        {
            if (extraBoxes.Contains(box.BoxId.ToString()) && selectedBoxIds.Add(box.BoxId))
            {
                selected.Add(box);
            }
        }

        var added = 0;

        foreach (var box in selected)
        {
            if (!addedTemplates.Add(box.BoxId))
            {
                continue;
            }

            var loyaltyLevel = cfg.UseDynamicLoyaltyLevels
                ? ResolveTierFromThresholds(box.Penetration, cfg.LoyaltyPenetrationThresholds)
                : Math.Clamp(cfg.DefaultLoyaltyLevel, 1, 4);

            var unitPrice = ResolveBaseItemPrice(box.AmmoId, handbookPrices);
            var llMultiplier = GetLoyaltyPriceMultiplier(cfg.PriceMultipliersByLoyalty, loyaltyLevel);
            var boxPrice = Math.Max(1, Math.Round(unitPrice * box.AmmoCount * cfg.PriceMultiplier * llMultiplier));
            var buyLimit = cfg.BuyLimitsByLoyalty.TryGetValue(loyaltyLevel, out var tierLimit)
                ? tierLimit
                : cfg.BuyLimit;

            var assortId = CreateDeterministicMongoId($"jero_ammobox_{box.BoxId}");
            var cartridgesId = CreateDeterministicMongoId($"jero_ammocart_{box.BoxId}");

            assort.Items.Add(new Item
            {
                Id = assortId,
                Template = box.BoxId,
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = CreateRootUpd(buyLimit)
            });

            assort.Items.Add(new Item
            {
                Id = cartridgesId,
                Template = box.AmmoId,
                ParentId = assortId,
                SlotId = "cartridges",
                Upd = new Upd
                {
                    StackObjectsCount = box.AmmoCount
                }
            });

            assort.BarterScheme[assortId] =
            [
                [
                    new BarterScheme
                    {
                        Count = boxPrice,
                        Template = RoublesId
                    }
                ]
            ];
            assort.LoyalLevelItems[assortId] = loyaltyLevel;
            added++;
        }

        return added;
    }

    private bool TryExtractAmmoBoxInfo(MongoId boxId, TemplateItem boxItem, out AmmoBoxCandidate candidate)
    {
        candidate = default;

        var stackSlot = boxItem.Properties?.StackSlots?.FirstOrDefault();
        if (stackSlot is null)
        {
            return false;
        }

        var ammoCount = (int)Math.Round(stackSlot.MaxCount ?? 0);
        if (ammoCount <= 0)
        {
            return false;
        }

        var ammoId = stackSlot.Properties?.Filters?.FirstOrDefault()?.Filter?.FirstOrDefault();
        if (ammoId is null || ammoId.Value.IsEmpty)
        {
            return false;
        }

        if (!templateTable.Items.TryGetValue(ammoId.Value, out var ammoItem) || ammoItem.Properties is null)
        {
            return false;
        }

        var caliber = ammoItem.Properties.Caliber;
        if (string.IsNullOrWhiteSpace(caliber))
        {
            return false;
        }

        var penetration = ammoItem.Properties.PenetrationPower ?? 0;
        var damage = ammoItem.Properties.Damage ?? 0;
        var projectiles = Math.Max(1, ammoItem.Properties.ProjectileCount ?? 1);

        candidate = new AmmoBoxCandidate(
            boxId,
            ammoId.Value,
            caliber,
            ammoCount,
            penetration,
            damage * projectiles);

        return true;
    }

    private IEnumerable<(int StageLevel, Stage Stage)> EnumerateHideoutStages()
    {
        IEnumerable<HideoutArea> areas = hideoutTable.Areas ?? [];
        if (hideoutTable.CustomAreas is { Count: > 0 })
        {
            areas = areas.Concat(hideoutTable.CustomAreas);
        }

        foreach (var area in areas)
        {
            if (area.Stages is null)
            {
                continue;
            }

            foreach (var (stageKey, stage) in area.Stages)
            {
                var stageLevel = int.TryParse(stageKey, out var parsed) && parsed > 0 ? parsed : 1;
                yield return (stageLevel, stage);
            }
        }
    }

    private IEnumerable<(int StageLevel, MongoId TemplateId)> EnumerateHideoutItemTemplateIds()
    {
        foreach (var (stageLevel, stage) in EnumerateHideoutStages())
        {
            if (stage.Requirements is not null)
            {
                foreach (var req in stage.Requirements)
                {
                    if (string.Equals(req.Type, "Item", StringComparison.OrdinalIgnoreCase))
                    {
                        yield return (stageLevel, req.TemplateId);
                    }
                }
            }

            if (stage.Improvements is not null)
            {
                foreach (var improvement in stage.Improvements)
                {
                    if (improvement.Requirements is null)
                    {
                        continue;
                    }

                    foreach (var req in improvement.Requirements)
                    {
                        if (string.Equals(req.Type, "Item", StringComparison.OrdinalIgnoreCase))
                        {
                            yield return (stageLevel, req.TemplateId);
                        }
                    }
                }
            }
        }
    }

    private Dictionary<MongoId, double> BuildHandbookPriceLookup()
    {
        var prices = new Dictionary<MongoId, double>();
        var items = templateTable.Handbook?.Items;
        if (items is null)
        {
            return prices;
        }

        foreach (var entry in items)
        {
            if (entry.Price is > 0)
            {
                prices[entry.Id] = entry.Price.Value;
            }
        }

        return prices;
    }

    private double ResolveBaseItemPrice(MongoId itemId, Dictionary<MongoId, double> handbookPrices)
    {
        if (handbookPrices.TryGetValue(itemId, out var hbPrice) && hbPrice > 0)
        {
            return hbPrice;
        }

        if (templateTable.Prices.TryGetValue(itemId, out var fleaPrice) && fleaPrice > 0)
        {
            return fleaPrice;
        }

        return 1000;
    }

    private static int ResolveTierFromThresholds(double value, List<double>? thresholds)
    {
        if (thresholds is null || thresholds.Count == 0)
        {
            return 1;
        }

        var tier = 1;
        foreach (var cutoff in thresholds)
        {
            if (value >= cutoff)
            {
                tier++;
            }
            else
            {
                break;
            }
        }

        return Math.Clamp(tier, 1, 4);
    }

    private static double GetLoyaltyPriceMultiplier(Dictionary<int, double>? multipliers, int loyaltyLevel)
    {
        if (multipliers is not null && multipliers.TryGetValue(loyaltyLevel, out var value) && value > 0)
        {
            return value;
        }

        return 1.0;
    }

    private static Upd CreateRootUpd(int buyLimit)
    {
        var upd = new Upd
        {
            UnlimitedCount = true,
            StackObjectsCount = 999999
        };

        if (buyLimit > 0)
        {
            upd.BuyRestrictionMax = buyLimit;
            upd.BuyRestrictionCurrent = 0;
        }

        return upd;
    }

    private static MongoId CreateDeterministicMongoId(string seed)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
        var hex = Convert.ToHexStringLower(hash.AsSpan(0, 12));
        return new MongoId(hex);
    }

    private readonly record struct AmmoBoxCandidate(
        MongoId BoxId,
        MongoId AmmoId,
        string Caliber,
        int AmmoCount,
        int Penetration,
        double TotalDamage);
}
