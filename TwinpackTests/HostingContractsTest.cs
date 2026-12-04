using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using Twinpack.Engineering.Hosting;

namespace TwinpackTests
{
    [TestClass]
    public class TreePathTest
    {
        [TestMethod]
        public void Plc_LeavesOutTheNestedProjectNode()
        {
            var path = TreePath.Plc("Plc1", "POUs", "MAIN");

            Assert.AreEqual("TIPC^Plc1^POUs^MAIN", path.ToString());
            Assert.IsNull(path.Project);
            Assert.AreEqual("TIPC", path.Root);
            CollectionAssert.AreEqual(new[] { "Plc1", "POUs", "MAIN" }, path.Segments.ToArray());
            Assert.AreEqual("MAIN", path.Name);
            Assert.IsTrue(path.IsPlc);
            Assert.AreEqual("Plc1", path.PlcName);
            Assert.AreEqual(TreePath.Plc("Plc1"), path.ContainingPlc);
        }

        [DataTestMethod]
        [DataRow("TIPC^Plc1^POUs^MAIN")]
        [DataRow("Machine:TIPC^Plc1^POUs^MAIN")]
        [DataRow("TIID^Device 1 (EtherCAT)^Term 2 (EL1008)")]
        [DataRow("TIPC")]
        [DataRow("TIPC^Plc1^Folder with spaces^FB_Axis.Method")]
        [DataRow("TIID^Box: Drive")]
        public void Parse_ReadsBackItsTextForm(string text)
        {
            var path = TreePath.Parse(text);

            Assert.AreEqual(text, path.ToString());
            Assert.AreEqual(path, TreePath.Parse(path.ToString()));
        }

        [TestMethod]
        public void Parse_SplitsTheProject()
        {
            var path = TreePath.Parse("Machine:TIPC^Plc1^POUs");

            Assert.AreEqual("Machine", path.Project);
            Assert.AreEqual("TIPC", path.Root);
            Assert.AreEqual("Plc1", path.PlcName);
        }

        [TestMethod]
        public void Parse_ColonAfterTheRootBelongsToAName()
        {
            var path = TreePath.Parse("TIID^Box: Drive");

            Assert.IsNull(path.Project);
            Assert.AreEqual("Box: Drive", path.Name);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("^Plc1")]
        [DataRow("TIPC^^MAIN")]
        [DataRow("TIPC^Plc1^")]
        [DataRow(":TIPC^Plc1")]
        [DataRow("Machine:")]
        [DataRow("a:b:c")]
        public void Parse_RejectsInvalidText(string text)
        {
            Assert.IsFalse(TreePath.TryParse(text, out var path));
            Assert.IsNull(path);
            Assert.ThrowsException<FormatException>(() => TreePath.Parse(text));
        }

        [TestMethod]
        public void Create_RejectsInvalidNames()
        {
            Assert.ThrowsException<ArgumentException>(() => TreePath.Plc("Plc^1"));
            Assert.ThrowsException<ArgumentException>(() => TreePath.Plc("Plc1", ""));
            Assert.ThrowsException<ArgumentException>(() => TreePath.Plc(null));
            Assert.ThrowsException<ArgumentException>(() => TreePath.Create("Machine:1", "TIPC", new[] { "Plc1" }));
            Assert.ThrowsException<ArgumentException>(() => TreePath.Create("TI:PC"));
            Assert.ThrowsException<ArgumentException>(() => TreePath.Plc("Plc1").Child("A^B"));
        }

        [TestMethod]
        public void ParentAndChild_WalkTheTree()
        {
            var main = TreePath.Plc("Plc1", "POUs", "MAIN");

            Assert.AreEqual(TreePath.Plc("Plc1", "POUs"), main.Parent);
            Assert.AreEqual(main, main.Parent.Child("MAIN"));
            Assert.AreEqual(TreePath.Create("TIPC"), TreePath.Plc("Plc1").Parent);
            Assert.IsNull(TreePath.Create("TIPC").Parent);
        }

        [TestMethod]
        public void Root_IsNotAPlc()
        {
            var root = TreePath.Create("TIPC");

            Assert.IsFalse(root.IsPlc);
            Assert.IsNull(root.PlcName);
            Assert.IsNull(root.ContainingPlc);
            Assert.AreEqual("TIPC", root.Name);
        }

        [TestMethod]
        public void SystemManagerPath_IsNotAPlc()
        {
            var path = TreePath.Create("TIID", "Device 1 (EtherCAT)");

            Assert.IsFalse(path.IsPlc);
            Assert.IsNull(path.ContainingPlc);
        }

        [TestMethod]
        public void InProject_KeepsTheItem()
        {
            var path = TreePath.Plc("Plc1", "POUs").InProject("Machine");

            Assert.AreEqual("Machine:TIPC^Plc1^POUs", path.ToString());
            Assert.AreEqual(TreePath.Plc("Plc1", "POUs"), path.InProject(null));
            Assert.AreEqual("Machine", path.Child("MAIN").Project);
            Assert.AreEqual("Machine", path.Parent.Project);
        }

        [TestMethod]
        public void Equality_IsOrdinal()
        {
            var a = TreePath.Plc("Plc1", "POUs", "MAIN");
            var b = TreePath.Parse("TIPC^Plc1^POUs^MAIN");

            Assert.IsTrue(a == b);
            Assert.IsFalse(a != b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, TreePath.Plc("Plc1", "POUs", "Main"));
            Assert.AreNotEqual(a, a.InProject("Machine"));
            Assert.IsFalse(a == null);
            Assert.IsTrue((TreePath)null == null);
            Assert.AreEqual(1, new HashSet<TreePath> { a, b }.Count);
        }

        [TestMethod]
        public void Segments_CannotBeChangedThroughTheList()
        {
            var path = TreePath.Plc("Plc1", "POUs");

            Assert.IsTrue(((ICollection<string>)path.Segments).IsReadOnly);
        }
    }

    [TestClass]
    public class TextHashTest
    {
        [TestMethod]
        public void Compute_IsSha256InLowercaseHex()
        {
            Assert.AreEqual("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", TextHash.Compute(""));
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", TextHash.Compute("abc"));
        }

        [TestMethod]
        public void Compute_IgnoresCrLfVersusLf()
        {
            Assert.AreEqual(TextHash.Compute("VAR\nEND_VAR\n"), TextHash.Compute("VAR\r\nEND_VAR\r\n"));
            Assert.AreNotEqual(TextHash.Compute("VAR\nEND_VAR"), TextHash.Compute("VAR END_VAR"));
        }

        [TestMethod]
        public void Compute_NullIsEmpty()
        {
            Assert.AreEqual(TextHash.Compute(""), TextHash.Compute(null));
        }

        [TestMethod]
        public void Compute_UsesUtf8()
        {
            Assert.AreEqual("33e6d73fee82904c8d7afb78de1154d1e8dc2a0edb08120e63df5b9385c2d9cc", TextHash.Compute("\u00e4"));
        }

        [TestMethod]
        public void Matches_ComparesHexInAnyCase()
        {
            var hash = TextHash.Compute("abc");

            Assert.IsTrue(TextHash.Matches("abc", hash));
            Assert.IsTrue(TextHash.Matches("abc", hash.ToUpperInvariant()));
            Assert.IsFalse(TextHash.Matches("abd", hash));
            Assert.IsFalse(TextHash.Matches("abc", null));
        }
    }

    [TestClass]
    public class HostingTypesTest
    {
        [TestMethod]
        public void TextSnapshot_HashesItsText()
        {
            var snapshot = new TextSnapshot("FUNCTION_BLOCK FB_Axis\r\n", EditorState.OpenUnsaved);

            Assert.AreEqual(TextHash.Compute("FUNCTION_BLOCK FB_Axis\n"), snapshot.Hash);
            Assert.AreEqual(EditorState.OpenUnsaved, snapshot.Editor);
            Assert.AreEqual(string.Empty, new TextSnapshot(null, EditorState.Unknown).Text);
        }

        [TestMethod]
        public void TextWriteOptions_RefuseOpenEditorsByDefault()
        {
            Assert.AreEqual(OpenEditorPolicy.Refuse, new TextWriteOptions().WhenOpen);
            Assert.AreEqual(OpenEditorPolicy.Refuse, TextWriteOptions.Default.WhenOpen);
            Assert.AreEqual(OpenEditorPolicy.Refuse, default(OpenEditorPolicy));

            TextWriteOptions.Default.WhenOpen = OpenEditorPolicy.Write;
            Assert.AreEqual(OpenEditorPolicy.Refuse, TextWriteOptions.Default.WhenOpen);
        }

        [TestMethod]
        public void TextWriteResult_SucceedsOnlyWhenWritten()
        {
            Assert.IsTrue(new TextWriteResult(TextWriteStatus.Written, "h").Succeeded);
            Assert.IsFalse(new TextWriteResult(TextWriteStatus.Conflict, "h").Succeeded);
            Assert.IsFalse(new TextWriteResult(TextWriteStatus.EditorOpen, "h").Succeeded);
            Assert.IsFalse(new TextWriteResult(TextWriteStatus.EditorOpenUnsaved, "h").Succeeded);
        }

        [DataTestMethod]
        [DataRow(-0.1)]
        [DataRow(1.1)]
        [DataRow(double.NaN)]
        public void HostProgress_RejectsFractionsOutsideZeroToOne(double fraction)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new HostProgress("saving", fraction));
        }

        [TestMethod]
        public void HostProgress_FractionIsOptional()
        {
            Assert.IsNull(new HostProgress("saving").Fraction);
            Assert.AreEqual(0.5, new HostProgress("saving", 0.5).Fraction);
        }

        [TestMethod]
        public void HostCapabilities_AreDistinctFlags()
        {
            var values = Enum.GetValues(typeof(HostCapabilities)).Cast<HostCapabilities>()
                .Where(c => c != HostCapabilities.None)
                .Select(c => (long)c)
                .ToList();

            foreach (var value in values)
                Assert.AreEqual(0, value & (value - 1), $"{(HostCapabilities)value} is not a single flag");

            Assert.AreEqual(values.Count, values.Distinct().Count());
        }

        [TestMethod]
        public void HostException_KeepsTheError()
        {
            var inner = new InvalidOperationException("COM");
            var ex = new HostException(HostError.NotFound, "TIPC^Plc1^POUs^MAIN does not exist", inner);

            Assert.AreEqual(HostError.NotFound, ex.Error);
            Assert.AreSame(inner, ex.InnerException);
            Assert.AreEqual(HostError.Busy, new HostException(HostError.Busy, "dialog open").Error);
        }

        [TestMethod]
        public void PlcReference_NeedsAName()
        {
            Assert.ThrowsException<ArgumentException>(() => new PlcReference(" ", null, "*", true, ReferenceOptions.None));

            var reference = new PlcReference("Tc2_Standard", "Beckhoff Automation GmbH", "*", true, ReferenceOptions.Optional | ReferenceOptions.QualifiedOnly);
            Assert.IsTrue(reference.Options.HasFlag(ReferenceOptions.QualifiedOnly));
        }

        [TestMethod]
        public void HostContext_SkipsMissingSelection()
        {
            var context = new HostContext(@"C:\work\Machine.sln", "TC3.1.4024", TreePath.Plc("Plc1"), new[] { TreePath.Plc("Plc1", "POUs"), null }, null);

            Assert.AreEqual(1, context.Selection.Count);
            Assert.AreEqual(0, new HostContext(null, null, null, null, null).Selection.Count);
        }

        [TestMethod]
        public void TreeItem_NeedsAPath()
        {
            Assert.ThrowsException<ArgumentNullException>(() => new TreeItem(null, 0, 0, false, false));
            Assert.AreEqual("MAIN", new TreeItem(TreePath.Plc("Plc1", "POUs", "MAIN"), 0, 0, true, true).Name);
        }

        [TestMethod]
        public void HostEvent_UnknownIsTheDefault()
        {
            Assert.AreEqual(HostEventKind.Unknown, default(HostEventKind));
            Assert.AreEqual(@"C:\work\Machine.sln", new HostEvent(HostEventKind.SolutionOpened, @"C:\work\Machine.sln").Path);
        }

        [TestMethod]
        public void HostingTypes_ArePublic()
        {
            var types = new[]
            {
                typeof(IEngineeringHost), typeof(TreePath), typeof(TreeItem), typeof(HostContext), typeof(HostInfo), typeof(HostKind),
                typeof(HostCapabilities), typeof(TextPart), typeof(EditorState), typeof(TextSnapshot), typeof(TextHash),
                typeof(TextWriteOptions), typeof(OpenEditorPolicy), typeof(TextWriteStatus), typeof(TextWriteResult),
                typeof(PlcReference), typeof(ReferenceOptions), typeof(HostEvent), typeof(HostEventKind), typeof(HostProgress),
                typeof(HostException), typeof(HostError),
            };

            foreach (var type in types)
                Assert.IsTrue(type.IsPublic, type.FullName);

            var hosting = typeof(IEngineeringHost).Assembly.GetExportedTypes().Where(t => t.Namespace == "Twinpack.Engineering.Hosting");
            CollectionAssert.AreEquivalent(types.Select(t => t.FullName).ToList(), hosting.Select(t => t.FullName).ToList());
        }
    }
}
