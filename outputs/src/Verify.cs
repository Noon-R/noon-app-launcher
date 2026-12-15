using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Noon;

class Verify {
    static void MakeShortcut(string path,string dest,string arguments) {
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic shortcut=shell.CreateShortcut(path);
        try {
            shortcut.TargetPath=dest;
            shortcut.Arguments=arguments;
            shortcut.Save();
        } finally {
            Marshal.FinalReleaseComObject(shortcut);
            Marshal.FinalReleaseComObject(shell);
        }
    }
    static int count;
    static void Check(bool ok,string name) {
        if (!ok) throw new Exception("FAILED: "+name);
        Console.WriteLine("ok "+(++count)+" "+name);
    }
    static void Reject(Action a,string label) {
        try { a(); } catch(InvalidDataException) { Check(true,label); return; }
        throw new Exception("Accepted "+label);
    }
    static void Click(ButtonBase b) {
        b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }
    static void Render(FrameworkElement root,string file,int width,int height) {
        root.Measure(new Size(width,height));
        root.Arrange(new Rect(0,0,width,height));
        root.UpdateLayout();
        var bmp = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(root);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var s=File.Create(file+".png")) png.Save(s);
    }
    static T Find<T>(DependencyObject obj,string name) where T:FrameworkElement {
        var e=obj as T;
        if(e!=null && e.Name==name)return e;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(obj);i++) {
            var found=Find<T>(VisualTreeHelper.GetChild(obj,i),name);
            if(found!=null)return found;
        }
        return null;
    }
    [STAThread] static int Main() {
        try {
            var app=new Application();
            string dir=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,"library.json");
            string exe=Path.Combine(dir,"空のテスト file.exe");
            File.WriteAllBytes(exe,new byte[0]);
            int starts=0;
            ProcessStartInfo last=null;
            Action<ProcessStartInfo> run=delegate(ProcessStartInfo psi){ starts++; last=psi; };
            var ui=Program.Create(file,run);
            var root=ui.Root;
            Check(ui.Get<Button>("Add")!=null,"XAML loaded from release EXE");
            Render(root,"home",1120,736);
            Check(ui.VisibleItems.Count==6 && !File.Exists(file),"demo only, no write on startup");
            Reject(()=>ui.Db.Open(ui.VisibleItems.First().Id),"no demo launch");
            Click(ui.Get<Button>("Add"));
            Render(root,"register",1120,736);
            var name=ui.Get<TextBox>("TitleBox");
            var dest=ui.Get<TextBox>("TargetBox");
            name.Text="自作ノート";
            dest.Text="javascript:alert(1)";
            Click(ui.Get<Button>("Save"));
            Check(ui.Db.Items.Count==0 && ui.Get<TextBlock>("Error").Text.Length>0,"invalid form stays open");
            dest.Text="https://example.invalid/app?x=1&y=2";
            Click(ui.Get<Button>("Save"));
            Check(ui.Db.Items.Count==1 && File.Exists(file),"save form");
            ui.Get<TextBox>("Search").Text="ノート";
            Check(ui.VisibleItems.Count==2,"demo and saved title match");
            ui.Get<TextBox>("Search").Text="自作ノート";
            Render(root,"filtered",1120,736);
            Check(ui.VisibleItems.Count==1,"search by title");
            Click(Find<Button>(root,"Star"));
            Click(ui.Get<Button>("Favorites"));
            Check(ui.VisibleItems.Count==1 && ui.VisibleItems[0].Favorite,"favorite filter");
            Render(root,"favorite",1120,736);
            Click(Find<Button>(root,"Launch"));
            Check(starts==1 && last.UseShellExecute && last.Arguments=="" && last.FileName==dest.Text,"web shell request with query");
            Click(Find<Button>(root,"Edit"));
            name.Text="制作メモ";
            Click(ui.Get<Button>("Save"));
            var db=new Library(file,run);
            Check(db.Items.Single().Name=="制作メモ" && db.Items.Single().Favorite,"edit and restart");
            ui.Get<TextBox>("Search").Text="";
            Click(ui.Get<Button>("Add"));
            ui.Get<RadioButton>("Local").IsChecked=true;
            Check(ui.Get<Button>("Browse").Visibility==Visibility.Visible,"Windows picker enabled");
            name.Text="テスト";
            dest.Text=exe;
            Click((Button)ui.Get<StackPanel>("Icons").Children[4]);
            Click(ui.Get<Button>("Save"));
            Click(ui.Get<Button>("Windows"));
            Render(root,"windows",900,600);
            var item=ui.Db.Items.Single(i=>i.Kind=="Windows");
            Check(new Library(file,run).Items.First().Icon==4,"icon saved");
            Check(ui.VisibleItems.Any(i=>i.Id==item.Id),"Windows form and filter");
            Click(Find<Button>(root,"Launch"));
            Check(starts==2 && last.FileName==exe && last.Arguments=="" && last.UseShellExecute,"existing exe, no arguments");
            string link=Path.Combine(dir,"テスト.lnk");
            MakeShortcut(link,exe,"");
            ui.Db.Save(new Entry{Name="ショートカット",Target=link,Kind="Windows"});
            var linkId=ui.Db.Items.First().Id;
            ui.Db.Open(linkId);
            Check(starts==3 && last.FileName==exe && last.Arguments=="" && last.UseShellExecute,"shortcut to local exe");
            MakeShortcut(link,exe,"--test");
            Reject(()=>ui.Db.Open(linkId),"shortcut with added arguments");
            MakeShortcut(link,file,"");
            Reject(()=>Targets.Validate("Windows",link),"shortcut to document");
            MakeShortcut(link,exe,"");
            ui.Get<TextBox>("Search").Text="FILE.EXE";
            Check(ui.VisibleItems.Single().Id==item.Id,"path search case insensitive");
            Click(ui.Get<Button>("Clear"));
            Click(ui.Get<Button>("Hide"));
            Check(!new Library(file,run).ShowDemos && ui.VisibleItems.Count==2,"hide demos persists");
            Click(ui.Get<Button>("Web"));
            ui.Get<TextBox>("Search").Text="EXAMPLE.INVALID";
            Check(ui.VisibleItems.Single().Name=="制作メモ","web filter and URL search");
            Click(ui.Get<Button>("Clear"));
            Click(ui.Get<Button>("All"));
            Click(ui.Get<Button>("Sort"));
            Check(ui.VisibleItems.Select(e=>e.Name).SequenceEqual(ui.VisibleItems.Select(e=>e.Name).OrderBy(n=>n,StringComparer.CurrentCultureIgnoreCase)),"sort by name");
            Click(ui.Get<Button>("Web"));
            Render(root,"saved",1120,736);
            Click(Find<Button>(root,"Edit"));
            Click(ui.Get<Button>("Remove"));
            Check(ui.Db.Items.Count==3,"delete needs confirmation");
            Click(ui.Get<Button>("Remove"));
            Check(new Library(file,run).Items.Count==2 && File.Exists(exe),"remove registration only");
            Click(ui.Get<Button>("Demos"));
            Click(ui.Get<Button>("All"));
            Render(root,"compact",834,560);
            string prior=File.ReadAllText(file);
            using(var locked=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                Click(ui.Get<Button>("Hide"));
                Check(ui.Get<TextBlock>("Status").Visibility==Visibility.Visible && ui.Db.ShowDemos,"failed write shows error, keeps memory");
            }
            Check(File.ReadAllText(file)==prior && Directory.GetFiles(dir,"*.tmp").Length==0,"failed write preserves disk and removes temp");
            Click(ui.Get<Button>("Hide"));
            Click(ui.Get<Button>("All"));
            Check(ui.VisibleItems.Count==2,"recovered after failed write");
            Click(ui.Get<Button>("Add"));
            Check(ui.Get<RadioButton>("Online").IsChecked==true,"new form resets type");
            Click(ui.Get<Button>("Cancel"));
            Check(ui.Db.Items.Count==2,"cancel does not add");
            File.Delete(exe);
            Reject(()=>ui.Db.Open(linkId),"broken shortcut");
            Reject(()=>ui.Db.Open(item.Id),"missing after save");
            Reject(()=>ui.Db.Open("unknown"),"unregistered");
            foreach(string s in new[]{"file:///C:/demo.exe","ftp://example.invalid","http:foo","https://","http://a b","https://a\r\nx","ms-settings:privacy","https://user@example.invalid","https://x/\"abc"})
                Reject(()=>Targets.Validate("Web",s),"invalid web "+s.Split(':')[0]);
            foreach(string s in new[]{@"\\server\share\file.exe",@"C:\file.exe --argument",@"D:\a.cmd","file.exe",@"D:\a.exe:other.exe",@"\\?\C:\a.exe",@"C:\file.lnk /x"})
                Reject(()=>Targets.Validate("Windows",s),"invalid path "+s);
            Check(Targets.Validate("Web","http://localhost:8080/")=="http://localhost:8080/","local web");
            Check(starts==3,"all rejected cases stayed inert");
            File.WriteAllText(file,"{broken");
            bool failed=false;
            try { new Library(file,run); } catch(InvalidDataException){failed=true;}
            Check(failed && File.ReadAllText(file)=="{broken","corrupt registry preserved");
            Console.WriteLine("PASS "+count);
            GC.KeepAlive(app);
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}
