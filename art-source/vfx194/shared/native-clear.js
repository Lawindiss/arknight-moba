// Match teardown must reach the current native disposer, including adapters
// installed after this bridge. The original combatClear only clears COMBAT5.
(()=>{
 let clearing=false,calls=0,completed=0,reentrant=0;
 const combatBase194=combatClear;
 combatClear=function(){
  if(clearing){reentrant++;return;}
  calls++;clearing=true;
  try{return combatBase194.apply(this,arguments);}
  finally{try{nClear10();completed++;}finally{clearing=false;}}
 };
 // The original public object captured nClear10 before later hero adapters.
 // Preserve its native-only meaning while dispatching through today's chain.
 if(window.__NATIVE10)window.__NATIVE10.clear=function(){return nClear10.apply(this,arguments);};
 window.__NATIVE_CLEAR194=Object.freeze({status:()=>({calls,completed,reentrant,clearing})});
})();
