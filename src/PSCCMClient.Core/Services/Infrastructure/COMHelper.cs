using System;
using System.Reflection;

namespace PSCCMClient.Core.Services.Infrastructure
{
    /// <summary>
    /// Helper class for safe COM object operations (local operations only)
    /// </summary>
    public static class COMHelper
    {
        /// <summary>
        /// Safely invokes a COM object method
        /// </summary>
        /// <param name="progId">COM object ProgID (e.g., "Microsoft.SMS.Client")</param>
        /// <param name="methodName">Method name to invoke</param>
        /// <param name="parameters">Method parameters</param>
        /// <returns>Method result or null</returns>
        /// <exception cref="InvalidOperationException">Thrown when COM object cannot be created</exception>
        public static object? InvokeMethod(string progId, string methodName, params object?[] parameters)
        {
            try
            {
                var comType = Type.GetTypeFromProgID(progId);
                if (comType == null)
                {
                    throw new InvalidOperationException($"Could not get COM type for ProgID: {progId}");
                }

                var comInstance = Activator.CreateInstance(comType);
                if (comInstance == null)
                {
                    throw new InvalidOperationException($"Could not create COM instance for ProgID: {progId}");
                }

                try
                {
                    return comInstance.GetType().InvokeMember(
                        methodName,
                        BindingFlags.InvokeMethod,
                        null,
                        comInstance,
                        parameters
                    );
                }
                finally
                {
                    // Release COM object
                    if (System.Runtime.InteropServices.Marshal.IsComObject(comInstance))
                    {
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(comInstance);
                    }
                }
            }
            catch (Exception ex)
            {
                // Reflection hides the COM error in a TargetInvocationException
                ex = (ex as TargetInvocationException)?.InnerException ?? ex;
                throw new InvalidOperationException($"Failed to invoke COM method '{methodName}' on '{progId}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Checks if a COM object is available for the specified ProgID
        /// </summary>
        /// <param name="progId">COM object ProgID</param>
        /// <returns>True if COM object is available</returns>
        public static bool IsAvailable(string progId)
        {
            return Type.GetTypeFromProgID(progId) != null;
        }

        /// <summary>
        /// Common ProgIDs used by CCM services
        /// </summary>
        public static class ProgIds
        {
            public const string SMSClient = "Microsoft.SMS.Client";
            public const string TSEnvironment = "Microsoft.SMS.TSEnvironment";
        }
    }
}
