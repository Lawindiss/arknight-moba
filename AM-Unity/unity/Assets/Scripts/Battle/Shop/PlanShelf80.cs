#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Text;

namespace AshLan
{
    // Same Windows-local profile as PlayerPlans59. A display alias is not an account.
    internal sealed class PlanShelf80
    {
        internal const int Legacy=-2, Recommended=-1;
        internal sealed class Plan
        {
            internal readonly string name;
            internal readonly string[] items;
            internal Plan(string label,string[] ids)
            {
                name=label;
                items=ids==null?Array.Empty<string>():(string[])ids.Clone();
            }
        }

        internal readonly Plan[] slots=new Plan[3];
        internal readonly string hero;
        readonly string path;
        string source;
        internal int active {get;private set;}
        internal bool locked {get;private set;}
        internal string[] legacy {get;private set;}
        internal string[] Selected => active==Legacy?legacy:active==Recommended?null:slots[active]?.items;

        static bool Named(string name)
        {
            if(string.IsNullOrWhiteSpace(name) || name.Length>24 || name!=name.Trim())return false;
            for(int i=0;i<name.Length;i++)
            {
                char c=name[i];
                if(char.IsControl(c) || c=='<' || c=='>' || char.IsLowSurrogate(c))return false;
                if(char.IsHighSurrogate(c) && (++i>=name.Length || !char.IsLowSurrogate(name[i])))return false;
            }
            return true;
        }

        internal static bool Valid(MatchCatalog catalog,Plan p) =>
            p!=null && Named(p.name) && PlayerPlans59.Valid(catalog,p.items);

        PlanShelf80(string root,string id,string[] previous)
        {
            hero=id;
            legacy=previous;
            active=previous==null?Recommended:Legacy;
            path=Path.Combine(root,id+".slots80");
        }

        string Current()
        {
            var file=new FileInfo(path);
            if(!file.Exists)return null;
            if(file.Length>2048 || (file.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            return File.ReadAllText(path,new UTF8Encoding(false,true));
        }

        internal static PlanShelf80 Open(string root,MatchCatalog catalog,string hero,string[] prior)
        {
            if(string.IsNullOrEmpty(root) || !PlayerPlans59.Hero(catalog,hero))return null;
            var shelf=new PlanShelf80(root,hero,PlayerPlans59.Valid(catalog,prior)?prior:null);
            try
            {
                shelf.source=shelf.Current();
                if(shelf.source==null)return shelf;
                var rows=shelf.source.Split('\n');
                if(rows.Length!=5 || rows[0]!="v1/"+hero ||
                    !int.TryParse(rows[1],out int current) || current<Legacy || current>2)
                    throw new InvalidDataException();
                for(int i=0;i<3;i++)
                {
                    string line=rows[2+i];
                    if(line.Length==0)continue;
                    var cells=line.Split('\t');
                    if(cells.Length<2 || cells.Length>7)throw new InvalidDataException();
                    var ids=new string[cells.Length-1];
                    Array.Copy(cells,1,ids,0,ids.Length);
                    var p=new Plan(cells[0],ids);
                    if(!Valid(catalog,p))throw new InvalidDataException();
                    shelf.slots[i]=p;
                }
                if(current>=0 && shelf.slots[current]==null)throw new InvalidDataException();
                // A missing read-only v1 file must not show a phantom active legacy plan.
                shelf.active=current==Legacy && shelf.legacy==null?Recommended:current;
            }
            catch(Exception)
            {
                Array.Clear(shelf.slots,0,3);
                shelf.active=Recommended;
                shelf.locked=true; // Keep unknown formats and damaged saves intact.
            }
            return shelf;
        }

        // Replace one named slot, or return to the system plan without erasing any slot.
        internal bool Save(MatchCatalog catalog,int index,Plan p,bool activate)
        {
            if(locked || !PlayerPlans59.Hero(catalog,hero))return false;
            bool reset=index==Recommended && p==null && activate;
            if(!reset && (index<0 || index>=3 || !Valid(catalog,p) || (!activate && index==active)))return false;
            var selected=activate?index:active;
            var rows=new string[5];
            rows[0]="v1/"+hero;
            rows[1]=selected.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for(int i=0;i<3;i++)
            {
                var v=i==index?p:slots[i];
                rows[2+i]=v==null?"":v.name+"\t"+string.Join("\t",v.items);
            }
            string next=string.Join("\n",rows),temp=null;
            try
            {
                if(Current()!=source)return false;
                if(source==next)return true;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                File.WriteAllText(temp,next,new UTF8Encoding(false,true));
                if(source==null)File.Move(temp,path);
                else File.Replace(temp,path,null);
                source=next;
                active=selected;
                if(!reset)slots[index]=p;
                return true;
            }
            catch(Exception) { return false; }
            finally { if(temp!=null)try { File.Delete(temp); }catch(Exception) {} }
        }
    }
}
#endif
