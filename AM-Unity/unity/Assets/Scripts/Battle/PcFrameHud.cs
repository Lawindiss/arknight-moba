#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Globalization;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal bool HasPitClockRow => ShowClocks;
        internal Rect FrameReadout;
    }

    public sealed partial class LanClient
    {
        const string FrameHudKey="ash.pc.showFrameTime";
        bool? frameHudPreference;
        bool ShowFrameHud
        {
            get
            {
                if(!frameHudPreference.HasValue)frameHudPreference=PcPreferences64.GetInt(FrameHudKey,1)!=0;
                return frameHudPreference.Value;
            }
        }
        PcFrameWindow frameWindow;
        NumberCaption frameRateCaption;
        int frameTimeTenths=-1;
        string frameTimeCaption;

        struct PcFrameWindow
        {
            double start,last;
            bool initialized,focus;
            int intervals;
            public int fps,tenths;
            public void Observe(double now,bool focused,bool enabled=true)
            {
                if(!enabled){this=default;return;}
                // Count real Update intervals, never GUI passes or simulation ticks.
                if(!initialized || focused!=focus || now<last || now-last>2)
                {
                    this=new PcFrameWindow {initialized=true,focus=focused,start=now,last=now};
                    return;
                }
                if(now==last)return;
                last=now;
                intervals++;
                double span=now-start;
                if(span<.5)return;
                fps=Math.Max(1,(int)Math.Round(intervals/span));
                tenths=(int)Math.Round(10000*span/intervals);
                intervals=0;
                start=now;
            }
        }

        void ToggleFrameHud(bool persist=true)
        {
            frameHudPreference=!ShowFrameHud;
            frameWindow=default;
            if(persist)PcPreferences64.SetInt(FrameHudKey,ShowFrameHud?1:0);
            // Unity persists preferences on quit. Avoid a synchronous disk flush mid-fight.
        }

        static Rect FrameHudBounds(Rect mini,Rect dock,bool clocks)
        {
            var panel=new Rect(mini.x,mini.yMax+(clocks && mini.width>=98?20:3),112,17);
            if(panel.yMax+2>dock.y && panel.xMax>dock.x)
                panel.position=new Vector2(mini.xMax+43,mini.y);
            return panel;
        }

        void DrawFrameHud(Rect mini,Rect dock)
        {
            if(Event.current.type!=EventType.Repaint || TouchInterface || !ShowFrameHud || battlefield==null)return;
            var bar=FrameHudBounds(mini,dock,battlefield.HasPitClockRow);
            int fps=frameWindow.fps;
            if(frameTimeTenths!=frameWindow.tenths)
            {
                frameTimeTenths=frameWindow.tenths;
                frameTimeCaption=frameTimeTenths==0?"— ms":(frameTimeTenths/10.0).ToString("0.0",CultureInfo.InvariantCulture)+" ms";
            }
            Glass(bar,DockInk,3);
            Glass(new Rect(bar.x+54,bar.y+3,1,11),DockEdge,0);
            BattleLabel(new Rect(bar.x,bar.y,54,17),fps==0?"FPS —":frameRateCaption.Get(fps,"FPS "),dockHint,
                fps==0?Color.white:fps>=60?SignalMint:fps>=30?BattleGold:new Color32(255,132,110,255));
            BattleLabel(new Rect(bar.x+55,bar.y,57,17),frameTimeCaption,dockHint,Color.white);
        }

        public static void VerifyPcFrameHud()
        {
            var w=new PcFrameWindow();
            for(int i=0;i<=72;i++)w.Observe(i/144.0,false);
            if(w.fps!=144 || w.tenths!=69)throw new InvalidOperationException("Hidden PC HUD timing");
            w.Observe(.52,true);
            if(w.fps!=0)throw new InvalidOperationException("PC HUD focus transition");
            for(int i=1;i<=30;i++)w.Observe(.52+i/60.0,true);
            if(w.fps!=60 || w.tenths!=167)throw new InvalidOperationException("PC HUD frame timing");
            var disabled=w;
            disabled.Observe(1.08,true,false);
            if(disabled.fps!=0)throw new InvalidOperationException("PC HUD toggle");
            w.Observe(4,true);
            if(w.fps!=0)throw new InvalidOperationException("PC HUD stale interval");
            var mini=new Rect(5,5,112,112);
            var dock=new Rect(20,225,684,124);
            var bar=FrameHudBounds(mini,dock,true);
            if(bar.y<mini.yMax+17 || bar.Overlaps(dock) || bar.Overlaps(EmoteTab(mini)) ||
                bar.Overlaps(EmoteGrid(EmoteTab(mini))) || FrameHudBounds(new Rect(5,5,210,210),dock,true).Overlaps(dock))
                throw new InvalidOperationException("PC HUD overlap");
            Debug.Log("PC_FRAME_HUD_PASS 144/60 focus reset and map clearance");
        }
    }
}
#endif
