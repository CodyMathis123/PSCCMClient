using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PSCCMClient.Core.Connection;
using PSCCMClient.Core.Models;

namespace PSCCMClient.Core.Services
{
    /// <summary>
    /// The client cache. It is read from WMI, and changed through the client's COM object: changing the WMI instances
    /// would bypass the client and leave files behind.
    /// </summary>
    public sealed class CCMCacheService
    {
        private const string ProgId = "UIResource.UIResourceMgr";

        private readonly ICCMConnection _connection;

        public CCMCacheService(ICCMConnection connection) => _connection = connection;

        /// <summary>Gets the cache settings, null when the client has none.</summary>
        public CCMCacheInfo? GetCacheInfo() =>
            _connection.Query(CCMNamespaces.Cache, "SELECT * FROM CacheConfig")
                .Select(source => new CCMCacheInfo
                {
                    ComputerName = _connection.ComputerName,
                    Location = source.GetString("Location"),
                    Size = source.GetInteger("Size")
                })
                .FirstOrDefault();

        /// <summary>Gets what is in the cache.</summary>
        public IReadOnlyList<CCMCacheContent> GetCacheContent() =>
            _connection.Query(CCMNamespaces.Cache, "SELECT * FROM CacheInfoEx")
                .Select(source => new CCMCacheContent
                {
                    ComputerName = _connection.ComputerName,
                    ContentId = source.GetString("ContentId"),
                    ContentVersion = source.GetString("ContentVer"),
                    Location = source.GetString("Location"),
                    LastReferenceTime = source.GetDate("LastReferenced"),
                    ReferenceCount = source.GetInteger("ReferenceCount"),
                    ContentSize = source.GetInteger("ContentSize"),
                    ContentComplete = source.GetBoolean("ContentComplete"),
                    CacheElementId = source.GetString("CacheID")
                })
                .ToList();

        /// <summary>
        /// Moves the cache to the ccmcache folder in <paramref name="location"/>, which may include "ccmcache" itself.
        /// Returns false when it was already there.
        /// </summary>
        public bool SetCacheLocation(string location)
        {
            var parent = Regex.Replace(location.TrimEnd('\\'), @"(\A|\\)ccmcache\z", "", RegexOptions.IgnoreCase);
            if (!Regex.IsMatch(parent, @"\A[A-Za-z]:(\\|\z)"))
            {
                throw new ArgumentException($"'{location}' is not a local path with a drive.", nameof(location));
            }

            var target = parent + @"\ccmcache";
            if (IsLocation(target))
            {
                return false;
            }

            // "C:" alone would mean the current directory of that drive
            _connection.SetComProperty(ProgId, "GetCacheInfo", "Location", parent.Length == 2 ? parent + "\\" : parent);
            return IsLocation(target) ? true : throw new InvalidOperationException($"The client did not change the cache location to {target}.");
        }

        /// <summary>Sets the size limit. Returns false when it already had that size.</summary>
        public bool SetCacheSize(int sizeInMB)
        {
            if (sizeInMB < 1 || sizeInMB > 99999)
            {
                throw new ArgumentOutOfRangeException(nameof(sizeInMB), sizeInMB, "The size must be 1 to 99999 MB.");
            }

            if (GetCacheInfo()?.Size == sizeInMB)
            {
                return false;
            }

            _connection.SetComProperty(ProgId, "GetCacheInfo", "TotalSize", sizeInMB);
            return GetCacheInfo()?.Size == sizeInMB ? true : throw new InvalidOperationException($"The client did not change the cache size to {sizeInMB} MB.");
        }

        /// <summary>Removes an item from <see cref="GetCacheContent"/> together with its files.</summary>
        /// <param name="content">The item.</param>
        /// <param name="force">Removes it even if it is marked as persistent.</param>
        public void RemoveCacheContent(CCMCacheContent content, bool force = false)
        {
            if (string.IsNullOrEmpty(content.CacheElementId))
            {
                throw new ArgumentException("The content has no cache element ID.", nameof(content));
            }

            if (force)
            {
                _connection.InvokeCom(ProgId, "GetCacheInfo.DeleteCacheElementEx", content.CacheElementId, 1);
            }
            else
            {
                _connection.InvokeCom(ProgId, "GetCacheInfo.DeleteCacheElement", content.CacheElementId);
            }
        }

        /// <summary>Repairs doubled separators and repeated ccmcache folders. Returns false when nothing was wrong.</summary>
        public bool RepairCacheLocation()
        {
            var current = GetCacheInfo()?.Location ?? throw new InvalidOperationException("The client has no cache location.");
            var repaired = Regex.Replace(current.Replace(@"\\", @"\"), @"(ccmcache\\?)+", "ccmcache", RegexOptions.IgnoreCase);
            return !string.Equals(repaired, current, StringComparison.OrdinalIgnoreCase) && SetCacheLocation(repaired);
        }

        private bool IsLocation(string path) => string.Equals(GetCacheInfo()?.Location, path, StringComparison.OrdinalIgnoreCase);
    }
}
