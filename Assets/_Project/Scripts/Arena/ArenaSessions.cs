using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed partial class ArenaGame
    {
        readonly HashSet<int> ready=new HashSet<int>();readonly Dictionary<int,string> guestTokens=new Dictionary<int,string>();
        string resumeToken=Guid.NewGuid().ToString("N"),roomCode="RUNNERS",relayAddress="127.0.0.1:7778";
        bool useRelay,localReady,dedicated;float pingAt,readyAt,pingMs,dedicatedNext;int remoteHill;
        bool CanStartMatch()=>LobbyPolicy.CanStart(Settings.RequireReady,Runners.Select(r=>r.Bot).ToArray(),Runners.Select(r=>r.LocalSlot>=0).ToArray(),Runners.Select(r=>ready.Contains(r.Id)).ToArray());
        bool TryReconnect(WirePacket packet,IPEndPoint source)
        {
            var slot=guestTokens.FirstOrDefault(x=>x.Value==packet.token);
            if(slot.Value==null||slot.Key>=Runners.Count)return false;
            foreach(var old in net.Peers.Where(p=>p.Value==slot.Key).Select(p=>p.Key).ToArray())net.Forget(old);
            net.Peers[source]=slot.Key;var runner=Runners[slot.Key];runner.Bot=false;runner.LastInput=Time.unscaledTime;runner.Intent=default;ready.Remove(slot.Key);
            net.Send(new WirePacket{kind="welcome",id=slot.Key},source);Rules.Event=runner.name+" reconnected";return true;
        }
        bool ReceiveSession(WirePacket packet,IPEndPoint source)
        {
            if(!client&&net.Peers.TryGetValue(source,out int id))
            {
                if(packet.kind=="vote"&&Rules.Finished){vote.Cast(id,packet.map);return true;}
                if(packet.kind=="ping"){net.Send(new WirePacket{kind="pong",stamp=packet.stamp},source);Runners[id].LastInput=Time.unscaledTime;return true;}
                if(packet.kind=="ready"&&(!running||Rules.Finished))
                {
                    if(packet.ready)ready.Add(id);else ready.Remove(id);Runners[id].LastInput=Time.unscaledTime;return true;
                }
                if(packet.kind=="leave"){Runners[id].Bot=true;ready.Remove(id);vote.Remove(id);net.Forget(source);return true;}
            }
            if(client&&packet.kind=="pong"){pingMs=Mathf.Clamp((Time.unscaledTime-packet.stamp)*1000,0,9999);lastServer=Time.unscaledTime;return true;}
            return false;
        }
        void SessionUpdate()
        {
            if(net!=null)
            {
                if(!string.IsNullOrEmpty(net.Error))status="Connection: "+net.Error;
                if(client&&clientId>=0&&Time.unscaledTime>=pingAt){pingAt=Time.unscaledTime+2;net.Send(new WirePacket{kind="ping",stamp=Time.unscaledTime});}
                if(client&&clientId>=0&&(!running||Rules.Finished)&&Time.unscaledTime>=readyAt){readyAt=Time.unscaledTime+1;net.Send(new WirePacket{kind="ready",ready=localReady});if(Rules.Finished&&localVote>=0)net.Send(new WirePacket{kind="vote",map=localVote});}
                if(!client)foreach(var r in Runners.Where(r=>!r.Bot&&r.LocalSlot<0&&Time.unscaledTime-r.LastInput>Settings.ClientTimeout)){r.Bot=true;ready.Remove(r.Id);vote.Remove(r.Id);Rules.Event=r.name+" disconnected; bot takeover";}
            }
            if(dedicated&&net!=null&&!client)
            {
                if(running&&Rules.Finished&&recorded&&Time.unscaledTime>=dedicatedNext)StartNext(Settings.RotateMaps);
                else if(!running&&Runners.Any(r=>!r.Bot&&r.LocalSlot<0)&&CanStartMatch())Begin();
            }
        }
        void ParseDedicated()
        {
            var args=Environment.GetCommandLineArgs();if(!args.Contains("-arena-server"))return;
            dedicated=true;localCount=0;botCount=Mathf.Max(2,Settings.DefaultBots);Settings.RotateMaps=true;Settings.Practice=false;sound=false;
            for(int i=0;i<args.Length-1;i++)
            {
                if(args[i]=="-arena-port"&&int.TryParse(args[i+1],out int port))Settings.Port=Mathf.Clamp(port,1024,65535);
                if(args[i]=="-arena-code")roomCode=LobbyPolicy.CleanRoom(args[i+1]);
                if(args[i]=="-arena-relay"){relayAddress=args[i+1];useRelay=true;}
            }
            if(roomCode.Length<6)roomCode="RUNNERS";Host();
        }
        void NetworkMenu()
        {
            Heading("MULTIPLAYER / SQUAD LOBBY");GUILayout.Label("12 total runners. Guests replace available bots. Use direct LAN or an optional self-hosted internet relay. Every player needs Finale 1.0.",label);
            GUI.enabled=net==null;useRelay=Toggle("Use internet relay",useRelay);
            GUILayout.Label(useRelay?"Relay hostname:port":"Host hostname:port (LAN / direct hosting)",small);
            if(useRelay)relayAddress=GUILayout.TextField(relayAddress,128,GUILayout.Height(32));else address=GUILayout.TextField(address,128,GUILayout.Height(32));
            GUILayout.Label("Room code (6-16 letters/digits, share with your friends)",small);roomCode=LobbyPolicy.CleanRoom(GUILayout.TextField(roomCode,16,GUILayout.Height(32)));
            if(Button("GENERATE ROOM CODE"))roomCode=Guid.NewGuid().ToString("N").Substring(0,8).ToUpperInvariant();
            GUILayout.BeginHorizontal();if(Button(useRelay?"HOST RELAY ROOM":"HOST LAN / DIRECT"))Host();if(Button(useRelay?"JOIN RELAY ROOM":"JOIN HOST"))Join();GUILayout.EndHorizontal();GUI.enabled=true;
            if(net!=null)
            {
                GUILayout.Label((client?"GUEST":"HOST")+" / "+(net.Relayed?"RELAY":"DIRECT UDP")+" / "+roomCode+(client?" / RTT "+Mathf.RoundToInt(pingMs)+" ms":" / port "+Settings.Port),label);
                GUILayout.Label("Traffic sent "+net.SentBytes/1024+" KiB / received "+net.ReceivedBytes/1024+" KiB",small);
                if(client){if(Button(localReady?"READY - CLICK TO UNREADY":"I AM READY")){localReady=!localReady;readyAt=0;}}
                Heading("ROSTER");foreach(var r in Runners)GUILayout.Label(r.name+" / "+skillNames[(int)r.SkillChoice]+" / "+(r.Bot?"BOT":r.LocalSlot>=0?"LOCAL":ready.Contains(r.Id)?"READY":"NOT READY"),small);
                if(!client){if(Button("START MATCH"))Begin();}
                if(Button("DISCONNECT")){if(client)net.Send(new WirePacket{kind="leave"});Disconnect();}
            }
            GUILayout.Label("Relay: run Relay/start-relay.mjs with Node 22+ on a reachable server and allow UDP 7778 there. The relay host and guests use that same endpoint and code. Direct hosting uses UDP "+Settings.Port+". Relay deployment, firewall configuration and internet connection tests remain external setup steps.",small);
        }
    }
}
