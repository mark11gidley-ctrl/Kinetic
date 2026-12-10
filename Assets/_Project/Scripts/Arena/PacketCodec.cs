using System;
using System.IO;
using System.IO.Compression;
namespace ParkourTag.Arena
{
    // Versioned, bounded raw-Deflate payloads. Plain small JSON remains valid inside protocol 8.
    public static class PacketCodec
    {
        public const int MaxEncoded=16000,MaxDecoded=48000;
        static readonly byte[] Header={80,84,75,56};
        public static byte[] Encode(byte[] data)
        {
            if(data==null||data.Length>MaxDecoded)return null;
            if(data.Length>1000)
            {
                using(var output=new MemoryStream())
                {
                    output.Write(Header,0,Header.Length);using(var stream=new DeflateStream(output,CompressionLevel.Fastest,true))stream.Write(data,0,data.Length);
                    if(output.Length<data.Length&&output.Length<=MaxEncoded)return output.ToArray();
                }
            }
            return data.Length<=MaxEncoded?data:null;
        }
        public static bool TryDecode(byte[] data,out byte[] decoded)
        {
            decoded=null;if(data==null||data.Length<2||data.Length>MaxEncoded)return false;
            bool packed=data.Length>=4&&data[0]==80&&data[1]==84&&data[2]==75&&data[3]==56;
            if(!packed){decoded=data;return true;}
            try
            {
                using(var input=new MemoryStream(data,4,data.Length-4))using(var stream=new DeflateStream(input,CompressionMode.Decompress))using(var output=new MemoryStream())
                {
                    var buffer=new byte[4096];int read;while((read=stream.Read(buffer,0,buffer.Length))>0){if(output.Length+read>MaxDecoded)return false;output.Write(buffer,0,read);}decoded=output.ToArray();return decoded.Length>=2;
                }
            }
            catch(InvalidDataException){return false;}catch(IOException){return false;}catch(ArgumentException){return false;}
        }
    }
}
