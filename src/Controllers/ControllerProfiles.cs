using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal sealed class ControllerProfiles {
    sealed class Profile {
        public string name { get; set; }
        public string vendorId { get; set; }
        public string productId { get; set; }
        public Dictionary<string,string> buttons { get; set; }
    }
    sealed class Catalog {
        public Dictionary<string,Profile> controllers { get; set; }
    }
    internal static readonly ControllerProfiles Current=new ControllerProfiles(
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources","controllers","controller-profiles.json"));
    readonly Dictionary<string,Profile> devices=new Dictionary<string,Profile>(StringComparer.OrdinalIgnoreCase);

    internal ControllerProfiles(string path) {
        try {
            var data=new JavaScriptSerializer().Deserialize<Catalog>(File.ReadAllText(path));
            if(data==null || data.controllers==null) return;
            foreach(var profile in data.controllers.Values) {
                if(profile==null || String.IsNullOrWhiteSpace(profile.name) || profile.buttons==null) continue;
                string id=profile.vendorId+":"+profile.productId;
                if(Regex.IsMatch(id,@"\A[0-9a-fA-F]{4}:[0-9a-fA-F]{4}\z") && !devices.ContainsKey(id))
                    devices.Add(id,profile);
            }
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
          catch(ArgumentException) {} catch(InvalidOperationException) {}
    }

    internal string Name(string id) {
        Profile device;
        return devices.TryGetValue(id,out device) ? device.name : "";
    }
    internal string ButtonKey(string id,int number) {
        Profile device;
        string key;
        if(number<1 || number>32 || !devices.TryGetValue(id,out device) ||
           !device.buttons.TryGetValue(number.ToString(System.Globalization.CultureInfo.InvariantCulture),out key)
           || String.IsNullOrWhiteSpace(key)) return "";
        return key;
    }
}
