using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<NetworkInterfaceInfo> networkInterfaces;
        private ObservableCollection<UrlHistoryItem> urlHistory;

        public MainWindow()
        {
            InitializeComponent();
            LoadNetworkInterfaces();
            InitializeUrlHistory();
        }

        private void LoadNetworkInterfaces()
        {
            networkInterfaces = new ObservableCollection<NetworkInterfaceInfo>();

            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                var ipProps = ni.GetIPProperties();
                var ipAddress = ipProps.UnicastAddresses
                    .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork);

                var interfaceInfo = new NetworkInterfaceInfo
                {
                    Name = ni.Name,
                    IPAddress = ipAddress?.Address.ToString() ?? "Нет IP",
                    SubnetMask = ipAddress?.IPv4Mask.ToString() ?? "Нет маски",
                    MACAddress = BitConverter.ToString(ni.GetPhysicalAddress().GetAddressBytes()),
                    Status = ni.OperationalStatus,
                    Speed = ni.Speed,
                    InterfaceType = ni.NetworkInterfaceType,
                    Description = ni.Description
                };

                networkInterfaces.Add(interfaceInfo);
            }

            NetworkInterfacesListView.ItemsSource = networkInterfaces;
        }

        private void NetworkInterfacesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NetworkInterfacesListView.SelectedItem is NetworkInterfaceInfo selectedInterface)
            {
                IpAddressText.Text = selectedInterface.IPAddress;
                SubnetMaskText.Text = selectedInterface.SubnetMask;
                MacAddressText.Text = selectedInterface.MACAddress;
                StatusText.Text = selectedInterface.Status.ToString();
                SpeedText.Text = selectedInterface.Speed > 0
                    ? $"{selectedInterface.Speed / 1000000} Мбит/с"
                    : "Неизвестно";
                InterfaceTypeText.Text = selectedInterface.InterfaceType.ToString();
            }
        }

        private void InitializeUrlHistory()
        {
            urlHistory = new ObservableCollection<UrlHistoryItem>();
            UrlHistoryListView.ItemsSource = urlHistory;
        }

        private async void AnalyzeUrlButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();

            if (string.IsNullOrEmpty(url))
            {
                MessageBox.Show("Введите URL для анализа", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                {
                    url = "http://" + url;
                }

                Uri uri = new Uri(url);

                SchemeText.Text = uri.Scheme;
                HostText.Text = uri.Host;
                PortText.Text = uri.Port.ToString();
                PathText.Text = string.IsNullOrEmpty(uri.AbsolutePath) ? "/" : uri.AbsolutePath;
                QueryText.Text = string.IsNullOrEmpty(uri.Query) ? "Нет" : uri.Query;
                FragmentText.Text = string.IsNullOrEmpty(uri.Fragment) ? "Нет" : uri.Fragment;

                AddressTypeText.Text = GetAddressType(uri.Host);

                await GetDnsInfo(uri.Host);

                StatusTextBlock.Text = $"Анализ URL завершен: {url}";
            }
            catch (UriFormatException)
            {
                MessageBox.Show("Некорректный формат URL", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при анализе URL: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetAddressType(string host)
        {
            if (IPAddress.TryParse(host, out IPAddress ipAddress))
            {
                if (IPAddress.IsLoopback(ipAddress))
                    return "Loopback (локальный)";
                else if (ipAddress.AddressFamily == AddressFamily.InterNetwork)
                {
                    byte[] bytes = ipAddress.GetAddressBytes();
                    if (bytes[0] == 10 ||
                        (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                        (bytes[0] == 192 && bytes[1] == 168))
                        return "Локальный (частный)";
                }
                return "Публичный";
            }
            else
            {
                return "Публичный (домен)";
            }
        }

        private async Task GetDnsInfo(string host)
        {
            try
            {
                DnsText.Text = "Получение информации...";
                var addresses = await Dns.GetHostAddressesAsync(host);
                DnsText.Text = string.Join(", ", addresses.Select(a => a.ToString()));
            }
            catch (Exception)
            {
                DnsText.Text = "Не удалось получить DNS информацию";
            }
        }

        private async void PingButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text.Trim();

            if (string.IsNullOrEmpty(url))
            {
                MessageBox.Show("Введите URL для проверки", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                {
                    url = "http://" + url;
                }
                Uri uri = new Uri(url);
                string host = uri.Host;

                Ping ping = new Ping();
                PingButton.IsEnabled = false;
                PingButton.Content = "Пингую...";
                StatusTextBlock.Text = $"Пингую {host}...";

                PingReply reply = await ping.SendPingAsync(host, 3000);

                bool isReachable = reply.Status == IPStatus.Success;

                urlHistory.Add(new UrlHistoryItem
                {
                    Url = url,
                    CheckedAt = DateTime.Now,
                    IsReachable = isReachable,
                    HostName = host
                });

                string pingResult = isReachable
                    ? $"Успешно (время: {reply.RoundtripTime} мс)"
                    : $"Недоступен: {reply.Status}";

                MessageBox.Show($"Результат ping для {host}: {pingResult}",
                    "Результат Ping", MessageBoxButton.OK,
                    isReachable ? MessageBoxImage.Information : MessageBoxImage.Warning);

                StatusTextBlock.Text = pingResult;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при пинге: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                PingButton.IsEnabled = true;
                PingButton.Content = "Ping";
            }
        }

        private void UrlHistoryListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (UrlHistoryListView.SelectedItem is UrlHistoryItem selectedItem)
            {
                UrlTextBox.Text = selectedItem.Url;
                AnalyzeUrlButton_Click(sender, e);
            }
        }

        private void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            urlHistory.Clear();
            StatusTextBlock.Text = "История очищена";
        }
    }
}