#if UNITY_STANDALONE_WIN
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
            yield return LobbyWait(()=>!frontTransition && localView!=null && !dockMenu,"shop ready",12);
            ReadPanelKeys(false,false,true);
            float deadline=Time.realtimeSinceStartup+6;
            while(store && recipePage==null && Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            if(!store || score || tactics || !prtsStore || prtsShopButton==null)
            {SaveFrontFrame(folder,"shop-failed");FailSmoke($"PC shop did not render store={store} score={score} prts={prtsStore} front={frontTransition} shelf={shelf80!=null} menu={dockMenu}");yield break;}
            int count=shopCatalog.matches.Count;
            float limit=Time.realtimeSinceStartup+6;
            bool ready;
            do
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ready=true;
                foreach(var id in shopDraft)if(media.VisibleIcon(id)==null)ready=false;
                foreach(var group in shopGroups)for(int i=0;i<Math.Min(40,group.Count);i++)
                    if(media.VisibleIcon(group[i].entry.id)==null)ready=false;
                for(int i=0;i<Math.Min(20,count);i++)
                    if(media.VisibleIcon(shopCatalog.matches[i].entry.id)==null)ready=false;
            }while(!ready && Time.realtimeSinceStartup<limit);
            if(!ready || count<20){FailSmoke("PC shop missing icons or inventory");yield break;}
            if(recipePage==null){FailSmoke("missing recipe panel");yield break;}
            recipePage.Show(shopCatalog.Recipes.Find("arena_6333"));
            yield return new WaitForSecondsRealtime(.7f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-prts-shop");
            var colors=new System.Collections.Generic.HashSet<Color>();
            int[] limits={0,500,501,999,1000,1999,2000,2999,3000,3500};
            for(int i=0;i<limits.Length;i++)
                LobbyCheck(QualityIndex(limits[i])==i/2,"quality boundary "+limits[i]);
            int[] totals=new int[5];
            foreach(var offer in shopCatalog.matches)
            {
                var recipe=shopCatalog.Recipes.Find(offer.entry.id);
                LobbyCheck(recipe!=null && recipe.cost==offer.entry.cost,"catalog price "+offer.entry.id);
                colors.Add(EquipmentQualityColor(recipe.cost));
                totals[QualityIndex(recipe.cost)]++;
            }
            LobbyCheck(colors.Count==5,"missing quality color");
            for(int k=0;k<totals.Length;k++)
            {
                var group=shopGroups[k];
                LobbyCheck(group.Count==totals[k],"quality group count");
                for(int i=0;i<group.Count;i++)
                {
                    LobbyCheck(QualityIndex(group[i].entry.cost)==k,"quality group membership");
                    if(i>0)LobbyCheck(group[i-1].entry.cost>=group[i].entry.cost,"original price order");
                }
            }
            Debug.Log($"SHOP_QUALITY_PASS items={count} colors={colors.Count} counts="+string.Join(",",totals));
            var blue=ShopPortrait("A");
            var red=ShopPortrait("E");
            LobbyCheck(blue!=null && blue.name=="ShopMechanist" && red!=null && red.name=="ShopMerchant"
                && ShopPortrait("A")==blue,"shop portraits by team");
            foreach(var pool in new[]{MerchantLines,MechanistLines})
            {
                var deck=new MerchantDeck(pool);
                var seen=new System.Collections.Generic.HashSet<string>();
                string previous=null;
                for(int round=0;round<3;round++)
                {
                    seen.Clear();
                    for(int i=0;i<pool.Length;i++)
                    {
                        string line=deck.Next();
                        LobbyCheck(!string.IsNullOrEmpty(line) && seen.Add(line) && line!=previous,"merchant line repeated");
                        previous=line;
                    }
                }
            }
            var pane=BattlePanelBounds(Screen.width/InterfaceScale,Screen.height/InterfaceScale);
            float merchantX=Mathf.Max(6,(pane.width-1160)/2)+52;
            var selection=recipePage.current;
            yield return LobbyTap(pane.width*.4f,135);
            LobbyCheck(foldedQuality[4],"fold gold");
            yield return LobbyTap(pane.width*.4f,135);
            LobbyCheck(!foldedQuality[4],"expand gold");
            shopCategory=3;
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-quality-groups");
            shopCategory=0;
            yield return null;
            recipePage.Show(selection);
            float panelWidth=Mathf.Min(1160,pane.width-12);
            float side=Mathf.Min(panelWidth*.46f,Mathf.Clamp(panelWidth*.365f,292,425));
            float filterX=(pane.width+panelWidth)/2-side-44;
            yield return LobbyTap(filterX,60);
            LobbyCheck(showShopFilters,"expand shop filters");
            yield return LobbyTap(filterX,60);
            LobbyCheck(!showShopFilters,"collapse shop filters");
            yield return LobbyTap(merchantX,145);
            string firstLine=merchantLine;
            LobbyCheck(firstLine!=null && recipePage.current==selection,"portrait tap");
            yield return LobbyTap(merchantX,pane.height-102);
            LobbyCheck(merchantLine!=null && merchantLine!=firstLine && recipePage.current==selection,"dialogue tap");
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-merchant");
            Debug.Log($"MERCHANT_PASS red={MerchantLines.Length} blue={MechanistLines.Length} rounds=3 portrait and dialogue");
            touchLayoutSmoke=true;
            yield return new WaitForSecondsRealtime(.3f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-touch-shop");
            shopCategory=5;
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-touch-groups");
            shopCategory=0;
            touchLayoutSmoke=false;
            detailsOnly=true;
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-details");
            detailsOnly=false;
            recipePage.Show(shopCatalog.Recipes.Find("arena_1036"));
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            SaveFrontFrame(folder,"80-upgrades");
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
            recipePage.Show(shopCatalog.Recipes.Find("arena_6333"));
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
