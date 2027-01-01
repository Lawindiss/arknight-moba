(function installTheresisVisibility250(Match){
    const P=Match.prototype,base=P.snapshot;
    const is=u=>u?.hero==='theresis'&&u.kind==='hero'||u?.kind==='theresisClone';
    P.snapshot=function(team,...args){
      const snap=base.call(this,team,...args);
      let lookup,visible;
      const sources={};
      for(const row of snap.units){
        if(!is(row))continue;
        if(!lookup)lookup=new Map(this.units.map(v=>[v.id,v]));
        const u=lookup.get(row.id);
        if(!u)continue;
        const a=u.theresisAim250;
        // Explicit null resets the field in unitDelta41, including on death.
        row.theresisAim250=u.alive&&a&&a.until>this.t+1e-7?{...a}:null;
        if(row.theresisAim250)row.face=(Math.abs(a.z)>.0001?a.z:a.x)>=0?1:-1;
        if(!team||team===u.team){
          const other=u.team==='A'?'E':'A',inside=!!u.alive&&!!BRUSH9.at(this.map,u);
          // The enemy's actual vision would disclose an unseen observer.
          // Modern HUDs know only brush membership and their own attack timer.
          row.theresisBrush250={inside};
          if(!this.c.balanceP0)row.theresisBrush250.hidden=inside&&
           !this.visible(other,u,sources[other]||(sources[other]=this.visionSources(other)));
        }else if(row.theresis?.r){
          visible=visible||new Set(snap.units.map(v=>v.id));
          row.theresis.r.cloneIds=row.theresis.r.cloneIds.filter(id=>visible.has(id));
        }
      }
      if(team){
        // Roster persists after units leave vision. It must not cache a hidden
        // cast point, shield or shade list, even on full snapshots/reconnects.
        for(const row of snap.roster)if(row.hero==='theresis'&&row.team!==team){
          delete row.theresis;delete row.shield;
        }
        if(snap.events.some(e=>e.type==='theresisR'&&e.cloneId)){
          visible=visible||new Set(snap.units.map(v=>v.id));
          snap.events=snap.events.filter(e=>e.type!=='theresisR'||!e.cloneId||visible.has(e.cloneId));
        }
      }
      return snap;
    };
  })(Match);
