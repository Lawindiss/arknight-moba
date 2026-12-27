using System;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class RosterBrowserSmoke
{
    [Serializable] sealed class Roster { public ContentEntry[] heroes; }
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("Roster search: "+message);
    }

    public static void Run()
    {
        var owner=new GameObject("Roster search test");
        owner.SetActive(false);
        try
        {
            var client=owner.AddComponent<LanClient>();
            var type=typeof(LanClient);
            object Get(string key)=>type.GetField(key,Private).GetValue(client);
            void Set(string key,object value)=>type.GetField(key,Private).SetValue(client,value);
            var heroes=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("FrontEnd/Roster").text).heroes;
            var filter=(Action<ContentEntry[]>)Delegate.CreateDelegate(typeof(Action<ContentEntry[]>),client,type.GetMethod("FilterRoster",Private));
            var results=(List<ContentEntry>)Get("rosterMatches");
            var tabs=(string[])type.GetField("RosterRoles",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            void Find(string role,string query)
            {
                Set("rosterRole",Array.IndexOf(tabs,role));
                Set("rosterQuery",query);
                filter(heroes);
            }

            var chen=Array.Find(heroes,entry=>entry.id=="chen");
            chen.name="陈";
            Array.Find(heroes,entry=>entry.id=="theresis").unavailable=true;
            Find("全部","");
            Check(results.Count==heroes.Length && results[0]==heroes[0],"catalog order");
            Set("selectScroll",new Vector2(0,48));
            filter(heroes);
            Check(((Vector2)Get("selectScroll")).y==48,"stable results changed scrolling");
            Find("近卫"," 陈 ");
            Check(results.Count==1 && results[0]==chen && (Vector2)Get("selectScroll")==Vector2.zero,"new filter");
            Find("术师","");
            Check(results.Exists(h=>h.id=="logos") && results.Exists(h=>h.id=="duke234"),"casters");
            Find("医疗","");
            Check(results.Exists(h=>h.id=="kaltsit") && results.Exists(h=>h.id=="mon3tr"),"medics");
            Find("特种","");
            Check(results.Exists(h=>h.id=="crownslayer") && results.Exists(h=>h.id=="wang"),"specialists");
            Find("术师","陈");
            Check(results.Count==0,"combined filter");
            Find("近卫","TheReSis");
            Check(results.Count==1 && results[0].unavailable,"locked result");
            var groups=new HashSet<ContentEntry>();
            for(int i=1;i<tabs.Length;i++)
            {
                Find(tabs[i],"");
                Check(results.Count>0,"empty category "+tabs[i]);
                foreach(var entry in results)Check(groups.Add(entry),"duplicate profession "+entry.id);
            }
            Check(heroes.Length==45 && groups.Count==heroes.Length,"uncategorized operator");
            type.GetMethod("ResetRosterBrowser",Private).Invoke(client,null);
            filter(heroes);
            Check(results.Count==heroes.Length,"reset");
            filter(new[]{chen});
            Check(results.Count==1 && results[0]==chen,"catalog replaced");
            Debug.Log($"ROSTER_BROWSER_PASS heroes={heroes.Length} filters={tabs.Length-1} search, scroll, lock, reset");
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }
    }
}
