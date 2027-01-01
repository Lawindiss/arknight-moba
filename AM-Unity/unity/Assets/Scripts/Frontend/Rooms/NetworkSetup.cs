using System;
using System.Collections;
using System.Text;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        string lanAddress="";
        bool creatingWeb;

        static string CleanRoomCode(string raw)
        {
            if(string.IsNullOrEmpty(raw))return "";
            var text=new StringBuilder();
            foreach(char c in raw??"")
            {
                if(char.IsWhiteSpace(c) || c=='-' || c=='－')continue;
                text.Append(c>='０' && c<='９'?(char)(c-'０'+'0'):c);
            }
            return text.ToString();
        }

        static bool WebEndpoint(string raw,out string normalized)
        {
            normalized=null;
            string address=(raw??"").Trim();
            if(address.Length==0)return false;
            if(!address.Contains("://"))address="http://"+address;
            if(!Uri.TryCreate(address,UriKind.Absolute,out var uri) ||
               (uri.Scheme!="http" && uri.Scheme!="https") || !string.IsNullOrEmpty(uri.UserInfo))return false;
            normalized=uri.GetLeftPart(UriPartial.Authority);
            return true;
        }

        static bool WebRoomCode(string value)
        {
            if(value==null || value.Length!=6 || value[0]=='0')return false;
            foreach(char c in value)if(c<'0' || c>'9')return false;
            return true;
        }

        // The web lobby copies two lines: address/?lan=1 and 房间号：123456.
        // Both are visible before joining. An invitation never initiates a request.
        static bool WebInvitation(string raw,out string origin,out string digits)
        {
            origin=digits=null;
            if(string.IsNullOrEmpty(raw) || raw.Length>512)return false;
            int cut=raw.IndexOf("房间号",StringComparison.Ordinal);
            if(cut<1)return false;
            string address=raw.Substring(0,cut).Trim();
            string number=CleanRoomCode(raw.Substring(cut+3).Trim().TrimStart(':','：'));
            if(!WebRoomCode(number) || !address.Contains("://") || !WebEndpoint(address,out origin))return false;
            digits=number;
            return true;
        }

        // Classify a paste without making a request or changing the current room.
        static int InvitationTab(string raw,out string entry,out string origin)
        {
            entry=origin=null;
            if(string.IsNullOrWhiteSpace(raw) || raw.Length>512)return -1;
            if(WebInvitation(raw,out origin,out entry))return 2;
            string value=raw.Trim();
            if(value.StartsWith("房间号",StringComparison.Ordinal))
                value=value.Substring(3).Trim().TrimStart(':','：');
            string digits=CleanRoomCode(value);
            if(RoomTunnel.Valid(digits)){entry=digits;return 0;}
            if(WebRoomCode(digits)){entry=digits;return 2;}
            if(NativeRoom.TryLanAddress(value,NativeRoom.Port,out var address,out int port) &&
                (System.Net.IPAddress.TryParse(address,out _) || value.Contains(":")))
            {entry=NativeRoom.LanEndpoint(address,port);return 1;}
            return -1;
        }

        string WebInviteText()
        {
            if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var serverUri) || room==null)return null;
            string origin=endpoint;
            if(serverUri.IsLoopback)
            {
                localAddresses??=LanAddresses();
                if(localAddresses.Length==0)return null;
                origin=new UriBuilder(serverUri){Host=localAddresses[0]}.Uri.GetLeftPart(UriPartial.Authority);
            }
            return origin+"/?lan=1\n房间号："+room.code;
        }

        static bool LanHost(string raw,out string address)
        {
            bool valid=NativeRoom.TryLanAddress(raw,NativeRoom.Port,out var host,out var port);
            address=valid?NativeRoom.LanEndpoint(host,port):"";
            return valid;
        }

        static string RoomCodeHint(string value,bool web)
        {
            if(!string.IsNullOrEmpty(value))
            {
                if(value[0]=='0')return "房间号首位不能为 0";
                foreach(char c in value)
                    if(c<'0' || c>'9')return "房间号只能填写数字";
            }
            if(web)return "请输入 6 位数字";
            if(!string.IsNullOrEmpty(value) && value[0]=='8')
                return value.Length==RoomTunnel.PersonalDigits?"节点或端口无效，请重新复制":"个人房号须为 14 位";
            return "请输入 8 位数字";
        }

        string JoinHint()
        {
            if(internetSetup)
            {
                string digits=CleanRoomCode(invite);
                if(!RoomTunnel.Valid(digits))return RoomCodeHint(digits,false);
                return digits[0]=='9' && !RoomTunnel.HasRelay?RoomTunnel.MissingRelay:null;
            }
            if(webSetup)
            {
                if(!WebEndpoint(server,out _))return "请填写服务器地址";
                string digits=CleanRoomCode(code);
                if(!WebRoomCode(digits))return RoomCodeHint(digits,true);
                return null;
            }
            return LanHost(lanAddress,out _)?null:"请填写房主 IP 或主机名";
        }

        void ConnectRoom(bool create)
        {
            if(busy || frontTransition || nativeRoom!=null || room!=null)return;
            if(!create && JoinHint() is string error){notice=error;return;}
            GUI.FocusControl(null);
            notice="";
            if(webSetup)
            {
                if(!WebEndpoint(server,out string url)){notice="请填写有效的服务器地址";return;}
                server=url;
                if(!create)code=CleanRoomCode(code);
                creatingWeb=create;
                options.scrim=null;
                StartCoroutine(Enter(create));
                return;
            }
            if(!create)
            {
                if(!internetSetup)LanHost(lanAddress,out hostAddress);
                OpenRoom(false,internetCode:internetSetup?CleanRoomCode(invite):null);
                return;
            }
            bool fixedRoom=preferDomestic && RoomTunnel.CanHostDomestic;
            var access=internetSetup?RoomTunnel.NewCode(fixedRoom,!fixedRoom && preferDomestic && RoomTunnel.PersonalInstalled):null;
            frontTransition=true;
            loadStage="正在创建房间";
            loadFraction=.15f;
            deployment=StartCoroutine(RunDeployment(PrepareHost(access)));
        }

        IEnumerator PrepareHost(string access)
        {
            if(localMatch==null)
            {
                localMatch=new EmbeddedMatch(true,true,matchSettings);
                while(!localMatch.Ready.IsCompleted)yield return null;
                localMatch.Ready.GetAwaiter().GetResult();
                ConfigureCatalog();
            }
            loadFraction=.8f;
            yield return null;
            OpenRoom(true,internetCode:access);
        }

        void SetConnectionTab(int index)
        {
            internetSetup=index==0;
            lanSetup=index==1;
            webSetup=index==2;
            if(webSetup && hallDialog!=HallDialog.Network)
            {
                options.scrim=null;
                if(options.map.StartsWith("custom-",StringComparison.Ordinal))options.map="sanctuary-forest-185";
            }
            GUI.FocusControl(null);
            notice="";
        }

        string PastedField(Rect r,string value,string name,string placeholder)
        {
            bool terminal=hallDialog==HallDialog.Network;
            var input=new Rect(r.x,r.y,r.width-(terminal?100:62),r.height);
            var e=Event.current;
            bool paste=GUI.enabled && e.type==EventType.KeyDown && e.keyCode==KeyCode.V &&
                (e.control || e.command) && GUI.GetNameOfFocusedControl()==name;
            if(paste)e.Use();
            string next=terminal?HallTextField(input,value,name):DeckInput(input,value,256,name);
            bool clicked=terminal?HallChip(new Rect(input.xMax+8,r.y,92,r.height),"粘贴"):
                DeployButton(new Rect(input.xMax+5,r.y,57,r.height),"粘贴");
            if(clicked || paste)
            {
                next=(GUIUtility.systemCopyBuffer??"").Trim();
                if(next.Length>512){notice="邀请信息太长，请检查粘贴内容";return value;}
                GUI.FocusControl(null);
                paste=true;
            }
            // Mobile keyboards can insert an entire invitation without a KeyDown.
            if(paste || next!=value && (next.Length-value.Length>1 || next.Contains("房间号")))
            {
                int tab=InvitationTab(next,out var entry,out var origin);
                if(tab>=0 && (name!="room-server" || origin!=null))
                {
                    SetConnectionTab(tab);
                    if(tab==2)
                    {
                        if(origin!=null)server=origin;
                        code=entry;
                        return name=="room-server"?server:name=="room-code"?entry:value;
                    }
                    if(tab==0)invite=entry;else lanAddress=entry;
                    return name==(tab==0?"internet-code":"room-host")?entry:value;
                }
            }
            value=next;
            if(value.Length==0 && GUI.GetNameOfFocusedControl()!=name)
            {
                if(terminal)SkyText(InsetHorizontal(input,14),placeholder,19,HallGray,LeftText,false);
                else GUI.Label(new Rect(r.x+8,r.y,input.width-15,r.height),placeholder,depFine);
            }
            // Keep rejected input editable. Normalize only for validation and dispatch.
            return value;
        }

        void DrawNetworkSetup(Rect area,Rect footer)
        {
            int index=internetSetup?0:lanSetup?1:2;
            float step=Mathf.Min(138,area.width*.165f);
            Rect Tab(int i)=>new Rect(area.x+step*i,area.y,step-4,33);
            if(DeployButton(Tab(0),"公网房间",selected:index==0))SetConnectionTab(0);
            if(DeployButton(Tab(1),"局域网",selected:index==1))SetConnectionTab(1);
            if(DeployButton(Tab(2),"网页互通",selected:index==2))SetConnectionTab(2);
            var right=new Rect(area.x+step*3+10,area.y,area.width-step*3-10,33);
            if(webSetup)
            {
                SkyText(new Rect(right.x,right.y,75,33),"服务器地址",13,HallInk,LeftText);
                server=PastedField(new Rect(right.x+79,right.y,right.width-79,33),server,"room-server","IP 或域名与端口");
            }
            else SkyText(right,internetSetup?"粘贴房号、IP 或网页邀请，自动识别连接方式。":"双方连接同一局域网，加入时填写房主 IP。",12,HallGray,LeftText,false);
            float join=Mathf.Clamp(area.width*.418f,293,515);
            var left=new Rect(area.x,area.y+42,join,area.height-42);
            var host=new Rect(left.xMax+10,left.y,area.width-join-10,left.height);
            bool canJoin=DrawJoinPanel(left);
            DrawCreatePanel(host,canJoin);

            if(webSetup && busy && !JoinedRoom)
            {
                bool enabled=GUI.enabled;
                GUI.enabled=true;
                GUI.Label(new Rect(footer.x,footer.y,footer.width-172,39),
                    checkingWeb?"正在检查服务器版本…":creatingWeb?"正在创建网页房间…":"正在加入网页房间…",depWhite);
                if(DeckTab(new Rect(footer.xMax-154,footer.y,154,39),"取消连接",true) || MenuEscape())
                {
                    if(MenuEscape())Event.current.Use();
                    CancelWebEntry();
                }
                GUI.enabled=enabled;
                return;
            }
            var me=RosterHero(options.hero);
            var icon=media.Icon(options.hero);
            if(icon!=null)GUI.DrawTexture(new Rect(footer.x,footer.y,39,39),icon,ScaleMode.ScaleAndCrop);
            GUI.Label(new Rect(footer.x+48,footer.y,180,21),me?.name+"   /   "+TeamName(options.team),depWhite);
            GUI.Label(new Rect(footer.x+48,footer.y+20,180,18),SpellLabel(options.summons[0])+"   +   "+SpellLabel(options.summons[1]),depTag);
            GUI.Label(new Rect(footer.x+232,footer.y,footer.width-418,39),"优先保留出战干员，进房后仍可调整阵营与技能。",depTag);
            var edit=new Rect(footer.xMax-168,footer.y,168,39);
            if(DeployButton(edit,"调整出战配置"))BeginSeatEdit();
        }

        GUIStyle joinDescription;
        GUIStyle JoinDescription=>joinDescription??=DeployStyle(13,HallGray);

        bool DrawJoinPanel(Rect area)
        {
            float x=area.x+15,y=area.y+44,w=area.width-30;
            HallPanel(area);
            string field=internetSetup?"internet-code":webSetup?"room-code":"room-host";
            bool submit=GUI.enabled && GUI.GetNameOfFocusedControl()==field && Event.current.type==EventType.KeyDown &&
                (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter);
            if(submit)Event.current.Use();
            SkyText(new Rect(x,y,w,25),internetSetup?"公网房间号":webSetup?"6 位网页房间号":"房主地址",14,HallInk,LeftText);
            var input=new Rect(x,y+29,w,38);
            if(internetSetup)invite=PastedField(input,invite,field,"粘贴房号（8 或 14 位）");
            else if(webSetup)code=PastedField(input,code,field,"输入或粘贴 6 位数字");
            else lanAddress=PastedField(input,lanAddress,field,"IP、主机名或 IP:端口");
            string hint=JoinHint();
            // Show recognition beside the form. Android's system input panel
            // can cover a notice near the bottom, and edits can invalidate it.
            string digits=internetSetup?CleanRoomCode(invite):"";
            string review=hint!=null?"":webSetup?"请核对服务器地址":internetSetup?(digits[0]=='9'?"国内中继":digits[0]=='8'?"个人国内中继":"普通中继"):"请核对房主地址";
            OptionHeading(new Rect(area.x,area.y,area.width,34),"加入房间",review);
            string current=internetSetup?invite:webSetup?code:lanAddress;
            if(current.Length!=0)
            {
                if(hint!=null)
                    SkyText(new Rect(x+108,y,w-108,25),hint,11,BattleRed,RightText,false);
                else DrawMark(SkySquare(new Vector2(x+w-10,y+13),16),Mark.Check,ReadyGreen);
            }
            var primary=new Rect(x,y+79,w,40);
            var wasEnabled=GUI.enabled;
            GUI.enabled=wasEnabled && hint==null;
            bool join=HallButton(primary,busy && !creatingWeb?"正在加入…":"加入房间",hint==null?HallOrange:HallLine,hint==null?Color.white:HallGray,16);
            GUI.enabled=wasEnabled;
            if(join || submit)ConnectRoom(false);
            float info=y+134;
            DeployFill(new Rect(x,info,w,1),HallLine);
            if(internetSetup)
            {
                var direct=new Rect(x,info+4,w,37);
                if(HallHit(direct))tryDirect=!tryDirect;
                SkyText(direct,"尝试 UDP 直连",14,HallInk,LeftText);
                DrawSwitch(new Rect(direct.xMax-62,direct.y+5,62,26),tryDirect);
                GUI.Label(new Rect(x,info+43,w,area.yMax-info-48),
                    "双方开启后才会尝试直连，并向房友和中继分享公网 IP。仅将房间号发给可信的好友。",JoinDescription);
            }
            else
            {
                string help=webSetup?"可粘贴网页房间的完整邀请，自动填写服务器和房间号。也可分别输入两项。":
                    "请粘贴房主复制的完整地址。默认端口为 "+NativeRoom.Port+"，若地址带端口，请一并保留。";
                GUI.Label(new Rect(x,info+7,w,area.yMax-info-17),help,JoinDescription);
            }
            return hint==null;
        }

        void DrawCreatePanel(Rect area,bool canJoin)
        {
            HallPanel(area,true);
            OptionHeading(new Rect(area.x,area.y,area.width,34),"创建房间","");
            float x=area.x+14,w=area.width-28,y=area.y+42;
            GUI.Label(new Rect(x,y,w,21),"作战区域",depFine);
            var catalog=frontCatalog;
            int n=Mathf.Min(3,catalog.maps.Length);
            float step=(w+5)/n;
            bool custom=options.map.StartsWith("custom-",StringComparison.Ordinal);
            for(int i=0;i<n;i++)
            {
                string key=custom && i==n-1?options.map:catalog.maps[i].id;
                var r=new Rect(x+i*step,y+24,step-5,33);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    options.map=key;
                    if(key=="prts-duel149h")options.scrim=null;
                }
                if(Event.current.type==EventType.Repaint)
                    DrawMapChoice(r,key,key=="prts-duel149h"?1:5);
            }
            y+=66;
            GUI.Label(new Rect(x,y,65,31),"房主阵营",depFine);
            if(FixedLineup)
            {
                if(DeployButton(new Rect(x+73,y,w-73,31),TeamName(options.team)+"  /  "+RosterHero(options.hero)?.name+"     更换席位"))
                    BeginSeatEdit();
            }
            else DrawTeamSwitch(new Rect(x+73,y,w-73,31));
            y+=39;
            GUI.Label(new Rect(x,y,65,31),"选人规则",depFine);
            float mode=(w-68)/(webSetup?2:3);
            Rect Rule(int i)=>new Rect(x+73+mode*i,y,mode-5,31);
            if(DeployButton(Rule(0),"自由选人",selected:!options.draft && !FixedLineup))
            {options.scrim=null;SelectMode(0);}
            if(DeployButton(Rule(1),"禁选 BP",selected:options.draft))SelectMode(1);
            if(!webSetup && DeployButton(Rule(2),"固定 5v5",selected:FixedLineup) && !FixedLineup)SwitchLineup();
            y+=38;
            bool fixedRoom=internetSetup && RoomTunnel.CanHostDomestic;
            bool personal=internetSetup && !fixedRoom && RoomTunnel.PersonalInstalled;
            bool domestic=fixedRoom || personal;
            if(webSetup)
            {
                if(RuleSwitch(new Rect(x,y,w,34),"AI 补齐空位",webAI))webAI=!webAI;
            }
            else
            {
                float half=(w-14)*.5f;
                if(RuleSwitch(new Rect(x,y,domestic?half:w,34),"录制对局",options.record))ToggleRecording();
                if(domestic && RuleSwitch(new Rect(x+half+14,y,half,34),personal?"个人中继 · 樱花":"国内中继 · 免费额度",preferDomestic))
                    preferDomestic=!preferDomestic;
            }
            var create=new Rect(x,area.yMax-52,w,39);
            string hint=webSetup && !webAI?"双方至少各 1 人才能开始":FixedLineup?"固定阵容的空位由 AI 补齐":"空位自动补齐 AI";
            bool five=internetSetup && Array.Find(catalog.maps,m=>m.id==options.map)?.teamSize==5;
            bool tenSeats=five && domestic && preferDomestic;
            if(personal && preferDomestic)hint="14 位房号，使用本人樱花流量，缺少隧道时新建 1 条免费隧道";
            else if(tenSeats)hint="含房主共 10 人，队员使用同版客户端加入";
            else if(five)
                hint="普通中继人数有限，建房后查看真人上限";
            GUI.Label(new Rect(x,y+34,w,Mathf.Max(17,create.y-y-36)),hint,depFine);
            // A valid invitation moves the primary emphasis to "Join" without
            // changing either target, focus or the existing submit behaviour.
            if(HallButton(create,busy && creatingWeb?"正在创建…":tenSeats?"创建 10 人国内房间":
                internetSetup && domestic && preferDomestic?"创建国内房间":"创建房间",canJoin?HallBlue:HallOrange,Color.white,16))ConnectRoom(true);
        }
    }
}
