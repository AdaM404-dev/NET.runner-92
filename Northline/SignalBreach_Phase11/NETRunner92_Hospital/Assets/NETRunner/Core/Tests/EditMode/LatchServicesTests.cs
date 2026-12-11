using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>Progress and connectivity follow the Northline world.</summary>
    public sealed class LatchServicesTests
    {
        [Test]
        public void ReceptionComesBeforeTheClimbEvenWhenTheStairsWereTakenFirst()
        {
            Assert.That(LatchServices.Goal(false, 3), Is.EqualTo(0));
            Assert.That(LatchServices.Goal(true, 2), Is.EqualTo(1));
            Assert.That(LatchServices.Goal(true, 3), Is.EqualTo(2));
        }

        [Test]
        public void NoCarrierOrNoPermissionDisconnectsImmediately()
        {
            var service = new LatchServices(new LatchJournal());
            service.Tick(2, 1, false, false, false, 0, false);
            Assert.That(service.Connected, Is.False);
            service.Tick(.1f, 1, true, false, true, 0, false);
            Assert.That(service.Connected, Is.False);
            service.Tick(2, 1, true, false, true, 0, false);
            Assert.That(service.Connected, Is.True);
            service.Tick(.1f, 1, true, false, false, 0, false);
            Assert.That(service.Connected, Is.False);
            service.Tick(2, 0, true, false, true, 0, false);
            Assert.That(service.Connected, Is.False);
        }

        [Test]
        public void ReloadDoesNotReissueTheSameTransmission()
        {
            var book = new LatchJournal();
            new LatchServices(book).Tick(1, 1, true, true, true, 2, false);
            Assert.That(book.Files.Count, Is.GreaterThan(0));
            LatchJournal copy = LatchJournal.Load(book.Save());
            new LatchServices(copy).Tick(1, 1, true, true, true, 2, false);
            Assert.That(copy.Files.Count, Is.EqualTo(book.Files.Count));
        }
    }
}
