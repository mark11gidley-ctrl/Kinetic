using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
namespace ParkourTag.Arena
{
    [Serializable] public sealed class FieldWire {public int owner,kind;public Vector3 position;public float remaining;}
    [Serializable] public sealed class AscensionFrame
    {
        public Vector3 flag0,flag1;public int carrier0=-1,carrier1=-1,seriesRounds;public bool drop0,drop1;public float return0,return1;public float[] orbWait;public int[] seriesWins,votes;
    }
    [Serializable] public sealed class WireRunner
    {
        public int stance;public float attack,shoveCooldown;public bool grounded,crouched,guarding;
        public int id,tags,rescues,team,streak,color,hat,skill,collected,uses,checkpoints,orbs,perk;public string name;
        public Vector3 position,anchor;public float yaw,score,protection,dash,shield,speed,energy,reveal,grapple,momentum,respawn,rescue,zonePressure,zip,cloak,slow,magnet,anchorTime,jet,rescueRequired;
        public bool trail,hunter,frozen,eliminated,ready,bot;
    }
    [Serializable] public sealed class WirePacket
    {
        public string kind,session,message,name,options,match,outcome,token,room;
        public int protocol=8,sequence,id,map,mode,color,hat,skill,perk,winningTeam=-1,hillIndex;
        public Vector2 move;public float yaw,pitch,remaining,fuse,countdown,elapsed,stamp;
        public bool shove,guard;public int held,pressed;public bool running,finished,dash,airDash,interact,trail,ready;
        public FieldWire[] fields;public AscensionFrame ascension;public WireRunner[] runners;public float[] pickups;
    }
    [Serializable] public sealed class RelayEnvelope
    {
        public int relay=8,peer,target;public string kind,room,token,message;public WirePacket packet;
    }
    // UDP authority transport. The optional relay forwards envelopes; it never simulates gameplay.
    public sealed class LanTransport:IDisposable
    {
        public readonly Dictionary<IPEndPoint,int> Peers=new Dictionary<IPEndPoint,int>();
        readonly Dictionary<IPEndPoint,int> sequences=new Dictionary<IPEndPoint,int>();
        UdpClient socket;public bool Host;public IPEndPoint Server;public string Session="",Error="";
        public long ReceivedBytes,SentBytes;public bool Relayed {get;private set;}
        IPEndPoint relayServer;string relayRoom,relayToken;float registerAt;
        public event Action<WirePacket,IPEndPoint> Received;
        public static IPEndPoint Resolve(string address,int fallback)
        {
            var parts=(address??"").Trim().Split(':');int port=fallback;
            if(parts.Length>2||parts.Length==2&&(!int.TryParse(parts[1],out port)||port<1024||port>65535))throw new ArgumentException("Use hostname:port or IPv4:port.");
            var ip=IPAddress.TryParse(parts[0],out var literal)?literal:Array.Find(Dns.GetHostAddresses(parts[0]),x=>x.AddressFamily==AddressFamily.InterNetwork);
            if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork)throw new ArgumentException("An IPv4 address is required.");return new IPEndPoint(ip,port);
        }
        public void Listen(int port){Dispose();socket=new UdpClient(new IPEndPoint(IPAddress.Any,port));socket.Client.Blocking=false;Host=true;Session=Guid.NewGuid().ToString("N");}
        public void Connect(string address,int port){Dispose();Server=Resolve(address,port);socket=new UdpClient(0);socket.Client.Blocking=false;Host=false;}
        public void ConnectRelay(string address,string room,bool host)
        {
            Dispose();relayServer=Resolve(address,7778);relayRoom=LobbyPolicy.CleanRoom(room);if(relayRoom.Length<6)throw new ArgumentException("Room code must be 6-16 letters or digits.");
            relayToken=Guid.NewGuid().ToString("N");Relayed=true;Host=host;Session=host?Guid.NewGuid().ToString("N"):"";
            Server=new IPEndPoint(IPAddress.Loopback,10000);socket=new UdpClient(0);socket.Client.Blocking=false;registerAt=0;
        }
        public void Poll()
        {
            if(socket==null)return;
            if(Relayed&&Time.unscaledTime>=registerAt){registerAt=Time.unscaledTime+2;SendEnvelope(new RelayEnvelope{kind=Host?"host":"join",room=relayRoom,token=relayToken});}
            for(int i=0;i<128&&socket.Available>0;i++)
            {
                IPEndPoint source=new IPEndPoint(IPAddress.Any,0);
                try
                {
                    var wire=socket.Receive(ref source);ReceivedBytes+=wire.Length;if(!PacketCodec.TryDecode(wire,out var bytes))continue;
                    WirePacket p;
                    if(Relayed)
                    {
                        if(!source.Equals(relayServer))continue;var e=JsonUtility.FromJson<RelayEnvelope>(Encoding.UTF8.GetString(bytes));if(e==null||e.relay!=8)continue;
                        if(e.kind=="ok"){Error="";continue;}if(e.kind=="error"){Error=e.message;continue;}if(e.kind!="data"||e.peer<0||e.peer>12||e.packet==null)continue;
                        source=new IPEndPoint(IPAddress.Loopback,10000+e.peer);p=e.packet;
                    }
                    else {if(!Host&&!source.Equals(Server))continue;p=JsonUtility.FromJson<WirePacket>(Encoding.UTF8.GetString(bytes));}
                    if(p==null||p.protocol!=8)continue;
                    if(p.kind!="hello"&&p.kind!="welcome"&&p.kind!="reject"&&p.session!=Session)continue;
                    if(p.kind=="input"&&sequences.TryGetValue(source,out int sequence)&&p.sequence<=sequence)continue;
                    if(p.kind=="input")sequences[source]=p.sequence;
                    Received?.Invoke(p,source);
                }
                catch(SocketException){break;}catch(ArgumentException){/* malformed datagram */}
            }
        }
        public void Forget(IPEndPoint source){Peers.Remove(source);sequences.Remove(source);}
        public void Send(WirePacket packet,IPEndPoint to=null)
        {
            if(socket==null)return;packet.session=Session;
            if(Relayed)
            {
                if(to!=null)SendEnvelope(new RelayEnvelope{kind="data",room=relayRoom,token=relayToken,target=to.Port-10000,packet=packet});
                else if(!Host)SendEnvelope(new RelayEnvelope{kind="data",room=relayRoom,token=relayToken,target=0,packet=packet});
                else foreach(var peer in Peers.Keys)SendEnvelope(new RelayEnvelope{kind="data",room=relayRoom,token=relayToken,target=peer.Port-10000,packet=packet});
                return;
            }
            var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(packet));if(bytes.Length>PacketCodec.MaxDecoded)return;
            try {if(to!=null)Raw(bytes,to);else if(!Host)Raw(bytes,Server);else foreach(var peer in Peers.Keys)Raw(bytes,peer);}catch(SocketException e){Error=e.SocketErrorCode.ToString();}
        }
        void SendEnvelope(RelayEnvelope e)
        {
            var bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(e));if(bytes.Length>PacketCodec.MaxDecoded)return;
            try{Raw(bytes,relayServer);}catch(SocketException error){Error=error.SocketErrorCode.ToString();}
        }
        void Raw(byte[] bytes,IPEndPoint destination){var encoded=PacketCodec.Encode(bytes);if(encoded==null){Error="Packet exceeded the bounded transport budget.";return;}socket.Send(encoded,encoded.Length,destination);SentBytes+=encoded.Length;}
        public void Dispose(){socket?.Close();socket=null;Peers.Clear();sequences.Clear();Session="";Server=null;Relayed=false;Host=false;Error="";SentBytes=ReceivedBytes=0;}
    }
}
