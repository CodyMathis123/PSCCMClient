using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PSCCMClient.Core.Connection
{
    /// <summary>Calls COM objects on this computer. Throws when a call fails.</summary>
    internal static class COMHelper
    {
        /// <summary>Calls a method. A dotted name calls the last method on the object that the methods before it return.</summary>
        public static object? InvokeMethod(string progId, string methodName, params object?[] parameters) =>
            Invoke(progId, methodName, BindingFlags.InvokeMethod, parameters);

        /// <summary>Sets a property. A dotted name works as in <see cref="InvokeMethod"/>.</summary>
        public static void SetProperty(string progId, string propertyName, object? value) =>
            Invoke(progId, propertyName, BindingFlags.SetProperty, new[] { value });

        private static object? Invoke(string progId, string memberName, BindingFlags kind, object?[] arguments)
        {
            object? current = null;
            try
            {
                var type = Type.GetTypeFromProgID(progId) ?? throw new InvalidOperationException("The class is not registered.");
                current = Activator.CreateInstance(type) ?? throw new InvalidOperationException("The object could not be created.");

                var path = memberName.Split('.');
                for (var i = 0; i < path.Length - 1; i++)
                {
                    var next = Call(current, path[i], BindingFlags.InvokeMethod, Array.Empty<object?>())
                        ?? throw new InvalidOperationException($"{path[i]} returned nothing.");
                    Release(current);
                    current = next;
                }

                return Call(current, path[path.Length - 1], kind, arguments);
            }
            catch (Exception ex)
            {
                // Reflection hides the COM error in a TargetInvocationException
                ex = (ex as TargetInvocationException)?.InnerException ?? ex;
                throw new InvalidOperationException($"COM call {progId}.{memberName} failed: {ex.Message}", ex);
            }
            finally
            {
                Release(current);
            }
        }

        private static object? Call(object target, string member, BindingFlags kind, object?[] arguments) =>
            target.GetType().InvokeMember(member, kind, null, target, arguments);

        private static void Release(object? instance)
        {
            if (instance != null && Marshal.IsComObject(instance))
            {
                Marshal.ReleaseComObject(instance);
            }
        }
    }
}
