using System;

namespace PSCCMClient.Core.Connection
{
    /// <summary>The client ran a method and returned a failure code.</summary>
    public sealed class CCMMethodException : Exception
    {
        public CCMMethodException(string method, long returnValue)
            : base($"{method} failed with return value {returnValue} (0x{returnValue & 0xFFFFFFFF:X8}).")
        {
            ReturnValue = returnValue;
        }

        public long ReturnValue { get; }

        /// <summary>Throws unless the method returned 0. A missing return value is a failure too.</summary>
        internal static void ThrowIfFailed(string method, CCMInstance result)
        {
            var returnValue = result.GetInteger("ReturnValue")
                ?? throw new InvalidOperationException($"{method} did not return a ReturnValue.");
            if (returnValue != 0)
            {
                throw new CCMMethodException(method, returnValue);
            }
        }
    }
}
