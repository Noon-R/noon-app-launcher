using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Noon {
    [DataContract]
    public sealed class Entry {
        [DataMember(IsRequired=true)] public string Id {get;set;}
        [DataMember(IsRequired=true)] public string Name {get;set;}
        [DataMember(IsRequired=true)] public string Kind {get;set;}
        [DataMember(IsRequired=true)] public string Target {get;set;}
        [DataMember] public bool Favorite {get;set;}
        [DataMember] public int Icon {get;set;}
        [DataMember(EmitDefaultValue=false)] public string GitHub {get;set;}
        [DataMember(EmitDefaultValue=false)] public string GitLab {get;set;}
        [DataMember(EmitDefaultValue=false)] public string Folder {get;set;}
        public bool Demo {get;set;}
        public Entry Copy() {return (Entry)MemberwiseClone();}
    }

    [DataContract]
    class State {
        [DataMember(IsRequired=true)] public List<Entry> Items=new List<Entry>();
        [DataMember] public bool HideDemos;
        [DataMember] public List<string> DemoStars=new List<string>();
    }

    public static class Targets {
        public static string Validate(string kind,string value) {
            if (String.IsNullOrWhiteSpace(value) || value.Length>4096 ||
                value.Any(c=>Char.IsControl(c) || c=='"'))
                throw new InvalidDataException("起動先を確認してください。引用符や改行は使えません。");
            if(kind=="Web") {
                Uri uri;
                if (!(value.StartsWith("https://",StringComparison.OrdinalIgnoreCase) ||
                      value.StartsWith("http://",StringComparison.OrdinalIgnoreCase)) ||
                    value.Contains("\\") || value.Any(Char.IsWhiteSpace) ||
                    !Uri.TryCreate(value,UriKind.Absolute,out uri) ||
                    String.IsNullOrEmpty(uri.Host) || uri.UserInfo.Length!=0 ||
                    !(uri.Scheme=="https" || uri.Scheme=="http"))
                    throw new InvalidDataException("http:// または https:// で始まる URL を入力してください。");
                return uri.AbsoluteUri;
            }
            if(kind!="Windows")throw new InvalidDataException("種別を確認してください。");
            LocalFile(value,true);
            if(value.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) {
                try {
                    var link=(IShellLink)new ShellLink();
                    try {
                        ((IPersistFile)link).Load(value,0);
                        var args=new StringBuilder(32768);
                        var path=new StringBuilder(32768);
                        link.GetArguments(args,args.Capacity);
                        link.GetPath(path,path.Capacity,IntPtr.Zero,4); // SLGP_RAWPATH, no Resolve
                        if(args.Length!=0)throw new InvalidDataException("引数付きショートカットは使用できません。");
                        value=path.ToString();
                        LocalFile(value,false);
                    } finally { Marshal.FinalReleaseComObject(link); }
                } catch(COMException) {throw new InvalidDataException("ショートカットを確認できません。直接 .exe を指定してください。");}
            }
            return value;
        }

        public static string ValidateFolder(string path) {
            if (String.IsNullOrEmpty(path) || path.Length<3 || path.Length>259 ||
                !((path[0]>='A' && path[0]<='Z') || (path[0]>='a' && path[0]<='z')) ||
                path[1]!=':' || path[2]!='\\' || path.IndexOf(':',2)>=0 ||
                path.IndexOfAny(new[]{'/','"','?','*','<','>','|'})>=0 || path.Any(Char.IsControl))
                throw new InvalidDataException("ローカルの開発フォルダを絶対パスで指定してください。");
            string clean=path.Length>3 ? path.TrimEnd('\\') : path;
            if(clean.Length<3 || clean.Length>3 && clean.Substring(3).Split('\\').Any(p=>p.Length==0 || p.EndsWith(".") || p.EndsWith(" ")))
                throw new InvalidDataException("開発フォルダのパスを確認してください。");
            var drive=new DriveInfo(clean.Substring(0,3)).DriveType;
            if((drive!=DriveType.Fixed && drive!=DriveType.Removable && drive!=DriveType.Ram) || !Directory.Exists(clean))
                throw new InvalidDataException("ローカルの開発フォルダが見つかりません。");
            for(var d=new DirectoryInfo(clean);d!=null;d=d.Parent)
                if((d.Attributes & FileAttributes.ReparsePoint)!=0)
                    throw new InvalidDataException("リンク経由ではなく、実際の開発フォルダを指定してください。");
            return clean;
        }

        static void LocalFile(string path,bool allowLink) {
            if (path.Length<4 || path.Length>259 || !Char.IsLetter(path[0]) || path[0]>127 ||
                path[1]!=':' || path[2]!='\\' || path.IndexOf(':',2)>=0 ||
                path.IndexOfAny(new[]{'/','"','?','*','<','>','|'})>=0 || path.Any(Char.IsControl) ||
                !(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) ||
                 (allowLink && path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))) ||
                path.Substring(3).Split('\\').Any(p=>p.Length==0 || p.EndsWith(".") || p.EndsWith(" ")))
                throw new InvalidDataException(allowLink ? "ローカルの .exe または .lnk を絶対パスで指定してください。" : "直接ローカルの .exe を指すショートカットだけ使えます。");
            var drive=new DriveInfo(path.Substring(0,3)).DriveType;
            if((drive!=DriveType.Fixed && drive!=DriveType.Removable && drive!=DriveType.Ram) ||
               !File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new InvalidDataException("ローカルファイルが見つかりません。起動先を確認してください。");
        }

        [ComImport,Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink {}
        [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLink {
            void GetPath([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder path,int size,IntPtr data,uint flags);
            void GetIDList(); void SetIDList(); void GetDescription(); void SetDescription();
            void GetWorkingDirectory(); void SetWorkingDirectory();
            void GetArguments([Out,MarshalAs(UnmanagedType.LPWStr)]StringBuilder args,int size);
        }
    }

    public sealed class Library {
        readonly string file;
        readonly Action<ProcessStartInfo> run;
        State state;
        public IList<Entry> Items {get{return state.Items.Select(e=>e.Copy()).ToList().AsReadOnly();}}
        public bool ShowDemos {get{return !state.HideDemos;}}
        static readonly DataContractJsonSerializer Json=new DataContractJsonSerializer(typeof(State));
        public Library(string path,Action<ProcessStartInfo> runner) {
            run=runner;
            file=path;
            if(!File.Exists(file)) {state=new State();return;}
            using(var stream=File.OpenRead(file)) {
                try {
                    state=(State)Json.ReadObject(stream);
                    Guid id;
                    if(state==null || state.Items==null || state.Items.Any(i=>i==null ||
                        !Guid.TryParseExact(i.Id,"N",out id) || String.IsNullOrWhiteSpace(i.Name) ||
                        !StoredTarget(i) ||
                        i.Icon<0 || i.Icon>5) ||
                        state.Items.GroupBy(i=>i.Id).Any(g=>g.Count()>1))throw new SerializationException();
                    if(state.DemoStars==null) state.DemoStars=new List<string>();
                } catch(SerializationException e) {throw new InvalidDataException("登録データを読み込めません。ファイルは上書きしていません。\n"+file,e);}
            }
        }
        static bool StoredTarget(Entry i) {
            if(i.Kind=="Project")return String.IsNullOrEmpty(i.Target) &&
                new[]{i.GitHub,i.GitLab,i.Folder}.Any(s=>!String.IsNullOrWhiteSpace(s));
            return (i.Kind=="Web" || i.Kind=="Windows") && !String.IsNullOrWhiteSpace(i.Target);
        }
        public List<Entry> All() {
            var list=Items.ToList();
            if(ShowDemos) {
                string[] names={"Canvas","Echo Studio","時間ノート","Palette","Flow Desk","Orbit"};
                string[] paths={@"C:\Demo\Canvas.exe","https://echo.example.invalid","https://time.example.invalid",
                    @"C:\Demo\Palette.lnk","https://flow.example.invalid",@"C:\Demo\Orbit.exe"};
                for(int i=0;i<names.Length;i++) {
                    string id="demo"+i;
                    list.Add(new Entry { Id=id, Name=names[i], Kind=paths[i].StartsWith("https")?"Web":"Windows",
                        Target=paths[i], Favorite=state.DemoStars.Contains(id), Icon=i, Demo=true });
                }
            }
            return list;
        }
        void Update(Action<State> change) {
            var next=new State{Items=Items.ToList(),HideDemos=state.HideDemos,DemoStars=state.DemoStars.ToList()};
            change(next);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    Json.WriteObject(stream,next);
                    stream.Flush(true);
                }
                if(File.Exists(file))File.Replace(tmp,file,null);
                else File.Move(tmp,file);
                state=next;
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        public void SetDemos(bool show) {Update(s=>s.HideDemos=!show);}
        public void Toggle(string id) {
            var entry=All().Single(i=>i.Id==id);
            Update(s=>{
                if(!entry.Demo)s.Items.Single(i=>i.Id==id).Favorite=!entry.Favorite;
                else if(entry.Favorite)s.DemoStars.Remove(id);
                else s.DemoStars.Add(id);
            });
        }
        public void Save(Entry entry) {
            Entry value=entry.Copy();
            if(value.Demo || String.IsNullOrWhiteSpace(value.Name) || value.Name.Length>64 ||
                value.Icon<0 || value.Icon>5) throw new InvalidDataException("アプリ名を入力してください（64文字以内）。");
            if(!StoredTarget(value))throw new InvalidDataException("起動先、リポジトリ URL、開発フォルダのいずれかを登録してください。");
            if(value.Kind!="Project") Targets.Validate(value.Kind,value.Target);
            value.GitHub=Optional(value.GitHub,false);
            value.GitLab=Optional(value.GitLab,false);
            value.Folder=Optional(value.Folder,true);
            Update(s=>{
                if(value.Id==null) {
                    value.Id=Guid.NewGuid().ToString("N");
                    s.Items.Insert(0,value);
                } else {
                    int index=s.Items.FindIndex(i=>i.Id==value.Id);
                    if(index<0)throw new InvalidDataException("登録が見つかりません。");
                    s.Items[index]=value;
                }
            });
        }
        public void Remove(string id) {Update(s=>s.Items.RemoveAll(e=>e.Id==id));}
        static string Optional(string value,bool folder) {
            if(String.IsNullOrWhiteSpace(value))return null;
            return folder ? Targets.ValidateFolder(value) : Targets.Validate("Web",value);
        }
        public void Open(string id) {Open(id,"Launch");}
        public void Open(string id,string action) {
            var item=state.Items.FirstOrDefault(i=>i.Id==id);
            if(item==null)throw new InvalidDataException("登録したプロジェクトだけ開けます。");
            string value;
            switch(action) {
                case "Launch": value=item.Kind=="Project"?null:Targets.Validate(item.Kind,item.Target); break;
                case "GitHub": value=Optional(item.GitHub,false); break;
                case "GitLab": value=Optional(item.GitLab,false); break;
                case "Folder": value=Optional(item.Folder,true); break;
                default: throw new InvalidDataException("開く対象を確認してください。");
            }
            if(value==null)throw new InvalidDataException("この開き先は登録されていません。");
            var info=new ProcessStartInfo {FileName=value,UseShellExecute=true,Verb="open",Arguments=""};
            if(action=="Launch" && item.Kind=="Windows") info.WorkingDirectory=Path.GetDirectoryName(value);
            run(info);
        }
    }
}
