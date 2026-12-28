using System.IO;
using System.Runtime.InteropServices;
namespace RomSelect;
public static class GitHubCredential {
 public const string Target="RomSelect/GitHub/NNCluber/RomSelect";
 const uint Generic=1, LocalMachine=2;
 const int NotFound=1168;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Credential {
  public uint Flags,Type;
  [MarshalAs(UnmanagedType.LPWStr)] public string TargetName;
  [MarshalAs(UnmanagedType.LPWStr)] public string? Comment;
  public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
  public uint CredentialBlobSize;
  public IntPtr CredentialBlob;
  public uint Persist,AttributeCount;
  public IntPtr Attributes;
  [MarshalAs(UnmanagedType.LPWStr)] public string? TargetAlias;
  [MarshalAs(UnmanagedType.LPWStr)] public string? UserName;
 }
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode,EntryPoint="CredReadW")]
 [return:MarshalAs(UnmanagedType.Bool)] static extern bool ReadNative(string target,uint type,uint flags,out IntPtr value);
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode,EntryPoint="CredWriteW")]
 [return:MarshalAs(UnmanagedType.Bool)] static extern bool WriteNative(ref Credential credential,uint flags);
 [DllImport("advapi32.dll",SetLastError=true,CharSet=CharSet.Unicode,EntryPoint="CredDeleteW")]
 [return:MarshalAs(UnmanagedType.Bool)] static extern bool DeleteNative(string target,uint type,uint flags);
 [DllImport("advapi32.dll")] static extern void CredFree(IntPtr value);
 static IOException Error(int error)=>new("Gestionnaire d’identifiants Windows indisponible ("+error+").");
 public static bool Exists(){if(!ReadNative(Target,Generic,0,out var ptr))return false;CredFree(ptr);return true;}
 public static string? Read()=>Read(Target);
 internal static string? Read(string target){
  if(!ReadNative(target,Generic,0,out var ptr)){var error=Marshal.GetLastWin32Error();if(error==NotFound)return null;throw Error(error);}
  try{
   var c=Marshal.PtrToStructure<Credential>(ptr);
   if(c.CredentialBlobSize==0||c.CredentialBlobSize>2048||c.CredentialBlobSize%2!=0||c.CredentialBlob==IntPtr.Zero)throw new IOException("Jeton GitHub invalide.");
   var token=Marshal.PtrToStringUni(c.CredentialBlob,(int)c.CredentialBlobSize/2);
   if(!GitHubUpdates.ValidToken(token))throw new IOException("Jeton GitHub invalide.");
   return token;
  }finally{CredFree(ptr);}
 }
 public static void Save(string token)=>Save(Target,token);
 internal static void Save(string target,string token){
  if(!GitHubUpdates.ValidToken(token))throw new IOException("Jeton GitHub invalide.");
  var ptr=Marshal.StringToCoTaskMemUni(token);
  try{
   var c=new Credential{Type=Generic,TargetName=target,Comment="RomSelect GitHub read-only update token",CredentialBlob=ptr,CredentialBlobSize=(uint)(token.Length*2),Persist=LocalMachine,UserName="GitHub"};
   if(!WriteNative(ref c,0))throw Error(Marshal.GetLastWin32Error());
  }finally{Marshal.ZeroFreeCoTaskMemUnicode(ptr);}
 }
 public static void Forget()=>Forget(Target);
 internal static void Forget(string target){
  if(!DeleteNative(target,Generic,0)){var error=Marshal.GetLastWin32Error();if(error!=NotFound)throw Error(error);}
 }
}
