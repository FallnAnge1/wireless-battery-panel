using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

// HID++ 2 only: root ping/feature discovery and read-only battery functions.
// No pairing, configuration, firmware, notification-enable or register writes.
static class LogitechBattery {
    [StructLayout(LayoutKind.Sequential)] struct Caps {
        public ushort Usage,Page,Input,Output,Feature;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=17)] public ushort[] Reserved;
        public ushort Links,IB,IV,II,OB,OV,OI,FB,FV,FI;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string p,uint a,uint s,IntPtr x,uint c,uint f,IntPtr t);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h,IntPtr p);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern uint CM_Locate_DevNode(out uint node,string id,uint flags);
    [DllImport("cfgmgr32.dll")] static extern uint CM_Get_Parent(out uint parent,uint node,uint flags);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,out Caps c);
    public sealed class Sample {public byte Slot;public int? Percent;public string Charge,Note,Name;public DateTime At=DateTime.Now;}
    sealed class Cache {public Task<List<Sample>> Pending;public List<Sample> Value=new List<Sample>();public DateTime Next;}
    static readonly object gate=new object();
    static readonly Dictionary<string,Cache> cache=new Dictionary<string,Cache>(StringComparer.OrdinalIgnoreCase);
    static int active;
    static bool IsC547(string path){return path.IndexOf("vid_046d&pid_c547",StringComparison.OrdinalIgnoreCase)>=0;}
    public static bool IsInterface(string path) {
        if(path.IndexOf("vid_046d&",StringComparison.OrdinalIgnoreCase)<0)return false;
        using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){
            IntPtr p;if(h.IsInvalid||!HidD_GetPreparsedData(h,out p))return false;
            try{Caps c;return HidP_GetCaps(p,out c)==0x110000&&c.Page==0xff00&&(c.Usage==2||IsC547(path))&&c.Input==20&&c.Output==20;}finally{HidD_FreePreparsedData(p);}
        }
    }
    public static bool Matches(byte[] r,int count,byte slot,byte feature,byte function,byte software=0x0a) {
        return r!=null&&count<=r.Length&&((count==7&&r[0]==0x10)||(count==20&&(r[0]==0x11||r[0]==0x10)))&&r[1]==slot&&r[2]==feature&&r[3]==(byte)(function|software);
    }
    public static bool IsError(byte[] r,int count,byte slot,byte feature,byte function,byte software){return r!=null&&count>=7&&count<=r.Length&&(r[0]==0x10||r[0]==0x11)&&r[1]==slot&&(r[2]==0xff||r[2]==0x8f)&&r[3]==feature&&r[4]==(byte)(function|software);}
    public static string Diagnostic="尚未扫描罗技接口";
    public static bool SameInterface(string a,string b){return System.Text.RegularExpressions.Regex.Replace(a,"&col[0-9a-f]{2}","",System.Text.RegularExpressions.RegexOptions.IgnoreCase).Equals(System.Text.RegularExpressions.Regex.Replace(b,"&col[0-9a-f]{2}","",System.Text.RegularExpressions.RegexOptions.IgnoreCase),StringComparison.OrdinalIgnoreCase);}
    static uint? ParentInterface(string path){
        var parts=path.Split('#');if(parts.Length<3)return null;
        uint node,parent;
        if(CM_Locate_DevNode(out node,"HID\\"+parts[1]+"\\"+parts[2],0)!=0||CM_Get_Parent(out parent,node,0)!=0)return null;
        return parent;
    }
    static bool IsShort(string path){
        if(path.IndexOf("vid_046d&",StringComparison.OrdinalIgnoreCase)<0)return false;
        using(var h=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)){IntPtr p;if(h.IsInvalid||!HidD_GetPreparsedData(h,out p))return false;try{Caps c;return HidP_GetCaps(p,out c)==0x110000&&c.Page==0xff00&&c.Input==7&&((c.Usage==1&&c.Output==7)||IsC547(path));}finally{HidD_FreePreparsedData(p);}}
    }
    sealed class Channel:IDisposable {
        readonly List<SafeFileHandle> handles=new List<SafeFileHandle>();readonly List<FileStream> streams=new List<FileStream>();byte software=0x0a;
        readonly bool longRequests;
        public bool HasShortReader {get{return streams.Count>1;}}
        void Open(string path,int size,bool readOnly){var h=CreateFile(path,readOnly?0x80000000u:0xc0000000u,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);if(h.IsInvalid){int error=Marshal.GetLastWin32Error();h.Dispose();throw new IOException("无法打开 HID++ 接口，Windows 错误 "+error);}try{var f=new FileStream(h,readOnly?FileAccess.Read:FileAccess.ReadWrite,size,true);handles.Add(h);streams.Add(f);}catch{h.Dispose();throw;}}
        public Channel(string path){
            longRequests=IsC547(path);
            try{
                Open(path,20,false);
                var parent=longRequests?ParentInterface(path):null;
                foreach(var sibling in Receiver.EnumeratePaths())if(IsShort(sibling)&&(SameInterface(path,sibling)||(parent.HasValue&&IsC547(sibling)&&ParentInterface(sibling)==parent))){
                    try{Open(sibling,7,longRequests);}catch(IOException){if(!longRequests)throw;}
                    break;
                }
            }catch{Dispose();throw;}
        }
        public byte[] Query(byte slot,byte feature,byte function,params byte[] args){
            software=(byte)(software%15+1);
            int writer=!longRequests&&streams.Count>1?1:0;int size=writer==1?7:20;
            var q=new byte[size];q[0]=(byte)(size==7?0x10:0x11);q[1]=slot;q[2]=feature;q[3]=(byte)(function|software);Array.Copy(args,0,q,4,Math.Min(size-4,args.Length));
            var pending=new IAsyncResult[streams.Count];var buffers=new byte[streams.Count][];
            try{
                for(int i=0;i<streams.Count;i++){buffers[i]=new byte[i==0?20:7];pending[i]=streams[i].BeginRead(buffers[i],0,buffers[i].Length,null,null);}
                var sending=streams[writer].BeginWrite(q,0,q.Length,null,null);
                using(var wait=sending.AsyncWaitHandle){if(!wait.WaitOne(500)){CancelIoEx(handles[writer],IntPtr.Zero);try{streams[writer].EndWrite(sending);}catch{}throw new IOException("HID++ 发送超时");}streams[writer].EndWrite(sending);}
                int timeout=longRequests&&slot==1?4000:650;
                var deadline=DateTime.UtcNow.AddMilliseconds(timeout);
                int ignored=0;
                string lastHeader="";
                while(DateTime.UtcNow<deadline){
                    var waits=new System.Threading.WaitHandle[pending.Length];for(int i=0;i<pending.Length;i++)waits[i]=pending[i].AsyncWaitHandle;
                    int ready=System.Threading.WaitHandle.WaitAny(waits,Math.Max(1,(int)(deadline-DateTime.UtcNow).TotalMilliseconds));if(ready==System.Threading.WaitHandle.WaitTimeout)break;
                    var op=pending[ready];pending[ready]=null;int count;try{count=streams[ready].EndRead(op);}finally{op.AsyncWaitHandle.Close();}
                    var r=buffers[ready];if(IsError(r,count,slot,feature,function,software))throw new IOException("HID++ 协议错误 "+r[5]);
                    if(Matches(r,count,slot,feature,function,software)){var data=new byte[r[0]==0x10?3:16];Array.Copy(r,4,data,0,data.Length);return data;}
                    ignored++;
                    if(count>=4)lastHeader=BitConverter.ToString(r,0,4);
                    pending[ready]=streams[ready].BeginRead(r,0,r.Length,null,null);
                }
                throw new IOException("等待回复超时 "+timeout+"ms，忽略其他回复 "+ignored+(lastHeader.Length==0?"":"，最近报文头 "+lastHeader));
            }finally{for(int i=0;i<pending.Length;i++)if(pending[i]!=null){CancelIoEx(handles[i],IntPtr.Zero);try{streams[i].EndRead(pending[i]);}catch{}finally{pending[i].AsyncWaitHandle.Close();}}}
        }
        public void Dispose(){foreach(var stream in streams)stream.Dispose();foreach(var h in handles)h.Dispose();}
    }
    public static Sample Parse(byte slot,int feature,byte[] capability,byte[] data){
        if(data==null||data.Length<3)return null;
        int status=data[2];var result=new Sample {Slot=slot,Note="罗技 HID++ 上报（适配未实测）"};
        if(feature==0x1004){if(capability==null||capability.Length<2||status>4)return null;if((capability[1]&2)!=0&&data[0]<=100)result.Percent=data[0];else result.Note="设备未提供有效的电量百分比";result.Charge=status==1||status==2?"正在充电":status==3?"已充满":null;}
        else if(feature==0x1000){if(status>7||data[0]>100)return null;result.Percent=status==0?(int?)data[0]:status==3?(int?)100:null;result.Charge=status==1||status==2||status==4?"正在充电":status==3?"已充满":null;}
        else return null;
        return result;
    }
    internal static List<Sample> Probe(Func<byte,byte,byte,byte[],byte[]> query,Action<string> trace=null,bool directFeatureDiscovery=false){
        var found=new List<Sample>();
        foreach(byte slot in new byte[]{1,2,3,4,5,6,0xff})try{
            if(!directFeatureDiscovery){
                byte nonce=Guid.NewGuid().ToByteArray()[0];var ping=query(slot,0,0x10,new byte[]{0,0,nonce});if(ping==null||ping.Length<3||ping[0]<2||ping[2]!=nonce)continue;
                if(trace!=null)trace("slot="+slot+" ping=ok protocol="+ping[0]+"."+ping[1]);
            }
            Sample fallback=null;
            foreach(int id in new[]{0x1004,0x1000}){
                string stage="查找功能";
                string label="slot="+slot+" feature="+id.ToString("X4");
                try {
                    var root=query(slot,0,0,new byte[]{(byte)(id>>8),(byte)id,0});
                    if(root==null||root.Length<1||root[0]==0||root[0]==0xff){if(trace!=null)trace(label+" 未提供功能");continue;}
                    byte index=root[0];
                    label+=" index="+index.ToString("X2");
                    stage="读取电量能力";
                    var cap=id==0x1004?query(slot,index,0,new byte[0]):null;
                    stage="读取电量状态";
                    var data=query(slot,index,(byte)(id==0x1004?0x10:0),new byte[0]);
                    var sample=Parse(slot,id,cap,data);
                    if(trace!=null)trace(label+" battery="+(sample!=null&&sample.Percent.HasValue?sample.Percent+"%":"--"));
                    if(sample==null)continue;
                    if(fallback==null||sample.Percent.HasValue)fallback=sample;
                    if(sample.Percent.HasValue)break;
                }catch(IOException e){if(trace!=null)trace(label+" "+stage+" "+e.Message);}catch(OperationCanceledException){}
            }
            if(fallback!=null){try{fallback.Name=ReadName(query,slot);}catch(IOException){}found.Add(fallback);}
        }catch(IOException e){if(trace!=null)trace("slot="+slot+" "+e.Message);}catch(OperationCanceledException){}
        return found;
    }
    static string ReadName(Func<byte,byte,byte,byte[],byte[]> query,byte slot){
        var root=query(slot,0,0,new byte[]{0,5,0});if(root==null||root.Length<1||root[0]==0)return null;
        var size=query(slot,root[0],0,new byte[0]);if(size==null||size.Length<1||size[0]==0||size[0]>80)return null;
        var bytes=new List<byte>();while(bytes.Count<size[0]){var chunk=query(slot,root[0],0x10,new byte[]{(byte)bytes.Count});if(chunk==null||chunk.Length==0)return null;int count=Math.Min(chunk.Length,size[0]-bytes.Count);for(int n=0;n<count;n++)bytes.Add(chunk[n]);}
        string name=System.Text.Encoding.UTF8.GetString(bytes.ToArray()).TrimEnd('\0').Trim();foreach(char c in name)if(Char.IsControl(c))return null;return DisplayName(name);
    }
    public static string DisplayName(string name){
        if(String.IsNullOrWhiteSpace(name))return null;
        // GPW 2 is the original SUPERLIGHT, not SUPERLIGHT 2 / GPW 3.
        string upper=name.Trim().ToUpperInvariant();
        if(upper=="PRO X SUPERLIGHT"||upper=="G PRO X SUPERLIGHT"||upper=="G PRO X SUPERLIGHT WIRELESS GAMING MOUSE")return "罗技 GPW 2 · G PRO X SUPERLIGHT";
        return name.Trim();
    }
    static List<Sample> ReadNative(string path){var trace=new List<string>();bool c547=IsC547(path);if(c547)trace.Add("046D:C547 · 长报文发送 · 直接查询电量功能");try{if(!IsInterface(path))return new List<Sample>();using(var channel=new Channel(path)){
        trace.Add("短接口="+(channel.HasShortReader?"已打开":"未打开"));
        Diagnostic=String.Join("; ",trace.ToArray())+" · 查询中";
        var result=Probe((s,f,n,a)=>channel.Query(s,f,n,a),message=>{trace.Add(message);Diagnostic=String.Join("; ",trace.ToArray())+" · 查询中";},c547);
        Diagnostic=String.Join("; ",trace.ToArray());return result;
    }}catch(Exception e){Diagnostic="HID++ "+e.GetType().Name+": "+e.Message;return new List<Sample>();}}
    public static List<Sample> Read(string path,bool force){
        lock(gate){Cache c;if(!cache.TryGetValue(path,out c))cache[path]=c=new Cache();
            if(c.Pending!=null&&c.Pending.IsCompleted){c.Value=c.Pending.Result;c.Pending=null;c.Next=DateTime.UtcNow.AddSeconds(30);}
            if(c.Pending==null&&(force||DateTime.UtcNow>=c.Next)&&active<2){active++;c.Pending=Task.Factory.StartNew(()=>{try{return ReadNative(path);}finally{lock(gate)active--; }},System.Threading.CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);}
            return c.Value.FindAll(sample=>DateTime.Now-sample.At<TimeSpan.FromMinutes(1));
        }
    }
    public static void Apply(List<DeviceEntry> devices,bool force){
        int interfaces=0;
        foreach(var path in Receiver.EnumeratePaths()){
            if(!IsInterface(path))continue;interfaces++;var parts=path.Split('#');if(parts.Length<3)continue;
            string root=KnownReceivers.UsbRoot("HID\\"+parts[1]+"\\"+parts[2]);if(root==null)continue;
            var samples=Read(path,force);foreach(var sample in samples){
                string id="usb:"+root+":hidpp:"+sample.Slot;if(devices.Exists(d=>d.Id==id))continue;
                devices.Add(new DeviceEntry {Id=id,Name=sample.Name??("罗技 HID++ 设备 · "+(sample.Slot==255?"直连":("槽位 "+sample.Slot))),Transport="USB HID++",Percent=sample.Percent,Connected=true,ChargeText=sample.Charge,SampledAt=sample.At,BatterySource="罗技 HID++ 上报",Note=sample.Note,IsLogitech=true});
            }
            if(samples.Count>0)devices.RemoveAll(d=>d.Id=="usb:"+root);
            else foreach(var d in devices)if(d.Id=="usb:"+root){d.Name="罗技接收器（型号未确认）";d.Note="HID++ 查询中或暂未响应；请唤醒鼠标后刷新";}
        }
        if(interfaces==0)Diagnostic="未找到 VID 046D FF00/0002 长报文集合；可能未连接、接口不兼容或设备枚举失败。";
    }
    public static void Verify(){
        var c547 = Probe((slot, feature, function, args) => {
            if(slot != 1) throw new IOException();
            if(feature == 0 && function == 0x10) throw new Exception("C547 should query features directly");
            if(feature == 0) return new byte[]{(byte)(args[0] == 0x10 && args[1] == 4 ? 6 : 0)};
            if(function == 0) return new byte[]{15, 2};
            return new byte[]{46, 4, 0, 0};
        }, null, true);
        if(c547.Count != 1 || c547[0].Slot != 1 || c547[0].Percent != 46) throw new Exception("C547 battery query failed");
        var stages = new List<string>();
        var noReply = Probe((slot, feature, function, args) => {
            if(slot != 1) return new byte[]{0};
            if(feature == 0) return new byte[]{(byte)(args[1] == 4 ? 6 : 0)};
            if(function == 0) return new byte[]{15, 2};
            throw new IOException("timeout");
        }, stages.Add, true);
        if(noReply.Count != 0 || !stages.Exists(line => line.Contains("index=06 读取电量状态 timeout"))) throw new Exception("C547 timeout stage misreported");
        if(Parse(1,0x1004,new byte[]{15,2},new byte[]{46,4,0}).Percent!=46)throw new Exception("Valid short battery reply rejected");
        if(!SameInterface("hid#vid_046d&pid_c547&mi_01&col01#abc#{guid}","hid#vid_046d&pid_c547&mi_01&col02#abc#{guid}")||SameInterface("hid#vid_046d&pid_c547&mi_01&col01#abc", "hid#vid_046d&pid_c547&mi_01&col02#other"))throw new Exception("HID++ sibling identity");
        if(DisplayName("PRO X SUPERLIGHT")!="罗技 GPW 2 · G PRO X SUPERLIGHT"||DisplayName("PRO X SUPERLIGHT 2")!="PRO X SUPERLIGHT 2")throw new Exception("GPW generations confused");
        var padded=new byte[20];padded[0]=0x10;padded[1]=1;padded[2]=6;padded[3]=0x1b;
        if(!Matches(padded,20,1,6,0x10,11)||Matches(padded,20,1,6,0x10,10))throw new Exception("Padded short reply or software correlation");
        byte[] error={0x11,1,0xff,6,0x1b,2,0};if(!IsError(error,7,1,6,0x10,11)||IsError(error,7,2,6,0x10,11))throw new Exception("Protocol error correlation");
        var fallback=Probe((s,f,n,a)=>{if(s!=1)throw new IOException();if(f==0&&n==0x10)return new byte[]{2,0,a[2]};if(f==0){if(a[0]==0)return new byte[]{0};if(a[1]==4)throw new IOException();return new byte[]{6};}return new byte[]{42,20,0};});
        if(fallback.Count!=1||fallback[0].Percent!=42)throw new Exception("Feature fallback failed");
        if(Probe((s,f,n,a)=>new byte[]{2,0,(byte)(a.Length>2?a[2]^255:0)}).Count!=0)throw new Exception("Stale ping accepted");
        if(Parse(1,0x1004,new byte[]{15,2},new byte[]{73,4,0,0}).Percent!=73)throw new Exception("HID++ percent");
        if(Parse(1,0x1004,new byte[]{15,0},new byte[]{0,4,0,0}).Percent.HasValue)throw new Exception("HID++ level is not percentage");
        if(Parse(1,0x1000,null,new byte[]{0,0,1}).Percent.HasValue||Parse(1,0x1000,null,new byte[]{0,0,1}).Charge!="正在充电")throw new Exception("HID++ charge unknown");
        if(Parse(1,0x1000,null,new byte[]{0,0,0}).Percent!=0||Parse(1,0x1000,null,new byte[]{0,0,3}).Percent!=100||Parse(1,0x1000,null,new byte[]{101,0,0})!=null)throw new Exception("HID++ boundaries");
        byte[] r={0x11,2,4,0x1a,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0};if(!Matches(r,20,2,4,0x10)||Matches(r,20,1,4,0x10)||Matches(r,19,2,4,0x10))throw new Exception("HID++ matching");
        var fixture=Probe((s,f,n,a)=>{if(s!=2)throw new IOException();if(f==0&&n==0x10)return new byte[]{2,0,a[2]};if(f==0)return new byte[]{(byte)(a[0]==0?0:7)};if(n==0)return new byte[]{15,2};return new byte[]{61,4,1,1};});if(fixture.Count!=1||fixture[0].Slot!=2||fixture[0].Percent!=61||fixture[0].Charge!="正在充电")throw new Exception("HID++ discovery fixture");
    }
}
