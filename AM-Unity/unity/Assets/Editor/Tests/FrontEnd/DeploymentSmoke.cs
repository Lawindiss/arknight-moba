using System;
using System.Linq;
using System.Threading;
using AshLan;
using UnityEngine;

public static class DeploymentSmoke
{
    static void Check(bool value,string message)
    {
        if(!value)throw new InvalidOperationException("Deployment: "+message);
    }

    public static void Verify()
    {
        using var game=new EmbeddedMatch();
        VerifyRoster(game);
        VerifyLobby(game.Catalog);
        VerifyTrainingInvite(game.Catalog);
        VerifyDraft(game);
    }

    static void VerifyRoster(EmbeddedMatch game)
    {
        var baseline=game.Catalog.heroes;
        Check(baseline.Length==43 && baseline.Any(h=>h.id=="patriot") && baseline.All(h=>h.id!="weedy" && h.id!="amiya" && h.id!="theresis" && h.id!="duke234"),"default roster");
        var trial=new MatchOptions{hero="theresis",unlocked=true};
        game.Begin(trial);
        Check(Array.Exists(game.Step(1).units,u=>u.id=="local" && u.hero=="theresis"),"unlocked Theresis");
        var training=new MatchOptions{hero="amiya",training=true};
        game.Begin(training);
        Unit Mine(int steps)=>Array.Find(game.Step(steps).units,u=>u.id=="local");
        bool Order(BattleOrder order)=>game.Order(order.CommandJson());
        Check(Mine(1).amiya1512?.form=="caster","caster spawn");
        var change=new BattleOrder{type="amiyaShift1512",form="guard"};
        Check(!Order(change),"locked before ultimate");
        Check(Order(new BattleOrder{type="training176",action="level",value=18}),"level");
        Check(Order(new BattleOrder{type="learn",i=2}) && Order(new BattleOrder{type="learn",i=1}),"learn ultimate and E");
        Check(Order(change),"change to guard");
        var guard=Mine(19);
        Check(guard.amiya1512?.form=="guard" && guard.amiya1512.shiftCd>0,"guard in local snapshot");
        change.form="medic";
        Check(!Order(change),"shared cooldown");
        Check(Order(new BattleOrder{type="skill",i=1,p=new Point{x=guard.x+5,z=guard.z}}),"guard E");
        Mine(335);
        Check(Order(change) && Mine(19).amiya1512?.form=="medic","change to medic");
        var medic=Mine(0);
        var heal=new BattleOrder{type="skill",i=1,p=new Point{x=medic.x,z=medic.z}};
        Check(medic.skillCd[1]>0 && !Order(heal),"E cooldown carried across forms");
        Mine(10);
        Check(Order(heal),"medic E");
        foreach(var hero in new[]{"amiya","weedy"})
        {
            bool rejected=false;
            try{game.Begin(new MatchOptions{hero=hero,unlocked=true});}
            catch(Exception){rejected=true;}
            Check(rejected,"preview not playable in normal matches "+hero);
        }
        foreach(var art in new[]{"amiya","amiyaGuard","amiyaMedic"})
        {
            Check(Resources.Load<GameObject>("Operators/"+art)!=null,"operator "+art);
            for(int i=0;i<3;i++)
            {
                Check(Resources.Load<Texture2D>("SkillIcons/"+art+"_"+i)!=null,"icon "+art);
                foreach(var phase in new[]{"cast","hit"})
                    Check(Resources.Load<Texture2D>("SkillFX/"+art+"_"+i+"_"+phase)!=null,"effect "+art+" "+phase);
            }
            Check(Resources.Load<Texture2D>("SkillFX/"+art+"_0_shift")!=null,"change effect "+art);
        }
        var portraits=baseline.Select(h=>h.id).Concat(new[]{"theresis","duke234","amiya","amiyaGuard","amiyaMedic","weedy"}).ToArray();
        foreach(var h in portraits)Check(LanClient.LoadOperatorPortrait(h)!=null,"portrait "+h);
        Check(Resources.Load<Texture2D>("FrontEnd/WeedyIdle")!=null,"Weedy preview motion");
        Debug.Log($"DEPLOYMENT_ROSTER_PASS {baseline.Length} standard, two trial operators, 3 Amiya forms, Weedy preview, {portraits.Length} portraits");
    }

    static void VerifyTrainingInvite(MatchCatalog catalog)
    {
        MatchOptions Blue()=>new MatchOptions{map="prts-duel149h",team="A",hero="chen"};
        using var first=new NativeRoom(Blue(),catalog,true,"",trainingDuel:true,loopbackOnly:true);
        using var host=new NativeRoom(Blue(),catalog,true,"",trainingDuel:true,loopbackOnly:true);
        string invite=NativeRoom.LanEndpoint("127.0.0.1",host.RoomPort,NativeRoom.DuelPort);
        Check(host.RoomPort!=NativeRoom.DuelPort && first.RoomPort!=host.RoomPort && invite.Contains(":"),
            "training fallback port");
        var red=new MatchOptions{map="prts-duel149h",team="E",hero="eyja"};
        using var guest=new NativeRoom(red,catalog,false,invite,trainingDuel:true,loopbackOnly:true);
        var end=DateTime.UtcNow.AddSeconds(8);
        while(guest.Seats.Length!=2)
        {
            host.Pump();guest.Pump();Thread.Sleep(1);
            Check(DateTime.UtcNow<end,"training invite timeout");
        }
        Check(guest.RoomPort==host.RoomPort && guest.Seats[1].hero=="eyja","training endpoint round trip");
        Debug.Log("TRAINING_PORT_PASS fallback, copied address and guest handshake");
    }

    static void VerifyLobby(MatchCatalog catalog)
    {
        var hostOptions=new MatchOptions{map="sanctuary-forest-185",team="A",hero="chen"};
        // Simulate a second room or a system-reserved default port. The
        // published endpoint must let the guest join without a test port override.
        using var first=new NativeRoom(new MatchOptions{map=hostOptions.map},catalog,true,"",loopbackOnly:true);
        using var host=new NativeRoom(hostOptions,catalog,true,"",loopbackOnly:true);
        Check(host.RoomPort>0 && host.RoomPort!=NativeRoom.Port && host.RoomPort!=first.RoomPort,"fallback port");
        var guestOptions=new MatchOptions{team="A",hero="chen"};
        string endpoint=NativeRoom.LanEndpoint("127.0.0.1",host.RoomPort);
        using var guest=new NativeRoom(guestOptions,catalog,false,endpoint,loopbackOnly:true);
        Check(guest.RoomPort==host.RoomPort,"copied address");
        Debug.Log("LAN_PORT_PASS reserved or in-use default, automatic port, address round trip");
        string failure=null;
        guest.Received=m=>{if(m.type=="error")failure=m.error;};
        void Until(Func<bool> ready,string what)
        {
            var end=DateTime.UtcNow.AddSeconds(8);
            while(!ready())
            {
                host.Pump();guest.Pump();Thread.Sleep(1);
                Check(DateTime.UtcNow<end,"timeout "+what);
            }
        }
        Until(()=>guest.Seats.Length==2,"enter");
        Check(guest.CanEditLobby && guestOptions.team=="E" && !host.CanStart,"assign alternate side");
        guest.Ready();
        Until(()=>host.CanStart,"ready");
        guest.SetReady(false);
        Until(()=>!host.CanStart,"not ready");
        guest.Ready();
        Until(()=>host.CanStart,"ready again");
        host.SetBp(true);
        Until(()=>guest.BpEnabled && !guest.Seats[1].ready && !host.CanStart,"enable BP clears ready");
        guest.Ready();
        Until(()=>host.CanStart,"ready after rule change");
        host.SetBp(false);
        Until(()=>!guest.BpEnabled && !guest.Seats[1].ready && !host.CanStart,"disable BP clears ready");
        guest.Ready();
        Until(()=>host.CanStart,"ready after disabling BP");
        var skills=new[]{"flash","smite"};
        guest.ChangeSeat("A","eyja",skills);
        Until(()=>guestOptions.hero=="eyja" && !host.CanStart,"guest edit clears readiness");
        Check(guestOptions.team=="A" && host.Seats[1].summons[1]=="smite","synced loadout");
        guestOptions.summons[0]="ignite";
        Check(guest.Seats[1].summons[0]=="flash","guest selection is a copy");
        foreach(var forbidden in new[]{"chen","amiya","weedy","theresis","duke234","missing"})
        {
            failure=null;
            guest.ChangeSeat("A",forbidden,skills);
            Until(()=>failure!=null,"reject "+forbidden);
            Check(host.Seats[1].hero=="eyja" && host.Seats[0].hero=="chen","seat preserved "+forbidden);
        }
        failure=null;
        guest.ChangeSeat("E","eyja",new[]{"heal","heal"});
        Until(()=>failure!=null,"duplicate spell");
        host.ChangeSeat("E","ulpian",skills);
        skills[1]="heal";
        Until(()=>guest.Seats[0].hero=="ulpian","host edit");
        Check(host.Seats[0].summons[1]=="smite" && hostOptions.team=="E" && host.Seats[0].ready,"host selection copied");
        guest.Ready();
        Until(()=>host.CanStart,"final ready");
        host.DraftState("{}");
        Until(()=>guest.Drafting,"draft");
        Check(!guest.CanEditLobby && host.CanCancelDraft,"lock roster");
        RoomMessage request=null;
        host.Received=m=>{if(m.type=="swap")request=m;};
        guest.DraftChoice(new RoomMessage{type="swap",draftId="test",player="invalid",
            swapAction="accept",swapTarget=host.PlayerId,revision=17});
        Until(()=>request!=null,"exchange packet");
        Check(request.player==guest.PlayerId && request.swapAction=="accept" &&
            request.swapTarget==host.PlayerId && request.revision==17,"authenticated exchange");
        guest.SetReady(false);
        host.CancelDraft();
        Until(()=>!guest.Drafting && !guest.Seats[1].ready,"return to lobby");
        Check(!host.CanStart && guest.CanEditLobby,"BP reset");
        Debug.Log("LOBBY_SEAT_PASS alternate side, ready, unready, switch, reject disabled heroes and invalid spells, cancel BP");
    }

    static void VerifyDraft(EmbeddedMatch game)
    {
        var options=new MatchOptions{draft=true,seats=new[]{
            new Seat{id="local",name="A",team="A",hero="chen",summons=new[]{"flash","heal"}},
            new Seat{id="guest",name="B",team="E",hero="eyja",summons=new[]{"flash","heal"}}
        }};
        DraftView State(string json)=>JsonUtility.FromJson<DraftView>(json);
        var state=State(game.BeginDraft(options));
        Check(state.sequence.Length==4 && state.phase=="ban" && state.available.Length==45 && state.available.Contains("duke234") && state.available.Contains("theresis"),"duel BP pool");
        string Pick(string hero,int revision)=>JsonUtility.ToJson(new PickCommand{
            draftId=state.id,revision=revision,player=state.turn.seatId,pick=hero});
        foreach(string hero in new[]{"ulpian","schwarz","chen","eyja"})
        {
            if(state.turnIndex==1)
            {
                bool rejected=false;
                try{game.DraftUpdate(Pick("saria",0));}catch(Exception){rejected=true;}
                Check(rejected,"reject stale choice");
            }
            int prior=state.revision;
            state=State(game.DraftUpdate(Pick(hero,prior)));
            Check(state.revision==prior+1 && !state.available.Contains(hero),"choice becomes unavailable");
        }
        Check(state.phase=="confirm" && state.bans.Has("ulpian") && state.picks.Has("eyja"),"phase after pick");
        int revision=state.revision;
        foreach(string player in new[]{"local","guest"})
            state=State(game.DraftUpdate(JsonUtility.ToJson(new PickCommand{
                draftId=state.id,revision=revision,player=player,summons=new[]{"ghost","heal"}})));
        Check(state.phase=="complete" && state.seats.All(s=>s.confirmed && s.summons[0]=="ghost"),"concurrent confirmations");
        Debug.Log("DRAFT_REVISION_PASS ban, pick, stale revision, confirm, team summary");
        options.map="sanctuary-forest-185";
        options.grandSanctuary=true;
        options.seats[1].team="A";
        state=State(game.BeginDraft(options));
        while(state.phase=="pick" || state.phase=="ban")
        {
            var hero=state.available.First(id=>id!="theresis" && id!="duke234");
            state=State(game.DraftUpdate(Pick(hero,state.revision)));
        }
        Seat Player(string id)=>state.seats.Single(s=>s.id==id);
        void Exchange(string player,string target,string action)
        {
            state=State(game.DraftUpdate(JsonUtility.ToJson(new PickCommand{
                player=player,draftId=state.id,revision=state.revision,swapTarget=target,swapAction=action})));
        }
        var original=Player("local");
        var guest=Player("guest");
        Exchange("local","guest","request");
        Check(state.swaps.Single().to=="guest" && Player("local").hero==original.hero,"await consent");
        Exchange("guest","local","accept");
        Check(Player("local").hero==guest.hero && Player("guest").hero==original.hero &&
            Player("local").lane163==original.lane163 && Player("guest").lane163==guest.lane163 &&
            state.swaps.Length==0,"only heroes exchanged");
        Debug.Log("DRAFT_SWAP_PASS");
    }

    [Serializable] sealed class PickCommand
    {
        public string draftId,player,pick,swapTarget,swapAction;
        public int revision;
        public string[] summons;
    }
}
