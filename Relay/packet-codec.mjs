import {deflateRawSync,inflateRawSync} from 'node:zlib';
const header=Buffer.from('PTK8');
export function encode(value){
  const data=Buffer.isBuffer(value)?value:Buffer.from(JSON.stringify(value));if(data.length>48000)return null;
  if(data.length>1000){const packed=Buffer.concat([header,deflateRawSync(data,{level:1})]);if(packed.length<data.length&&packed.length<=16000)return packed;}
  return data.length<=16000?data:null;
}
export function decode(data){
  if(!Buffer.isBuffer(data)||data.length<2||data.length>16000)return null;
  if(data.length>=4&&data.subarray(0,4).equals(header)){try{return inflateRawSync(data.subarray(4),{maxOutputLength:48000});}catch{return null;}}
  return data;
}
