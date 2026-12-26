using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
public class DeviceNameAlias {public string Id,Name;}
static class DeviceNames {
    public static string Get(List<DeviceNameAlias> values,string id,string automatic){if(values!=null)foreach(var item in values)if(item!=null&&String.Equals(item.Id,id,StringComparison.OrdinalIgnoreCase)&&!String.IsNullOrWhiteSpace(item.Name))return item.Name;return automatic;}
    public static void Set(List<DeviceNameAlias> values,string id,string text){if(String.IsNullOrEmpty(id))throw new ArgumentException("Device ID required");text=(text??"").Trim();if(text.Length>40)throw new ArgumentException("名称最多 40 个字符");foreach(char c in text)if(Char.IsControl(c))throw new ArgumentException("名称不能包含控制字符");values.RemoveAll(item=>item==null||String.Equals(item.Id,id,StringComparison.OrdinalIgnoreCase));if(text.Length>0)values.Add(new DeviceNameAlias {Id=id,Name=text});}
    public static void Verify(){var settings=new Preferences();Set(settings.DeviceNames,"usb:one","我的键盘");Set(settings.DeviceNames,"usb:two","GPW 2");if(Get(settings.DeviceNames,"usb:one","auto")!="我的键盘"||Get(settings.DeviceNames,"usb:three","auto")!="auto")throw new Exception("Alias isolation");using(var stream=new MemoryStream()){var serializer=new XmlSerializer(typeof(Preferences));serializer.Serialize(stream,settings);stream.Position=0;var restored=(Preferences)serializer.Deserialize(stream);if(Get(restored.DeviceNames,"USB:ONE","auto")!="我的键盘")throw new Exception("Alias persistence");Set(restored.DeviceNames,"usb:one","");if(Get(restored.DeviceNames,"usb:one","HI75C")!="HI75C"||Get(restored.DeviceNames,"usb:two","auto")!="GPW 2")throw new Exception("Alias reset");}Set(settings.DeviceNames,"usb:one","新名字");if(settings.DeviceNames.Count!=2)throw new Exception("Alias duplicate");}
}
