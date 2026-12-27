using System.Diagnostics;
namespace RomSelect;
public sealed class AuditTiming {
 public double MeanSeconds{get;set;} public int Samples{get;set;}
 public void Observe(double seconds){
  if(!double.IsFinite(seconds)||seconds<0)return;
  int n=Math.Min(Samples,199);MeanSeconds=(MeanSeconds*n+seconds)/(n+1);Samples=n+1;
 }
}
public enum AuditOrigin { Live,Cache,Skipped }
public sealed record AuditWork(AuditResult Result,AuditOrigin Origin,double Seconds);
public sealed class AuditRun {
 readonly Stopwatch clock=Stopwatch.StartNew();readonly AuditTiming history;
 public int Total{get;}public int Live{get;private set;}public int Cached{get;private set;}public int Skipped{get;private set;}
 public int Valid{get;private set;}public int Warning{get;private set;}public int Invalid{get;private set;}public int Missing{get;private set;}public int Unknown{get;private set;}
 public int Done=>Live+Cached+Skipped;public TimeSpan Elapsed=>clock.Elapsed;
 public string Current{get;set;}="";
 public AuditRun(int total,AuditTiming history){Total=total;this.history=history;}
 public void Add(AuditWork work){
  switch(work.Origin){case AuditOrigin.Live:Live++;history.Observe(work.Seconds);break;case AuditOrigin.Cache:Cached++;break;default:Skipped++;break;}
  switch(work.Result.Status){case "Valide":Valid++;break;case "Meilleur disponible":Warning++;break;case "Invalide":Invalid++;break;case "Absente":Missing++;break;default:Unknown++;break;}
 }
 public double? RemainingSeconds=>Done>=Total?0:history.Samples==0?null:Math.Max(0,Total-Done)*history.MeanSeconds;
 public double? PerMinute=>history.Samples==0||history.MeanSeconds<=0?null:60/history.MeanSeconds;
 public static string Duration(double seconds){var t=TimeSpan.FromSeconds(Math.Clamp(seconds,0,TimeSpan.MaxValue.TotalSeconds-1));return t.TotalHours>=1?$"{(int)t.TotalHours} h {t.Minutes:00} min":t.TotalMinutes>=1?$"{(int)t.TotalMinutes} min {t.Seconds:00} s":$"{t.Seconds} s";}
 public static string LargeSelectionWarning(int rows)=>rows<50?"":rows<200?"Attention : le nombre de lignes sélectionnées est élevé.":rows<1000?"Attention : traitement volumineux.":"Attention : traitement potentiellement très long.";
 public string Summary=>$"{Done:N0}/{Total:N0} traitées • MAME : {Live:N0} • cache : {Cached:N0} • sans lancement : {Skipped:N0}\nValides : {Valid:N0} | Meilleur disponible : {Warning:N0} | Invalides : {Invalid:N0} | Absentes : {Missing:N0} | Indéterminées : {Unknown:N0}\nTemps écoulé : {Duration(Elapsed.TotalSeconds)}";
}
public sealed record AuditBatch(List<AuditResult> Results,string Log,bool Completed,AuditRun Run);
