using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace Noon {
    public static class Program {
        [STAThread] public static int Main(string[] args) {
            bool check=args.Length==1 && args[0]=="--self-check";
            if(args.Length!=0 && !check)return 2;
            bool first;
            using(var singleton=new Mutex(true,check ? null : @"Local\NoonLauncher_AAB47CB8_5EC1_46B6_9580_7725CAD2C951",out first)) {
                if(!first) {MessageBox.Show("Noon Launcher はすでに開いています。","Noon Launcher");return 0;}
                try {
                    var app=new Application();
                    string file=check ? null : Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","library.json");
                    var view=Create(file,info=>{
                        if(check)throw new InvalidOperationException();
                        using(var process=Process.Start(info)) {}
                    });
                    var window=WindowFor(view);
                    if(check) {
                        window.ShowActivated=false;
                        window.ShowInTaskbar=false;
                        window.Opacity=0;
                        window.ContentRendered+=delegate {
                            bool ready=view.Root.ActualWidth>0 && view.Get<ItemsControl>("Cards").Items.Count==6;
                            app.Shutdown(ready ? 0 : 3);
                        };
                    }
                    return app.Run(window);
                } catch(Exception error) {
                    if(!check)MessageBox.Show(error.Message,"Noon Launcher",MessageBoxButton.OK,MessageBoxImage.Error);
                    return 1;
                }
            }
        }
        public static Window WindowFor(MainView view) {
            var area=SystemParameters.WorkArea;
            var win=new Window {Title="Noon Launcher",Content=view.Root,
                WindowStartupLocation=WindowStartupLocation.CenterScreen,
                Width=Math.Min(area.Width,1136),Height=Math.Min(area.Height,775),
                MinWidth=Math.Min(area.Width,850),MinHeight=Math.Min(area.Height,605)};
            win.PreviewKeyDown+=view.Keys;
            return win;
        }
        public static MainView Create(string file,Action<ProcessStartInfo> runner) {
            return new MainView(new Library(file,runner));
        }
    }

    public sealed class Card {
        public readonly Entry Data;
        public Card(Entry item) {Data=item;}
        public string Name {get{return Data.Name;}}
        public string Kind {get{return Data.Kind;}}
        public string Target {get{return Kind=="Project"?"開発用の登録":Data.Target;}}
        public Visibility LaunchVisibility {get{return Data.Demo || Kind=="Project"?Visibility.Collapsed:Visibility.Visible;}}
        public Visibility GitHubVisibility {get{return LinkVisibility(Data.GitHub);}}
        public Visibility GitLabVisibility {get{return LinkVisibility(Data.GitLab);}}
        public Visibility FolderVisibility {get{return LinkVisibility(Data.Folder);}}
        public Visibility LinksVisibility {get{return LinkVisibility(Data.GitHub ?? Data.GitLab ?? Data.Folder);}}
        Visibility LinkVisibility(string value) {return Data.Demo || String.IsNullOrEmpty(value)?Visibility.Collapsed:Visibility.Visible;}
        public string KindLabel {get{return Kind=="Project"?"開発":Kind;}}
        public string TypeGlyph {get{return Kind=="Web"?"\uE774":"\uE7F8";}}
        public string StarHint {get{return Data.Favorite?"お気に入りから外す":"お気に入りに追加";}}
        public string OpenHint {get{return Name+" を開く";}}
        public string StarGlyph {get{return Data.Favorite?"\uE735":"\uE734";}}
        public string StarColor {get{return Data.Favorite?"#E49A17":"#909DB4";}}
        public Visibility RealVisibility {get{return Data.Demo?Visibility.Collapsed:Visibility.Visible;}}
        public Visibility DemoVisibility {get{return Data.Demo?Visibility.Visible:Visibility.Collapsed;}}
        static readonly string[] Tints={"#E2E9FF","#D9F5EF","#FEEAD9","#F8E2EE","#EDE5FF","#DCF0FF"};
        static readonly string[] Inks={"#4663D6","#12846E","#C66320","#C34F83","#8054CD","#247CAE"};
        static readonly string[] Drawings={
            "M4,19 L5,14 L17,2 Q18,1 19,2 L22,5 Q23,6 22,7 L10,19 L4,20 Z M15,4 L20,9 M2,23 L23,23",
            "M2,10 L2,15 M7,5 L7,20 M12,1 L12,24 M17,7 L17,18 M22,10 L22,15",
            "M12,2 A10,10 0 1 0 12.01,2 M12,6 L12,12 L16,15",
            "M12,2 C1,2 -2,14 4,20 Q9,24 13,21 C16,18 10,15 17,14 Q24,14 22,9 Q20,2 12,2 Z M6,13 L6,13.4 M9,8 L9,8.4 M15,7 L15,7.4 M18,10 L18,10.4",
            "M2,7 L12,2 L22,7 L12,12 Z M2,12 L12,17 L22,12 M2,17 L12,22 L22,17",
            "M12,3 A9,9 0 1 0 12.01,3 M4,11 C-8,24 8,21 17,15 C29,7 26,1 19,5"
        };
        public string Tint {get{return Tints[Data.Icon];}}
        public string Ink {get{return Inks[Data.Icon];}}
        public Geometry Drawing {get{return Geometry.Parse(Drawings[Data.Icon]);}}
    }

    public sealed class MainView {
        public readonly Grid Root;
        public readonly Library Db;
        public List<Entry> VisibleItems {get;private set;}
        readonly TextBox search,name,target,github,gitlab,folder;
        readonly RadioButton local;
        readonly ItemsControl cards;
        readonly Grid overlay;
        readonly TextBlock error,status;
        string section="All";
        bool alphabetical;
        Entry editing;
        int icon;
        bool deleting;
        int cardWidth;
        static readonly string[] Filters={"All","Favorites","Web","Windows"};
        static readonly string[] Titles={"すべてのアプリ","お気に入り","Web","Windows"};
        public T Get<T>(string key) where T:FrameworkElement {return (T)Root.FindName(key);}
        static Visibility Show(bool yes) {return yes?Visibility.Visible:Visibility.Collapsed;}
        void On(string key,Action action) {Get<Button>(key).Click+=delegate{Try(action);};}
        void Try(Action action) {
            status.Visibility=Visibility.Collapsed;
            error.Text="";
            try {action();}
            catch(Exception e) {
                if(overlay.Visibility==Visibility.Visible)error.Text=e.Message;
                else {status.Text=e.Message;status.Visibility=Visibility.Visible;}
            }
        }
        public MainView(Library library) {
            Db=library;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("View.xaml"))
                Root=(Grid)XamlReader.Load(stream);
            search=Get<TextBox>("Search");name=Get<TextBox>("TitleBox");target=Get<TextBox>("TargetBox");
            github=Get<TextBox>("GitHubBox");gitlab=Get<TextBox>("GitLabBox");folder=Get<TextBox>("FolderBox");
            local=Get<RadioButton>("Local");
            cards=Get<ItemsControl>("Cards");
            overlay=Get<Grid>("Overlay");
            error=Get<TextBlock>("Error");status=Get<TextBlock>("Status");
            foreach(string key in Filters)On(key,()=>{section=key;Refresh(true);});
            On("Sort",()=>{alphabetical=!alphabetical;Refresh(true);});
            On("Clear",()=>{search.Clear();search.Focus();});
            On("Hide",()=>{Db.SetDemos(false);Refresh(true);});
            On("Demos",()=>{Db.SetDemos(!Db.ShowDemos);Refresh(true);});
            On("Add",()=>Edit(null));
            On("Cancel",Close);
            On("Close",Close);
            On("Browse",Browse);
            On("BrowseFolder",BrowseFolder);
            On("Save",Save);
            On("Remove",Remove);
            local.Checked+=delegate{TypeChanged();};
            local.Unchecked+=delegate{TypeChanged();};
            search.TextChanged+=delegate{Refresh(true);};
            cards.SizeChanged+=delegate{Resize();};
            cards.AddHandler(Button.ClickEvent,new RoutedEventHandler(CardClicked));
            MakeIcons();
            Refresh(true);
        }
        void Resize() {
            int width=(int)cards.ActualWidth;
            int columns=Math.Max(1,Math.Min(6,width/255));
            int next=width/columns;
            if(next==cardWidth || next<1)return;
            cardWidth=next;
            var style=new Style(typeof(ContentPresenter));
            style.Setters.Add(new Setter(FrameworkElement.WidthProperty,(double)next));
            cards.ItemContainerStyle=style;
        }
        void CardClicked(object sender,RoutedEventArgs args) {
            var b=args.OriginalSource as Button;
            var card=b==null?null:b.DataContext as Card;
            if(card==null)return;
            var item=card.Data;
            Try(()=>{
                switch(b.Tag as string) {
                    case "Star":Db.Toggle(item.Id);Refresh(false);break;
                    case "Edit":if(!item.Demo)Edit(item);break;
                    case "Launch":case "GitHub":case "GitLab":case "Folder":Db.Open(item.Id,(string)b.Tag);break;
                }
            });
        }
        static bool Match(Entry i,string key) {
            return key=="All" || (key=="Favorites" && i.Favorite) || i.Kind==key;
        }
        void Refresh(bool scroll) {
            var all=Db.All();
            foreach(string key in Filters) {
                Get<Button>(key).Tag=key==section?"active":"";
                Get<TextBlock>(key+"Count").Text=all.Count(x=>Match(x,key)).ToString();
            }
            string query=search.Text.Trim();
            var results=all.Where(i=>Match(i,section) &&
                (i.Name.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0 ||
                 new[]{i.Target,i.GitHub,i.GitLab,i.Folder}.Any(t=>t!=null && t.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)));
            VisibleItems=(alphabetical ? results.OrderBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase):results).ToList();
            cards.ItemsSource=VisibleItems.Select(i=>new Card(i)).ToList();
            if(scroll)Get<ScrollViewer>("Scroll").ScrollToTop();
            Get<TextBlock>("Heading").Text=Titles[Array.IndexOf(Filters,section)];
            Get<TextBlock>("Total").Text=VisibleItems.Count.ToString();
            Get<TextBlock>("SortText").Text=alphabetical?"名前順":"登録順";
            Get<TextBlock>("Hint").Visibility=Get<TextBlock>("Shortcut").Visibility=Show(search.Text.Length==0);
            Get<Button>("Clear").Visibility=Show(search.Text.Length>0);
            Get<Border>("Notice").Visibility=Show(VisibleItems.Any(i=>i.Demo));
            Get<TextBlock>("DemoText").Text=Db.ShowDemos?"デモを隠す":"デモを表示";
            Get<TextBlock>("DemoIcon").Text=Db.ShowDemos?"\uED1A":"\uE890";
            Get<StackPanel>("Empty").Visibility=Show(VisibleItems.Count==0);
            bool fav=section=="Favorites";
            Get<TextBlock>("EmptyTitle").Text=query.Length>0?"一致するアプリがありません":fav?"お気に入りはまだありません":"アプリがまだありません";
            Get<TextBlock>("EmptyHint").Text=query.Length>0?"別の名前や起動先で検索してください。":fav?"カードの星を押すと、ここに表示されます。":"「アプリを登録」から最初のアプリを追加しましょう。";
        }
        void MakeIcons() {
            var row=Get<StackPanel>("Icons");
            for(int i=0;i<6;i++) {
                var c=new Card(new Entry{Icon=i});
                var brush=new BrushConverter();
                var button=new Button {Background=(Brush)brush.ConvertFromString(c.Tint),Margin=new Thickness(0,0,10,0),
                    Padding=new Thickness(9),BorderThickness=new Thickness(2),ToolTip="アイコン "+(i+1),
                    Content=new System.Windows.Shapes.Path {Data=c.Drawing,Width=20,Height=20,
                        Stroke=(Brush)brush.ConvertFromString(c.Ink),StrokeThickness=2,Stretch=Stretch.Uniform,
                        StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round}};
                int index=i;
                button.Click+=delegate{SelectIcon(index);};
                row.Children.Add(button);
            }
        }
        void SelectIcon(int selected) {
            icon=selected;
            var row=Get<StackPanel>("Icons");
            for(int i=0;i<6;i++)((Button)row.Children[i]).BorderBrush=i==icon?(Brush)Root.Resources["Primary"]:Brushes.Transparent;
        }
        void TypeChanged() {
            bool windows=local.IsChecked==true;
            Get<TextBlock>("TargetLabel").Text=windows?"起動先のファイル（任意）":"起動先の URL（任意）";
            Get<TextBlock>("TargetHint").Text=windows?"信頼できる .exe または引数なしの .lnk を選んでください。":"http:// または https:// で始まる URL を入力してください。";
            Get<Button>("Browse").Visibility=Show(windows);
            error.Text="";
        }
        void Edit(Entry item) {
            editing=item;
            deleting=false;
            Get<TextBlock>("EditorTitle").Text=item==null?"アプリを登録":"アプリを編集";
            Get<Button>("Save").Content=item==null?"登録する":"保存する";
            Get<Button>("Remove").Visibility=Show(item!=null);
            Get<Button>("Remove").Content="登録を削除";
            Get<RadioButton>((item==null?section:item.Kind)=="Windows"?"Local":"Online").IsChecked=true;
            TypeChanged();
            name.Text=item==null?"":item.Name;
            target.Text=item==null?"":item.Target;
            github.Text=item==null?"":item.GitHub ?? "";
            gitlab.Text=item==null?"":item.GitLab ?? "";
            folder.Text=item==null?"":item.Folder ?? "";
            SelectIcon(item==null?Db.Items.Count%6:item.Icon);
            Get<CheckBox>("Pinned").IsChecked=item==null?section=="Favorites":item.Favorite;
            Get<Grid>("LibraryPanel").IsEnabled=false;
            overlay.Visibility=Visibility.Visible;
            name.Focus();
        }
        void Browse() {
            var pick=new OpenFileDialog {Filter="アプリ (*.exe;*.lnk)|*.exe;*.lnk",CheckFileExists=true,
                DereferenceLinks=false,Multiselect=false,Title="起動するアプリを選択"};
            if(pick.ShowDialog(Window.GetWindow(Root))!=true)return;
            target.Text=pick.FileName;
            if(String.IsNullOrWhiteSpace(name.Text))name.Text=Path.GetFileNameWithoutExtension(pick.FileName);
        }
        sealed class DialogOwner : System.Windows.Forms.IWin32Window {
            public DialogOwner(IntPtr handle) {Handle=handle;}
            public IntPtr Handle {get;private set;}
        }
        void BrowseFolder() {
            using(var pick=new System.Windows.Forms.FolderBrowserDialog {
                Description="ローカルの開発フォルダを選択",ShowNewFolderButton=false,
                SelectedPath=Directory.Exists(folder.Text)?folder.Text:""}) {
                var window=Window.GetWindow(Root);
                var result=window==null?pick.ShowDialog():pick.ShowDialog(new DialogOwner(new System.Windows.Interop.WindowInteropHelper(window).Handle));
                if(result==System.Windows.Forms.DialogResult.OK) folder.Text=pick.SelectedPath;
            }
        }
        void Close() {
            overlay.Visibility=Visibility.Collapsed;
            Get<Grid>("LibraryPanel").IsEnabled=true;
            editing=null;
            search.Focus();
        }
        void Save() {
            string launch=target.Text.Trim();
            var entry=new Entry { Id=editing==null?null:editing.Id,Name=name.Text.Trim(),
                Kind=launch.Length==0?"Project":local.IsChecked==true?"Windows":"Web",
                Favorite=Get<CheckBox>("Pinned").IsChecked==true,Target=launch,Icon=icon,
                GitHub=github.Text.Trim(),GitLab=gitlab.Text.Trim(),Folder=folder.Text.Trim() };
            Db.Save(entry);
            if(!Match(entry,section))section="All";
            search.Clear();
            Close();Refresh(true);
        }
        void Remove() {
            if(editing==null)return;
            if(!deleting) {
                deleting=true;
                error.Text="もう一度押すと登録だけを削除します。元のファイルは残ります。";
                Get<Button>("Remove").Content="削除を確定";
                return;
            }
            Db.Remove(editing.Id);
            Close();Refresh(false);
        }
        public void Keys(object sender,KeyEventArgs e) {
            if(overlay.Visibility==Visibility.Visible) {
                if(e.Key==Key.Escape) {Close();e.Handled=true;}
                else if(e.Key==Key.Enter && (name.IsKeyboardFocusWithin || target.IsKeyboardFocusWithin || github.IsKeyboardFocusWithin || gitlab.IsKeyboardFocusWithin || folder.IsKeyboardFocusWithin)) {Try(Save);e.Handled=true;}
                return;
            }
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.K){search.Focus();search.SelectAll();e.Handled=true;}
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.N){Try(()=>Edit(null));e.Handled=true;}
            if(e.Key==Key.Escape && search.IsKeyboardFocusWithin) {search.Clear();e.Handled=true;}
        }
    }
}
