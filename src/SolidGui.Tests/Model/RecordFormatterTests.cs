using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using NUnit.Framework;
using SIL.WritingSystems;
using SolidGui.Engine;
using SolidGui.Model;

namespace SolidGui.Tests.Model
{
    [TestFixture, Apartment(System.Threading.ApartmentState.STA)]
    public class RecordFormatterTests
    {
        private MainWindowPM _model;
        private RichTextBox _box;
        private MarkerTip _tip;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            if (!Sldr.IsInitialized) Sldr.Initialize(true);
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            if (Sldr.IsInitialized) Sldr.Cleanup();
        }

        [SetUp]
        public void Setup()
        {
            _model = new MainWindowPM();
            var settings = new SolidSettings();
            settings.MarkerSettings.Add(new SolidMarkerSetting("lx", true));
            settings.MarkerSettings.Add(new SolidMarkerSetting("ge", true));
            settings.MarkerSettings.Add(new SolidMarkerSetting("old", false));
            _model.MarkerSettingsModel.SolidSettings = settings;
            _box = new RichTextBox();
            _tip = new MarkerTip(_box, new System.ComponentModel.Container());
        }

        [TearDown]
        public void TearDown()
        {
            _box.Dispose();
        }

        private static SfmLexEntry NewEntry()
        {
            var entry = new SfmLexEntry();
            if (entry.RecordId == 0) entry = new SfmLexEntry(); // ReportEntry refuses record id 0
            return entry;
        }

        // Unicode markers hold their UTF-8 bytes as one char per byte, as SfmRecordReader stores them.
        private static string AsStored(string s)
        {
            return SolidSettings.LegacyEncoding.GetString(Encoding.UTF8.GetBytes(s));
        }

        private void Format(Record record, params string[] highlightMarkers)
        {
            _model.EditorRecordFormatter.FormatRich(record, _model, _box, highlightMarkers, _tip);
        }

        private void SelectText(string text)
        {
            int start = _box.Text.IndexOf(text);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "'" + text + "' not in: " + _box.Text);
            _box.Select(start, text.Length);
        }

        [Test]
        public void FormatRich_TextMatchesFormatPlain()
        {
            // Find/Replace searches FormatPlain's text and then highlights the same offsets in the editor.
            var entry = NewEntry();
            entry.Fields.Add(new SfmFieldModel("lx", AsStored("kɔnɔ {a} \\b 😀"), "\r\n", 0, false));
            entry.Fields.Add(new SfmFieldModel("ge", "line one\r\nline two\ttabbed", "\r\n\r\n", 1, false));
            entry.Fields.Add(new SfmFieldModel("sn", "", "\r\n", 1, true));
            entry.Fields.Add(new SfmFieldModel("old", "caf\u00e9", "\r\n", 2, false));
            var record = new Record(entry, null);

            Format(record);

            string plain = _model.EditorRecordFormatter.FormatPlain(record, _model.Settings);
            Assert.AreEqual(plain, _box.Text);
            StringAssert.Contains("kɔnɔ {a} \\b 😀", _box.Text);
            StringAssert.Contains("\\+sn", _box.Text);
        }

        [Test]
        public void FormatRich_ColorsAndBoldMarkersByTheirState()
        {
            var entry = NewEntry();
            var lx = new SfmFieldModel("lx", "word", "\r\n", 0, false);
            var ge = new SfmFieldModel("ge", "gloss", "\r\n", 1, false);
            var sn = new SfmFieldModel("sn", "", "\r\n", 1, true);
            var old = new SfmFieldModel("old", "legacy", "\r\n", 2, false);
            entry.Fields.Add(lx);
            entry.Fields.Add(ge);
            entry.Fields.Add(sn);
            entry.Fields.Add(old);
            ge.AddReportEntry(new ReportEntry(SolidReport.EntryType.StructureParentNotFound, entry, ge, "no parent"));
            lx.AddReportEntry(new ReportEntry(SolidReport.EntryType.EncodingUpperAscii, entry, lx, "upper ascii"));

            Format(new Record(entry, null), "lx");

            SelectText("\\lx");
            Assert.IsTrue(_box.SelectionFont.Bold, "highlighted marker is bold");
            Assert.AreEqual(Color.Black.ToArgb(), _box.SelectionColor.ToArgb());
            SelectText("word");
            Assert.AreEqual(Color.Red.ToArgb(), _box.SelectionColor.ToArgb(), "unicode value with an encoding warning");

            SelectText("\\ge");
            Assert.IsFalse(_box.SelectionFont.Bold);
            Assert.AreEqual(Color.Red.ToArgb(), _box.SelectionColor.ToArgb(), "marker with a structure error");
            SelectText("gloss");
            Assert.AreEqual(Color.Black.ToArgb(), _box.SelectionColor.ToArgb());

            SelectText("\\+sn");
            Assert.AreEqual(Color.Blue.ToArgb(), _box.SelectionColor.ToArgb(), "inferred marker");

            SelectText("legacy");
            Assert.AreEqual(Color.DarkMagenta.ToArgb(), _box.SelectionColor.ToArgb(), "value of a legacy-encoded marker");
        }

        [Test]
        public void FormatRich_TreeMode_IndentsEachLineByItsFieldDepth()
        {
            var entry = NewEntry();
            entry.Fields.Add(new SfmFieldModel("lx", "word", "\r\n", 0, false));
            entry.Fields.Add(new SfmFieldModel("ge", "first\r\nsecond", "\r\n", 2, false));
            entry.Fields.Add(new SfmFieldModel("old", "x", "\r\n", 1, false));

            Format(new Record(entry, null));

            SelectText("word");
            int depth0 = _box.SelectionIndent;
            SelectText("first");
            int depth2 = _box.SelectionIndent;
            SelectText("second");
            int depth2SecondLine = _box.SelectionIndent;
            SelectText("\\old");
            int depth1 = _box.SelectionIndent;

            Assert.AreEqual(0, depth0);
            Assert.That(depth1, Is.InRange(11, 13));
            Assert.That(depth2, Is.InRange(23, 25));
            Assert.AreEqual(depth2, depth2SecondLine, "a field's later lines keep its indent");
        }

        [TestCase(true, SfmEditorView.TabPositionFar)]
        [TestCase(false, SfmEditorView.TabPositionNear)]
        public void FormatRich_SetsTheTabStopOfTheCurrentView(bool showIndented, int expectedTabPixels)
        {
            var entry = NewEntry();
            entry.Fields.Add(new SfmFieldModel("lx", "word", "\r\n", 0, false));
            entry.Fields.Add(new SfmFieldModel("ge", "gloss", "\r\n", 1, false));
            _model.EditorRecordFormatter.ShowIndented = !showIndented;
            Format(new Record(entry, null));

            _model.EditorRecordFormatter.ShowIndented = showIndented;
            Format(new Record(entry, null));

            SelectText("gloss");
            Assert.That(_box.SelectionTabs.Length, Is.EqualTo(1));
            Assert.That(_box.SelectionTabs[0], Is.InRange(expectedTabPixels - 1, expectedTabPixels + 1));
        }

        [Test]
        public void FormatRich_RecordWithTenThousandFields_TakesUnderFiveSeconds()
        {
            // FormatRich runs on every record change, so its time must grow in proportion to the record's length (issue 44).
            var entry = NewEntry();
            entry.Fields.Add(new SfmFieldModel("lx", "word", "\r\n", 0, false));
            for (int i = 0; i < 10000; i++)
            {
                entry.Fields.Add(new SfmFieldModel(i % 2 == 0 ? "ge" : "old", "some text " + i, "\r\n", 1, false));
            }
            var record = new Record(entry, null);

            var stopwatch = Stopwatch.StartNew();
            Format(record);
            stopwatch.Stop();

            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(5000));
            StringAssert.EndsWith("some text 9999\n", _box.Text);
        }
    }
}
