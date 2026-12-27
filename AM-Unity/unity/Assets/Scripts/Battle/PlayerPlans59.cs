using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    // Product names vary with the preview number. The PC profile contains only
    // the local player's last confirmed choice, never a roster or a room token.
    internal static class PlayerPlans59
    {
        internal static string TestRoot;
        internal static string Root()
        {
            try
            {
                if(!string.IsNullOrEmpty(TestRoot))
                    return Path.IsPathRooted(TestRoot)?Path.Combine(TestRoot,"QA-PC-plans-59"):null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR && !DEVELOPMENT_BUILD && !UNITY_INCLUDE_TESTS
                if(!IsPlayerLaunch())return null;
                string home=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if(!string.IsNullOrEmpty(home))return Path.Combine(home,"AshCrossroads","UnityPC","Plans","v1");
#endif
            }
            catch(Exception) { /* Continue without personal storage. */ }
            return null;
        }

        static bool IsPlayerLaunch() => NormalLaunch(Application.productName,Application.isBatchMode,
            Debug.isDebugBuild,Environment.GetCommandLineArgs().Length);

        internal static bool NormalLaunch(string product,bool batch,bool development,int argc)
        {
            if(batch || development || argc!=1 || string.IsNullOrEmpty(product))return false;
            const string prefix="灰烬交汇 Unity 移植预览 ";
            if(product=="灰烬交汇")return true;
            if(!product.StartsWith(prefix,StringComparison.Ordinal) || product.Length==prefix.Length)return false;
            for(int i=prefix.Length;i<product.Length;i++)if(product[i]<'0'||product[i]>'9')return false;
            return true;
        }

        static bool Identifier(string id)
        {
            if(string.IsNullOrEmpty(id)||id.Length>48)return false;
            foreach(char c in id)
                if(!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='_'))return false;
            return true;
        }

        internal static bool Hero(MatchCatalog catalog,string hero) =>
            Identifier(hero) && catalog?.heroes!=null && Array.Exists(catalog.heroes,h=>h?.id==hero);

        internal static bool Valid(MatchCatalog catalog,string[] items)
        {
            if(items==null || items.Length<1 || items.Length>6 || catalog?.items==null)return false;
            for(int i=0;i<items.Length;i++)
            {
                string id=items[i];
                if(!Identifier(id))return false;
                var item=Array.Find(catalog.items,e=>e?.id==id);
                if(item==null || item.unavailable || item.cost<0 || item.category=="视野" ||
                    item.active=="ward" || item.active=="controlWard" || item.active=="farWard" ||
                    item.active=="sweep" || id=="arena_3340" || id=="arena_3363" ||
                    id=="arena_3364" || id=="arena_2055")return false;
                for(int j=0;j<i;j++)
                {
                    if(item.unique && items[j]==id)return false;
                    if(!string.IsNullOrEmpty(item.group) &&
                        Array.Exists(catalog.items,e=>e?.id==items[j] && e.group==item.group))return false;
                }
            }
            return true;
        }

        internal static bool Same(string[] a,string[] b)
        {
            if((a?.Length??0)!=(b?.Length??0))return false;
            if(a!=null)for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }

        internal static string[] Read(string root,MatchCatalog catalog,string hero)
        {
            if(root==null || !Hero(catalog,hero))return null;
            try
            {
                var file=new FileInfo(Path.Combine(root,hero+".plan"));
                if(!file.Exists || file.Length>512 || (file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
                string[] rows=File.ReadAllLines(file.FullName);
                if(rows.Length<2 || rows.Length>7 || rows[0]!="v1/"+hero)return null;
                string[] items=new string[rows.Length-1];
                Array.Copy(rows,1,items,0,items.Length);
                return Valid(catalog,items)?items:null;
            }
            catch(Exception) { return null; }
        }

        internal static bool Write(string root,MatchCatalog catalog,string hero,string[] items)
        {
            if(root==null || !Hero(catalog,hero) || (items!=null && !Valid(catalog,items)))return false;
            try
            {
                string file=Path.Combine(root,hero+".plan");
                if(items==null && !File.Exists(file))return true;
                Directory.CreateDirectory(root);
                string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                // A header alone means that the server confirmed "restore recommended".
                File.WriteAllText(temp,"v1/"+hero+(items==null?"":"\n"+string.Join("\n",items)));
                if(File.Exists(file))File.Replace(temp,file,null);
                else File.Move(temp,file);
                return true;
            }
            catch(Exception) { return false; }
        }
    }

    public sealed partial class LanClient
    {
        sealed class PlanEdit59
        {
            internal BattleOrder order;
            internal string[] before;
            internal int ticket;
            internal float sent;
            internal bool accepted;
            internal string web;
            internal object stream;
            internal PlanEdit59 previous;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            internal PlanShelf80 book80;
            internal PlanShelf80.Plan plan80;
            internal int slot80;
#endif
        }
        PlanEdit59 edit59,restoring59;
        int planTicket59;
        MatchCatalog PlanCatalog59 => frontCatalog??BattleCatalog;
        string owner59,hero59,team59,root59;
        bool awaitSeat59,keepPlan59;

        void StopPlans59()
        {
            awaitSeat59=false;
            owner59=hero59=team59=root59=null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            EndShelf80();
#endif
            edit59=restoring59=null;
        }

        bool ActiveShop59() => localView?.units!=null && string.IsNullOrEmpty(localView.winner) &&
            !library && playingReplay==null && rulesTraining==null && room?.trainingShop!=true &&
            nativeRoom?.Reconnecting!=true && (room==null || connected && room.phase=="playing");

        void StartPlans59(Unit me)
        {
            awaitSeat59=root59!=null && (me==null || PlanCatalog59?.heroes==null || PlanCatalog59.items==null);
            if(awaitSeat59)return;
            if(root59!=null && ActiveShop59() && me!=null && me.kind=="hero" && me.team==options.team &&
                me.id==LocalId && PlayerPlans59.Hero(PlanCatalog59,me.hero))
            {
                owner59=me.id;hero59=me.hero;team59=me.team;
                // The original web service can expose a plan in the opposing
                // public roster. Never send a local preference there automatically.
                if(room==null && !keepPlan59 && !(me.customBuild171?.Length>0) && !me.autoEquip171)
                {
                    var saved=PlayerPlans59.Read(root59,PlanCatalog59,hero59);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    if(localMatch!=null && nativeRoom==null)
                    {
                        shelf80=PlanShelf80.Open(root59,PlanCatalog59,hero59,saved);
                        if(shelf80!=null)saved=shelf80.Selected;
                    }
#endif
                    // The native and offline routes preserve discrete command order. Install
                    // the choice before enabling automatic purchases on the first tick.
                    if(saved!=null)
                    {
                        // A first-frame restore can arrive after the user has already edited.
                        // Ticket zero can explain this frame, but must never persist anything.
                        var order=new BattleOrder{type="customBuild171",items=saved};
                        restoring59=new PlanEdit59{order=order,sent=localView.time,stream=webSync,accepted=true};
                        Order(order);
                    }
                }
            }
            keepPlan59=false;
            if(me!=null && me.autoEquip171!=autoEquipWanted)
                Order(new BattleOrder{type="autoEquip171",enabled=autoEquipWanted});
        }

        bool Owner59(Unit me) => owner59!=null && owner59==LocalId && me?.id==owner59 &&
            me.team==team59 && options.team==team59 && me.kind=="hero" && me.hero==hero59;

        // Only the newest eight local intentions survive. A skipped, older frame can
        // never count as acceptance of a newer command. No transport order changes.
        const int PlanDepth59=8;

        void SendShopPlan59(BattleOrder order)
        {
            if(library || playingReplay!=null){edit59=restoring59=null;return;}
            CheckShopPlan59();
            var me=InputCaster();
            var prior=edit59??restoring59;
            edit59=restoring59=null;
            if(Owner59(me) && ActiveShop59() &&
                (prior!=null || !PlayerPlans59.Same(me.customBuild171,order.items)) &&
                (order.items==null || PlayerPlans59.Valid(PlanCatalog59,order.items)))
            {
                // Native guests receive no separate acceptance response. Only a
                // later transition on this exact seat can confirm their request.
                edit59=new PlanEdit59{order=order,before=me.customBuild171,sent=localView.time,
                    ticket=++planTicket59,accepted=nativeRoom?.Host==false,stream=webSync,previous=prior};
                var tail=edit59;
                for(int n=1;n<PlanDepth59 && tail.previous!=null;n++)tail=tail.previous;
                tail.previous=null;
            }
            Order(order);
        }

        bool WebPlanTicket59(string body,out int ticket)
        {
            if(body!=null)for(var e=edit59;e!=null;e=e.previous)
                if(ReferenceEquals(body,e.web)){ticket=e.ticket;return true;}
            ticket=0;
            return false;
        }

        void PlanAnswer59(int ticket,bool accepted)
        {
            if(ticket==0)return;
            PlanEdit59 newer=null;
            for(var e=edit59;e!=null;e=e.previous)
            {
                if(e.ticket==ticket)
                {
                    if(accepted)e.accepted=true;
                    else if(newer==null)edit59=e.previous;
                    else newer.previous=e.previous;
                    return;
                }
                newer=e;
            }
        }

        void CheckShopPlan59()
        {
            if(!awaitSeat59 && edit59==null && restoring59==null)return;
            if(!ActiveShop59()){awaitSeat59=false;edit59=restoring59=null;return;}
            var me=InputCaster();
            if(awaitSeat59)
            {
                if(me!=null)StartPlans59(me);
                return;
            }
            if(!Owner59(me)){edit59=restoring59=null;return;}
            float now=localView.time;
            if(restoring59!=null)
            {
                if(keepPlan59 || me.customBuild171?.Length>0 || now<restoring59.sent || now>restoring59.sent+12)
                    restoring59=null;
                return;
            }
            var shown=me.customBuild171;
            PlanEdit59 newer=null;
            for(var e=edit59;e!=null;e=e.previous)
            {
                if(!ReferenceEquals(webSync,e.stream) || now<e.sent || now>e.sent+12)
                {
                    if(newer==null)edit59=null;else newer.previous=null;
                    break;
                }
                if(!PlayerPlans59.Same(shown,e.order.items)){newer=e;continue;}
                if(now<=e.sent)return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(e.book80!=null)
                {
                    if(!e.accepted)return;
                    edit59=null;
                    Confirm80(e,me);
                    return;
                }
#endif
                if(PlayerPlans59.Same(shown,e.before)){newer=e;continue;}
                // A valid intermediate frame is the baseline for later edits (including
                // a reset back to the starting state). Keep those newer requests alive.
                for(var next=edit59;next!=e;next=next.previous)next.before=shown;
                if(!e.accepted)return;
                if(newer==null)edit59=null;else newer.previous=null;
                if(e.ticket!=0 && !PlayerPlans59.Write(root59,PlanCatalog59,hero59,e.order.items))
                    ShopMessage("本局已生效，但未能保存到本机");
                return;
            }
            if(edit59!=null && !PlayerPlans59.Same(shown,edit59.before))edit59=null;
        }
    }
}
