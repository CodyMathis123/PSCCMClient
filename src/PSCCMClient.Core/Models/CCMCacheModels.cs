using System;

namespace PSCCMClient.Core.Models
{
    /// <summary>Cache settings (CacheConfig).</summary>
    public class CCMCacheInfo
    {
        public string ComputerName { get; set; } = "";
        public string? Location { get; set; }

        /// <summary>Size limit in MB.</summary>
        public long? Size { get; set; }
    }

    /// <summary>An item in the cache (CacheInfoEx).</summary>
    public class CCMCacheContent
    {
        public string ComputerName { get; set; } = "";
        public string? ContentId { get; set; }
        public string? ContentVersion { get; set; }
        public string? Location { get; set; }
        public DateTime? LastReferenceTime { get; set; }
        public long? ReferenceCount { get; set; }
        public long? ContentSize { get; set; }
        public bool? ContentComplete { get; set; }
        public string? CacheElementId { get; set; }
    }
}
