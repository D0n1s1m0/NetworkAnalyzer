using System.Net.NetworkInformation;

namespace NetworkAnalyzer.Models
{
    public class NetworkInterfaceInfo
    {
        public string Name { get; set; }
        public string IPAddress { get; set; }
        public string SubnetMask { get; set; }
        public string MACAddress { get; set; }
        public OperationalStatus Status { get; set; }
        public long Speed { get; set; }
        public NetworkInterfaceType InterfaceType { get; set; }
        public string Description { get; set; }
    }
}