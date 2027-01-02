using RomSelect;
void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
Files.DataDir=Path.Combine(Path.GetTempPath(),"rs141-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Files.DataDir);
try{
 var rows=Enumerable.Range(0,10596).Select(i=>new RomRow(new InventoryEntry{File=$"game{i}.7z"},null)).ToArray();
 int changed=0;foreach(var row in rows)row.PropertyChanged+=(s,e)=>{if(e.PropertyName==nameof(RomRow.Selected))changed++;};
 rows[667].Selected=true;Assert(rows.Count(r=>r.Selected)==1&&rows[667].Selected&&changed==1,"single row selection: other 10595 rows unchanged");
 rows[667].Selected=false;Assert(rows.All(r=>!r.Selected)&&changed==2,"uncheck changes exactly one row");
 rows[8].SetState("Déjà présent","Valide","Valide");Assert(rows[8].AlreadyExported&&!rows[8].Selected,"already exported state independent of selection");
 rows[8].Entry.ForceReplace=true;rows[8].Selected=true;Assert(rows.Count(r=>r.Selected)==1,"forced export selection independent");
 var state=new State{Source="source",Destination="export",AuditMode="all",Dark=true,Inventory=rows.Select(r=>r.Entry).ToList(),PendingSourceAudit=new(){Ids=["a","b"],Done=1}};Files.SaveState(state);
 var loaded=Files.LoadState();Assert(loaded.Inventory.Count==10596&&loaded.Inventory.Count(r=>r.Selected)==1&&loaded.Source=="source"&&loaded.PendingSourceAudit!.Done==1,"existing state, selections and resume information round-trip");
 var g=GenreCatalog.Load();Assert(g.Version=="0.289"&&g.Entries.Count>50000,"embedded reference loads");
 Assert(g.Entries["sf2"].Subgenre=="Duel 2D"&&g.Entries["ffight"].Subgenre=="Beat 'em up"&&g.Entries["mslug"].Subgenre=="Run and gun"&&g.Entries["1943"].Subgenre=="Shoot 'em up vertical"&&g.Entries["gauntlet"].Genre=="Aventure","known arcade genre examples");
 Assert(g.Entries["dkong"].Arcade&&!g.Entries["100lions"].Arcade&&!g.Entries["aes"].Arcade&&!g.Entries["lola8a"].Arcade&&!g.Entries["neogeo"].Arcade,"arcade excludes slots, consoles, computers, BIOS");
 Assert(g.Resolve("unknown",new Meta{Parent="dkong",Kind="Clone"},new Dictionary<string,Meta>()).Genre=="Plateforme","clone inherits category when missing");
 Assert(g.Resolve("unknown",new Meta{RomOf="dkong",Kind="Machine / jeu"},new Dictionary<string,Meta>())==GameGenre.Unknown,"no BIOS/ROM dependency inheritance");
 Assert(g.Resolve("unknown",new Meta{Parent="dkong",Kind="BIOS"},new Dictionary<string,Meta>()).Arcade==false,"BIOS excluded even with parent");
 var parsed=GenreCatalog.Parse(";; catver.ini 0.290\n[Category]\na=Fighter / 2.5D\nb=Computer / Home System\n[VerAdded]\na=0.001",null,"Import local");Assert(parsed.Entries.Count==2&&parsed.Entries["a"].Arcade&&!parsed.Entries["b"].Arcade,"INI import limits parsing to Category");
 bool rejected=false;try{GenreCatalog.Parse("[VerAdded]\na=0.001",null,"Import local");}catch(IOException){rejected=true;}Assert(rejected,"reject malformed import");
 parsed.Save();Assert(GenreCatalog.Load().Entries.Count==2,"custom categories persist independently");File.Delete(GenreCatalog.CachePath);Assert(GenreCatalog.Load().Version=="0.289","restore embedded categories");
 Assert(Updater.CurrentVersion=="1.9.0","exact previous v1.9 validator");
 string path=Path.GetFullPath(args[0]);Assert(Updater.FindLatest(Path.GetDirectoryName(path)!)==path,"v1.9 detects the new update");
 var package=await Updater.Prepare(path,"",CancellationToken.None);Assert(package.Manifest.Version==args[1]&&File.Exists(Path.Combine(package.Stage,"candidate.exe")),"v1.9 validates SHA256, x64 PE and version and stages executable");Updater.Clean(package.Stage);
 await GitHubTests.Run(Files.DataDir);
 Release110Tests.Run();
 Release111Tests.Run();
}finally{Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();Directory.Delete(Files.DataDir,true);}
