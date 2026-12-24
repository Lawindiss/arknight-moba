using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        [Serializable] class MapHandle {public float x,z;public int i,j;public string label;}
        [Serializable] class MapHandleList {public MapHandle[] rows;}
        [Serializable] class MoveHandle {public string category;public int i,j;public float x,z;}
        static readonly string[] Layers={"lanes","walls23","brushes","camps","objectives","crabs","towersA","towersE","fountains28","river23"};
        string rawMap,layer="lanes",layerJson,undoMap;
        Vector2 layerScroll;
        MapData editMap;
        MapHandle[] handles;
        MapHandle grabbed;
        static string MapFolder => Path.Combine(Application.persistentDataPath,"maps");

        void LoadCustomMaps()
        {
            if(!Directory.Exists(MapFolder))return;
            foreach(var file in Directory.GetFiles(MapFolder,"*.json"))
            {
                try{localMatch.RegisterMap(File.ReadAllText(file));}
                catch(Exception e){Debug.LogWarning(Path.GetFileName(file)+": "+e.Message);}
            }
        }
        void OpenWorkshop()
        {
            undoMap=layerJson=null;rawMap=localMatch.EditMap(options.map);
            RefreshGeometry();
        }
        void RefreshGeometry()
        {
            editMap=JsonUtility.FromJson<MapData>(rawMap);
            arena.Configure(editMap);
            handles=JsonUtility.FromJson<MapHandleList>(localMatch.MapHandles(layer)).rows;
        }
        void DrawWorkshop(float width,float height)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("地图工作室 · 选择图层，拖动点位后保存副本");
            if(GUILayout.Button(layerJson==null?"编辑图层数据":"取消编辑",GUILayout.Width(110)))
                layerJson=layerJson==null?localMatch.ReadLayer(layer):null;
            if(undoMap!=null && GUILayout.Button("撤销",GUILayout.Width(55)))
            {rawMap=localMatch.RestoreMap(undoMap);undoMap=layerJson=null;RefreshGeometry();}
            if(GUILayout.Button("保存",GUILayout.Width(65)))
            {
                try{
                    var entry=localMatch.RegisterMap(rawMap);
                    Directory.CreateDirectory(MapFolder);
                    var target=Path.Combine(MapFolder,entry.id+".json");
                    string stage=target+".tmp";File.WriteAllText(stage,rawMap);
                    if(File.Exists(target))File.Replace(stage,target,null);else File.Move(stage,target);
                    options.map=entry.id;notice="已保存 "+entry.name;
                }catch(Exception saveError){notice=saveError.Message;}
            }
            if(GUILayout.Button("返回",GUILayout.Width(65))){rawMap=null;grabbed=null;arena.Clear();}
            GUILayout.EndHorizontal();
            if(rawMap==null)return;
            GUILayout.BeginHorizontal();
            foreach(string entry in Layers)
                if(GUILayout.Toggle(layer==entry,entry,"Button") && layer!=entry){
                    layer=entry;if(layerJson!=null)layerJson=localMatch.ReadLayer(layer);handles=JsonUtility.FromJson<MapHandleList>(localMatch.MapHandles(layer)).rows;
                }
            GUILayout.EndHorizontal();
            if(layerJson!=null)
            {
                GUILayout.Label("可在当前图层的 JSON 数组中新增、修改或删除对象。应用后使用原地图校验器检查。");
                layerScroll=GUILayout.BeginScrollView(layerScroll,GUILayout.Height(height-142));
                layerJson=GUILayout.TextArea(layerJson);
                GUILayout.EndScrollView();
                if(GUILayout.Button("应用图层修改"))
                {
                    try{var next=localMatch.ReplaceLayer(layer,layerJson);undoMap=rawMap;rawMap=next;layerJson=null;RefreshGeometry();}
                    catch(Exception ex){notice=ex.Message;}
                }
                return;
            }
            float hx=editMap.halfX,hz=editMap.halfZ;
            float scale=Mathf.Min(width/(2*hx),(height-110)/(2*hz));
            var center=new Vector2(width/2,75+(height-110)/2);
            var area=new Rect(center.x-hx*scale,center.y-hz*scale,2*hx*scale,2*hz*scale);
            GUI.DrawTexture(area,arena.Texture);
            var e=Event.current; MapHandle near=null;float distance=10;
            foreach(var p in handles)
            {
                var pt=new Vector2(center.x+p.x*scale,center.y-p.z*scale);
                GUI.color=p==grabbed?Color.yellow:Color.cyan;
                GUI.DrawTexture(new Rect(pt.x-3,pt.y-3,6,6),Texture2D.whiteTexture);
                float d=Vector2.Distance(e.mousePosition,pt);
                if(d<distance){near=p;distance=d;}
            }
            GUI.color=Color.white;
            if(e.type==EventType.MouseDown && area.Contains(e.mousePosition)){grabbed=near;e.Use();}
            if(e.type==EventType.MouseUp && grabbed!=null)
            {
                try{
                    var move=new MoveHandle{category=layer,i=grabbed.i,j=grabbed.j,
                        x=Mathf.Clamp((e.mousePosition.x-center.x)/scale,-hx+.2f,hx-.2f),
                        z=Mathf.Clamp((center.y-e.mousePosition.y)/scale,-hz+.2f,hz-.2f)};
                    var next=localMatch.MoveHandle(JsonUtility.ToJson(move));undoMap=rawMap;rawMap=next;RefreshGeometry();
                }catch(Exception ex){notice=ex.Message;}
                grabbed=null;e.Use();
            }
        }
    }
}
