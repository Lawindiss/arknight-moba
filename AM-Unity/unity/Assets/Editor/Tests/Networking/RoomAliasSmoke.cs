using System;
using System.Reflection;
using AshLan;
using UnityEngine;

// Check payload compatibility without opening sockets or touching saved preferences.
public static class RoomAliasSmoke
{
    static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Room alias: "+detail);
    }

    public static void Run()
    {
        var method=typeof(LanClient).GetMethod("RoomAlias",BindingFlags.NonPublic|BindingFlags.Static);
        string Alias(string text,string fallback)=>(string)method.Invoke(null,new object[]{text,fallback});
        var legacy=JsonUtility.FromJson<RoomMessage>("{\"type\":\"join\",\"team\":\"E\"}");
        Check(Alias(legacy.name,"guest4")=="guest4","legacy guest");
        Check(Alias(null,"Host")=="Host","legacy host");
        var web=new Entry();
        Check(Alias("   ",web.name)=="Unity","legacy web");

        const string name="晨星07";
        web.name=Alias(name,web.name);
        Check(JsonUtility.FromJson<Entry>(JsonUtility.ToJson(web)).name==name,"web entry");
        var join=new RoomMessage{type="join",name=Alias(name,null)};
        var incoming=JsonUtility.FromJson<RoomMessage>(JsonUtility.ToJson(join));
        var seat=new Seat{id="guest4",name=Alias(incoming.name,"guest4")};
        var lobby=new RoomMessage{type="lobby",seats=new[]{seat}};
        var display=JsonUtility.FromJson<RoomMessage>(JsonUtility.ToJson(lobby)).seats[0];
        Check(display.name==name && display.id=="guest4","display name replaced seat ID");

        var dirty=Alias(" A<\r\nB>\t"+new string('C',28),"guest4");
        Check(dirty.Length<=16 && dirty.IndexOfAny(new[]{'<','>','\r','\n','\t'})<0,"unsafe guest label");
        Debug.Log("ROOM_ALIAS_PASS legacy, web, join, lobby, length and control characters");
    }
}
