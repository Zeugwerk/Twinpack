using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Twinpack.Configuration;
using Twinpack.Core;
using Twinpack.Engineering.Packages;
using Twinpack.Engineering.Plc;
using Twinpack.Engineering.Processes;

namespace TwinpackTests
{
    [TestClass]
    public class PlcProjectKindsTest
    {
        [DataTestMethod]
        [DataRow(@"C:\work\Plc1\Plc1.plcproj", PlcProjectKind.Classic)]
        [DataRow(@"Plc1.PLCPROJ", PlcProjectKind.Classic)]
        [DataRow(@"relative/dir/Untitled1.plcproj", PlcProjectKind.Classic)]
        [DataRow(@" Plc1.plcproj ", PlcProjectKind.Classic)]
        [DataRow(@"C:\work\Solution.tsproj", PlcProjectKind.Unknown)]
        [DataRow(@"C:\work\Plc1\Plc1.plcproj.bak", PlcProjectKind.Unknown)]
        [DataRow(@"plcproj", PlcProjectKind.Unknown)]
        [DataRow("", PlcProjectKind.Unknown)]
        [DataRow("   ", PlcProjectKind.Unknown)]
        [DataRow(null, PlcProjectKind.Unknown)]
        public void FromProjectFile(string path, PlcProjectKind expected)
        {
            Assert.AreEqual(expected, PlcProjectKinds.FromProjectFile(path));
        }

        [TestMethod]
        public void Unknown_IsTheDefault()
        {
            Assert.AreEqual(PlcProjectKind.Unknown, default(PlcProjectKind));
        }
    }

    [TestClass]
    public class CommandLineTest
    {
        [DllImport("shell32.dll", SetLastError = true)]
        static extern IntPtr CommandLineToArgvW([MarshalAs(UnmanagedType.LPWStr)] string commandLine, out int count);

        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr memory);

        static string[] Parse(string commandLine)
        {
            var argv = CommandLineToArgvW(commandLine, out var count);
            if (argv == IntPtr.Zero)
                throw new Win32Exception();

            try
            {
                var result = new string[count];
                for (var i = 0; i < count; i++)
                    result[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size));
                return result;
            }
            finally
            {
                LocalFree(argv);
            }
        }

        [DataTestMethod]
        [DataRow("plain", "plain")]
        [DataRow("with space", "\"with space\"")]
        [DataRow("", "\"\"")]
        [DataRow(null, "\"\"")]
        [DataRow("say \"hi\"", "\"say \\\"hi\\\"\"")]
        [DataRow(@"C:\path with space\", "\"C:\\path with space\\\\\"")]
        [DataRow(@"C:\no\space\", @"C:\no\space\")]
        public void Quote(string argument, string expected)
        {
            Assert.AreEqual(expected, CommandLine.Quote(argument));
        }

        [TestMethod]
        public void Join_ReadsBackUnchanged()
        {
            var arguments = new[]
            {
                "plain",
                "with space",
                "",
                "tab\there",
                "say \"hi\"",
                @"C:\path with space\",
                @"C:\trailing\\",
                @"back\\""slash",
                @"\\server\share\file.library",
                "--profile=TwinCAT PLC Control_Build_4026",
                "[{\"cmd\":\"sm.variant\",\"id\":1}]",
            };

            // CommandLineToArgvW treats the first token as the program name with simpler rules, so prepend one.
            var parsed = Parse("program.exe " + CommandLine.Join(arguments));

            CollectionAssert.AreEqual(arguments, parsed.Skip(1).ToArray());
        }

        [TestMethod]
        public void Join_EmptyOrNull()
        {
            Assert.AreEqual("", CommandLine.Join(null));
            Assert.AreEqual("", CommandLine.Join(new string[0]));
            Assert.AreEqual("a \"b c\"", CommandLine.Join(new[] { "a", "b c" }));
        }
    }

    [TestClass]
    public class ProcessRequestTest
    {
        [TestMethod]
        public void FileName_IsRequired()
        {
            foreach (var fileName in new[] { null, "", "  " })
                Assert.ThrowsException<ArgumentException>(() => new ProcessRequest(fileName, new string[0]), fileName ?? "null");
        }

        [TestMethod]
        public void Arguments_AreCopied()
        {
            var arguments = new List<string> { "a" };
            var request = new ProcessRequest("tool.exe", arguments);
            arguments.Add("b");

            CollectionAssert.AreEqual(new[] { "a" }, request.Arguments.ToArray());
            Assert.AreEqual(0, new ProcessRequest("tool.exe").Arguments.Count);
        }

        [TestMethod]
        public void ToString_QuotesForTheLog()
        {
            Assert.AreEqual("\"C:\\Program Files\\tool.exe\" --lib \"a b.library\"",
                new ProcessRequest(@"C:\Program Files\tool.exe", new[] { "--lib", "a b.library" }).ToString());
            Assert.AreEqual("tool.exe", new ProcessRequest("tool.exe").ToString());
        }

        [TestMethod]
        public void Defaults()
        {
            var request = new ProcessRequest("tool.exe");

            Assert.IsNull(request.WorkingDirectory);
            Assert.IsNull(request.Timeout);
            Assert.AreEqual(0, request.Environment.Count);
            Assert.IsNull(request.OnStandardOutputLine);
            Assert.IsNull(request.OnStandardErrorLine);
        }

        [TestMethod]
        public void Result_SucceededMeansExitCodeZero()
        {
            Assert.IsTrue(new ProcessResult(0, null, null, TimeSpan.Zero).Succeeded);
            Assert.IsFalse(new ProcessResult(1, "", "", TimeSpan.Zero).Succeeded);
            Assert.AreEqual("", new ProcessResult(0, null, null, TimeSpan.Zero).StandardOutput);
            Assert.AreEqual("", new ProcessResult(0, null, null, TimeSpan.Zero).StandardError);
        }
    }

    /// <summary>
    /// Runs cmd.exe and ping.exe, which every Windows machine has.
    /// </summary>
    [TestClass]
    public class ProcessRunnerTest
    {
        static readonly string Cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        static readonly string Ping = Path.Combine(Environment.SystemDirectory, "PING.EXE");

        static ProcessResult RunCmd(string command, Action<ProcessRequest> configure = null)
        {
            var request = new ProcessRequest(Cmd, new[] { "/d", "/c", command });
            configure?.Invoke(request);
            return ProcessRunner.Default.RunAsync(request, CancellationToken.None).GetAwaiter().GetResult();
        }

        static string[] Lines(string text)
        {
            return text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        }

        [TestMethod]
        public void ExitCode_IsReturnedNotThrown()
        {
            var result = RunCmd("exit 3");

            Assert.AreEqual(3, result.ExitCode);
            Assert.IsFalse(result.Succeeded);
        }

        [TestMethod]
        public void StandardOutputAndError_AreCollectedSeparately()
        {
            var result = RunCmd("echo out1& echo out2& echo err1 1>&2");

            Assert.AreEqual(0, result.ExitCode);
            Assert.IsTrue(result.Succeeded);
            CollectionAssert.AreEqual(new[] { "out1", "out2" }, Lines(result.StandardOutput));
            CollectionAssert.AreEqual(new[] { "err1 " }, Lines(result.StandardError));
            Assert.IsTrue(result.Duration > TimeSpan.Zero);
        }

        [TestMethod]
        public void Environment_IsAddedToTheInheritedOne()
        {
            var result = RunCmd("echo %TWINPACK_PROCESS_RUNNER_TEST%& echo %SystemRoot%",
                r => r.Environment["TWINPACK_PROCESS_RUNNER_TEST"] = "from the request");

            CollectionAssert.AreEqual(new[] { "from the request", Environment.GetEnvironmentVariable("SystemRoot") }, Lines(result.StandardOutput));
        }

        [TestMethod]
        public void WorkingDirectory_IsUsed()
        {
            var directory = Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\');
            var result = RunCmd("cd", r => r.WorkingDirectory = directory);

            Assert.AreEqual(directory, Lines(result.StandardOutput).Single(), true);
        }

        [TestMethod]
        public void LineCallbacks_SeeEachLine()
        {
            var output = new List<string>();
            var error = new List<string>();

            RunCmd("echo a& echo b& echo c 1>&2", r =>
            {
                r.OnStandardOutputLine = line => { lock (output) output.Add(line); };
                r.OnStandardErrorLine = line => { lock (error) error.Add(line); };
            });

            CollectionAssert.AreEqual(new[] { "a", "b" }, output);
            CollectionAssert.AreEqual(new[] { "c " }, error);
        }

        [TestMethod]
        public void FailingCallback_IsThrownAfterTheProgramExits()
        {
            var request = new ProcessRequest(Cmd, new[] { "/d", "/c", "echo a" })
            {
                OnStandardOutputLine = line => throw new InvalidDataException("callback failed on " + line),
            };

            var ex = Assert.ThrowsException<InvalidDataException>(() => ProcessRunner.Default.RunAsync(request, CancellationToken.None).GetAwaiter().GetResult());
            Assert.AreEqual("callback failed on a", ex.Message);
        }

        [TestMethod]
        public void Timeout_KillsTheProgram()
        {
            var request = new ProcessRequest(Ping, new[] { "-n", "30", "127.0.0.1" }) { Timeout = TimeSpan.FromMilliseconds(500) };
            var watch = Stopwatch.StartNew();

            Assert.ThrowsException<TimeoutException>(() => ProcessRunner.Default.RunAsync(request, CancellationToken.None).GetAwaiter().GetResult());
            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(15), $"took {watch.Elapsed}");
        }

        [TestMethod]
        public void Cancellation_KillsTheProgram()
        {
            var request = new ProcessRequest(Ping, new[] { "-n", "30", "127.0.0.1" });
            var watch = Stopwatch.StartNew();

            using (var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500)))
            {
                var ex = Assert.ThrowsException<OperationCanceledException>(() => ProcessRunner.Default.RunAsync(request, cts.Token).GetAwaiter().GetResult());
                Assert.AreEqual(cts.Token, ex.CancellationToken);
            }

            Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(15), $"took {watch.Elapsed}");
        }

        [TestMethod]
        public void AlreadyCancelled_DoesNotStart()
        {
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                Assert.ThrowsException<OperationCanceledException>(() =>
                    ProcessRunner.Default.RunAsync(new ProcessRequest(Cmd, new[] { "/d", "/c", "exit 0" }), cts.Token).GetAwaiter().GetResult());
            }
        }

        [TestMethod]
        public void MissingProgram_Throws()
        {
            var request = new ProcessRequest(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".exe"));

            Assert.ThrowsException<Win32Exception>(() => ProcessRunner.Default.RunAsync(request, CancellationToken.None).GetAwaiter().GetResult());
        }

        [TestMethod]
        public void NullRequest_Throws()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ProcessRunner.Default.RunAsync(null, CancellationToken.None));
        }

        [TestMethod]
        public async Task RunAsync_DoesNotBlockTheCaller()
        {
            var task = ProcessRunner.Default.RunAsync(new ProcessRequest(Ping, new[] { "-n", "2", "127.0.0.1" }), CancellationToken.None);

            Assert.IsFalse(task.IsCompleted);
            Assert.AreEqual(0, (await task).ExitCode);
        }
    }

    [TestClass]
    public class EngineeringPublicApiTest
    {
        [TestMethod]
        public void Contracts_ArePublic()
        {
            foreach (var type in new[]
            {
                typeof(PlcProjectKind), typeof(PlcProjectKinds),
                typeof(IProcessRunner), typeof(ProcessRequest), typeof(ProcessResult), typeof(CommandLine), typeof(ProcessRunner),
                typeof(IPackageInstaller),
            })
            {
                Assert.IsTrue(type.IsPublic, type.FullName);
            }
        }

        [TestMethod]
        public void HeadlessWithInstaller_IsPublic()
        {
            var constructor = typeof(AutomationInterfaceHeadless).GetConstructor(new[] { typeof(Config), typeof(IPackageInstaller) });

            Assert.IsNotNull(constructor);
            Assert.IsTrue(constructor.IsPublic);
        }
    }
}
