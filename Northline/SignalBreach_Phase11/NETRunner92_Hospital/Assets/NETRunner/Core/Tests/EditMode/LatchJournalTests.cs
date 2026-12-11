using NetRunner.Core;
using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>Device entries never grant world permissions or cross save slots.</summary>
    public sealed class LatchJournalTests
    {
        [Test]
        public void OldAndMalformedPayloadsProduceAnEmptyDevice()
        {
            foreach (string value in new[] { null, "", "broken!", "AQ==" })
            {
                LatchJournal journal = LatchJournal.Load(value);
                Assert.That(journal.Rooms, Is.Empty);
                Assert.That(journal.Files, Is.Empty);
            }
        }

        [Test]
        public void AVisitIsRecordedOnceAndSurvivesLoadingInAnotherSession()
        {
            var journal = new LatchJournal();
            journal.Visit(7, "Recepció");
            journal.Visit(7, "Recepció");
            journal.Note("Őr ☀");
            journal.Mark(journal.Files[0]);
            LatchJournal copy = LatchJournal.Load(journal.Save());
            Assert.That(copy.Rooms, Is.EqualTo(new[] { 7 }));
            Assert.That(copy.Files[0].Body, Is.EqualTo("Őr ☀"));
            Assert.That(copy.Files[0].Star, Is.True);
            Assert.That(new LatchJournal().Rooms, Is.Empty);
        }

        [Test]
        public void SleepingChargesAndTheTimerExpiresOnlyOnce()
        {
            var journal = new LatchJournal();
            journal.Advance(300, true, false);
            float before = journal.Charge;
            Assert.That(before, Is.LessThan(100));
            journal.Timer = 5;
            journal.Advance(6, false, false);
            int after = journal.History.Count;
            Assert.That(journal.Charge, Is.GreaterThan(before));
            Assert.That(journal.Timer, Is.Zero);
            journal.Advance(6, false, false);
            Assert.That(journal.History.Count, Is.EqualTo(after));
        }

        [Test]
        public void RepeatedLoggingAndLongNotesStayWithinTheSlotBudget()
        {
            var journal = new LatchJournal();
            for (int i = 0; i < 500; i++)
            {
                journal.Note(new string('ű', 200) + i);
                journal.Record("Rendszer", new string('字', 200));
            }

            Assert.That(journal.Save().Length, Is.LessThan(40000));
            Assert.That(LatchJournal.Load(journal.Save()).Files, Is.Not.Empty);
        }
    }
}
