using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Twinpack.Configuration;
using Twinpack.Models;
using Twinpack.Protocol;
using Twinpack.Protocol.Api;

namespace TwinpackTests
{
    [TestClass]
    public class TwinpackServerPushTest
    {
        sealed class RecordingServer : TwinpackServer
        {
            public List<PackageVersionPostRequest> Posted { get; } = new List<PackageVersionPostRequest>();

            public override Task<PackageVersionGetResponse> GetPackageVersionAsync(PlcLibrary library, string branch, string configuration, string target, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new PackageVersionGetResponse());
            }

            public override Task<PackageVersionGetResponse> PostPackageVersionAsync(PackageVersionPostRequest packageVersion, CancellationToken cancellationToken = default)
            {
                Posted.Add(packageVersion);
                return Task.FromResult(new PackageVersionGetResponse { PackageVersionId = Posted.Count, Name = packageVersion.Name, Version = packageVersion.Version });
            }
        }

        static ConfigPlcProject Plc(string libraryFile)
        {
            return new ConfigPlcProject
            {
                Name = "ZPlatform",
                Version = "1.0.0.0",
                DistributorName = "Zeugwerk GmbH",
                FilePath = libraryFile,
                Packages = new List<ConfigPlcPackage>
                {
                    new ConfigPlcPackage { Name = "ZCore", Version = "1.0.0.0", DistributorName = "Zeugwerk GmbH" },
                    new ConfigPlcPackage
                    {
                        Name = "TwinCAT.XAE.PLC.Lib.Motion.MC3.Tc3_Mc3Ptp",
                        DistributorName = "Beckhoff Automation GmbH",
                        When = new ConfigWhen { Target = new List<string> { "[TC3.1.4026,)" } }
                    }
                }
            };
        }

        static async Task<List<string>> PushedDependencies(string target)
        {
            var libraryFile = Path.GetTempFileName();
            try
            {
                File.WriteAllText(libraryFile, "library-bytes");
                var server = new RecordingServer();
                await server.PushAsync(new[] { (Plc(libraryFile), (PlcPublishMetadata)null) }, "Release", "main", target, null, compiled: false);
                return server.Posted.Single().Dependencies.Select(x => x.Name).ToList();
            }
            finally
            {
                File.Delete(libraryFile);
            }
        }

        [TestMethod]
        public async Task PushLeavesOutADependencyWhoseWhenExcludesTheTarget()
        {
            CollectionAssert.AreEqual(new[] { "ZCore" }, await PushedDependencies("TC3.1.4024"));
        }

        [TestMethod]
        public async Task PushKeepsADependencyWhoseWhenMatchesTheTarget()
        {
            CollectionAssert.AreEqual(new[] { "ZCore", "TwinCAT.XAE.PLC.Lib.Motion.MC3.Tc3_Mc3Ptp" }, await PushedDependencies("TC3.1.4026"));
        }

        [TestMethod]
        public async Task PushToTheUnpinnedTargetLeavesOutConditionalDependencies()
        {
            CollectionAssert.AreEqual(new[] { "ZCore" }, await PushedDependencies("TC3.1"));
        }
    }
}
