using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using WirelessKitAddon.Lib;
using WirelessKitAddon.Lib.RPC;
#if OTD06
using OpenTabletDriver.Plugin.DependencyInjection;
using WirelessKitAddon.Bluetooth;
#endif

namespace WirelessKitAddon
{
    [PluginName("Wireless Kit Daemon")]
    public sealed class WirelessKitDaemon : WirelessKitDaemonBase, ITool
    {
        public WirelessKitDaemon()
        {
            _rpcServer ??= new RpcServer<WirelessKitDaemonBase>("WirelessKitDaemon", this);
            Instance ??= this;
        }

#if OTD06
        [Resolved]
        public IDriver? Driver { get; set; }

#endif
        #region Methods

        public override bool Initialize()
        {
#if OTD06
            BluetoothTabletHub.Connect(Driver);

#endif
            if (_rpcServer != null)
            {
                base.Initialize();
                _ = Task.Run(_rpcServer.MainAsync);
            }

            return true;
        }

        public void Dispose() => _rpcServer.Dispose();

        #endregion
    }
}