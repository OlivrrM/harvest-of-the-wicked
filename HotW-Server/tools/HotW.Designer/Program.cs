using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using HotW.Shared;

var options=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true};
var home=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../.."));
var root=Path.GetFullPath(Path.Combine(home,"../../.."));
var workshop=Path.Combine(root,"Designs","Workshop.json");
var code=Path.Combine(root,"HotW-Client","Assets","HotW","Shared","Data","DesignedContent.cs");
var icons=Path.Combine(root,"HotW-Client","Assets","HotW","Resources","HotW","ItemIcons");
var soundFolder=Path.Combine(root,"HotW-Client","Assets","HotW","Resources","HotW","Combat");
IEnumerable<ushort> IconIds(){
    if(!Directory.Exists(icons))yield break;
    foreach(string path in Directory.EnumerateFiles(icons,"*.png"))
        if(ushort.TryParse(Path.GetFileNameWithoutExtension(path),out var id))yield return id;
}
var layout=File.ReadAllText(Path.Combine(home,"wwwroot","layout.json"));
var groups=JsonNode.Parse(layout);
var initial = new Library(new(),new());
if(!Directory.Exists(Path.GetDirectoryName(code)))throw new Exception("Open the tool from the HotW project.");
var ends=groups[Catalog.Enemy]["Ranges"].AsArray().Select(n=>n.ToString()).ToHashSet();
if(!ends.SetEquals(Catalog.SpawnRanges.Keys.Select(n=>n+"To")))
    throw new Exception("Keep NPC range controls and limits in sync.");
var damage=groups[Catalog.Enemy]["Special damage"].AsArray().Select(n=>n.ToString()).ToHashSet();
if(!damage.SetEquals(Catalog.SpecialDamage))throw new Exception("Update the damage fields for each NPC special.");
foreach(var kind in Catalog.Types.Keys)
{
    var assigned=groups[kind].AsObject().SelectMany(p=>p.Value.AsArray()).Select(x=>x.ToString()).ToArray();
    var expected=Catalog.Fields(kind).Select(f=>f.Name).ToArray();
    var missing=expected.Except(assigned).Concat(assigned.Except(expected)).ToArray();
    if(missing.Length>0||assigned.Length!=expected.Length)throw new Exception("Update Designer layout for "+kind+": "+string.Join(", ",missing));
}
string Serial(Library db)=>JsonSerializer.Serialize(db,options).Replace("\r\n","\n")+"\n";
string Read(string path)=>File.Exists(path)?File.ReadAllText(path).Replace("\r\n","\n"):"";
Library Load()=>File.Exists(workshop)?JsonSerializer.Deserialize<Library>(Read(workshop),options):initial;
void Write(string path,string content)
{
    string previous=Read(path);
    if(previous==content)return;
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    string temp=path+"."+Guid.NewGuid().ToString("N")+"~";
    try
    {
        File.WriteAllText(temp,content);
        // Windows indexers and the editor can briefly hold a destination open after a save.
        for(int retry=0;;retry++)
        {
            if(retry>0 && Read(path)!=previous)throw new InvalidDataException(Path.GetFileName(path)+" changed while saving. Reopen the designer.");
            try { File.Move(temp,path,true);break; }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException)
            {
                if(retry>=5)throw new IOException("Could not replace "+Path.GetFileName(path)+". "+e.Message,e);
                Thread.Sleep(40<<retry);
            }
        }
    }
    finally {if(File.Exists(temp))File.Delete(temp);}
}
if(args.Contains("--init")&&!File.Exists(workshop)&&!File.Exists(code)){
    Write(workshop,Serial(initial));Write(code,Catalog.Generate(initial.Published));
}
var db=Catalog.Upgrade(Load());
var source=Read(code);
var disk=Read(workshop);
bool InSync()=>Catalog.Generate(db.Published)==source;
var originals=Catalog.Originals.Values.ToList();
Catalog.CheckLibrary(db);
if(args.Contains("--check")||args.Contains("--init")){
    if(!InSync())throw new Exception("Workshop source and generated code differ. Review the file and apply from Designer.");
    Catalog.Check(originals.Select(d=>new Design(d.Kind,d.Id,new JsonObject())).ToList());
    var blanks=Catalog.BlankGear().Select((fields,index)=>{
        fields["Name"]="Blank "+fields["Category"];
        return new Design(Catalog.Item,(ushort)(EntityTypes.FirstDesign+index),fields);
    }).ToList();
    Catalog.Check(blanks);
    // Report published art coverage without blocking drafts and future items.
    var retail=originals.Where(d=>d.Kind==Catalog.Item && d.Retail==true).Select(d=>d.Id).ToHashSet();
    foreach(var d in db.Published.Where(d=>d.Kind==Catalog.Item)){
        if(d.Retail==true) retail.Add(d.Id);
        if(d.Retail==false) retail.Remove(d.Id);
    }
    var available=IconIds().ToHashSet();
    var missing=retail.Except(available).OrderBy(id=>id).ToArray();
    Console.WriteLine($"Retail item icons: {retail.Count-missing.Length}/{retail.Count} present.");
    if(missing.Length!=0)Console.WriteLine("Using initials for item IDs " + string.Join(", ",missing));
    Console.WriteLine($"Build {BuildInfo.Build} | {originals.Count} templates | {Catalog.Stats.Length} stats | {db.Published.Count} applied | {db.Drafts.Count} drafts. Layout, references and generated code checked.");
    return;
}
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=home, WebRootPath=Path.Combine(home,"wwwroot")});
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(k=>{k.Listen(System.Net.IPAddress.Loopback,0);k.Limits.MaxRequestBodySize=262144;});
var app=builder.Build();
var gate=new object();
string revision=Guid.NewGuid().ToString("N");
var abilityDetails=Catalog.Choices["Ability"].Keys.ToDictionary(id=>id,
    id=>Enumerable.Range(0,Items.MaxAccessoryTier+1).Select(tier=>Items.AbilityDescription((byte)id,tier)).ToArray());
object Model()=>new {
    fuel=Enumerable.Range(0,11).Select(i=>new ItemDef{Tier=i}.Fuel).ToArray(),
    pawnOverrides=new Dictionary<int,int>{{Items.Jawbone,Items.Get(Items.Jawbone).PawnValue},{Items.Lumber,Items.Get(Items.Lumber).PawnValue}},
    pawn=Enumerable.Range(0,11).Select(i=>new ItemDef{Tier=i,Category=ItemCategory.Material}.PawnValue).ToArray(),
    itemIcons=IconIds().OrderBy(id=>id).ToArray(),
    activeTiers=Balance.ActiveAbilityTiers, abilityDetails, abilityNames=Catalog.Choices["Ability"].Keys.ToDictionary(id=>id,id=>GearAbility.Name((byte)id)),
    larvaFight=new { cutPercent=Balance.LarvaCutPercent, step=Balance.LarvaCounterStep, tell=Balance.LarvaCounterWindup,
        brace=Balance.LarvaBracePerLink, min=Balance.LarvaVolleyMin, max=Balance.LarvaVolleyMax },
    larva=EntityTypes.WashedLarvae,pincer=Items.PincerBite,rat=EntityTypes.Rat,heron=EntityTypes.DitchHeron,bill=Items.HeronBill,maggot=EntityTypes.Maggot,dog=EntityTypes.StrayDog,watcher=EntityTypes.Watcher,neighbour=EntityTypes.Neighbour,
    dashMultiplier=Balance.DashDamageMultiplier,blankGear=Catalog.BlankGear(),
    advanceLimit=MeleeSim.AdvanceLimit,advanceTime=MeleeSim.AdvanceWindup,advanceCooldown=MeleeSim.AdvanceCooldown,
    swipeFraction=MeleeSim.SwipeVisualFraction,
    impact=new { slow=Balance.HitSlowFraction, duration=Balance.HitSlowDuration,
        perPoint=Balance.ReductionPerHardiness, cap=Balance.MaxHardinessReduction,
        resist=Balance.SlowReductionPerQuickness, slowCap=Balance.MaxSlowReduction, pulseRadius=Balance.LevelPulseRadius, followUp=Balance.FollowUpPush },
    boltFraction=Balance.OrbBoltDamageFraction,lumberAxe=Items.LumberjackAxe,wood=Items.Log,planks=Items.Lumber,treeHealth=TileDefs.Block(BlockType.Tree).MaxHp,playable=Enumerable.Range(FactionId.FirstPlayable,FactionId.PlayableCount),
    build=BuildInfo.Build,escapedCube=EntityTypes.LostCube,revision,inSync=InSync(),originals,db,layout=groups,
    spawnRanges=Catalog.SpawnRanges,levelBandChance=EntityTypeDef.LevelBandChance,choices=Catalog.Choices, stats=Catalog.Stats, first=EntityTypes.FirstDesign,
    schema=Catalog.Types.Keys.ToDictionary(k=>k,Catalog.Schema),
    limits=new { tier=Items.MaxGearTier, accessory=Items.MaxAccessoryTier, level=Balance.MaxLevel },
    motions=Items.All.Where(x=>x.IsWeapon).ToDictionary(x=>x.Id,x=>Items.MotionFor(x.Id).ToString())
};
app.Use(async (ctx,next)=>{
    var request=ctx.Request;
    if(request.Host.Host!="127.0.0.1" || (request.Method!="GET" &&
        (request.Headers.Origin!="http://"+request.Host || !request.HasJsonContentType()))){
        ctx.Response.StatusCode=403;return;
    }
    ctx.Response.Headers["Cache-Control"]="no-store";
    ctx.Response.Headers["Content-Security-Policy"]="default-src 'self'; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/type/{face}.ttf",(string face)=>{
    var path=Path.Combine(root,"HotW-Client","Assets","HotW","Resources","HotW","Hud",face=="bold"?"PTSerif-Bold.ttf":"PTSerif-Regular.ttf");
    return File.Exists(path)?Results.File(path,"font/ttf"):Results.NotFound();
});
app.MapGet("/speaker-portraits.png",()=>{
    var path=Path.Combine(root,"HotW-Client","Assets","HotW","Resources","HotW","Hud","Speakers.bytes");
    return File.Exists(path)?Results.File(path,"image/png"):Results.NotFound();
});
app.MapGet("/item-icons/unknown.png",()=>Results.File(Path.GetFullPath(Path.Combine(icons,"..","Hud","Unknown.png")),"image/png"));
app.MapGet("/item-icons/{id:int}.png",(ushort id)=>{
    var path=Path.Combine(icons,id+".png");
    return File.Exists(path)?Results.File(path,"image/png"):Results.NotFound();
});
app.MapGet("/combat-sounds/{name}.wav",(string name)=>{
    if(name.Any(ch=>!char.IsAsciiLetterOrDigit(ch)&&ch!='-'))return Results.NotFound();
    var path=Path.Combine(soundFolder,name+".wav");
    return File.Exists(path)?Results.File(path,"audio/wav"):Results.NotFound();
});
app.MapGet("/catalog",()=>{lock(gate)return Results.Json(Model());});
app.MapPost("/edit/{action}",(string action,Edit edit)=>{
    lock(gate)try{
        if(edit.Revision!=revision||Read(workshop)!=disk||Read(code)!=source)
            return Results.Conflict(new {error="Another window or process changed these designs. Reopen the tool before saving."});
        var drafts=db.Drafts.ToList();
        var pub=db.Published;
        var pending=new HashSet<ushort>(db.PendingItemDeletes);
        var retired=new HashSet<ushort>(db.RetiredItemIds);
        if(action=="apply"){
            pub=db.Merged();
            retired.UnionWith(pending);
            pending.Clear();
            drafts.Clear();
        }else if(action is "delete" or "undoDelete"){
            var item=edit.Entry;
            if(item==null || item.Kind!=Catalog.Item || item.Id<EntityTypes.FirstDesign ||
                Catalog.Originals.ContainsKey(item.Key) || !pub.Concat(drafts).Any(d=>d.Key==item.Key))
                throw new InvalidDataException("Only saved custom items can be deleted.");
            if(action=="delete") pending.Add(item.Id);
            else pending.Remove(item.Id);
        }else{
            var row=edit.Entry??throw new InvalidDataException("Select a design.");
            if(row.Kind==Catalog.Item && pending.Contains(row.Id))
                throw new InvalidDataException("Undo this deletion in Drafts before editing the item.");
            var previous=pub.FirstOrDefault(p=>p.Key==row.Key);
            drafts.RemoveAll(p=>p.Key==row.Key);
            if(action=="save"){
                if(row.Fields==null||!Catalog.Types.ContainsKey(row.Kind))throw new InvalidDataException("Missing fields.");
                var delta=Catalog.Delta(row);
                var old=previous==null?null:Catalog.Full(previous);
                if(old!=null&&!Catalog.Originals.ContainsKey(row.Key)&&row.Kind==Catalog.Item)
                    foreach(string k in new[]{"Category","Weapon","NpcOnly","IsBelt"})
                        if(!JsonNode.DeepEquals(old.Fields[k],row.Fields[k]))throw new InvalidDataException("Keep the published "+k+" for saved inventories.");
                if(previous!=null ? previous.Retail!=delta.Retail || !JsonNode.DeepEquals(previous.Fields,delta.Fields) : delta.Retail.HasValue || delta.Fields.Count!=0)
                    drafts.Add(delta);
            }else if(action!="discard")throw new InvalidDataException("Unknown editor action.");
        }
        var next=new Library(pub,drafts){PendingItemDeletes=pending,RetiredItemIds=retired};
        Catalog.CheckLibrary(next);
        string file=action=="apply"?Catalog.Generate(pub):source;
        string data=Serial(next);
        if(action=="apply")Write(code,file);
        try{Write(workshop,data);}catch{if(action=="apply")Write(code,source);throw;}
        source=file;disk=data;db=next;revision=Guid.NewGuid().ToString("N");
        return Results.Json(Model());
    }catch(Exception e){return Results.BadRequest(new {error=e.Message});}
});
await app.StartAsync();
var url=app.Urls.Single();
Console.WriteLine("HotW Designer is open at "+url);
Console.WriteLine("Close this window to stop the editor. Saved drafts stay in Designs/Workshop.json.");
if(!args.Contains("--headless"))Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
await app.WaitForShutdownAsync();

record Edit(string Revision, Design Entry);
