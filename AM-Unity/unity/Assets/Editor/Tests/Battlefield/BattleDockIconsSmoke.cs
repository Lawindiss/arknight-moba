using System;
using UnityEngine;

public static class BattleDockIconsSmoke
{
    [Serializable] sealed class HeroIcon { public string id,icon; }
    [Serializable] sealed class Roster { public HeroIcon[] heroes; }

    public static void Run()
    {
        var table = Resources.Load<TextAsset>("FrontEnd/Roster");
        var heroes = JsonUtility.FromJson<Roster>(table.text).heroes;
        if (heroes == null || heroes.Length == 0) throw new InvalidOperationException("Missing roster");
        var portraits=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("BattleMedia").text).heroes;
        void CheckIcon(string path)
        {
            var icon = Resources.Load<Texture2D>(path);
            if (icon == null || icon.width < 16 || icon.height < 16)
                throw new InvalidOperationException("Missing or invalid battle icon " + path);
        }
        foreach (var hero in heroes)
        {
            if(hero.id=="patriot")
            {
                var asset=typeof(AshLan.LanClient).Assembly.GetType("AshLan.NorthAssets",true);
                void Inspect(Texture2D image)
                {
                    if(!image || image.width<16 || image.height<16)throw new InvalidOperationException("Missing Patriot icon");
                }
                Inspect((Texture2D)asset.GetMethod("Pic").Invoke(null,new object[]{"avatar"}));
                var method=asset.GetMethod("Skill",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
                for(int slot=0;slot<3;slot++)
                    foreach(bool destroy in new[]{false,true})
                        Inspect((Texture2D)method.Invoke(null,new object[]{slot,destroy}));
                continue;
            }
            var portrait=Array.Find(portraits,row=>row.id==hero.id);
            if (string.IsNullOrEmpty(portrait?.icon)) throw new InvalidOperationException("Missing portrait for " + hero.id);
            CheckIcon(portrait.icon);
            for (int slot = 0; slot < 3; slot++)
                CheckIcon("SkillIcons/" + hero.id + "_" + slot);
        }
        foreach (string action in new[]{"recall","restore","drone"})
            CheckIcon("SkillIcons/" + action);
        foreach (string summon in new[]{"flash","ignite","heal","ghost","barrier","exhaust","smite"})
            CheckIcon("FrontEnd/" + summon);
        Debug.Log($"BATTLE_DOCK_ICONS_PASS {heroes.Length} portraits, {heroes.Length*3+3} skills, 3 auxiliary, 7 summons");
    }
}
