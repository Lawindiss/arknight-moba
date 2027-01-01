using System;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

// Deterministic regression for identical head anchors, screen edges and narrow displays.
public static class BattlefieldHudSmoke
{
    delegate bool Place(Rect area,Rect wanted,bool named,float scale,List<Rect> occupied,out Rect result);
    delegate bool PlaceHero(Rect area,Rect wanted,float scale,List<Rect> occupied,out Rect result);
    public static void Run()
    {
        var method=typeof(Battlefield).GetMethod("FindPlate",BindingFlags.Static|BindingFlags.NonPublic);
        var place=(Place)Delegate.CreateDelegate(typeof(Place),method);
        var occupied=new List<Rect>();
        foreach(var area in new[]{new Rect(15,100,960,520),new Rect(0,74,340,245)})
        {
            occupied.Clear();
            var desired=new Rect(area.center.x-38,area.yMax-54,76,22);
            for(int i=0;i<10;i++)
            {
                if(!place(area,desired,true,1,occupied,out var result))throw new Exception("Lost a melee operator at index "+i);
                if(i==0 && result!=desired)throw new Exception("Priority operator lost its head anchor");
                Add(area,occupied,result);
            }
            foreach(float edge in new[]{area.xMin,area.xMax})
            {
                var desiredEdge=new Rect(edge-22,area.yMin-6,44,6);
                if(!place(area,desiredEdge,false,1,occupied,out var placed))throw new Exception("Lost edge bar");
                Add(area,occupied,placed);
            }
            if(place(area,new Rect(0,0,area.width+1,8),true,1,occupied,out _))
                throw new Exception("Oversize HUD placed outside screen");
        }
        var heroes=(PlaceHero)Delegate.CreateDelegate(typeof(PlaceHero),typeof(Battlefield).GetMethod(
            "FindHudSpace",BindingFlags.Static|BindingFlags.NonPublic));
        foreach(var area in new[]{new Rect(0,0,852,480),new Rect(15,10,340,245)})
        {
            foreach(var center in new[]{area.center,new Vector2(area.xMin,area.yMin)})
            {
                occupied.Clear();
                var desired=new Rect(center.x-48.5f,center.y-32,97,32);
                for(int i=0;i<10;i++)
                {
                    if(!heroes(area,desired,1,occupied,out var result))
                        throw new Exception("Lost stacked health and energy bars at "+i);
                    Add(area,occupied,result);
                }
            }
        }
        Debug.Log("BATTLEFIELD_HUD_PASS melee=10 viewports=2 edge_bars=4 hero_stacks=4");
    }

    static void Add(Rect area,List<Rect> occupied,Rect r)
    {
        if(r.xMin<area.xMin || r.yMin<area.yMin || r.xMax>area.xMax || r.yMax>area.yMax)
            throw new Exception("HUD escaped viewport");
        foreach(var prior in occupied)if(prior.Overlaps(r))throw new Exception("HUD overlap");
        occupied.Add(r);
    }
}
