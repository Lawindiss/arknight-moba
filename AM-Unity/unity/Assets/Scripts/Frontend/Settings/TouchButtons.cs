using System;
using UnityEngine;

namespace AshLan
{
    // Stable save order: movement, attacks, cancel, skills, summons, utilities.
    // Offsets use the same units as the default arc, relative to each key's
    // own anchor. Moving attack never pulls the other keys along with it.
    [Serializable]
    internal sealed class TouchButtons
    {
        internal const int Count=13,MinSize=75,MaxSize=125;
        [Serializable]
        internal struct Key
        {
            public Vector2 offset;
            public int percent;
            internal int Size=>percent==0?100:Mathf.Clamp(percent,MinSize,MaxSize);
        }

        public Key[] keys=new Key[Count];
        internal TouchButtons Copy()=>new TouchButtons{keys=(Key[])keys.Clone()};

        internal static TouchButtons Parse(string json)
        {
            if(string.IsNullOrEmpty(json))return null;
            try
            {
                var data=JsonUtility.FromJson<TouchButtons>(json);
                if(data?.keys==null || data.keys.Length!=Count)return null;
                foreach(var k in data.keys)
                    if(float.IsNaN(k.offset.sqrMagnitude) || float.IsInfinity(k.offset.sqrMagnitude))return null;
                return data;
            }
            catch(ArgumentException){return null;}
        }

        internal Rect Apply(int id,Rect original,Rect safe,Rect dock,float unit)
        {
            var key=keys[id];
            if(key.offset==Vector2.zero && key.Size==100)return original;
            float size=original.width*key.Size/100f,r=size*.5f;
            float inset=id>=5 && id<=7?Mathf.Max(r,44*unit*key.Size/100f):r;
            var center=original.center+key.offset*unit;
            center.x=Mathf.Clamp(center.x,safe.x+inset,safe.xMax-r);
            float bottom=dock.width>0?Mathf.Min(safe.yMax,dock.y):safe.yMax;
            center.y=Mathf.Clamp(center.y,safe.y+inset,bottom-r);
            return MobileBattleLayout.Centered(center,size);
        }

        static bool Collides(Rect a,Rect b)
        {
            float distance=(a.width+b.width)*.5f+1;
            return (a.center-b.center).sqrMagnitude<distance*distance;
        }

        internal static bool Blocked(MobileBattleLayout layout,int id,Rect toolbar)
        {
            bool Hits(Rect r)
            {
                if(r.Overlaps(toolbar) || r.Overlaps(layout.Mini) || r.Overlaps(layout.Zoom) ||
                   r.Overlaps(layout.Follow) || r.Overlaps(layout.Reinforce) || r.Overlaps(layout.Shop) || r.Overlaps(layout.Attributes) ||
                   r.Overlaps(layout.Menu) || r.Overlaps(layout.Signal) || r.Overlaps(layout.Expand) ||
                   r.Overlaps(layout.Score))return true;
                for(int j=0;j<5;j++)if(Collides(r,layout.Portrait(j)))return true;
                for(int j=0;j<Count;j++)
                {
                    if(j==id)continue;
                    if(Collides(r,layout.Button(j)))return true;
                    if(j>=5 && j<=7 && Collides(r,layout.Learn(j-5)))return true;
                }
                return false;
            }
            return Hits(layout.Button(id)) || (id>=5 && id<=7 && Hits(layout.Learn(id-5)));
        }
    }

    public sealed partial class LanClient
    {
        const string ButtonPrefs="ash.touch.buttons.v1";
        static readonly string[] ButtonTitles={"移动","普攻","补兵","推塔","取消","技能 1","技能 2","技能 3","技能 4","携带 1","携带 2","回城","回复"};
        TouchButtons savedButtons,buttonDraft;
        bool buttonsLoaded;
        int editKey=1,dragKey=-1;
        Vector2 dragOffset;
        TouchButtons.Key previousKey;
        string buttonWarning;
        TouchButtons SavedTouchButtons
        {
            get
            {
                if(!TouchInterface)return null;
                if(!buttonsLoaded)
                {
                    savedButtons=TouchButtons.Parse(PlayerPrefs.GetString(ButtonPrefs,""));
                    buttonsLoaded=true;
                }
                return savedButtons;
            }
        }

        void BeginButtonEdit()
        {
            buttonDraft=SavedTouchButtons?.Copy()??new TouchButtons();
            editKey=1;
        }

        void EndButtonEdit()
        {
            if(dragKey>=0 && Event.current!=null)GUIUtility.hotControl=0;
            buttonDraft=null;
            dragKey=-1;
            buttonWarning=null;
        }

        void DrawButtonEdit(Rect area,Rect safe)
        {
            DeployFill(area,new Color32(5,14,26,224));
            var dock=MobileBattleLayout.BattleAnchor(safe);
            var mini=MiniRect(area);
            var defaults=new MobileBattleLayout(safe,dock,mini,true);
            MobileBattleLayout Preview()=>new MobileBattleLayout(safe,dock,mini,true,buttonDraft);
            var layout=Preview();
            float x=safe.center.x-204,y=safe.y+6;
            var toolbar=new Rect(x-5,y-4,418,100);
            var e=Event.current;
            int handle=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown && e.button==0 && !toolbar.Contains(e.mousePosition))
            {
                for(int i=0;i<TouchButtons.Count;i++)
                {
                    var r=layout.Button(i);
                    if(!MobileBattleLayout.Inside(r,e.mousePosition))continue;
                    GUIUtility.hotControl=handle;
                    editKey=dragKey=i;
                    previousKey=buttonDraft.keys[i];
                    dragOffset=r.center-e.mousePosition;
                    buttonWarning=null;
                    e.Use();
                    break;
                }
            }
            if(dragKey>=0 && GUIUtility.hotControl==handle &&
               (e.type==EventType.MouseDrag || e.type==EventType.MouseUp))
            {
                var origin=defaults.Button(dragKey).center;
                buttonDraft.keys[dragKey].offset=(e.mousePosition+dragOffset-origin)/layout.UnitScale;
                layout=Preview();
                if(e.type==EventType.MouseUp)
                {
                    if(TouchButtons.Blocked(layout,dragKey,toolbar))
                    {
                        buttonDraft.keys[dragKey]=previousKey;
                        buttonWarning="位置重叠，请换个位置";
                    }
                    else buttonDraft.keys[dragKey].offset=(layout.Button(dragKey).center-origin)/layout.UnitScale;
                    dragKey=-1;
                    GUIUtility.hotControl=0;
                }
                e.Use();
            }
            bool invalid=dragKey>=0 && TouchButtons.Blocked(layout,dragKey,toolbar);
            if(e.type==EventType.Repaint)
            {
                void Reserve(Rect r,string label)
                {
                    Glass(r,DockInk,6);
                    SkyText(r,label,11,Muted);
                }
                Reserve(mini,"小地图");
                Reserve(layout.Zoom,"＋");
                Reserve(layout.Follow,"跟随");
                Reserve(layout.Shop,"商店");
                Reserve(layout.Attributes,"属性");
                Reserve(layout.Reinforce,"增援");
                Reserve(layout.Signal,"信号");
                Reserve(layout.Expand,"战绩");
                Reserve(layout.Menu,"菜单");
                for(int i=0;i<5;i++)TouchDisc(layout.Portrait(i),DockEdge);
                for(int i=0;i<TouchButtons.Count;i++)
                {
                    var r=layout.Button(i);
                    bool selected=i==editKey;
                    TouchDisc(r,selected?(invalid?BattleRed:DockMint):DockEdge,selected);
                    SkyText(r,ButtonTitles[i],r.width<48?10:13,selected?DockMint:Ivory);
                    if(i>=5 && i<=7)
                    {
                        var plus=layout.Learn(i-5);
                        TouchDisc(plus,Gilt);
                        SkyText(plus,"+",14,Gilt);
                    }
                }
            }
            DeployFill(toolbar,Card);
            if(DeployButton(new Rect(x,y,78,39),"取消") || e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape)
            {
                if(e.type==EventType.KeyDown)e.Use();
                EndButtonEdit();
                return;
            }
            if(DeployButton(new Rect(x+84,y,112,39),"恢复默认"))
            {
                buttonDraft=new TouchButtons();
                buttonWarning=null;
            }
            if(DeployButton(new Rect(x+202,y,100,39),"重置单键"))
            {
                buttonDraft.keys[editKey]=default;
                buttonWarning=null;
            }
            if(DeployButton(new Rect(x+308,y,100,39),"保存",true))
            {
                var candidate=Preview();
                for(int i=0;i<TouchButtons.Count;i++)
                {
                    if(candidate.Button(i)==defaults.Button(i) || !TouchButtons.Blocked(candidate,i,toolbar))continue;
                    buttonWarning=ButtonTitles[i]+"位置重叠，请调整";
                    editKey=i;
                    return;
                }
                PlayerPrefs.SetString(ButtonPrefs,JsonUtility.ToJson(buttonDraft));
                PlayerPrefs.Save();
                savedButtons=buttonDraft;
                buttonsLoaded=true;
                EndButtonEdit();
                mobileTouches.Reset(true);
                return;
            }
            int size=buttonDraft.keys[editKey].Size;
            SkyText(new Rect(x,y+46,132,40),ButtonTitles[editKey]+"   "+size+"%",14,DockMint);
            int step=0;
            if(DeployButton(new Rect(x+134,y+46,51,40),"－"))step=-5;
            if(DeployButton(new Rect(x+191,y+46,51,40),"＋"))step=5;
            if(step!=0)
            {
                int next=Mathf.Clamp(size+step,TouchButtons.MinSize,TouchButtons.MaxSize);
                buttonDraft.keys[editKey].percent=next;
                buttonWarning=next==size?"大小范围 75% ~ 125%":null;
                if(next>size && TouchButtons.Blocked(Preview(),editKey,toolbar))
                {
                    buttonDraft.keys[editKey].percent=size;
                    buttonWarning="空间不足，请先移开";
                }
            }
            SkyText(new Rect(x+246,y+46,162,40),invalid?"松手将还原":buttonWarning??"拖动按键调整位置",12,invalid?BattleRed:Body);
        }
    }
}
