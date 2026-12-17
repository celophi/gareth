using System.CommandLine;

namespace Gareth.Tools.Phones;

public static class PhoneOptions
{
    public static Option<string?> CreateDevice() => new("--device")
    {
        Description = "The serial number of the phone, from adb devices. Only needed when several are connected.",
    };

    public static Option<string> CreateAdb() => new("--adb")
    {
        Description = "The adb program, from Android's Platform Tools.",
        DefaultValueFactory = _ => "adb",
    };
}
