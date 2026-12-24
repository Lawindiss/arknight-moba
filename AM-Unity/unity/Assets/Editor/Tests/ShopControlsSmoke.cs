using System;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class ShopControlsSmoke
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;

    public static void Run()
    {
        var root=new GameObject("Shop controls test");
        root.SetActive(false);
        try
        {
            var client=root.AddComponent<LanClient>();
            var type=typeof(LanClient);
            var keys=type.GetMethod("ReadPanelKeys",Private);
            var focus=type.GetMethod("RememberStoreFocus",Private);
            var reset=type.GetMethod("ResetBattlePanels",Private);
            var toggle=type.GetMethod("SwitchPanel",Private);
            var panel=toggle.GetParameters()[0].ParameterType;
            bool Flag(string field)=>(bool)type.GetField(field,Private).GetValue(client);
            void Key(bool esc=false,bool tab=false,bool shop=false)=>keys.Invoke(client,new object[]{esc,tab,shop});
            void Panel(string target)=>toggle.Invoke(client,new[]{Enum.Parse(panel,target)});
            void Check(bool value,string reason){if(!value)throw new InvalidOperationException(reason);}

            const string textField="ShopSearchControl";
            {
                Key(shop:true);
                var name=type.GetField(textField,BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
                focus.Invoke(client,new[]{name});
                Key(shop:true);
                Key(tab:true);
                Check(Flag("store")&&!Flag("score")&&!Flag("tactics"),"Typing or tabbing closed the shop");
                Key(esc:true);
                Check(!Flag("store")&&!Flag("storeTextFocused"),"Escape left shop keyboard capture active");
            }

            Panel("Tactics");
            Key(shop:true);
            Check(Flag("store")&&!Flag("tactics"),"Store did not replace tactics");
            Key(tab:true);
            Check(Flag("score")&&!Flag("store"),"Scoreboard did not replace store");
            Key(shop:true);
            Check(Flag("store")&&!Flag("score"),"Store did not replace scoreboard");
            type.GetField("query",Private).SetValue(client,"靴");
            var draft=(System.Collections.Generic.List<string>)type.GetField("shopDraft",Private).GetValue(client);
            draft.Add("arena_1001");
            reset.Invoke(client,null);
            Check(!Flag("store") && !Flag("score") && !Flag("tactics") && !Flag("storeTextFocused"),"Panel survived match exit");
            Check(draft.Count==0,"New match inherited old draft");
            Check((string)type.GetField("query",Private).GetValue(client)=="","New match inherited old shop input");
            Key(shop:true);Key(shop:true);
            Check(!Flag("store"),"Unfocused keyboard toggle failed after restart");
            Debug.Log("SHOP_CONTROLS_PASS fields=1 panels=3 escape+restart");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
