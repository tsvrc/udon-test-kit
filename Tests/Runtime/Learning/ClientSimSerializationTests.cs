#if VRC_ENABLE_PLAYER_PERSISTENCE
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tsvrc.UdonTestKit.Tests.Helpers;
using UnityEngine;
using UnityEngine.TestTools;
using VRC.SDK3.ClientSim.Persistence;
using VRC.Udon;

namespace Tsvrc.UdonTestKit.Tests.Learning
{
    // With player persistence on, ClientSim queues every RequestSerialization and sends the queue every 50 ms,
    // reading the GameObject of each behaviour without checking that it still exists. Ending ClientSim stops
    // neither the sending nor the player storages that queue requests, and a send that throws ends the sending
    // for good. ClientSimSession.End stops both; these tests start ClientSim themselves and clean up with the kit
    // only after each test has observed ClientSim without it.
    public class ClientSimSerializationTests
    {
        private readonly RawClientSim _clientSim = new RawClientSim();
        private GameObject _behaviourObject;

        // A test that ended ClientSim's sending, here or anywhere earlier in the run, leaves it ended.
        [SetUp]
        public void SetUp() => ClientSimSession.StopSerializations();

        [TearDown]
        public void TearDown()
        {
            _clientSim.End();
            ClientSimSession.DestroySavedDataObjects();
            ClientSimSession.StopSerializations();
            ClientSimSession.DeleteSavedData();
            if (_behaviourObject != null)
            {
                Object.DestroyImmediate(_behaviourObject);
            }
        }

        // What a test that ends right after its behaviour serialized leaves behind: the next test fails on an
        // exception it has nothing to do with.
        [UnityTest]
        public IEnumerator End_BehaviourQueuedBeforeIt_ThrowsOnceTheBehaviourIsDestroyed()
        {
            // Arrange
            yield return _clientSim.Start();
            Assume.That(ClientSimSession.SavedDataObjects(), Is.Not.Empty, SavedData.PersistenceOffMessage);
            NewBehaviour().RequestSerialization();
            _clientSim.End();

            // Act
            Object.DestroyImmediate(_behaviourObject);

            // Assert: LogAssert fails the test unless the next send logs the exception.
            LogAssert.Expect(LogType.Exception, new Regex("MissingReferenceException"));
            yield return new WaitForSecondsRealtime(SerializationQueue.SendsSeconds);
        }

        [UnityTest]
        public IEnumerator RequestSerialization_AfterASendThrew_IsNeverSent()
        {
            // Arrange
            yield return _clientSim.Start();
            Assume.That(ClientSimSession.SavedDataObjects(), Is.Not.Empty, SavedData.PersistenceOffMessage);
            NewBehaviour().RequestSerialization();
            LogAssert.Expect(LogType.Exception, new Regex("MissingReferenceException"));
            Object.DestroyImmediate(_behaviourObject);
            yield return new WaitForSecondsRealtime(SerializationQueue.SendsSeconds);
            UdonBehaviour later = NewBehaviour();

            // Act
            later.RequestSerialization();
            yield return new WaitForSecondsRealtime(SerializationQueue.SendsSeconds);

            // Assert
            Assert.That(SerializationQueue.Contains(later), Is.True);
        }

        [UnityTest]
        public IEnumerator End_StorageDestroyed_StaysInTheSerializationHook()
        {
            // Arrange
            yield return _clientSim.Start();
            ClientSimPlayerObjectStorage storage = ClientSimSession.SavedDataObjects().FirstOrDefault();
            Assume.That(storage != null, SavedData.PersistenceOffMessage);
            _clientSim.End();

            // Act
            Object.DestroyImmediate(storage.gameObject);

            // Assert
            Assert.That(SerializationQueue.HookedStorages(), Has.Some.SameAs(storage));
        }

        [UnityTest]
        public IEnumerator RequestSerialization_AfterTheSessionEnded_IsQueuedForItsDestroyedStorage()
        {
            // Arrange
            yield return _clientSim.Start();
            ClientSimPlayerObjectStorage storage = ClientSimSession.SavedDataObjects().FirstOrDefault();
            Assume.That(storage != null, SavedData.PersistenceOffMessage);
            _clientSim.End();
            Object.DestroyImmediate(storage.gameObject);
            UdonBehaviour behaviour = NewBehaviour();

            // Act
            behaviour.RequestSerialization();

            // Assert
            Assert.That(SerializationQueue.HasDestroyedStorage(), Is.True);
        }

        // A behaviour with no program: RequestSerialization calls the hook whatever the behaviour runs.
        private UdonBehaviour NewBehaviour()
        {
            if (_behaviourObject != null)
            {
                Object.DestroyImmediate(_behaviourObject);
            }
            _behaviourObject = new GameObject(nameof(ClientSimSerializationTests));
            return _behaviourObject.AddComponent<UdonBehaviour>();
        }
    }
}
#endif
