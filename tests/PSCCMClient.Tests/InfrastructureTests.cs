using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using PSCCMClient.Core.Connection;
using Xunit;

namespace PSCCMClient.Tests
{
    public class CCMTargetTests
    {
        [Theory]
        [InlineData("user", null, "user", null)]
        [InlineData("user", "CORP", "user", "CORP")]
        [InlineData("CORP\\user", null, "user", "CORP")]
        [InlineData("CORP\\user", "OTHER", "user", "OTHER")]
        [InlineData("user@corp.local", "", "user@corp.local", null)]
        public void SplitUsername_SeparatesDomain(string username, string? domain, string expectedUser, string? expectedDomain)
        {
            Assert.Equal((expectedUser, expectedDomain), CCMTarget.SplitUsername(username, domain));
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData(" ", true)]
        [InlineData(".", true)]
        [InlineData("LOCALHOST", true)]
        [InlineData("some-other-machine", false)]
        public void IsLocal_RecognisesLocalNames(string? name, bool expected)
        {
            Assert.Equal(expected, new CCMTarget(name).IsLocal);
        }
    }

    public class RegistryHelperTests
    {
        [Theory]
        [InlineData("HKEY_LOCAL_MACHINE", 0x80000002u)]
        [InlineData("hklm", 0x80000002u)]
        [InlineData("HKEY_DYN_DATA", 0x80000006u)]
        public void GetHiveValue_MapsKnownHives(string hive, uint expected)
        {
            Assert.Equal(expected, RegistryHelper.GetHiveValue(hive));
        }

        [Theory]
        [InlineData("HKEY_LOCAL_MACHNE")]
        [InlineData("")]
        [InlineData(null)]
        public void GetHiveValue_RejectsUnknownHives(string? hive)
        {
            Assert.Throws<ArgumentException>(() => RegistryHelper.GetHiveValue(hive!));
        }

        [Theory]
        [InlineData(1, "GetStringValue", "sValue")]
        [InlineData(2, "GetExpandedStringValue", "sValue")]
        [InlineData(3, "GetBinaryValue", "uValue")]
        [InlineData(4, "GetDWORDValue", "uValue")]
        [InlineData(7, "GetMultiStringValue", "sValue")]
        [InlineData(11, "GetQWORDValue", "uValue")]
        public void GetReadMethod_MatchesPowerShellMap(int type, string method, string property)
        {
            Assert.Equal((method, property), RegistryHelper.GetReadMethod(type));
        }

        [Fact]
        public void GetWriteMethod_MatchesPowerShellMapAndConverts()
        {
            Assert.Equal(("SetStringValue", "sValue", (object)"5"), RegistryHelper.GetWriteMethod("String", 5));
            Assert.Equal(("SetExpandedStringValue", "sValue", (object)"%TEMP%"), RegistryHelper.GetWriteMethod("ExpandedString", "%TEMP%"));
            Assert.Equal(("SetDWORDValue", "uValue", (object)1u), RegistryHelper.GetWriteMethod("dword", 1));
            Assert.Equal(("SetQWORDValue", "uValue", (object)5000000000ul), RegistryHelper.GetWriteMethod("QWORD", 5000000000L));
            Assert.Equal(new[] { "a", "b" }, Assert.IsType<string[]>(RegistryHelper.GetWriteMethod("MultiString", new[] { "a", "b" }).Value));
            Assert.Equal(new[] { "a" }, Assert.IsType<string[]>(RegistryHelper.GetWriteMethod("MultiString", "a").Value));
            Assert.Equal(new byte[] { 1, 255 }, Assert.IsType<byte[]>(RegistryHelper.GetWriteMethod("Binary", new object[] { 1, 255 }).Value));
        }

        [Fact]
        public void GetWriteMethod_RejectsWhatItCannotWrite()
        {
            Assert.Throws<ArgumentException>(() => RegistryHelper.GetWriteMethod("REG_NONE", "x"));
            Assert.Throws<ArgumentException>(() => RegistryHelper.GetWriteMethod("String", new[] { "a", "b" }));
            Assert.Throws<OverflowException>(() => RegistryHelper.GetWriteMethod("DWORD", -1));
        }

        [Fact]
        public void GetValue_WhenWmiFails_Throws()
        {
            // The host name cannot resolve (RFC 2606), and off Windows WMI itself is missing
            Assert.ThrowsAny<Exception>(() => RegistryHelper.GetValue(new CCMTarget("host.invalid"), "HKLM", "SOFTWARE", "x"));
        }
    }

    /// <summary>Real registry access through WMI, inside a throwaway key of the current user.</summary>
    public class RegistryHelperWindowsTests
    {
        private const string Hive = "HKEY_CURRENT_USER";
        private static readonly CCMTarget Local = new CCMTarget(".");

        [WindowsFact]
        public void SetValue_ThenGetValue_RoundTripsEveryType()
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            var key = @"Software\PSCCMClientTests-" + Guid.NewGuid().ToString("N");
            Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key).Dispose();
            try
            {
                Assert.False(RegistryHelper.SetValue(Local, Hive, key, "Text", "a", "String", force: false));
                Assert.Null(RegistryHelper.GetValue(Local, Hive, key, "Text"));

                void Check(string name, string type, object value, object expected)
                {
                    Assert.True(RegistryHelper.SetValue(Local, Hive, key, name, value, type, force: true));
                    Assert.Equal(expected, RegistryHelper.GetValue(Local, Hive, key, name));
                }

                Check("Text", "String", "a", "a");
                Check("Expanded", "ExpandedString", "%SystemRoot%", Environment.ExpandEnvironmentVariables("%SystemRoot%"));
                Check("Binary", "Binary", new byte[] { 1, 255 }, new byte[] { 1, 255 });
                Check("Number", "DWORD", uint.MaxValue, uint.MaxValue);
                Check("Multi", "MultiString", new[] { "a", "b" }, new[] { "a", "b" });
                Check("Big", "QWORD", ulong.MaxValue, ulong.MaxValue);

                Assert.True(RegistryHelper.SetValue(Local, Hive, key, "TEXT", "b", "String", force: false));
                Assert.Equal("b", RegistryHelper.GetValue(Local, Hive, key, "text"));
                Assert.Null(RegistryHelper.GetValue(Local, Hive, key + "-missing", "Text"));
                Assert.Throws<InvalidOperationException>(() => RegistryHelper.SetValue(Local, Hive, key + "-missing", "Text", "a", "String", force: true));
            }
            finally
            {
                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(key);
            }
        }
    }

    public class RemoteCOMHelperTests
    {
        private const int Timeout = 30000;

        // Stands in for the COM object. Echo returns its arguments so that quoting can be checked.
        private const string FakeCom = @"
function New-Object { param($ComObject)
    $com = [pscustomobject]@{ }
    $com | Add-Member ScriptMethod GetAssignedSite { 'PS1' }
    $com | Add-Member ScriptMethod IsClientOnInternet { $false }
    $com | Add-Member ScriptMethod SetAssignedSite { }
    $com | Add-Member ScriptMethod Echo { ($args | ForEach-Object { if ($null -eq $_) { 'null' } else { $_.GetType().Name + '=' + $_ } }) -join '|' }
    $com | Add-Member ScriptMethod Number { 42 }
    $inner = [pscustomobject]@{ Size = 1 }
    $inner | Add-Member ScriptMethod Twice { param($n) 2 * $n }
    $global:inner = $inner
    $com | Add-Member ScriptMethod GetInner { $global:inner }
    $com | Add-Member ScriptMethod Fail { throw 'Zugriff verweigert ü' }
    $com
}
";

        private static object? Run(string method, params object?[] parameters) => Run(method, false, "", parameters);

        private static object? Run(string method, bool setProperty, string after, object?[] parameters)
        {
            var pipeName = Guid.NewGuid().ToString();
            var script = FakeCom + RemoteCOMHelper.BuildScript(pipeName, "Microsoft.SMS.Client", method, parameters, Timeout, setProperty) + after;
            var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? "powershell" : "pwsh", "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script)))
            {
                UseShellExecute = false
            };
            using var process = Process.Start(start)!;
            try
            {
                return RemoteCOMHelper.ParseResponse(RemoteCOMHelper.ReadResponse(new CCMTarget("."), pipeName, Timeout));
            }
            finally
            {
                if (!process.WaitForExit(Timeout))
                {
                    process.Kill();
                }
            }
        }

        [Fact]
        public void Script_ReturnsTypedResultsThroughThePipe()
        {
            Assert.Equal("PS1", Run("GetAssignedSite"));
            Assert.Equal(false, Run("IsClientOnInternet"));
            Assert.Equal(42, Run("Number"));
            Assert.Null(Run("SetAssignedSite", "PS1", 0));
        }

        [Fact]
        public void Script_PassesParametersWithoutInterpretingThem()
        {
            const string hostile = "it's \u2019; $(throw 'x') `n \" ü";
            Assert.Equal($"String={hostile}|Int32=1|Boolean=True|null", Run("Echo", hostile, 1, true, null));
        }

        [Fact]
        public void Script_CallsMethodsOfReturnedObjects()
        {
            Assert.Equal(42, Run("GetInner.Twice", 21));
        }

        [Fact]
        public void Script_SetsPropertiesOfReturnedObjects()
        {
            var file = System.IO.Path.GetTempFileName();
            try
            {
                Assert.Null(Run("GetInner.Size", true, $"[IO.File]::WriteAllText('{file}', $global:inner.Size)", new object?[] { 5 }));
                Assert.Equal("5", System.IO.File.ReadAllText(file));
            }
            finally
            {
                System.IO.File.Delete(file);
            }
        }

        [Fact]
        public void Script_ReportsTheMethodsError()
        {
            var error = Assert.Throws<InvalidOperationException>(() => Run("Fail"));
            Assert.Contains("Zugriff verweigert ü", error.Message);
        }

        [WindowsFact]
        public void InvokeMethod_StartsPowerShellThroughWmiAndCallsRealCom()
        {
            var result = RemoteCOMHelper.InvokeMethod(new CCMTarget("."), "Scripting.FileSystemObject", "FolderExists",
                new object?[] { Environment.SystemDirectory }, Timeout);
            Assert.Equal(true, result);
        }

        [WindowsFact]
        public void LocalCom_ReturnsTheSameAndReportsErrors()
        {
            Assert.Equal(true, COMHelper.InvokeMethod("Scripting.FileSystemObject", "FolderExists", Environment.SystemDirectory));
            Assert.Throws<InvalidOperationException>(() => COMHelper.InvokeMethod("Scripting.FileSystemObject", "GetFile", @"C:\does\not\exist"));
            Assert.Throws<InvalidOperationException>(() => COMHelper.InvokeMethod("PSCCMClient.NoSuchClass", "X"));
        }

        [Fact]
        public void ReadResponse_WithoutAServer_SaysTheMethodWasNotCalled()
        {
            var error = Assert.Throws<InvalidOperationException>(() => RemoteCOMHelper.ReadResponse(new CCMTarget("."), Guid.NewGuid().ToString(), 200));
            Assert.Contains("was not called", error.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void ParseResponse_WithNoLine_Throws(string? response)
        {
            Assert.Throws<InvalidOperationException>(() => RemoteCOMHelper.ParseResponse(response));
        }

        [Theory]
        [InlineData("X'; evil", "Method")]
        [InlineData("X.Y", "Method(); evil")]
        public void BuildScript_RejectsNamesThatAreNotIdentifiers(string progId, string method)
        {
            Assert.Throws<ArgumentException>(() => RemoteCOMHelper.BuildScript("pipe", progId, method, null, 1));
        }
    }

    public class CCMConnectionTests
    {
        [Fact]
        public void Query_WhenItFails_Throws()
        {
            Assert.ThrowsAny<Exception>(() => new CCMConnection("host.invalid").Query(@"root\ccm", "SELECT * FROM CCM_Client"));
        }

        [WindowsFact]
        public void Query_ConvertsValuesAndTellsNothingFoundFromFailure()
        {
            var connection = new CCMConnection();
            var system = Assert.Single(connection.Query(@"root\cimv2", "SELECT Caption, LastBootUpTime, MUILanguages FROM Win32_OperatingSystem"));
            Assert.Contains("Windows", system.GetString("caption"));
            Assert.InRange(system.GetDate("LastBootUpTime")!.Value, DateTime.Now.AddYears(-1), DateTime.Now);
            Assert.NotEmpty(system.GetStrings("MUILanguages")!);
            Assert.Empty(connection.Query(@"root\cimv2", "SELECT Name FROM Win32_Process WHERE ProcessId = 1"));
            Assert.ThrowsAny<Exception>(() => connection.Query(@"root\cimv2", "SELECT * FROM NoSuchClass"));
        }

        [WindowsFact]
        public void InvokeMethod_PassesArgumentsAndReturnsOutput()
        {
            var result = new CCMConnection().InvokeMethod(@"root\cimv2", "StdRegProv", "GetStringValue", new Dictionary<string, object?>
            {
                ["hDefKey"] = 0x80000002u,
                ["sSubKeyName"] = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                ["sValueName"] = "ProductName"
            });
            Assert.Equal(0, result.GetInteger("ReturnValue"));
            Assert.Contains("Windows", result.GetString("sValue"));
        }

        [WindowsFact]
        public void Wql_QuotedTextMatchesLiterally()
        {
            // A backslash and a LIKE wildcard have to survive quoting
            var connection = new CCMConnection();
            var path = Environment.SystemDirectory + @"\kernel32.dll";
            Assert.Single(connection.Query(@"root\cimv2", "SELECT Name FROM CIM_DataFile WHERE Name = " + Wql.Quote(path)));
            Assert.Empty(connection.Query(@"root\cimv2", "SELECT Name FROM Win32_Service WHERE Name LIKE " + Wql.StartsWith("%")));
            Assert.Empty(connection.Query(@"root\cimv2", "SELECT Name FROM Win32_Service WHERE Name = " + Wql.Quote("it's \\ \"x\"")));
        }
    }
}
