import dgram from 'node:dgram';
import {fileURLToPath} from 'node:url';
import {resolve} from 'node:path';
import {encode} from './packet-codec.mjs';
import {RelayRooms} from './relay-core.mjs';
export function startRelay({port=7778,host='0.0.0.0',quiet=false}={}) {
  const rooms=new RelayRooms(),socket=dgram.createSocket('udp4');
  socket.on('message',(data,remote)=>{for(const r of rooms.receive(data,remote)){const bytes=encode(r.body);if(bytes&&bytes.length<=16000)socket.send(bytes,r.to.port,r.to.address);}});
  socket.on('error',error=>{if(!quiet)console.error('Relay socket:',error.message);});
  const timer=setInterval(()=>rooms.sweep(),5000);timer.unref();socket.on('close',()=>clearInterval(timer));
  socket.bind(port,host,()=>{if(!quiet)console.log(`Parkour Tag Kinetic relay listening on UDP ${socket.address().port}. No rooms or player data are persisted.`);});
  return {socket,rooms};
}
if(process.argv[1]&&fileURLToPath(import.meta.url)===resolve(process.argv[1])) {
  const port=Number(process.env.PORT||7778);if(!Number.isInteger(port)||port<1024||port>65535)throw Error('PORT must be 1024-65535');
  const relay=startRelay({port,host:process.env.BIND||'0.0.0.0'});
  for(const signal of ['SIGINT','SIGTERM'])process.on(signal,()=>relay.socket.close(()=>process.exit(0)));
}
