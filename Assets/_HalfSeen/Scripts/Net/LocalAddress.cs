using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace HalfSeen.Net
{
    /// <summary>Finds the IPv4 addresses other laptops on the LAN can reach.</summary>
    public static class LocalAddress
    {
        public static string Describe()
        {
            var found = new List<string>();
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;

                // Virtual adapters (VirtualBox, WSL) normally have no gateway.
                IPInterfaceProperties ip = nic.GetIPProperties();
                if (!HasIPv4Gateway(ip)) continue;

                foreach (UnicastIPAddressInformation a in ip.UnicastAddresses)
                {
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                        found.Add(a.Address.ToString());
                }
            }
            return found.Count > 0 ? string.Join("  or  ", found) : "127.0.0.1";
        }

        private static bool HasIPv4Gateway(IPInterfaceProperties ip)
        {
            foreach (GatewayIPAddressInformation g in ip.GatewayAddresses)
            {
                if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))
                    return true;
            }
            return false;
        }
    }
}
