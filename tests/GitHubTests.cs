using RomSelect;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
internal static class GitHubTests {
 sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> respond):HttpMessageHandler {
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){ct.ThrowIfCancellationRequested();return Task.FromResult(respond(request));}
 }
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 static string Json(byte[] data,string tag="v1.9",bool draft=false,bool prerelease=false,string? digest=null,string? name=null)=>JsonSerializer.Serialize(new{
  tag_name=tag,draft,prerelease,body="Sample release notes",
  assets=new[]{new{id=42L,name=name??"RomSelect_Update_"+tag[1..]+".zip",size=(long)data.Length,state="uploaded",digest=digest??"sha256:"+Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()}}
 });
 static HttpResponseMessage Reply(HttpStatusCode code,HttpContent? body=null)=>new(code){Content=body??new StringContent("")};
 static HttpResponseMessage Redirect(string url){var r=Reply(HttpStatusCode.Found);r.Headers.Location=new Uri(url);return r;}
 static async Task Reject(Func<Task> work,string message){try{await work();}catch(IOException){Assert(true,message);return;}throw new Exception("Expected rejection: "+message);}
 public static async Task Run(string path){
  byte[] bytes=[1,2,3,4,5];var token="github_pat_"+new string('x',60);var json=Json(bytes);
  Assert(GitHubUpdates.ValidToken(token)&&!GitHubUpdates.ValidToken("token with spaces"),"fine-grained token format");
  var rel=GitHubUpdates.ParseRelease(json);
  Assert(rel.Version==new Version(1,9,0)&&rel.AssetId==42&&rel.Notes=="Sample release notes","GitHub stable release metadata and version normalization");
  await Reject(()=>Task.FromResult(GitHubUpdates.ParseRelease(Json(bytes,prerelease:true))),"reject prereleases");
  await Reject(()=>Task.FromResult(GitHubUpdates.ParseRelease(Json(bytes,draft:true))),"reject drafts");
  await Reject(()=>Task.FromResult(GitHubUpdates.ParseRelease(Json(bytes,digest:""))),"require GitHub asset SHA-256");
  await Reject(()=>Task.FromResult(GitHubUpdates.ParseRelease(Json(bytes,name:"unrelated.zip"))),"reject unexpected asset name");
  using(var http=new HttpClient(new Handler(r=>{
   Assert(r.RequestUri!.AbsoluteUri=="https://api.github.com/repos/NNCluber/RomSelect/releases/latest"&&r.Headers.Authorization?.Parameter==token,"metadata request uses exact repository and bearer token");
   return Reply(HttpStatusCode.OK,new StringContent(json));
  })))Assert((await GitHubUpdates.LatestAsync(http,token,CancellationToken.None)).Tag=="v1.9","read latest private release");
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.Unauthorized))))await Reject(()=>GitHubUpdates.LatestAsync(http,token,CancellationToken.None),"expired token rejected");
  int reads=0, attempts=0;
  using(var http=new HttpClient(new Handler(r=>{
   Assert(r.Headers.Authorization==null,"public request carries no token");
   return Reply(HttpStatusCode.OK,new StringContent(json));
  }))){
   var publicResult=await GitHubUpdates.LatestPreferredAsync(http,()=>{reads++;return token;},CancellationToken.None);
   Assert(publicResult.Token==null&&reads==0&&publicResult.Release.Tag=="v1.9","public release never accesses stored credentials");
  }
  using(var http=new HttpClient(new Handler(r=>{
   attempts++;
   if(attempts==1){Assert(r.Headers.Authorization==null,"private discovery starts anonymously");return Reply(HttpStatusCode.NotFound);}
   Assert(r.Headers.Authorization?.Parameter==token,"private retry uses saved credential");
   return Reply(HttpStatusCode.OK,new StringContent(json));
  }))){
   var privateResult=await GitHubUpdates.LatestPreferredAsync(http,()=>{reads++;return token;},CancellationToken.None);
   Assert(privateResult.Token==token&&reads==1&&attempts==2,"private repository falls back to saved token");
  }
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.NotFound)))){
   try{await GitHubUpdates.LatestPreferredAsync(http,()=>null,CancellationToken.None);throw new Exception("Missing access exception");}
   catch(GitHubAccessException){Assert(true,"private repository without token requires authorization");}
  }
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.InternalServerError)))){
   await Reject(()=>GitHubUpdates.LatestPreferredAsync(http,()=>{reads++;return token;},CancellationToken.None),"server error is not an authentication prompt");
   Assert(reads==1,"server error never accesses credentials");
  }
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.OK,new StringContent("not json"))))){
   await Reject(()=>GitHubUpdates.LatestPreferredAsync(http,()=>{reads++;return token;},CancellationToken.None),"invalid metadata is not an authentication prompt");
   Assert(reads==1,"malformed release never accesses credentials");
  }
  using(var http=new HttpClient(new Handler(r=>{
   Assert(r.RequestUri!.AbsoluteUri=="https://api.github.com/repos/NNCluber/RomSelect"&&r.Headers.Authorization==null,"repository visibility probed anonymously");
   return Reply(HttpStatusCode.OK);
  })))Assert(await GitHubUpdates.ProbeAccessAsync(http,CancellationToken.None)==RepositoryAccess.Public,"public repository hides token setup");
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.NotFound))))Assert(await GitHubUpdates.ProbeAccessAsync(http,CancellationToken.None)==RepositoryAccess.Restricted,"inaccessible repository permits token setup");
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.Forbidden))))Assert(await GitHubUpdates.ProbeAccessAsync(http,CancellationToken.None)==RepositoryAccess.Unknown,"rate limit does not incorrectly classify repository as private");
  var file=Path.Combine(path,"testgithub.zip");int requests=0;
  using(var http=new HttpClient(new Handler(r=>{
   requests++;
   if(requests==1){Assert(r.RequestUri!.AbsoluteUri.EndsWith("/releases/assets/42")&&r.Headers.Authorization?.Parameter==token,"asset API receives token");
    return Redirect("https://release-assets.githubusercontent.com/test?signature=example");}
   Assert(r.RequestUri!.Host=="release-assets.githubusercontent.com"&&r.Headers.Authorization==null,"token never forwarded to download redirect");
   return Reply(HttpStatusCode.OK,new ByteArrayContent(bytes));
  })))await GitHubUpdates.DownloadAsync(http,rel,token,file,null,CancellationToken.None);
  Assert(File.ReadAllBytes(file).SequenceEqual(bytes),"GitHub ZIP download verified");File.Delete(file);
  using(var http=new HttpClient(new Handler(r=>Redirect("https://example.com/file"))))await Reject(()=>GitHubUpdates.DownloadAsync(http,rel,token,file,null,CancellationToken.None),"reject untrusted redirect");
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.OK,new ByteArrayContent([1,2,3,4,6])))))await Reject(()=>GitHubUpdates.DownloadAsync(http,rel,token,file,null,CancellationToken.None),"reject ZIP hash mismatch");
  Assert(!File.Exists(file),"failed download removes partial file");
  using(var http=new HttpClient(new Handler(r=>Reply(HttpStatusCode.OK,new ByteArrayContent([1,2,3])))))await Reject(()=>GitHubUpdates.DownloadAsync(http,rel,token,file,null,CancellationToken.None),"reject mismatched asset size");
  Assert(!File.Exists(file),"size mismatch leaves no partial file");
  if(OperatingSystem.IsWindows()){
   var target="RomSelect/CI-test/"+Guid.NewGuid().ToString("N");
   try{GitHubCredential.Save(target,token);}catch(IOException e)when(e.Message.Contains("(1312)")){Console.WriteLine("SKIP Credential Manager unavailable in noninteractive CI session");return;}
   try{
    Assert(GitHubCredential.Read(target)==token,"Windows Credential Manager isolated mock token round-trip");
   }finally{GitHubCredential.Forget(target);}
   Assert(GitHubCredential.Read(target)==null,"Windows Credential Manager forget credential");
  }
 }
}
