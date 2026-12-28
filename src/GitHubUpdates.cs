using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RomSelect;
public sealed record GitHubRelease(string Tag,Version Version,string Notes,long AssetId,string AssetName,long Size,string Digest);
public sealed class GitHubAccessException(string message):IOException(message) { }
public enum RepositoryAccess { Unknown, Public, Restricted }
public static class GitHubUpdates {
 public const string Repository="NNCluber/RomSelect";
 public const string ReleasesPage="https://github.com/"+Repository+"/releases";
 public const string TokenSettings="https://github.com/settings/personal-access-tokens/new";
 const string Api="https://api.github.com/repos/"+Repository;
 const long MaxZip=400_000_000;
 const int MaxMetadata=1_048_576;
 public static bool ValidToken(string? token)=>token!=null&&token.Length>=20&&token.Length<=1024&&token.StartsWith("github_pat_",StringComparison.Ordinal)&&token.All(c=>char.IsAsciiLetterOrDigit(c)||c=='_');
 static HttpClient Client()=>new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=Timeout.InfiniteTimeSpan};
 static HttpRequestMessage Request(Uri uri,string accept,string? token){
  var r=new HttpRequestMessage(HttpMethod.Get,uri);
  r.Headers.UserAgent.ParseAdd("RomSelect/1.10");r.Headers.Accept.ParseAdd(accept);
  if(uri.Host.Equals("api.github.com",StringComparison.OrdinalIgnoreCase)){
   r.Headers.Add("X-GitHub-Api-Version","2022-11-28");
   if(token!=null){if(!ValidToken(token))throw new IOException("Jeton GitHub invalide.");r.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);}
  }
  return r;
 }
 static void Check(HttpResponseMessage r){
  if(r.StatusCode==HttpStatusCode.Unauthorized)throw new GitHubAccessException("Jeton GitHub expiré ou invalide. Configure à nouveau l’accès GitHub.");
  if(r.StatusCode==HttpStatusCode.NotFound)throw new GitHubAccessException("Dépôt ou publication GitHub inaccessible. Vérifie le jeton et ses droits de lecture.");
  if(r.StatusCode==HttpStatusCode.Forbidden)throw new GitHubAccessException("Accès GitHub refusé ou limite API atteinte. Vérifie les droits du jeton ou réessaie plus tard.");
  if(r.StatusCode==(HttpStatusCode)429)throw new IOException("Accès GitHub refusé ou limite API atteinte. Vérifie les droits du jeton ou réessaie plus tard.");
  if(!r.IsSuccessStatusCode)throw new IOException("GitHub : erreur HTTP "+(int)r.StatusCode+".");
 }
 static bool SafeRedirect(Uri u)=>u.IsAbsoluteUri&&u.Scheme==Uri.UriSchemeHttps&&u.IsDefaultPort&&u.UserInfo==""&&
 (u.Host.Equals("release-assets.githubusercontent.com",StringComparison.OrdinalIgnoreCase)||u.Host.Equals("objects.githubusercontent.com",StringComparison.OrdinalIgnoreCase));
 public static GitHubRelease ParseRelease(string json){
  using var doc=JsonDocument.Parse(json);var root=doc.RootElement;
  var tag=root.GetProperty("tag_name").GetString()??"";
  if(root.GetProperty("draft").GetBoolean()||root.GetProperty("prerelease").GetBoolean()||
     !Regex.IsMatch(tag,@"^v[0-9]{1,5}\.[0-9]{1,5}(\.[0-9]{1,5})?$",RegexOptions.CultureInvariant)||!Version.TryParse(tag[1..],out var v))
   throw new IOException("Publication GitHub incompatible.");
  var version=new Version(v.Major,v.Minor,Math.Max(v.Build,0));
  var name="RomSelect_Update_"+tag[1..]+".zip";
  var assets=root.GetProperty("assets").EnumerateArray().Where(a=>a.GetProperty("name").GetString()==name).ToArray();
  if(assets.Length!=1)throw new IOException("Paquet ZIP GitHub introuvable ou ambigu.");
  var asset=assets[0];var id=asset.GetProperty("id").GetInt64();var size=asset.GetProperty("size").GetInt64();
  var digest=asset.TryGetProperty("digest",out var h)?h.GetString()??"":"";
  if(asset.GetProperty("state").GetString()!="uploaded"||id<=0||size<=0||size>MaxZip||!Regex.IsMatch(digest,@"^sha256:[0-9a-fA-F]{64}$",RegexOptions.CultureInvariant))
   throw new IOException("Empreinte ou taille du paquet GitHub invalide.");
  var notes=root.TryGetProperty("body",out var body)&&body.ValueKind==JsonValueKind.String?body.GetString()??"":"";
  if(notes.Length>100000)notes=notes[..100000]+"…";
  return new(tag,version,notes,id,name,size,digest[7..]);
 }
 public static async Task<RepositoryAccess> ProbeAccessAsync(CancellationToken ct){
  using var http=Client();return await ProbeAccessAsync(http,ct);
 }
 internal static async Task<RepositoryAccess> ProbeAccessAsync(HttpClient http,CancellationToken ct){
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(8));
  try{
   using var req=Request(new Uri(Api),"application/vnd.github+json",null);
   using var resp=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
   return resp.StatusCode switch {HttpStatusCode.OK=>RepositoryAccess.Public,HttpStatusCode.NotFound=>RepositoryAccess.Restricted,HttpStatusCode.Unauthorized=>RepositoryAccess.Restricted,_=>RepositoryAccess.Unknown};
  }catch(OperationCanceledException)when(!ct.IsCancellationRequested){return RepositoryAccess.Unknown;}
  catch(HttpRequestException){return RepositoryAccess.Unknown;}
 }
 public static async Task<(GitHubRelease Release,string? Token)> LatestPreferredAsync(Func<string?> readCredential,CancellationToken ct){
  using var http=Client();return await LatestPreferredAsync(http,readCredential,ct);
 }
 internal static async Task<(GitHubRelease Release,string? Token)> LatestPreferredAsync(HttpClient http,Func<string?> readCredential,CancellationToken ct){
  try{return (await LatestAsync(http,null,ct),null);}
  catch(GitHubAccessException){
   ct.ThrowIfCancellationRequested();
   var token=readCredential();
   if(token==null)throw;
   return (await LatestAsync(http,token,ct),token);
  }
 }
 public static async Task<GitHubRelease> LatestAsync(string? token,CancellationToken ct){
  using var http=Client();return await LatestAsync(http,token,ct);
 }
 internal static async Task<GitHubRelease> LatestAsync(HttpClient http,string? token,CancellationToken ct){
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(45));var cancel=timeout.Token;
  try{
   using var req=Request(new Uri(Api+"/releases/latest"),"application/vnd.github+json",token);
   using var response=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cancel);Check(response);
   if(response.Content.Headers.ContentLength>MaxMetadata)throw new IOException("Réponse GitHub trop volumineuse.");
   await using var stream=await response.Content.ReadAsStreamAsync(cancel);using var output=new MemoryStream();
   var buffer=new byte[8192];int n;while((n=await stream.ReadAsync(buffer,cancel))>0){if(output.Length+n>MaxMetadata)throw new IOException("Réponse GitHub trop volumineuse.");output.Write(buffer,0,n);}
   return ParseRelease(System.Text.Encoding.UTF8.GetString(output.ToArray()));
  }catch(OperationCanceledException)when(!ct.IsCancellationRequested){throw new IOException("Délai de connexion GitHub dépassé.");}
  catch(HttpRequestException){throw new IOException("Connexion GitHub impossible. Vérifie le réseau.");}
  catch(JsonException){throw new IOException("Réponse GitHub non reconnue.");}
  catch(KeyNotFoundException){throw new IOException("Réponse GitHub non reconnue.");}
  catch(InvalidOperationException){throw new IOException("Réponse GitHub non reconnue.");}
 }
 public static async Task DownloadAsync(GitHubRelease release,string? token,string path,IProgress<(long Done,long Total)>? progress,CancellationToken ct){
  using var http=Client();await DownloadAsync(http,release,token,path,progress,ct);
 }
 internal static async Task DownloadAsync(HttpClient http,GitHubRelease release,string? token,string path,IProgress<(long Done,long Total)>? progress,CancellationToken ct){
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromMinutes(10));var cancel=timeout.Token;
  if(release.AssetId<=0||release.Size<=0||release.Size>MaxZip||release.Digest.Length!=64||!release.Digest.All(Uri.IsHexDigit))throw new IOException("Empreinte ou taille du paquet GitHub invalide.");
  bool created=false;
  try{
   var uri=new Uri(Api+"/releases/assets/"+release.AssetId.ToString(System.Globalization.CultureInfo.InvariantCulture));
   for(int redirects=0;redirects<=4;redirects++){
    using var req=Request(uri,"application/octet-stream",redirects==0?token:null);
    using var response=await http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cancel);
    if((int)response.StatusCode is 301 or 302 or 303 or 307 or 308){
     var location=response.Headers.Location;
     if(location==null||!location.IsAbsoluteUri||!SafeRedirect(location))throw new IOException("Redirection GitHub non autorisée.");
     uri=location;continue;
    }
    Check(response);
    if(response.Content.Headers.ContentLength is long len&&len!=release.Size)throw new IOException("Taille du paquet GitHub incorrecte.");
    using var digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    await using(var input=await response.Content.ReadAsStreamAsync(cancel))
    await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     created=true;var buffer=new byte[131072];long total=0;int n;
     while((n=await input.ReadAsync(buffer,cancel))>0){
      total+=n;if(total>release.Size)throw new IOException("Taille du paquet GitHub incorrecte.");
      digest.AppendData(buffer,0,n);await output.WriteAsync(buffer.AsMemory(0,n),cancel);progress?.Report((total,release.Size));
     }
     if(total!=release.Size)throw new IOException("Taille du paquet GitHub incorrecte.");
    }
    if(!Convert.ToHexString(digest.GetHashAndReset()).Equals(release.Digest,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 du paquet GitHub incorrect.");
    created=false;return;
   }
   throw new IOException("Redirection GitHub non autorisée.");
  }catch(OperationCanceledException)when(!ct.IsCancellationRequested){throw new IOException("Délai de connexion GitHub dépassé.");}
  catch(HttpRequestException){throw new IOException("Connexion GitHub impossible. Vérifie le réseau.");}
  finally{if(created)try{File.Delete(path);}catch{}}
 }
}
