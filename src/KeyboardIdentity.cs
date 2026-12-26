using System;
static class KeyboardIdentity {
    public static string Resolve(string product,string selected="") {
        if(selected=="HI75C"||selected=="HI98 Pro")return selected;
        string value=(product??"").Replace(" ","").Replace("-","").Replace("_","");
        if(value.IndexOf("HI75C",StringComparison.OrdinalIgnoreCase)>=0)return "HI75C";
        if(value.IndexOf("HI98",StringComparison.OrdinalIgnoreCase)>=0)return "HI98 Pro";
        return "LEOBOG 键盘（型号未确认）";
    }
    public static void Verify(){if(Resolve("LEOBOG HI75C Pro")!="HI75C"||Resolve("2.4G Wireless Receiver")=="HI98 Pro"||Resolve("", "HI75C")!="HI75C"||Resolve("Hi98 Pro")!="HI98 Pro")throw new Exception("Shared keyboard VID must not imply model");}
}
