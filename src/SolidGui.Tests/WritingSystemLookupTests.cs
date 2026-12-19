using System.Collections.Generic;
using NUnit.Framework;
using SIL.WritingSystems;

namespace SolidGui.Tests
{
    [TestFixture]
    public class WritingSystemLookupTests
    {
        private List<string> _asked;
        private WritingSystemLookup _lookup;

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
            _asked = new List<string>();
            var repository = new Dictionary<string, WritingSystemDefinition> { { "en", new WritingSystemDefinition("en") } };
            _lookup = new WritingSystemLookup(id =>
            {
                _asked.Add(id);
                return repository.TryGetValue(id, out var definition) ? definition : null;
            });
        }

        [Test]
        public void Find_SameIdTwice_AsksTheRepositoryOnce()
        {
            var first = _lookup.Find("en");
            var second = _lookup.Find("en");

            Assert.AreEqual("en", first.LanguageTag);
            Assert.AreSame(first, second);
            CollectionAssert.AreEqual(new[] { "en" }, _asked);
        }

        [Test]
        public void Find_UnknownIdTwice_ReturnsNullAndAsksTheRepositoryOnce()
        {
            Assert.IsNull(_lookup.Find("vern"));
            Assert.IsNull(_lookup.Find("vern"));
            CollectionAssert.AreEqual(new[] { "vern" }, _asked);
        }

        [Test]
        public void Find_AfterClear_AsksTheRepositoryAgain()
        {
            _lookup.Find("en");
            _lookup.Find("vern");
            _lookup.Clear();
            _lookup.Find("en");
            _lookup.Find("vern");

            CollectionAssert.AreEqual(new[] { "en", "vern", "en", "vern" }, _asked);
        }
    }
}
