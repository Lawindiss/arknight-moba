using System;
using System.Collections.Generic;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class BattleHudEquivalenceSmoke
{
    delegate bool Place(Rect area,Rect wanted,bool named,float scale,List<Rect> occupied,out Rect result);

    public static void Run()
    {
        var method=typeof(Battlefield).GetMethod("FindPlate",BindingFlags.Static|BindingFlags.NonPublic);
        var place=(Place)Delegate.CreateDelegate(typeof(Place),method);
        int cases=Compare(place);
        Debug.Log("BATTLE_HUD_EQUIVALENCE_PASS placements="+cases);
    }

    static int Compare(Place place)
    {
        var random=new System.Random(6811);
        var occupied=new List<Rect>(96);
        int cases=0;
        foreach(float scale in new[]{.9f,1f,1.07f,1.2f})
        foreach(var area in new[]{new Rect(0,0,45,30),new Rect(62,90,339,180),new Rect(8,32,1280,720)})
        for(int scene=0;scene<40;scene++)
        {
            occupied.Clear();
            for(int i=0;i<80;i++)
            {
                bool named=random.Next(2)==0;
                float w=(named?75:21)*scale, h=(named?22:5)*scale;
                int cluster=scene%5;
                float x=cluster==0?area.xMin:cluster==1?area.xMax:cluster==2?area.center.x:area.xMin+(float)random.NextDouble()*area.width;
                float y=cluster==0?area.yMin:cluster==1?area.yMax:cluster==2?area.center.y:area.yMin+(float)random.NextDouble()*area.height;
                var desired=new Rect(x-w*.5f+random.Next(-15,16),y-h+random.Next(-12,13),w,h);
                bool expected=Reference(area,desired,named,scale,occupied,out var oldRect);
                bool actual=place(area,desired,named,scale,occupied,out var newRect);
                if(expected!=actual || !oldRect.Equals(newRect))throw new Exception("Plate position changed at "+cases);
                if(actual)occupied.Add(newRect);
                cases++;
            }
        }
        return cases;
    }

    static bool Reference(Rect area,Rect desired,bool named,float scale,List<Rect> occupied,out Rect placed)
    {
        placed=default;
        if(desired.width>area.width || desired.height>area.height)return false;
        for(int tier=0;tier<(named?4:2);tier++)
        for(int side=0;side<3;side++)
        {
            float dx=side==0?0:(side==1?-1:1)*(desired.width+3*scale);
            float x=Mathf.Clamp(desired.x+dx,area.xMin,area.xMax-desired.width);
            float y=Mathf.Clamp(desired.y-tier*(desired.height+3*scale),area.yMin,area.yMax-desired.height);
            var rect=new Rect(x,y,desired.width,desired.height);
            bool free=true;
            foreach(var other in occupied)
            {
                if(rect.xMin<other.xMax+scale && rect.xMax+scale>other.xMin &&
                   rect.yMin<other.yMax+scale && rect.yMax+scale>other.yMin){free=false;break;}
            }
            if(free){placed=rect;return true;}
        }
        return false;
    }
}
