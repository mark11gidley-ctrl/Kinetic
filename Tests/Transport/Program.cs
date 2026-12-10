using System;using System.Net;using System.Net.Sockets;using System.Threading;using ParkourTag.Arena;
class Program
{
    static int checks;static void Check(bool b,string label){checks++;if(!b)throw new Exception(label);}
    static void Pump(LanTransport host,LanTransport guest,Func<bool> until){for(int i=0;i<500&&!until();i++){host.Poll();guest.Poll();Thread.Sleep(2);}Check(until(),"transport round trip timed out");}
    static void Run(bool relay,int relayPort)
    {
        using var host=new LanTransport();using var guest=new LanTransport();int port;
        using(var temp=new UdpClient(0))port=((IPEndPoint)temp.Client.LocalEndPoint).Port;
        if(relay){host.ConnectRelay("127.0.0.1:"+relayPort,"NETTEST",true);guest.ConnectRelay("127.0.0.1:"+relayPort,"NETTEST",false);}else{host.Listen(port);guest.Connect("127.0.0.1:"+port,port);}
        bool welcomed=false,hello=false,state=false;int inputs=0;IPEndPoint endpoint=null;
        host.Received+=(p,source)=>{if(p.kind=="hello"){hello=true;endpoint=source;host.Peers[source]=1;host.Send(new WirePacket{kind="welcome",id=1},source);}if(p.kind=="input"){inputs++;if(p.sequence==4)Check(p.shove&&p.guard,"combat input preserved");}};
        guest.Received+=(p,source)=>{if(p.kind=="welcome"){welcomed=true;guest.Session=p.session;}if(p.kind=="state"){state=true;Check(p.options.Length==18000&&p.fields.Length==8,"compressed snapshot preserved");Check(p.runners[0].stance==2&&p.runners[0].grounded&&p.runners[0].crouched&&p.runners[0].guarding&&p.runners[0].attack==.2f,"humanoid and combat pose preserved");}};
        // Poll once to register relay peers, then retry hello as a real client does.
        for(int i=0;i<20&&!welcomed;i++){host.Poll();guest.Poll();guest.Send(new WirePacket{kind="hello",name="M"});Thread.Sleep(10);host.Poll();guest.Poll();}
        Pump(host,guest,()=>welcomed);Check(hello&&endpoint!=null,"hello identity");Check(guest.Session==host.Session,"session handshake");
        guest.Send(new WirePacket{kind="input",sequence=4,shove=true,guard=true});Pump(host,guest,()=>inputs==1);
        guest.Send(new WirePacket{kind="input",sequence=3});guest.Send(new WirePacket{kind="input",sequence=4});for(int i=0;i<10;i++){host.Poll();guest.Poll();Thread.Sleep(3);}Check(inputs==1,"stale input and duplicates dropped");
        guest.Send(new WirePacket{kind="input",sequence=5});Pump(host,guest,()=>inputs==2);
        guest.Send(new WirePacket{protocol=7,kind="input",sequence=6});for(int i=0;i<10;i++){host.Poll();guest.Poll();Thread.Sleep(3);}Check(inputs==2,"old protocol rejected");
        string session=guest.Session;guest.Session="wrong";guest.Send(new WirePacket{kind="input",sequence=6});guest.Session=session;for(int i=0;i<10;i++){host.Poll();guest.Poll();Thread.Sleep(3);}Check(inputs==2,"wrong session dropped");
        host.Send(new WirePacket{kind="state",sequence=7,options=new string('x',18000),fields=new FieldWire[8],runners=new[]{new WireRunner{stance=2,grounded=true,crouched=true,guarding=true,attack=.2f}}});Pump(host,guest,()=>state);
        Check(host.SentBytes>0&&host.ReceivedBytes>0&&guest.SentBytes>0&&guest.ReceivedBytes>0,"traffic accounting");
        host.Forget(endpoint);Check(host.Peers.Count==0,"peer removal");
        Console.WriteLine("PASS: "+(relay?"relayed":"direct")+" C# UDP handshake, snapshots, sequencing and session checks.");
    }
    static void CodecTests()
    {
        var source=System.Text.Encoding.UTF8.GetBytes(new string('x',30000));var packed=PacketCodec.Encode(source);Check(packed!=null&&packed.Length<1000,"compression reduces large snapshot");Check(PacketCodec.TryDecode(packed,out var decoded)&&decoded.Length==source.Length,"bounded decompression round trip");Check(PacketCodec.Encode(new byte[48001])==null,"outgoing decoded cap");Check(!PacketCodec.TryDecode(new byte[16001],out _),"incoming wire cap");Check(!PacketCodec.TryDecode(new byte[]{80,84,75,56,255,255,255},out _),"malformed compressed packet dropped");
        using(var large=new System.IO.MemoryStream()){large.Write(new byte[]{80,84,75,56},0,4);using(var zipped=new System.IO.Compression.DeflateStream(large,System.IO.Compression.CompressionLevel.Fastest,true)){var oversized=new byte[60000];zipped.Write(oversized,0,oversized.Length);}Check(!PacketCodec.TryDecode(large.ToArray(),out _),"incoming expanded limit");}
    }
    static void Main(string[] args)
    {
        Check(LanTransport.Resolve("127.0.0.1:7777",8888).Port==7777,"explicit port");Check(LanTransport.Resolve("127.0.0.1",8888).Port==8888,"fallback port");bool bad=false;try{LanTransport.Resolve("localhost:no",7777);}catch(ArgumentException){bad=true;}Check(bad,"bad endpoint rejected");
        var sample=new WirePacket{kind="state",runners=new WireRunner[12],options=new string('x',2500),ascension=new AscensionFrame{seriesWins=new int[12],votes=new int[3],orbWait=new float[7]}};for(int i=0;i<12;i++)sample.runners[i]=new WireRunner{id=i,name="RUNNER-123456789012",skill=9,checkpoints=99};Check(System.Text.Encoding.UTF8.GetByteCount(UnityEngine.JsonUtility.ToJson(sample))<PacketCodec.MaxDecoded,"twelve player snapshot fits datagram budget");
        Run(false,0);if(args.Length>0)Run(true,int.Parse(args[0]));CodecTests();Console.WriteLine("PASS: "+checks+" transport assertions (test-only JSON/time shims).");
    }
}
