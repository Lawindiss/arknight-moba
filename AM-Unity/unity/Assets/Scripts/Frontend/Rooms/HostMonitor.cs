using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        NativeRoom monitoredRoom;
        bool CanMonitor=>nativeRoom?.Host==true;
        bool MonitorOpen=>CanMonitor && monitoredRoom==nativeRoom;
        float monitorRefresh;
        readonly RoomReading[] monitorRows=new RoomReading[RoomTunnel.MaxGuests];
        readonly string[,] monitorCells=new string[RoomTunnel.MaxGuests,8];
        readonly int[] monitorLevel=new int[RoomTunnel.MaxGuests];
        int monitorCount;
        string monitorSummary;
        GUIStyle monitorGood,monitorWarn,monitorBad;

        void ToggleLobbyMonitor()
        {
            monitoredRoom=MonitorOpen?null:nativeRoom;
            monitorRefresh=0;
        }

        // TCP and direct RTT are separate. The same order can travel over
        // both paths, so neither latency is necessarily its delivery time.
        static readonly string[] MonitorHead={"玩家","通道","TCP 往返","UDP 往返","TCP 抖动","更新峰值","FPS","状态"};
        static readonly float[] MonitorCols={0, .205f, .353f, .457f, .56f, .666f, .773f, .848f,1};
        static string MonitorNumber(int n)=>n<0?"—":n.ToString();

        void RefreshMonitor(float now)
        {
            monitorRefresh=now+.35f;
            monitorCount=nativeRoom.ReadMonitor(monitorRows,now);
            int issues=0,online=0;
            for(int i=0;i<monitorCount;i++)
            {
                var r=monitorRows[i];
                if(!r.Offline)online++;
                int level=0;
                string state;
                if(r.Offline){state="已断线";level=3;}
                else if(r.Legacy){state="旧版客机";level=1;}
                else if(r.Stale){state="上报超时";level=3;}
                else if(r.Rtt<0){state="测量中";level=1;}
                else if(r.Gap>=200){state="更新不稳";level=3;}
                else if(r.Fps>=0 && r.Fps<30 && nativeRoom.Playing){state="帧率低";level=2;}
                else if(r.Rtt>=200 && (r.Direct<0 || r.Direct>=200)){state="高延迟";level=3;}
                else if(r.Jitter>=50){state="TCP 波动";level=2;}
                else if(r.Rtt>=200){state="TCP 较慢";level=2;}
                else if(r.Direct>=200){state="UDP 较慢";level=2;}
                else {state="正常";level=0;}
                if(level>=2)issues++;
                monitorLevel[i]=level;
                monitorCells[i,0]=r.Name;
                monitorCells[i,1]=r.Route;
                monitorCells[i,2]=MonitorNumber(r.Rtt);
                monitorCells[i,3]=MonitorNumber(r.Direct);
                monitorCells[i,4]=MonitorNumber(r.Jitter);
                monitorCells[i,5]=MonitorNumber(r.Gap);
                monitorCells[i,6]=MonitorNumber(r.Fps);
                monitorCells[i,7]=state;
            }
            monitorSummary="客机在线  "+online+" / "+monitorCount+"      需关注  "+issues;
        }

        void DrawHostMonitor(Rect safe)
        {
            DeploymentStyles();
            monitorGood??=TerminalText(12,ReadyGreen,true,TextAnchor.MiddleCenter);
            monitorWarn??=TerminalText(12,BattleGold,true,TextAnchor.MiddleCenter);
            monitorBad??=TerminalText(12,BattleRed,true,TextAnchor.MiddleCenter);
            float now=Time.realtimeSinceStartup;
            if(now>=monitorRefresh)RefreshMonitor(now);
            float w=Mathf.Min(safe.width,920),h=Mathf.Min(safe.height,508);
            GUI.BeginGroup(new Rect(safe.center.x-w/2,safe.center.y-h/2,w,h));
            DeployFill(new Rect(0,0,w,h),localView==null?Paper:LayoutCanvas);
            DeployFill(new Rect(0,0,w,51),localView==null?Ink:PanelNavy);
            DeployFill(new Rect(12,12,4,27),Signal);
            GUI.Label(new Rect(24,0,148,51),"房主网络监控",depTitle);
            GUI.Label(new Rect(183,0,w-300,51),monitorSummary,depWhite);
            bool close=DeckTab(new Rect(w-108,8,96,35),TouchInterface?"返回":"返回  Esc");
            float width=w-24;
            Rect Cell(int j,float top,float height)=>new Rect(12+width*MonitorCols[j],top,
                width*(MonitorCols[j+1]-MonitorCols[j]),height);
            if(localView!=null)
            {
                DeployFill(new Rect(12,51,width,32),PanelNavy);
                DeployFill(new Rect(0,h-56,w,56),PanelNavy);
            }
            for(int j=0;j<8;j++)GUI.Label(Cell(j,52,31),MonitorHead[j],depTab);
            float row=(h-145)/9;
            for(int i=0;i<monitorCount;i++)
            {
                var r=monitorRows[i];
                float y=83+row*i;
                int level=monitorLevel[i];
                var emphasis=level==3?monitorBad:level==2?monitorWarn:level==1?depTab:monitorGood;
                DeployFill(new Rect(12,y,width,row-2),level==3?new Color32(75,42,51,255):
                    level==2?WarmSelection:Card);
                DeployFill(new Rect(12,y,4,row-2),TeamColor(r.Team));
                var name=Cell(0,y,row-2);
                name.xMin+=11;
                GUI.Label(name,monitorCells[i,0],depWhiteSmall);
                for(int j=1;j<8;j++)
                {
                    bool bad=j==2 && r.Rtt>=200 || j==3 && r.Direct>=200 || j==4 && r.Jitter>=50 ||
                        j==5 && r.Gap>=200 || j==6 && r.Fps>=0 && r.Fps<30 && nativeRoom.Playing;
                    GUI.Label(Cell(j,y,row-2),monitorCells[i,j],j==7?emphasis:bad?monitorBad:depButton);
                }
            }
            if(monitorCount==0)SkyText(new Rect(12,90,width,h-160),"等待队友加入房间",14,localView==null?Ivory:LayoutInk);
            DeployFill(new Rect(12,h-56,width,1),Muted);
            GUI.Label(new Rect(16,h-54,w-32,24),"时间单位 ms    ·    TCP 抖动为相邻两次往返差值    ·    更新峰值为客机最近一次采样中最长的战场画面更新间隔",depFine);
            GUI.Label(new Rect(16,h-30,w-32,23),"约每秒采样    ·    UDP 往返仅显示公网直连    ·    — 表示暂无数据    ·    蓝红色条对应阵营",depFine);
            GUI.EndGroup();
            if(close)
            {
                if(localView==null)ToggleLobbyMonitor();
                else SwitchPanel(BattlePanel.None);
            }
        }
    }
}
