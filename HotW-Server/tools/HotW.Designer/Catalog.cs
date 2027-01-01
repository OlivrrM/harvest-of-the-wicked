using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HotW.Shared;

record Design(string Kind, ushort Id, JsonObject Fields, bool? Retail = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Key => Kind + "/" + Id;
}
record Library(List<Design> Published, List<Design> Drafts)
{
    // Keep the entire draft until Apply so undo restores even unpublished field edits.
    public HashSet<ushort> PendingItemDeletes { get; init; } = new();
    public HashSet<ushort> RetiredItemIds { get; init; } = new();
    public List<Design> Merged() => Published.Where(p => !Drafts.Any(d => p.Key == d.Key)).Concat(Drafts)
        .Where(d => d.Kind!=Catalog.Item || !PendingItemDeletes.Contains(d.Id))
        .Where(d => d.Fields.Count > 0 || d.Retail.HasValue).OrderBy(d => d.Kind, StringComparer.Ordinal).ThenBy(d => d.Id).ToList();
}

static class Catalog
{
    public const string Item = "item", Enemy = "enemy", Table = "table";
    public static readonly Dictionary<string,Type> Types = new() { [Item]=typeof(ItemDef), [Enemy]=typeof(EntityTypeDef), [Table]=typeof(LootTableDef) };
    // Bounds for both endpoints. The ordinary field is the minimum, NameTo is optional.
    public static readonly Dictionary<string,double[]> SpawnRanges = new()
    {
        ["Level"]=new double[]{1,Balance.MaxLevel}, ["MaxHp"]=new double[]{1,1000000}, ["Xp"]=new double[]{0,1000000},
        ["Speed"]=new double[]{0,20}, ["Sight"]=new double[]{.1,40}, ["Leash"]=new double[]{.1,150},
        ["SpriteScale"]=new double[]{.1,5}, ["Radius"]=new double[]{.05,2}, ["CastPreference"]=new double[]{0,1}
    };
    public static readonly string[] SpecialDamage = Enum.GetValues<EnemySpecial>()
        .Where(s=>s is not (EnemySpecial.None or EnemySpecial.Automatic)).Select(s=>s+"Damage").ToArray();
    public static readonly Dictionary<string,Design> Originals = new();
    public static readonly string[] Stats = Enumerable.Range(0,StatId.Count).Select(StatId.Name).ToArray();
    public static readonly Dictionary<string,Dictionary<int,string>> Choices = new()
    {
        ["ResidentVariant"] = new() {
            [0]="None", [EntityTypes.Resident]="Resident", [EntityTypes.Watcher]="Watcher",
            [EntityTypes.Neighbour]="Neighbour", [EntityTypes.Peon]="Peon", [EntityTypes.PeonRunner]="Peon runner"
        },
        ["Ability"] = Constants(typeof(GearAbility)),
        ["Faction"] = Constants(typeof(FactionId),false,FactionId.Count),
        ["UniqueFrom"] = Constants(typeof(FactionId),false,FactionId.Count),
        ["Biome"] = Constants(typeof(FactionId),false,FactionId.Count),
        ["PlacesBlock"] = Constants(typeof(BlockType)).Where(p=> p.Key==0 || Items.All.Any(i=>i.PlacesBlock==p.Key)).ToDictionary()
    };
    static Dictionary<int,string> Constants(Type type,bool none=false,int limit=int.MaxValue)
    {
        var result = new Dictionary<int,string>();
        if(none) result.Add(0,"None");
        foreach(var f in type.GetFields(BindingFlags.Static|BindingFlags.Public).Where(f=>f.IsLiteral && f.FieldType.IsPrimitive))
        {
            int value = Convert.ToInt32(f.GetRawConstantValue());
            if(value < limit) result.TryAdd(value,f.Name);
        }
        return result;
    }
    public static FieldInfo[] Fields(string kind) => Types[kind].GetFields(BindingFlags.Instance|BindingFlags.Public)
        .Where(f=>f.Name!="Id").ToArray();
    static Catalog()
    {
        foreach(var d in Items.All.Where(d=>d.Category!=ItemCategory.Hat)) Add(Item,d.Id,d);
        foreach(var d in EntityTypes.All.Where(d=>d.Kind is EntityKind.Npc or EntityKind.Boss or EntityKind.Pest))
            Add(Enemy,d.Id,d);
    }
    // These are starting values only. They never occupy an item ID or enter a loot pool.
    public static JsonObject[] BlankGear() => new[] { ItemCategory.Armour, ItemCategory.Chain, ItemCategory.Ability }
        .Select(category=>Describe(Item,new ItemDef { Category=category, Name="", Tier=1 })).ToArray();

    static JsonObject Describe(string kind,object obj)
    {
        var fields=new JsonObject();
        foreach(var f in Fields(kind))
        {
            object value=f.GetValue(obj);
            if(f.FieldType==typeof(StatBlock))
            {
                foreach(var (name,i) in Stats.Select((s,i)=>(s,i))) fields["Stat_"+name]=(value as StatBlock)?[i]??0;
            }
            else if(f.FieldType.IsEnum) fields[f.Name]=value.ToString();
            else if(f.FieldType==typeof(uint)) fields[f.Name]="#"+((uint)value).ToString("X6");
            else fields[f.Name]=JsonSerializer.SerializeToNode(value??"");
        }
        return fields;
    }
    static void Add(string kind,ushort id,object obj)
    {
        var fields=Describe(kind,obj);
        // Curated defaults for existing definitions. Workshop choices override these by stable ID.
        bool retail=kind==Enemy ? id is EntityTypes.WashedLarvae or EntityTypes.Rat or EntityTypes.DitchHeron or EntityTypes.Maggot or EntityTypes.StrayDog or EntityTypes.LostCube || EntityTypes.IsResident(id) :
            (obj is ItemDef gear && gear.StarterOnly) || id is Items.Cent or Items.Dollars or Items.Jawbone or Items.RatSwipe or Items.PincerBite or Items.HeronBill or Items.Log or Items.Lumber or Items.MaggotBite or Items.StrayBite or Items.LumberjackAxe or Items.JumpyCoupe or Items.CubeFall;
        var entry=new Design(kind,id,fields,retail);
        Originals.Add(entry.Key,entry);
    }
    public static object Schema(string kind) => Fields(kind).Select(f=>new {
        name=f.Name, type=f.FieldType.IsEnum?"Enum":f.FieldType.Name,
        options=f.FieldType.IsEnum ? Enum.GetNames(f.FieldType) : null
    });
    public static Design Full(Design patch)
    {
        var fields=Originals.TryGetValue(patch.Key,out var original) ? original.Fields.DeepClone().AsObject() : new JsonObject();
        foreach(var pair in patch.Fields) fields[pair.Key]=pair.Value?.DeepClone();
        if(patch.Kind==Item && !fields.ContainsKey("Quality")) fields["Quality"]="Standard";
        if(patch.Kind==Item && !fields.ContainsKey("QualityColor")) fields["QualityColor"]="#E3BF86";
        if(patch.Kind==Item) { fields["FuelPower"]??=0; fields["PawnCents"]??=0; }
        if(patch.Kind==Item && !fields.ContainsKey("Handling")) fields["Handling"]="Automatic";
        if(patch.Kind==Item && !fields.ContainsKey("StarterFactions")) fields["StarterFactions"]=0;
        if(patch.Kind==Enemy)
        {
            // Custom NPCs authored before Build 110 inherit all weapon-based damage.
            foreach(var name in SpecialDamage) {
                if(!fields.ContainsKey(name)) fields[name]=0;
                if(!fields.ContainsKey(name+"To")) fields[name+"To"]=0;
            }
            if(!fields.ContainsKey("MovementPattern")) fields["MovementPattern"]=CombatMovement.Direct.ToString();
            if(!fields.ContainsKey("ResidentVariant")) fields["ResidentVariant"]=0;
            foreach(string name in SpawnRanges.Keys)
                if(!fields.ContainsKey(name+"To")) fields[name+"To"]=0;
        }
        return new(patch.Kind,patch.Id,fields,patch.Retail ?? original?.Retail ?? false);
    }
    public static Design Delta(Design full)
    {
        var diff=full.Fields.DeepClone().AsObject();
        if(Originals.TryGetValue(full.Key,out var original))
            foreach(var pair in original.Fields)
                if(JsonNode.DeepEquals(diff[pair.Key],pair.Value)) diff.Remove(pair.Key);
        return new(full.Kind,full.Id,diff,full.Retail==original?.Retail ? null : full.Retail);
    }

    // Build 96 stored one optional item and a fractional probability. Tables 1-8 are retired.
    public static Library Upgrade(Library library)
    {
        foreach (var row in library.Published.Concat(library.Drafts).Where(d=>d.Kind==Enemy))
        {
            var fields=row.Fields;
            if(fields["LootTable"] is JsonNode table && Int(table) is >=1 and <=8)
            {
                if(Originals.ContainsKey(row.Key))fields.Remove("LootTable");
                else fields["LootTable"]=0;
            }
            if(fields.ContainsKey("BonusDrop")||fields.ContainsKey("DropChance"))
            {
                var entries=new JsonArray();
                if(fields["BonusDrop"] is JsonNode item && Int(item)>0 && fields["DropChance"] is JsonNode probability)
                    entries.Add(new JsonObject{["item"]=Int(item),["chance"]=probability.GetValue<double>()*100,["min"]=1,["max"]=1});
                fields["Drops"]=entries;
                fields.Remove("BonusDrop");fields.Remove("DropChance");
            }
        }
        return library;
    }

    static IEnumerable<LootEntry> Entries(JsonNode value)
    {
        if(value is not JsonArray rows)throw new InvalidDataException("Expected a list of drops.");
        foreach(var row in rows)
        {
            if(row is not JsonObject entry || entry.Count!=4 ||
                !ushort.TryParse(entry["item"]?.ToJsonString(),out ushort item) || item==0 ||
                !double.TryParse(entry["chance"]?.ToJsonString(),NumberStyles.Float,CultureInfo.InvariantCulture,out double chance) ||
                !double.IsFinite(chance) || chance<0 || chance>100 ||
                !int.TryParse(entry["min"]?.ToJsonString(),out int min) || min<1 ||
                !int.TryParse(entry["max"]?.ToJsonString(),out int max) || max<min)
                throw new InvalidDataException("Choose an item, a chance from 0 to 100% and a valid whole quantity range.");
            yield return new LootEntry(item,chance,min,max);
        }
    }

    // Accept only literal values for a reflected field. Designer text never becomes executable code.
    static string Literal(FieldInfo field,JsonNode value)
    {
        string name=field.Name;
        var t=field.FieldType;
        if(t==typeof(LootEntry[]))
        {
            var rows=Entries(value).Select(r=>FormattableString.Invariant($"new LootEntry({r.Item}, {r.Chance:R}d, {r.Min}, {r.Max})"));
            return "new LootEntry[] { "+string.Join(", ",rows)+" }";
        }
        string v=value?.ToString()??throw new InvalidDataException(name+" requires a value.");
        if(t==typeof(string))
        {
            if(value.GetValueKind()!=JsonValueKind.String || v.Length>(name=="Description"?480:64) ||
                v.Any(c=>char.IsControl(c) && !(name=="Description" && c=='\n')) || v.IndexOfAny(new[]{'<','>'})>=0)
                throw new InvalidDataException("Check the length and characters in "+name+".");
            return JsonSerializer.Serialize(v);
        }
        if(t==typeof(uint) && Regex.IsMatch(v,@"\A#[0-9a-fA-F]{6}\z")) return "0x"+v[1..].ToUpperInvariant();
        if(t.IsEnum && Enum.GetNames(t).Contains(v)) return t.Name+"."+v;
        if(t==typeof(bool) && value.GetValueKind() is JsonValueKind.True or JsonValueKind.False) return v.ToLowerInvariant();
        if(value.GetValueKind()==JsonValueKind.Number)
        {
            if(t==typeof(float) && float.TryParse(v,NumberStyles.Float,CultureInfo.InvariantCulture,out float x) && float.IsFinite(x))
                return x.ToString("R",CultureInfo.InvariantCulture)+"f";
            if((t==typeof(int)||t==typeof(byte)||t==typeof(ushort)) && int.TryParse(v,out int n) &&
                (t!=typeof(byte)||n is >=0 and <=255) && (t!=typeof(ushort)||n is >=0 and <=65535) &&
                (!Choices.TryGetValue(name,out var choices)||choices.ContainsKey(n))) return n.ToString(CultureInfo.InvariantCulture);
        }
        throw new InvalidDataException("Invalid "+name+" value.");
    }
    static bool Stat(string k) => k.StartsWith("Stat_",StringComparison.Ordinal) && Stats.Contains(k[5..]);
    static int Int(JsonNode value) => int.Parse(value.ToString(),CultureInfo.InvariantCulture);
    public static void CheckLibrary(Library library)
    {
        foreach(var id in library.PendingItemDeletes)
            if(id<EntityTypes.FirstDesign || !library.Published.Concat(library.Drafts).Any(d=>d.Kind==Item && d.Id==id))
                throw new InvalidDataException("Only saved custom items can be deleted.");
        foreach(var row in library.Published.Concat(library.Drafts))
            if(row.Kind==Item && library.RetiredItemIds.Contains(row.Id))
                throw new InvalidDataException("Item #"+row.Id+" has been retired. Choose a new ID.");
        var merged=library.Merged();
        if(library.PendingItemDeletes.Count!=0)
        {
            foreach(var row in merged.Where(d=>d.Kind==Enemy || d.Kind==Table))
            {
                var f=Full(row).Fields;
                var refs=Entries(f["Drops"]).Select(e=>e.Item);
                if(row.Kind==Enemy) refs=refs.Append((ushort)Int(f["Weapon"]));
                foreach(ushort id in refs)
                    if(library.PendingItemDeletes.Contains(id))
                        throw new InvalidDataException($"Remove item #{id} from {f["Name"]} ({row.Key}) first.");
            }
        }
        Check(merged);
    }

    static bool Starter(Design item) => Int(item.Fields["Tier"])==0 &&
        item.Fields["Category"].ToString() is "Weapon" or "Armour" or "Ability" or "Chain";

    public static void Check(List<Design> changes)
    {
        var all=new Dictionary<string,Design>(Originals);
        foreach(var patch in changes)
        {
            if(!Types.ContainsKey(patch.Kind)||patch.Id==0 || patch.Fields==null) throw new InvalidDataException("Unknown design type.");
            if(!Originals.ContainsKey(patch.Key) && (patch.Id<EntityTypes.FirstDesign ||
                (patch.Kind==Item ? Items.Get(patch.Id)!=null : EntityTypes.Get(patch.Id)!=null)))
                throw new InvalidDataException("Reserved or conflicting ID "+patch.Id);
            all[patch.Key]=Full(patch);
        }
        // Check the complete loadouts, including unchanged built-ins and other saved drafts.
        var slots=new Dictionary<(int,string),string>();
        foreach(var item in all.Values.Where(d=>d.Kind==Item && Starter(d)))
        {
            int mask=Int(item.Fields["StarterFactions"]);
            for(int faction=FactionId.FirstPlayable;faction<=FactionId.LastPlayable;faction++)
            {
                if((mask & (1 << faction))==0) continue;
                string slot=item.Fields["Category"].ToString(), name=item.Fields["Name"].ToString();
                if(!slots.TryAdd((faction,slot),name))
                    throw new InvalidDataException($"{Choices["Faction"][faction]} can only start with one {slot}. Check {slots[(faction,slot)]} and {name}.");
            }
        }
        foreach(var npc in all.Values.Where(d=>d.Kind==Enemy && d.Id!=EntityTypes.LostCube))
            if(all.TryGetValue("item/"+npc.Fields["Weapon"],out var held) && Starter(held))
                throw new InvalidDataException(npc.Fields["Name"]+" needs a weapon above Tier 0.");
        int cacheTables=0;
        foreach(var patch in changes)
        {
            var d=all[patch.Key];
            var f=d.Fields;
            bool fresh=!Originals.ContainsKey(d.Key);
            string V(string name)=>f[name]?.ToString()??"";
            int I(string name)=>Int(f[name]);
            bool B(string name)=>f[name].GetValue<bool>();
            void Need(bool ok,string message){if(!ok)throw new InvalidDataException(d.Key+" · "+message);}
            void Range(string key,double min,double max){
                Need(double.TryParse(V(key),NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&n>=min&&n<=max,
                    key+" must be between "+min+" and "+max+".");
            }
            var fields=Fields(d.Kind);
            foreach(var field in fields.Where(x=>x.FieldType!=typeof(StatBlock))) Literal(field,f[field.Name]);
            foreach(var pair in f)
            {
                if(d.Kind==Item && Stat(pair.Key)) { Range(pair.Key,-999,999); Int(pair.Value); }
                else Need(fields.Any(a=>a.Name==pair.Key && a.FieldType!=typeof(StatBlock)),"Unrecognised field "+pair.Key);
            }
            Need(V("Name").Trim().Length>0 && V("Name")==V("Name").Trim(),"Give this design a name without leading or trailing spaces.");
            static string Key(string name)=>Regex.Replace(name.Replace(" ","").Replace("'","").ToLowerInvariant(),"^the","");
            if(fresh||patch.Fields.ContainsKey("Name"))
                Need(!all.Values.Any(a=>a.Kind==d.Kind && a.Id!=d.Id && Key(a.Fields["Name"].ToString())==Key(V("Name"))),"That name is already in use.");
            if(d.Kind==Table || d.Kind==Enemy)
            {
                foreach(var entry in Entries(f["Drops"]))
                {
                    Need(all.TryGetValue("item/"+entry.Item,out var target) && !target.Fields["NpcOnly"].GetValue<bool>(),
                         "Choose a player item for each drop. Check item #"+entry.Item+".");
                    Need(!Starter(target),target.Fields["Name"]+" is starter gear and cannot drop.");
                    Need(entry.Max<=Int(target.Fields["MaxStack"]),target.Fields["Name"]+" has a stack limit of "+target.Fields["MaxStack"]+".");
                }
                if(d.Kind==Table)
                {
                    if(B("WorldCaches"))Need(++cacheTables<=1,"Only one table can supply world caches. Untick the previous one first.");
                    continue;
                }
                Need(I("LootTable")==0||all.ContainsKey("table/"+I("LootTable")),"The selected base table is missing.");
            }
            if(d.Kind==Item)
            {
                var category=V("Category"); var weapon=V("Weapon");
                Need(category is not ("None" or "Hat") && (!fresh || category is not ("Ammo" or "Cartridge")),"This category has dedicated game logic.");
                if(!fresh) foreach(string locked in new[]{"Category","Weapon","NpcOnly","Ammo","IsBelt","PlacesBlock"})
                    Need(!patch.Fields.ContainsKey(locked)|| (locked=="Ammo" && weapon=="Firearm"),"Keep the original "+locked+" for existing items.");
                Need((category=="Weapon")== (weapon!="None"),"Choose a compatible weapon family.");
                Range("Tier",B("NpcOnly")?1:0,category is "Chain" or "Ability"?Items.MaxAccessoryTier:Items.MaxGearTier);
                Need(d.Id!=Items.LumberjackAxe || I("Tier")==1,"The Lumber Axe stays at Tier 1.");
                Need((I("StarterFactions") & ~Factions.AliveMaskAll())==0,"Choose playable starter factions.");
                Need(I("StarterFactions")==0 || Starter(d),"Only Tier 0 equipment can be assigned to new characters.");
                Need(!Starter(d) || I("UniqueFrom")==0,"Starter items cannot be boss rewards.");
                Range("FuelPower",0,1000000); Range("PawnCents",0,30000);
                if(d.Id==Items.Cent)Need(I("MaxStack")==999 && category=="Currency" && I("FuelPower")==0,"Cent must stack to 999 and derive fuel from Dollars.");
                Range("MaxStack",1,category is "Ammo" or "Placeable" or "Material" or "Currency" or "Trophy"?9999:1);
                Need(!B("NpcOnly")||category=="Weapon","Only weapons can be NPC equipment.");
                Need(I("UniqueFrom")==0||category=="Weapon"&&!B("NpcOnly"),"Boss rewards must be player weapons.");
                if(category=="Weapon"){
                    Range("DamageMin",1,100000);Range("DamageMax",I("DamageMin"),100000);
                    Range("Range",.1,50);Range("Cooldown",.05,60);
                    if(weapon=="Melee")Need(V("Motion") is "Automatic" or "Axe" or "Blade","Select a melee animation.");
                    else {Range("ProjectileSpeed",.1,100);Range("ProjectileRadius",.01,3);}
                    if(weapon=="Firearm"){
                        Need(V("Ammo")!="None"||B("NpcOnly"),"Select ammunition.");
                        Need(V("Motion") is "Automatic" or "Pistol" or "Smg" or "Rifle","Select a gun animation.");
                        Range("ReloadTime",.05,60);Range("AmmoCapacity",1,999);Range("Ricochet",0,12);
                    }
                    if(weapon=="Orb"){Range("CastTime",.05,60);Range("BigProjectileSpeed",.1,100);Range("BigProjectileRadius",.01,3);}
                }
                Need(I("Ability")==GearAbility.None || I("Tier")>=1 && I("Tier")<=Balance.ActiveAbilityTiers,
                    "Vanish, Fear and Blind currently support T1 and T2. Use Placeholder for other tiers.");
                // GearAbility.None deliberately reserves a lootable item for a later effect.
                Need(category=="Ability" || I("Ability")==GearAbility.None,"Only ability gear can have an active effect.");
                Need(category=="Chain" || V("Passive")=="None","Only chains can have a passive effect.");
                if(category=="Placeable")Need(I("PlacesBlock")!=0,"Select a placeable block.");
                if(category=="Container")Need(I("ContainerSlots")==InventoryLayout.SlotsPerContainer,"Container capacity is shared with the inventory layout.");
            }
            else
            {
                Need(V("Kind") is "Boss" or "Npc" or "Pest","Choose an NPC, boss or pest.");
                bool cube=d.Id==EntityTypes.LostCube;
                if(cube)Need(patch.Fields.All(p=>p.Key is "MaxHp" or "MaxHpTo"),"Cube Fall controls the escaped Cube. Only its health can be changed.");
                if(!fresh)Need(!patch.Fields.ContainsKey("Role") && !patch.Fields.ContainsKey("ResidentVariant"),"Keep original NPC roles and variants.");
                if(V("Role")!="None")Need(V("Kind")=="Npc" && (I("ResidentVariant")==0 || d.Id is EntityTypes.MillHand or EntityTypes.JawCollector or EntityTypes.Hoarder or EntityTypes.Broker or EntityTypes.Stoker),"Only service NPCs provide a service.");
                Need((V("Role")=="Broker")==(d.Id==EntityTypes.Broker),"Only the pawnbroker runs the pawn shop.");
                Need((V("Role")=="Stoker")==(d.Id==EntityTypes.Stoker),"Only the Ash Tender feeds the Cinder Maw.");
                if(d.Id==EntityTypes.Hoarder)Need(V("Role")=="Banker","The Hoarder runs the West Wood bank.");
                if(V("Role")=="Collector")Need(d.Id==EntityTypes.JawCollector,"Jaw Collection belongs to the Jaw Collector.");
                if(I("ResidentVariant")!=0)Need(V("Kind")=="Npc","Resident variants need the NPC type.");
                Need(!fresh || V("Kind")!="Boss","Boss encounters require faction setup. Choose NPC or pest.");
                if(!fresh)Need(!patch.Fields.ContainsKey("Kind") && !patch.Fields.ContainsKey("Faction"),"Keep existing NPC types and factions.");
                Need(V("Kind")!="Pest" || I("Faction")==FactionId.Pests,"Wild pests need the Pests faction.");
                foreach(string name in SpecialDamage)
                {
                    Range(name,0,100000);
                    Range(name+"To",0,100000);
                    int low=I(name),high=I(name+"To");
                    Need(high==0 || (low>0 && high>=low),name+" needs a positive minimum and an equal or higher maximum.");
                }
                foreach(var (name,limits) in SpawnRanges)
                {
                    Range(name,limits[0],limits[1]);
                    string end=name+"To";
                    double high=double.Parse(V(end),CultureInfo.InvariantCulture);
                    if(high==0)continue;
                    Need(high>=double.Parse(V(name),CultureInfo.InvariantCulture),name+" maximum cannot be below its minimum.");
                    Range(end,limits[0],limits[1]);
                }
                Need(Regex.IsMatch(V("SpriteKey"),"^[a-zA-Z0-9_-]+$") && Regex.IsMatch(V("ArtTemplate"),"^[a-zA-Z0-9_-]*$"),"Use simple sprite keys.");
                if(d.Id==EntityTypes.WashedLarvae)
                {
                    Need(V("SpriteKey")=="washed_larvae" && V("ArtTemplate")=="" && V("SpriteScale")=="1" && V("SpriteScaleTo")=="0",
                        "Washed Larvae uses fixed-size articulated artwork.");
                    Need(I("MaxHp")>=8,"Allow at least 8 HP for the head and severable sections.");
                }
                if(!cube)Need(all.TryGetValue("item/"+I("Weapon"),out var w) && w.Fields["Category"].ToString()=="Weapon","Select a valid weapon.");

            }
        }
    }

    public static string Generate(List<Design> changes)
    {
        Check(changes);
        var b=new StringBuilder("// Generated by HotW Designer from Designs/Workshop.json. Edit designs in the tool.\nnamespace HotW.Shared\n{\n");
        foreach(string kind in Types.Keys)
        {
            if(kind==Table&&!changes.Any(d=>d.Kind==Table))continue;
            string table=kind==Item?"Items":kind==Table?"LootTables":"EntityTypes",type=Types[kind].Name;
            b.Append("    public static partial class "+table+"\n    {\n        static partial void RegisterDesigns()\n        {\n");
            foreach(var patch in changes.Where(x=>x.Kind==kind && x.Fields.Count>0).OrderBy(x=>x.Id))
            {
                bool fresh=!Originals.ContainsKey(patch.Key);
                var f=Full(patch).Fields;
                b.Append("            {\n                "+type+" d = "+(fresh?"new "+type+"()":"Get("+patch.Id+")")+";\n");
                void Set(string name,string value)=>b.Append("                d."+name+" = "+value+";\n");
                if(fresh)Set("Id",patch.Id.ToString());
                foreach(var field in Fields(kind).OrderBy(x=>x.Name,StringComparer.Ordinal)){
                    if(field.FieldType==typeof(StatBlock)){
                        if(f["Category"].ToString() is "Armour" or "Ability" or "Chain"){
                            if(fresh)Set("Stats","new StatBlock()");
                            foreach(string stat in Stats)
                                if(patch.Fields.TryGetPropertyValue("Stat_"+stat,out var v))Set("Stats[StatId."+stat+"]",Int(v).ToString());
                        }
                    }
                    else if(patch.Fields.ContainsKey(field.Name))Set(field.Name,Literal(field,f[field.Name]));
                }
                if(kind==Item && f["Category"].ToString()=="Weapon" && (fresh||patch.Fields.ContainsKey("Ammo"))){
                    bool npc=f["NpcOnly"].GetValue<bool>();
                    if(f["Weapon"].ToString()=="Firearm")
                        Set("ProjectileKind","ProjectileKind."+(npc?"EnemyBullet":"Bullet"+f["Ammo"]));
                    if(f["Weapon"].ToString()=="Orb"){
                        Set("ProjectileKind",npc?"ProjectileKind.EnemyBolt":"ProjectileKind.OrbBolt");
                        Set("BigProjectileKind",npc?"ProjectileKind.EnemyBig":"ProjectileKind.OrbBig");
                    }
                }
                if(fresh)b.Append("                Defs.Add(d.Id, d);\n");
                if(fresh&&kind!=Table)b.Append("                AllList.Add(d);\n");
                b.Append("            }\n");
            }
            b.Append("        }\n    }\n");
        }
        return b.Append("}\n").ToString();
    }
}
