// Original dependency-free UDP room router. No game simulation or persistent accounts.
import {decode} from './packet-codec.mjs';
export class RelayRooms {
  constructor({now=()=>Date.now(),maxRooms=100,maxGuests=12,peerTimeout=30000}={}) {
    this.now=now;this.maxRooms=maxRooms;this.maxGuests=maxGuests;this.peerTimeout=peerTimeout;
    this.rooms=new Map();this.rates=new Map();
  }
  receive(data,remote) {
    const responses=[]; const send=(body,to=remote)=>responses.push({body,to});
    const error=message=>send({relay:8,kind:'error',message});
    const key=`${remote.address}:${remote.port}`,time=this.now();
    if(!Buffer.isBuffer(data)||data.length>16000||data.length<2)return responses;
    let rate=this.rates.get(key);if(!rate||time-rate.start>=1000){rate={start:time,count:0};this.rates.set(key,rate);}
    if(++rate.count>500)return responses;
    let e;const decoded=decode(data);if(!decoded)return responses;try{e=JSON.parse(decoded.toString('utf8'));}catch{return responses;}
    if(!e||e.relay!==8||!['host','join','data'].includes(e.kind)||typeof e.room!=='string'||!/^[A-Z0-9]{6,16}$/.test(e.room)||typeof e.token!=='string'||!/^[a-f0-9]{32}$/.test(e.token))return responses;
    this.sweep(); let room=this.rooms.get(e.room);
    if(e.kind==='host') {
      if(room&&room.host.token!==e.token){error('Room already exists. Generate a different room code.');return responses;}
      if(!room){if(this.rooms.size>=this.maxRooms){error('Relay has reached its room limit.');return responses;}
        room={host:{id:0,token:e.token,remote,last:time},guests:new Map(),next:1};this.rooms.set(e.room,room);
      }
      room.host.remote=remote;room.host.last=time;send({relay:8,kind:'ok',peer:0});return responses;
    }
    if(!room){error('Room is unavailable. The host must create it first.');return responses;}
    if(e.kind==='join') {
      let guest=room.guests.get(e.token);
      if(!guest){if(room.guests.size>=this.maxGuests){error('Room is full.');return responses;}
        let id=1;const used=new Set([...room.guests.values()].map(g=>g.id));while(used.has(id))id++;
        guest={id,token:e.token,remote,last:time};room.guests.set(e.token,guest);
      }
      guest.remote=remote;guest.last=time;send({relay:8,kind:'ok',peer:guest.id});return responses;
    }
    const isHost=room.host.token===e.token,peer=isHost?room.host:room.guests.get(e.token);
    if(!peer||peer.remote.address!==remote.address||peer.remote.port!==remote.port)return responses;
    peer.last=time;
    if(!e.packet||e.packet.protocol!==8||typeof e.packet.kind!=='string'||!Number.isInteger(e.target))return responses;
    // Guests can send only to their host. Only the host can send to guests.
    if(!isHost&&e.target!==0)return responses;
    const target=e.target===0?room.host:[...room.guests.values()].find(g=>g.id===e.target);
    if(!target||target===peer)return responses;
    send({relay:8,kind:'data',peer:peer.id,packet:e.packet},target.remote);return responses;
  }
  sweep() {
    const now=this.now();for(const [name,room] of this.rooms){
      if(now-room.host.last>this.peerTimeout){this.rooms.delete(name);continue;}
      for(const [token,guest] of room.guests)if(now-guest.last>this.peerTimeout)room.guests.delete(token);
    }
    for(const [key,rate] of this.rates)if(now-rate.start>5000)this.rates.delete(key);
  }
}
