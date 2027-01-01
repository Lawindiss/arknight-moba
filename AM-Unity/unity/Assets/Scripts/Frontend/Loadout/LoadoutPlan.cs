#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Collections.Generic;
using AshRules;

namespace AshLan
{
    // Main-menu draft only. No MatchOptions, credentials, player progress or order dispatch.
    internal sealed class FrontPlan86
    {
        internal readonly string root;
        internal readonly MatchCatalog catalog;
        internal readonly List<ContentEntry> operators=new List<ContentEntry>();
        internal readonly ShopCatalog shop=new ShopCatalog();
        internal readonly List<string> items=new List<string>(6);
        internal ContentEntry hero {get;private set;}
        internal PlanShelf80 shelf {get;private set;}
        internal int slot {get;private set;}
        internal int selected=-1;
        internal string name,hint;
        internal int Price {get;private set;}
        internal string[] systemItems {get;private set;}
        internal bool Dirty
        {
            get
            {
                var saved=shelf.slots[slot];
                if(name!=(saved?.name??("方案 "+(slot+1))) || items.Count!=(saved?.items?.Length??0))return true;
                for(int i=0;i<items.Count;i++)if(items[i]!=saved.items[i])return true;
                return false;
            }
        }
        internal bool CanSave=>!shelf.locked && items.Count>0;
        internal string Active=>shelf.locked?"只读":
            shelf.active==PlanShelf80.Recommended?(systemItems==null?"无预设":"系统推荐"):
            shelf.active==PlanShelf80.Legacy?"旧版出装":shelf.slots[shelf.active].name;

        FrontPlan86(string folder,MatchCatalog source){root=folder;catalog=source;}

        internal static FrontPlan86 Open(string folder,RuleCatalog rules,MatchCatalog source,string initial)
        {
            if(string.IsNullOrEmpty(folder) || rules==null || source?.heroes==null || source.items==null ||
               source.heroes.Length!=rules.HeroIds.Count || source.items.Length!=rules.ShopItemIds.Count)return null;
            var ui=new FrontPlan86(folder,source);
            var ids=new HashSet<string>(rules.HeroIds,StringComparer.Ordinal);
            ContentEntry first=null;
            foreach(var h in source.heroes)
            {
                if(h==null || !ids.Remove(h.id))return null;
                if(h.unavailable)continue;
                ui.operators.Add(h);
                if(h.id==initial)first=h;
            }
            if(ui.operators.Count==0)return null;
            ids=new HashSet<string>(rules.ShopItemIds,StringComparer.Ordinal);
            var choices=new List<ContentEntry>();
            foreach(var item in source.items)
            {
                if(item==null || !ids.Remove(item.id))return null;
                if(PlayerPlans59.Valid(source,new[]{item.id}))choices.Add(item);
            }
            if(choices.Count==0)return null;
            ui.shop.Ensure(choices.ToArray());
            return ui.SwitchHero(first??ui.operators[0])?ui:null;
        }

        internal bool SwitchHero(ContentEntry h)
        {
            if(h==null || h.unavailable || !operators.Contains(h))return false;
            var old=PlayerPlans59.Read(root,catalog,h.id);
            var next=PlanShelf80.Open(root,catalog,h.id,old);
            if(next==null)return false;
            shelf=next;
            hero=h;
            // FrontEnd may fill build with another hero's display fallback.
            // Only recommended carries names from an actual recommendation.
            systemItems=h.recommended?.Length>0 && PlayerPlans59.Valid(catalog,h.build)?h.build:null;
            return Select(Math.Max(0,shelf.active));
        }

        internal bool Select(int index)
        {
            if(index<0 || index>=3)return false;
            slot=index;
            var p=shelf.slots[slot];
            name=p?.name??("方案 "+(slot+1));
            items.Clear();
            if(p!=null)items.AddRange(p.items);
            Refresh(shelf.locked?"无法读取方案，原文件已保留":"点装备加入，选中右侧装备后可替换。切换前请保存。");
            return true;
        }

        void Refresh(string text)
        {
            selected=-1;
            Price=0;
            foreach(string id in items)Price+=shop.Find(id).entry.cost;
            hint=text;
        }

        internal bool Place(string id)
        {
            if(shelf.locked || shop.Find(id)==null || selected< -1 || selected>=items.Count)return false;
            int i=selected<0?items.Count:selected;
            if(i>=6){hint="方案已满，请先点选要替换的装备";return false;}
            var trial=new List<string>(items);
            if(i==items.Count)trial.Add(id);else trial[i]=id;
            if(!PlayerPlans59.Valid(catalog,trial.ToArray()))
            {hint="与已选装备互斥，或该装备仅可加入一次";return false;}
            items.Clear();items.AddRange(trial);
            Refresh("草稿已修改，尚未保存");
            return true;
        }

        internal bool Move(int delta)
        {
            int i=selected,j=i+delta;
            if(shelf.locked || i<0 || i>=items.Count || j<0 || j>=items.Count || delta< -1 || delta>1)return false;
            if(delta==0){items.RemoveAt(i);Refresh("已从草稿移除");}
            else {string id=items[i];items[i]=items[j];items[j]=id;selected=j;hint="顺序已修改，尚未保存";}
            return true;
        }

        internal bool Draft(bool clear,bool legacy)
        {
            if(shelf.locked)return false;
            var src=legacy?shelf.legacy:systemItems;
            if(!clear && !PlayerPlans59.Valid(catalog,src))
            {hint=legacy?"没有可复制的旧版方案":"暂无可复制的系统推荐";return false;}
            items.Clear();
            if(!clear)items.AddRange(src);
            Refresh(clear?"已清空草稿，原有方案仍保留":"已复制到草稿，尚未保存");
            return true;
        }

        // Only a deliberate pre-game save changes the next game. Never send an order from the menu.
        internal bool Commit(bool activate,bool system=false)
        {
            if(shelf.locked || hero.unavailable || hero.id!=shelf.hero || system && !activate)return false;
            var plan=system?null:new PlanShelf80.Plan(name?.Trim(),items.ToArray());
            if(!system && !PlanShelf80.Valid(catalog,plan))
            {hint="请填写有效名称，并加入 1 至 6 件可购买装备";return false;}
            bool select=activate || shelf.active==slot;
            if(!shelf.Save(catalog,system?PlanShelf80.Recommended:slot,plan,select))
            {hint="保存失败，请重新打开配装后再试";return false;}
            if(!system)name=plan.name;
            hint=system?(systemItems==null?"已停用个人方案，该干员未配置系统推荐":"已恢复系统推荐，个人方案仍保留"):select?"已启用，下一场本机对局生效":"已保存，未切换启用方案";
            return true;
        }
    }
}
#endif
