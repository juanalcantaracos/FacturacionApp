namespace FacturacionApp.Services
{
    public static class ConfiguracionService
    {
        private const string IpKey = "server_ip";
        private const string PortKey = "server_port";
        private const string DefaultIp = "192.168.68.112";
        private const string DefaultPort = "5030";

        public static string ServerIp
        {
            get => Preferences.Default.Get(IpKey, DefaultIp);
            set => Preferences.Default.Set(IpKey, value);
        }

        public static string ServerPort
        {
            get => Preferences.Default.Get(PortKey, DefaultPort);
            set => Preferences.Default.Set(PortKey, value);
        }

        public static string BaseUrl => $"http://{ServerIp}:{ServerPort}/api/Lectura";
    }
}
