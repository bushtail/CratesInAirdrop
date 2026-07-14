#pragma warning disable CS0618 // Type or member is obsolete

using System.Reflection;
using System.Text.Json;
using JetBrains.Annotations;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Servers;

namespace CratesInAirdrop;

[Injectable(TypePriority = OnLoadOrder.PostSptModLoader), UsedImplicitly]
public class CratesInAirdrop(ConfigServer configServer, DatabaseServer databaseServer, ModHelper modHelper) : IOnLoad
{
    private ModConfig? _config;
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };
    private readonly MongoId _otherParentTpl = new("590c745b86f7743cc433c5f2");
    private readonly List<MongoId> _otherItems = [];
    private readonly MongoId[] _caseList = 
    [
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_GEARCRATE_BLUE_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_GEARCRATE_BP_SEASON0_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_GEARCRATE_GREEN_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_GEARCRATE_VIOLET_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JEWELRYCRATE_BLUE_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JEWELRYCRATE_GREEN_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JEWELRYCRATE_VIOLET_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JUNKCRATE_BLUE_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JUNKCRATE_GREEN_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_JUNKCRATE_VIOLET_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_WEAPONCRATE_BLUE_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_WEAPONCRATE_GREEN_OPEN,
        ItemTpl.RANDOMLOOTCONTAINER_ARENA_WEAPONCRATE_VIOLET_OPEN,
        ItemTpl.BARTER_SEALED_BOX,
        ItemTpl.BARTER_LOCKED_CASE
    ];
    
    private readonly HideoutProduction _contrabandBoxCraft = new()
    {
        Id = new MongoId("692f861ebc798f3129fbd0e2"),
        AreaType = HideoutAreas.Workbench,
        Requirements = 
        [
            new Requirement
            {
                AreaType = (int?)HideoutAreas.Workbench,
                RequiredLevel = 1,
                Type = "Area"
            },
            new Requirement
            {
                TemplateId = ItemTpl.BARTER_CONTRABAND_BOX,
                Count = 1,
                Type = "Item"
            }
        ],
        ProductionTime = 10.0,
        EndProduct = ItemTpl.AMMOBOX_545X39_7N40_120RND,
        Count = 4,
        ProductionLimitCount = 0
    };
    
    public Task OnLoad()
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var configPath = Path.Combine(pathToMod, "config.json");
        if (!File.Exists(configPath))
        {
            var json = JsonSerializer.Serialize(new ModConfig(), _options);
            File.WriteAllText(configPath, json);
        }
        _config = modHelper.GetJsonDataFromFile<ModConfig>(pathToMod, "config.json");
        var airdropConfig = configServer.GetConfig<AirdropConfig>();
        var loot = airdropConfig.Loot;
        var idb = databaseServer.GetTables().Templates.Items;
        var hideout = databaseServer.GetTables().Hideout;
        hideout.Production.Recipes?.Add(_contrabandBoxCraft);
        var globals = databaseServer.GetTables().Globals;
        foreach (var _case in _caseList)
        {
            if (!idb.TryGetValue(_case, out var item)) continue;
            if (item.Properties == null) continue;
            var restrictionsInRaid = globals.Configuration.RestrictionsInRaid;
            foreach (var restriction in restrictionsInRaid)
            {
                if (restriction.TemplateId != _case) continue;
                if (restriction.MaxInLobby == 0)
                {
                    restriction.MaxInLobby = _config!.AmountInInventory;
                }

                if (restriction.MaxInRaid == 0)
                {
                    restriction.MaxInRaid = _config!.AmountInInventory;
                }
            }
        }
        
        foreach (var item in idb.Where(item => item.Value.Parent == _otherParentTpl).Where(item => !_caseList.Contains(item.Key)))
        {
            _otherItems.Add(item.Key);
        }

        foreach (var airdropLoot in loot.Values)
        {
            airdropLoot.ItemTypeWhitelist.Add(_otherParentTpl);
            airdropLoot.ItemLimits.Add(_otherParentTpl, _config!.AmountInInventory);
            foreach (var otherItem in _otherItems)
            {
                airdropLoot.ItemBlacklist.Add(otherItem);
            }
        }
        
        return Task.CompletedTask;
    }
}