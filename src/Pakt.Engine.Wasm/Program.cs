using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Pakt.Engine.Json;

// The runtime needs an entry point; the work happens in the exports below.
return;

namespace Pakt.Engine.Wasm
{
    /// <summary>Calls JavaScript can make into the engine. JSON in, JSON out; see <see cref="JsonBridge"/>.</summary>
    [SupportedOSPlatform("browser")]
    public static partial class Exports
    {
        [JSExport]
        public static string Pack(string requestJson) => JsonBridge.Pack(requestJson);

        [JSExport]
        public static string CalculateDesi(string requestJson) => JsonBridge.CalculateDesi(requestJson);
    }
}
