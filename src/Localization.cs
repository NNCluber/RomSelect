using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RomSelect;
public record Language(string Code,string Name);
public static class L {
 public static readonly Language[] Languages=[new("fr","Français"),new("en","English"),new("de","Deutsch"),new("it","Italiano"),new("es","Español"),new("pt","Português"),new("ar","العربية"),new("ru","Русский"),new("zh-Hans","简体中文"),new("zh-Hant","繁體中文"),new("ja","日本語"),new("ko","한국어"),new("pl","Polski")];
 public static string Current{get;private set;}="fr";
 static string Preference=>Path.Combine(Files.DataDir,"language.txt");
 public static bool HasPreference=>File.Exists(Preference);
 public static ImageSource Logo=>new BitmapImage(new Uri("pack://application:,,,/Assets/romselect.png",UriKind.Absolute));
 public static void Load(){try{Set(HasPreference?File.ReadAllText(Preference).Trim():"fr");}catch{Set("fr");}}
 static string SystemLanguage(){var c=CultureInfo.InstalledUICulture;var id=c.Name;if(id.StartsWith("zh",StringComparison.OrdinalIgnoreCase))return id.Contains("Hant")||id.EndsWith("TW")||id.EndsWith("HK")||id.EndsWith("MO")?"zh-Hant":"zh-Hans";return Languages.Any(x=>x.Code==c.TwoLetterISOLanguageName)?c.TwoLetterISOLanguageName:"en";}
 static void Set(string code){Current=Languages.Any(x=>x.Code==code)?code:"fr";try{CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo(Current);}catch{}}
 public static void Save(string code){Directory.CreateDirectory(Files.DataDir);var tmp=Preference+".tmp";File.WriteAllText(tmp,code);File.Move(tmp,Preference,true);}
 public static string Source(string text)=>TranslationCatalog.Source(Current,text);
 public static object? View(object? value)=>value is string s?Display(s):value;
 public static void Direction(Window w){w.FlowDirection=Current=="ar"?FlowDirection.RightToLeft:FlowDirection.LeftToRight;}
 public static void Register(){
  EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.LoadedEvent,new RoutedEventHandler((s,e)=>{if(s is Window w&&ReferenceEquals(w,e.OriginalSource))Direction(w);}),true);
  EventManager.RegisterClassHandler(typeof(TextBox),FrameworkElement.LoadedEvent,new RoutedEventHandler((s,e)=>{if(s is TextBox t&&ReferenceEquals(t,e.OriginalSource))t.FlowDirection=FlowDirection.LeftToRight;}),true);
 }
 public static string Display(string? value)=>TranslationCatalog.Display(Current,value);
 public static string Format(string template,params string[] arguments)=>TranslationCatalog.Format(Current,template,arguments);
 public static string Size(string value){var split=value.LastIndexOf(' ');return split>0?Format("ZXPH0HPXZ"+value[split..],value[..split]):value;}
 public static bool SelectLanguage(){
  Set(HasPreference?Current:SystemLanguage());
  var w=new Window{Title="RomSelect",Icon=Logo,Width=510,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,FontSize=15,FontFamily=new FontFamily("Segoe UI")};
  w.SetResourceReference(Window.BackgroundProperty,"Background");w.SetResourceReference(Window.ForegroundProperty,"Ink");
  var body=new StackPanel{Margin=new Thickness(24)};w.Content=body;
  body.Children.Add(new Image{Source=Logo,Width=76,Height=76,HorizontalAlignment=HorizontalAlignment.Center});
  var title=new TextBlock{FontSize=23,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,12)};body.Children.Add(title);
  var help=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};body.Children.Add(help);
  var list=new ComboBox{ItemsSource=Languages,DisplayMemberPath="Name",SelectedItem=Languages.First(x=>x.Code==Current),Margin=new Thickness(0,0,0,15),FlowDirection=FlowDirection.LeftToRight};body.Children.Add(list);
  var ok=new Button{IsDefault=true,Style=(Style)Application.Current.FindResource("Primary")};var cancel=new Button{IsCancel=true};body.Children.Add(ok);body.Children.Add(cancel);
  void Update(){title.Text=Display("Choisir la langue");help.Text=Display("Sélectionnez la langue de RomSelect.");ok.Content=Display("Continuer");cancel.Content=Display("Annuler");Direction(w);}
  list.SelectionChanged+=(s,e)=>{if(list.SelectedItem is Language l){Set(l.Code);Update();}};ok.Click+=(s,e)=>w.DialogResult=true;Update();
  return w.ShowDialog()==true;
 }
}
public sealed class TExtension:MarkupExtension{
 readonly string key;public TExtension(string key){this.key=key;}
 public override object ProvideValue(IServiceProvider serviceProvider){try{return L.Display(Encoding.UTF8.GetString(Convert.FromBase64String(key.PadRight((key.Length+3)/4*4,'='))));}catch{return key;}}
}
public sealed class StatusConverter:IValueConverter{
 public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>L.Display(value as string??value?.ToString());
 public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
}
public static class LocalizedMessage{
 public static MessageBoxResult Show(string message,string title="RomSelect",MessageBoxButton buttons=MessageBoxButton.OK,MessageBoxImage icon=MessageBoxImage.None)=>Show(null,message,title,buttons,icon);
 public static MessageBoxResult Show(Window? owner,string message,string title="RomSelect",MessageBoxButton buttons=MessageBoxButton.OK,MessageBoxImage icon=MessageBoxImage.None){
  // Use our own translated buttons rather than the Windows system language.
  owner??=Application.Current.Windows.OfType<Window>().FirstOrDefault(x=>x.IsActive);
  var w=new Window{Title=L.Display(title),Icon=L.Logo,Width=650,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=owner?.IsVisible==true?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen,FontSize=14,FontFamily=new FontFamily("Segoe UI")};
  if(owner?.IsVisible==true)w.Owner=owner;L.Direction(w);w.SetResourceReference(Window.BackgroundProperty,"Background");w.SetResourceReference(Window.ForegroundProperty,"Ink");
  var p=new StackPanel{Margin=new Thickness(20)};w.Content=p;
  var t=new TextBlock{Text=L.Display(message),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,14)};
  if(icon==MessageBoxImage.Error)t.SetResourceReference(TextBlock.ForegroundProperty,"BadText");else if(icon==MessageBoxImage.Warning)t.SetResourceReference(TextBlock.ForegroundProperty,"WarnText");
  p.Children.Add(new ScrollViewer{Content=t,MaxHeight=480,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};p.Children.Add(row);
  var result=buttons==MessageBoxButton.OK?MessageBoxResult.OK:buttons==MessageBoxButton.YesNo?MessageBoxResult.No:MessageBoxResult.Cancel;
  void Add(string label,MessageBoxResult r,bool primary=false){var b=new Button{Content=L.Display(label),MinWidth=95,IsDefault=primary};if(primary)b.Style=(Style)Application.Current.FindResource("Primary");b.Click+=(s,e)=>{result=r;w.Close();};row.Children.Add(b);}
  if(buttons==MessageBoxButton.OK||buttons==MessageBoxButton.OKCancel)Add("OK",MessageBoxResult.OK,true);else{Add("Oui",MessageBoxResult.Yes,true);Add("Non",MessageBoxResult.No);}
  if(buttons==MessageBoxButton.OKCancel||buttons==MessageBoxButton.YesNoCancel)Add("Annuler",MessageBoxResult.Cancel);
  var app=Application.Current;var mode=app.ShutdownMode;
  // Modal dialogs during setup/updater startup must not implicitly shut down the application.
  app.ShutdownMode=ShutdownMode.OnExplicitShutdown;try{w.ShowDialog();}finally{app.ShutdownMode=mode;}return result;
 }
}
