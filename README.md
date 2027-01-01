# Trader Jeronimo (SPT 5.0)

Custom server trader mod for **SP-Tushonka (SPT ~5.0.0)** — 100% native (no external mod dependencies).

**Jeronimo** is a builder from Motuca, Brazil, who came to Tushonka to put up industrial sheds and got stuck when the roads closed. He turned his workshop into a precision reloading shop. He supplies **Hideout upgrade materials** and **top-tier meta ammo boxes**, unlocked progressively through **4 loyalty levels** and a **9-quest storyline**.

---

## Features

- **100% Native SPT 5.0**: Built with `SPTushonka.*` (`5.0.0`) on `.NET 10`, using native `CustomQuestService` and `QuestAssort` — no third-party libraries required.
- **Dynamic Hideout Catalog**: Automatically reads `HideoutTable.Areas` (+ stage improvements) at startup to stock all Hideout upgrade items (excluding currencies), priced from the Handbook.
- **Hideout FiR Removal**: Optionally removes the Found-in-Raid (`isSpawnedInSession`) requirement from Hideout upgrades so items bought from Jeronimo can be used immediately without requiring SVM.
- **Dynamic Meta Ammo Boxes**: Automatically scans all `AmmoBox` items in the database, groups by caliber, selects the top `N` rounds per caliber (sorted by `PenetrationPower`, tie-broken by `Damage × ProjectileCount`), fills each box with its `cartridges`, and prices it from the internal ammo's Handbook value.
- **Balanced LL1–LL4 Progression**: Tiered loyalty levels, per-tier restock limits on ammo boxes, optional convenience price multipliers on higher tiers, and balanced trader buyback (`buy_price_coef = 54`, paying 46% of Handbook).
- **9 Native Quests (3 Acts, EN + PT-BR)**: Full narrative arc with `onlyFoundInRaid` handovers, map extractions, combat objectives, a final Boss hunt, and `QuestAssort` unlocks for endgame items.

---

## Loyalty Progression

| Level | Min PMC Level | Min Spent (RUB) | Min Standing | Hideout Tier Rule | Ammo Box Penetration | Ammo Restock Limit | Price Multiplier |
|---|---:|---:|---:|---|---|---:|---:|
| **LL1** | 1 | 0 | 0.00 | Stage 1 & `< 15k` | `< 30` | 6 | 1.00× |
| **LL2** | 15 | 750,000 | 0.20 | Stage 2 or `< 45k` | `30–39` | 4 | 1.00× |
| **LL3** | 28 | 1,800,000 | 0.45 | Stage 3 or `< 120k` | `40–52` | 3 | 1.15× |
| **LL4** | 40 | 3,500,000 | 0.75 | Stage 4 or `120k+` | `53+` | 2 | 1.25× |

---

## Questline (3 Acts — 9 Quests)

Total standing earned across the questline: **`+0.76`** (matches LL2 `0.20`, LL3 `0.45`, LL4 `0.75`). Localized in **English (`en`, default fallback)** and **Portuguese (`po`)**.

### Act I — Hands On (*Mãos à Obra*) → Unlocks LL2 (`+0.21`)
1. **Makeshift Worksite** (*Canteiro Improvisado*, Lv 1, `+0.07`) — Hand over FiR Bolts, Screw nuts, Wrench + survive Customs once.
2. **Power to the Workshop** (*Energia na Oficina*, Lv 7, `+0.07`) — Hand over FiR Wires, Power cords, Spark plug + eliminate 5 Scavs on Customs or Interchange.
3. **Gunpowder in the Concrete** (*Pólvora no Cimento*, Lv 12, `+0.07`) — Hand over FiR Kite gunpowder & Metal cutting scissors + eliminate 8 Scavs.

### Act II — From Masonry to Ballistics (*Da Obra à Balística*) → Unlocks LL3 (`+0.25`, total `0.46`)
4. **Structural Reinforcement** (*Reforço Estrutural*, Lv 16, `+0.08`) — Hand over FiR Corrugated hoses, Metal spare parts, Electric drill + survive Woods or Shoreline twice.
5. **Penetration Test** (*Teste de Penetração*, Lv 21, `+0.08`) — Receive 2 boxes of 7.62x39mm BP, eliminate 8 PMCs using 7.62x39mm weapons + hand over FiR Eagle gunpowder.
6. **Assembly Line** (*Linha de Montagem*, Lv 26, `+0.09`) — Hand over FiR Electric motor, PCBs, Pressure gauge + eliminate 12 Scavs on Reserve or Factory.

### Act III — War Engineering (*Engenharia de Guerra*) → Unlocks LL4 (`+0.30`, total `0.76`)
7. **Military Specification** (*Especificação Militar*, Lv 30, `+0.10`) — Hand over FiR Military cables, Military power filter, Hawk gunpowder + survive Reserve or Lighthouse twice.
8. **Heavy Caliber** (*Calibre Pesado*, Lv 34, `+0.10`) — Receive 2 boxes of 7.62x51mm M61, eliminate 12 PMCs using 7.62x51mm weapons + hand over 3 FiR PMC Dogtags (level 20+).
9. **Jeronimo's Masterpiece** (*Obra-Prima do Jeronimo*, Lv 38, `+0.10`) — Eliminate any Boss + hand over FiR Virtex and Military corrugated tubes.
   - **QuestAssort Unlocks**: `.50 BMG M903 SLAP`, `.338 Lapua Magnum AP`, `7.62x51mm M993`, `5.45x39mm PPBS Igolnik`, `5.56x45mm SSA AP`, and `LEDX Skin Transilluminator` (only the ones stocked by your config; each still requires its loyalty level).

---

## Installation

1. Copy the release folder (`bin/Release/traderJeronimo`) to:
   ```text
   <SPT_DIR>\SPT_Runtime\user\mods\traderJeronimo
   ```
2. Ensure the folder contains:
   - `traderJeronimo.dll`
   - `data/base.json`
   - `data/config.json`
   - `data/jeronimo.jpg`
   - `data/jeronimo_quest.jpg`
   - `data/jeronimo_quest_act1.jpg`, `_act2.jpg`, `_act3.jpg` (optional, one quest image per act)
3. Start the SPT server.

---

## Configuration (`data/config.json`)

| Key | Default | Description |
|---|---|---|
| `RemoveHideoutFirRequirement` | `true` | Removes FiR requirement from all Hideout upgrade items |
| `EnableQuests` | `true` | Registers all 9 quests and QuestAssort unlocks. When `false`, loyalty levels no longer require standing |
| `TraderBuyPriceCoef` | `54` | Buyback discount (`payout = Handbook × (100 - coef) / 100`; `54` = 46%) |
| `HideoutItems.Enabled` | `true` | Enables dynamic Hideout upgrade items |
| `HideoutItems.UseDynamicLoyaltyLevels` | `true` | Distributes Hideout items across LL1–LL4 via `max(MinStage, PriceTier)` |
| `HideoutItems.PriceMultiplier` | `1.0` | Base Handbook price multiplier |
| `HideoutItems.LoyaltyPriceThresholds` | `[15000, 45000, 120000]` | Handbook RUB cutoffs for LL2 / LL3 / LL4 |
| `HideoutItems.PriceMultipliersByLoyalty` | `{1:1.0, 2:1.0, 3:1.15, 4:1.25}` | Extra price multiplier per Loyalty Level |
| `HideoutItems.BuyLimitsByLoyalty` | `{1:15, 2:10, 3:5, 4:2}` | Per-restock purchase limit per Loyalty Level (`0` = unlimited) |
| `HideoutItems.BuyLimit` | `0` | Fallback limit for levels missing above (`0` = unlimited) |
| `HideoutItems.ExcludedItemIds` | `[]` | Item template IDs to omit from Hideout stock |
| `AmmoBoxes.Enabled` | `true` | Enables dynamic meta ammo boxes |
| `AmmoBoxes.TopPerCaliber` | `2` | Number of top-penetration rounds included per caliber |
| `AmmoBoxes.PreferLargestBox` | `true` | Picks largest pack size when multiple pack sizes exist |
| `AmmoBoxes.LoyaltyPenetrationThresholds` | `[30, 40, 53]` | Penetration cutoffs for LL2 / LL3 / LL4 |
| `AmmoBoxes.BuyLimitsByLoyalty` | `{1:6, 2:4, 3:3, 4:2}` | Per-restock purchase limit per Loyalty Level |
| `AmmoBoxes.ExcludedCalibers` | `[]` | Caliber names to skip (e.g., `"Caliber127x99"`) |
| `AmmoBoxes.ExcludedAmmoBoxIds` | `[]` | Specific ammo box template IDs to exclude |
| `AmmoBoxes.ExtraAmmoBoxIds` | `[]` | Extra ammo box template IDs to force-include |

---

## Building from Source

Requires **.NET 10 SDK**.

```bash
dotnet build traderJeronimo.csproj -c Release
```

The clean mod folder is generated in `bin/Release/traderJeronimo/`.

---

## License

MIT — see [LICENSE.txt](LICENSE.txt).
