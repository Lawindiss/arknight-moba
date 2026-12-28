#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using AshRules;

namespace AshLan
{
    // A read-only, one-hop view. Never walk the graph recursively.
    internal sealed class ShopLinks111
    {
        internal sealed class Node
        {
            internal readonly string Id;
            internal bool ReadOnly;
            internal readonly List<string> Parts=new List<string>();
            internal readonly List<string> Results=new List<string>();
            internal Node(string id) { Id=id; }
        }
        internal readonly RuleCatalog Rules;
        readonly Dictionary<string,Node> view=new Dictionary<string,Node>(StringComparer.Ordinal);
        internal ShopLinks111(RuleCatalog rules, ShopCatalog catalog)
        {
            Rules=rules;
            // Do not derive visibility from the bag index. It also contains
            // non-purchasable transformed items. Nor use the filtered matches.
            foreach(var id in rules.ShopItemIds)
                if(catalog.Find(id)!=null)view.Add(id,new Node(id));
            foreach(var id in rules.ShopItemIds)
            {
                if(!view.TryGetValue(id,out var node))continue;
                var parts=rules.GetItem(id)["recipe"];
                if(parts==null)continue;
                foreach(string part in parts)
                {
                    if(part==null || id==part)continue;
                    if(!view.TryGetValue(part,out var component))
                    {
                        // The support quest grants a hidden component. It may
                        // only be reached through the explicit recipe link.
                        if(catalog.Find(part)==null)continue;
                        component=new Node(part){ReadOnly=true};
                        view.Add(part,component);
                    }
                    node.Parts.Add(part); // a double ingredient takes two slots
                    if(!component.Results.Contains(id))component.Results.Add(id);
                }
            }
        }

        internal bool Has(string id)=>id!=null && view.TryGetValue(id,out var node) && !node.ReadOnly;
        internal Node Current { get; private set; }
        internal int Page { get; private set; }
        internal int PartPage { get; private set; }
        internal bool Pinned { get; private set; }
        internal const int Limit=16;
        readonly List<(Node item,int part,int result)> history=new List<(Node,int,int)>(Limit);
        internal int Depth=>history.Count;

        internal void Reset()
        {
            history.Clear();Pinned=false;Current=null;Page=PartPage=0;
        }

        // A direct lookup starts a new path, independent of shop filters.
        internal bool Select(string id,bool pin)
        {
            if(!Has(id))return false;
            if(!pin && Pinned)return false;
            if(Current==view[id]){Pinned|=pin;return true;}
            history.Clear();Pinned=pin;Current=view[id];Page=PartPage=0;
            return true;
        }

        internal static int Pages(int count,int slots)=>Math.Max(1,(count+Math.Max(1,slots)-1)/Math.Max(1,slots));
        internal int Fit(bool parts,int slots,int step=0)
        {
            if(Current==null)return 0;
            int count=parts?Current.Parts.Count:Current.Results.Count;
            int previous=parts?PartPage:Page;
            int page=Math.Max(0,Math.Min(previous+Math.Sign(step),Pages(count,slots)-1));
            if(parts)PartPage=page;else Page=page;
            if(step!=0 && page!=previous)Pinned=true;
            return page;
        }

        internal bool Visit(bool parts,int index)
        {
            if(Current==null)return false;
            var row=parts?Current.Parts:Current.Results;
            if((uint)index>=(uint)row.Count)return false;
            var key=row[index];
            if(!view.TryGetValue(key,out var item) || Current==item)return false;
            if(history.Count==Limit)history.RemoveAt(0);
            history.Add((Current,PartPage,Page));
            Current=item;Pinned=true;Page=PartPage=0;
            return true;
        }

        internal bool Back()
        {
            int i=history.Count-1;
            if(i<0)return false;
            var prev=history[i];
            history.RemoveAt(i);
            Current=prev.item;PartPage=prev.part;Page=prev.result;
            return true;
        }

        // Coordinates are GUI-space units. The added strip sits outside both
        // the scrolling grid and the bag/plan column. At 750x420 two full
        // grid rows and all original right-column actions remain visible.
        internal static int Height(float height)=>height>=540?114:96;
        internal static int Left(float width)=>Math.Max(176,Math.Min(308,(int)(width*.40f)));
        internal static int Slots(float width,int count)
        {
            int available=(int)width-Left(width)-80;
            int capacity=Math.Max(1,available/36);
            return count<=capacity?capacity:Math.Max(1,(available-52)/36);
        }
    }
}
#endif
