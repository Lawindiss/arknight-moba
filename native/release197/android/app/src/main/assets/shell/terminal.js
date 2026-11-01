'use strict';
(function(){
 const form=document.getElementById('connectForm'),input=document.getElementById('hostAddress'),status=document.getElementById('formStatus');
 // Native validation is authoritative; this only gives immediate empty-input feedback.
 form.addEventListener('submit',function(event){event.preventDefault();const value=input.value.trim();if(!value){status.textContent='请先填写电脑房主的 IP 地址和端口。';input.focus();return;}status.textContent='';location.href='https://appassets.androidplatform.net/connect?url='+encodeURIComponent(value);});
})();
