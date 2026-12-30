using System;
using System.Collections.Generic;
using AshRules;

namespace AshLan
{
    // Rules are shared between the live store and the pre-match build editor.
    // Availability is always checked against the current shop, never the graph.
    internal sealed class EquipmentRecipes
    {
        internal static readonly string[] Stats={"不限属性","攻击力","攻速","暴击","穿甲","吸血","法强","法穿","急速","生命","护甲","魔抗","法力","移速","韧性","治疗"};
        // Match granted stats, not arbitrary mentions in a passive's description.
        static readonly string[][] fields={
            Array.Empty<string>(),new[]{"ad"},new[]{"asPct"},new[]{"crit","critDamage"},
            new[]{"armorPen","lethality"},new[]{"lifesteal","omni"},new[]{"ap"},new[]{"magicPen","magicPenPct"},
            new[]{"haste"},new[]{"hp","hpRegen"},new[]{"armor"},new[]{"mr"},
            new[]{"mp","mpRegen"},new[]{"ms","msPct"},new[]{"tenacity"},new[]{"healPower"}};

        internal sealed class Entry
        {
            internal readonly string id,name,category,description,tier;
            internal readonly int cost;
            readonly int stats;
            internal bool Grants(int index)=>index==0 || (stats & (1<<index))!=0;
            internal readonly bool hidden,needsSmite,quest,support;
            internal readonly List<Entry> parts=new List<Entry>(),upgrades=new List<Entry>();
            internal Entry(string id,Newtonsoft.Json.Linq.JObject data)
            {
                this.id=id;
                for(int i=1;i<fields.Length;i++)
                    foreach(string field in fields[i])
                        if((double?)data[field]>0){stats|=1<<i;break;}
                name=(string)data["name"]??id;
                tier=(string)data["tier160"]??"";
                category=(string)data["category"]??"";
                description=(string)data["desc"]??"";
                cost=(int?)data["cost"]??0;
                hidden=(bool?)data["hidden160"]==true;
                needsSmite=(bool?)data["needsSmite"]==true;
                quest=(bool?)data["quest160"]==true;
                support=(int?)data["effects160"]?["support"]>0;
            }
        }

        readonly Dictionary<string,Entry> items=new Dictionary<string,Entry>(StringComparer.Ordinal);
        internal Entry Find(string id)=>id!=null && items.TryGetValue(id,out var item)?item:null;

        internal EquipmentRecipes(RuleCatalog source)
        {
            var records=source.GetSection("items");
            foreach(Newtonsoft.Json.Linq.JObject data in records)
            {
                string id=(string)data["id"];
                items.Add(id,new Entry(id,data));
            }
            foreach(var data in records)
            {
                var parent=Find((string)data["id"]);
                if(data["recipe"]==null)continue;
                foreach(string id in data["recipe"])
                {
                    var part=Find(id);
                    if(part==null || part==parent)continue;
                    parent.parts.Add(part);
                    if(!parent.hidden && !part.upgrades.Contains(parent))part.upgrades.Add(parent);
                }
            }
        }

        // Each occurrence has its own state. Never credit two identical parts
        // for a single inventory slot, or credit children of an owned component.
        internal sealed class Branch
        {
            internal readonly Entry item;
            internal readonly List<Branch> children=new List<Branch>();
            internal readonly bool credited,covered;
            internal int leaves=1,levels=1;
            internal float center;
            internal Branch(Entry entry,EquipmentQuote quote):this(entry,
                quote==null?new List<string>():new List<string>(quote.Used),new HashSet<Entry>(),false,0){}
            Branch(Entry entry,List<string> used,HashSet<Entry> ancestors,bool covered,int first)
            {
                item=entry;
                this.covered=covered;
                credited=!covered && ancestors.Count>0 && used.Remove(entry.id);
                int count=0;
                if(ancestors.Count<8 && ancestors.Add(entry))
                {
                    foreach(var child in entry.parts)
                    {
                        if(ancestors.Contains(child))continue;
                        var next=new Branch(child,used,ancestors,covered||credited,first+count);
                        children.Add(next);
                        count+=next.leaves;
                        levels=Math.Max(levels,1+next.levels);
                    }
                    ancestors.Remove(entry);
                }
                leaves=Math.Max(1,count);
                center=first+leaves*.5f;
            }
        }
    }

    internal sealed partial class ShopCatalog
    {
        internal EquipmentRecipes Recipes {get;private set;}
        internal static readonly string[] Tiers={"全阶","基础","过渡","成装"};
        internal bool choosingStat;
        internal int Stat {get;private set;}
        internal void SetStat(int value)
        {
            choosingStat=false;
            if(Stat==value)return;
            Stat=value;
            input=null;
        }
        internal int Tier {get;private set;}
        internal int SortPrice {get;private set;}
        internal bool ActiveOnly {get;private set;}
        internal void BindRecipes(EquipmentRecipes recipes)
        {
            if(Recipes==recipes)return;
            Recipes=recipes;
            input=null;
        }
        internal void Refine(int tier,bool active,int order)
        {
            if(Tier==tier && ActiveOnly==active && SortPrice==order)return;
            Tier=tier;ActiveOnly=active;SortPrice=order;input=null;
        }
        internal bool CanOffer(EquipmentRecipes.Entry entry)=>entry!=null && !entry.hidden && Find(entry.id)!=null;
    }
}
