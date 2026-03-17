using System;

namespace NetworkAnalyzer.Models
{
    public class UrlHistoryItem
    {
        public string Url { get; set; }
        public DateTime CheckedAt { get; set; }
        public bool IsReachable { get; set; }
        public string HostName { get; set; }
    }
}