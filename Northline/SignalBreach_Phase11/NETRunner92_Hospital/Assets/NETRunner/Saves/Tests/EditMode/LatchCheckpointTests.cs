using System;
using System.IO;
using NetRunner.Core;
using NUnit.Framework;
using UnityEngine;

namespace NetRunner.Saves.Tests
{
    /// <summary>Exercise the release slot writer with and without the optional LATCH payload.</summary>
    public sealed class LatchCheckpointTests
    {
        [Test]
        public void LoadingOneSlotCannotReadAnotherSlotsNotesOrGrantCameras()
        {
            string path = Path.Combine("Logs", "Tests", Guid.NewGuid().ToString("N"));
            var store = new CheckpointStore(path);
            var journal = new LatchJournal();
            journal.Note("Őrség");
            journal.Visit(3, "Teszt");
            Assert.That(store.Save(0, Make(journal.Save())), Is.True);
            Assert.That(store.Save(1, Make(null)), Is.True);
            HospitalCheckpoint restored = store.Read(0);
            Assert.That(restored.CctvUnlocked, Is.False);
            Assert.That(LatchJournal.Load(restored.LatchData).Files[0].Body, Is.EqualTo("Őrség"));
            Assert.That(LatchJournal.Load(store.Read(1).LatchData).Rooms, Is.Empty);
        }

        [Test]
        public void TheOriginalJsonWithoutTheDeviceFieldIsValid()
        {
            const string original = "{\"version\":1,\"time\":1,\"position\":{\"x\":0,\"y\":0,\"z\":0}," +
                "\"highestFloor\":0,\"location\":\"Northline\",\"openDoors\":[]}";
            HospitalCheckpoint checkpoint = JsonUtility.FromJson<HospitalCheckpoint>(original);
            Assert.That(checkpoint.IsValid, Is.True);
            Assert.That(LatchJournal.Load(checkpoint.LatchData).Files, Is.Empty);
        }

        private static HospitalCheckpoint Make(string payload)
        {
            return new HospitalCheckpoint(DateTime.UtcNow, Vector3.zero, 0, 0, 0, false, false,
                "Northline", Array.Empty<string>(), payload);
        }
    }
}
