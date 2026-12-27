#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Run in the local migration training match. Only training commands grant funds.
        IEnumerator PrtsShopSmoke(string folder)
        {
            if(TouchInterface || !options.training || room!=null || InputCaster()==null)
            {FailSmoke("PC shop needs local training");yield break;}
            ReadPanelKeys(false,false,true);
            yield return null;
            yield return new WaitForEndOfFrame();
            if(!store || score || tactics || !prtsStore || prtsShopButton==null)
            {FailSmoke("PC shop did not render");yield break;}
            int count=shopCatalog.matches.Count;
            float limit=Time.realtimeSinceStartup+6;
            bool ready;
            do
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ready=true;
                foreach(var id in shopDraft)if(media.VisibleIcon(id)==null)ready=false;
                for(int i=0;i<Math.Min(20,count);i++)
                    if(media.VisibleIcon(shopCatalog.matches[i].entry.id)==null)ready=false;
            }while(!ready && Time.realtimeSinceStartup<limit);
            if(!ready || count<20){FailSmoke("PC shop missing icons or inventory");yield break;}
            SaveFrontFrame(folder,"80-prts-shop");
            var plan=BattleHero(InputCaster().hero)?.build??Array.Empty<string>();
            shopCategory=1;
            yield return null;
            yield return new WaitForEndOfFrame();
            if(shopCatalog.matches.Exists(item=>Array.IndexOf(plan,item.entry.id)<0) ||
                (plan.Length==0)!=(shopCatalog.matches.Count==0))
            {FailSmoke("PC shop recommendations");yield break;}
            shopCategory=0;
            bool auto=autoEquipWanted;
            if(auto)SetAutoEquip(false);
            Order(new BattleOrder{type="training176",action="gold",op="add",value=3000});
            limit=Time.realtimeSinceStartup+5;
            while((InputCaster().autoEquip171 || InputCaster().gold<3000) && Time.realtimeSinceStartup<limit)
                yield return null;
            const string target="arena_1036";
            query=target;
            yield return null;
            yield return new WaitForEndOfFrame();
            var me=InputCaster();
            if(me.autoEquip171 || me.gold<3000 || shopCatalog.matches.Count!=1 ||
                shopCatalog.matches[0].entry.id!=target || storeScroll.y!=0)
            {FailSmoke("PC shop manual/search "+notice);yield break;}
            var entry=shopCatalog.matches[0].entry;
            PickEquipment(entry,true);
            if(!draftEdited || shopDraft.Count!=1 || shopDraft[0]!=target)
            {FailSmoke("PC shop custom plan");yield break;}
            QuoteShopCard(entry,me,out int due,out bool blocked);
            if(blocked || due!=entry.cost || due<=0 || due>me.gold)
            {FailSmoke("PC shop wrong base price "+due);yield break;}
            int Held(Unit u)=>Array.FindAll(u.items??Array.Empty<string>(),id=>id==target).Length;
            int before=Held(me);
            float balance=me.gold;
            RequestShopPurchase(entry,me,due,blocked);
            limit=Time.realtimeSinceStartup+5;
            while(Held(InputCaster())==before && Time.realtimeSinceStartup<limit)yield return null;
            var bought=InputCaster();
            if(Held(bought)!=before+1 || bought.gold>=balance || bought.gold<balance-due-1)
            {FailSmoke("PC shop purchase "+notice+" gold="+balance+"->"+bought.gold);yield break;}
            bagSlot=Array.LastIndexOf(bought.items,target);
            bagSelection=previewItem=target;
            query="";
            shopCategory=2;
            yield return new WaitForSecondsRealtime(.8f);
            yield return new WaitForEndOfFrame();
            if(bagSlot<0 || media.VisibleIcon(target)==null || shopCatalog.matches.Count==0 ||
               shopCatalog.matches.Exists(item=>item.entry.category!="攻击"))
            {FailSmoke("PC shop bag/attack filter");yield break;}
            SaveFrontFrame(folder,"81-prts-shop-bag");
            if(auto)SetAutoEquip(true);
            ReadPanelKeys(false,false,true);
            if(store || tactics || score){FailSmoke("PC shop toggle close");yield break;}
            ReadPanelKeys(false,false,true);
            yield return null;
            RememberStoreFocus(ShopSearchControl);
            ReadPanelKeys(false,true,true);
            if(!store || score){FailSmoke("PC shop focused keys");yield break;}
            ReadPanelKeys(true,false,false);
            if(store || tactics || score || storeTextFocused){FailSmoke("PC shop Escape");yield break;}
            Debug.Log($"PORT_PRTS_SHOP_PASS catalog={count} item={target} price={due} gold={balance}->{bought.gold} search=1 recommended={plan.Length} draft=1 attack=1 toggle=1 escape=1");
        }
    }
}
#endif
