#if VRC_ENABLE_PLAYER_PERSISTENCE
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tsvrc.UdonTestKit.Tests.Helpers;
using UnityEngine;
using UnityEngine.TestTools;
using VRC.Udon;

namespace Tsvrc.UdonTestKit.Tests
{
    public class ClientSimSessionSerializationTests : ClientSimTestBase
    {
        private GameObject _behaviourObject;

        [TearDown]
        public void TearDown()
        {
            Session.End();
            ClientSimSession.DeleteSavedData();
            if (_behaviourObject != null)
            {
                Object.DestroyImmediate(_behaviourObject);
            }
        }

        [UnityTest]
        public IEnumerator End_BehaviourQueuedBeforeIt_NothingThrowsOnceTheBehaviourIsDestroyed()
        {
            // Arrange
            yield return Session.Start();
            Assume.That(ClientSimSession.SavedDataObjects(), Is.Not.Empty, SavedData.PersistenceOffMessage);
            NewBehaviour().RequestSerialization();
            Session.End();

            var logs = new List<(LogType Type, string Message)>();

            // Act
            Object.DestroyImmediate(_behaviourObject);
            yield return Logs.During(new WaitForSecondsRealtime(SerializationQueue.SendsSeconds), logs);

            // Assert
            Assert.That(logs.Messages(LogType.Exception), Is.Empty);
        }

        [UnityTest]
        public IEnumerator End_AfterASession_LeavesNoStorageInTheSerializationHook()
        {
            // Arrange
            yield return Session.Start();
            Assume.That(ClientSimSession.SavedDataObjects(), Is.Not.Empty, SavedData.PersistenceOffMessage);

            // Act
            Session.End();

            // Assert
            Assert.That(SerializationQueue.HookedStorages(), Is.Empty);
        }

        // A test that destroys a behaviour right after it serialized ends ClientSim's sending; the next session
        // sends again.
        [UnityTest]
        public IEnumerator Start_AfterASendThrewInTheLastSession_SendsSerializations()
        {
            // Arrange
            yield return Session.Start();
            Assume.That(ClientSimSession.SavedDataObjects(), Is.Not.Empty, SavedData.PersistenceOffMessage);
            NewBehaviour().RequestSerialization();
            LogAssert.Expect(LogType.Exception, new Regex("MissingReferenceException"));
            Object.DestroyImmediate(_behaviourObject);
            yield return new WaitForSecondsRealtime(SerializationQueue.SendsSeconds);
            Session.End();
            yield return Session.Start();
            UdonBehaviour later = NewBehaviour();

            // Act
            later.RequestSerialization();
            yield return new WaitForSecondsRealtime(SerializationQueue.SendsSeconds);

            // Assert
            Assert.That(SerializationQueue.Contains(later), Is.False);
        }

        // A behaviour with no program: RequestSerialization calls the hook whatever the behaviour runs.
        private UdonBehaviour NewBehaviour()
        {
            _behaviourObject = new GameObject(nameof(ClientSimSessionSerializationTests));
            return _behaviourObject.AddComponent<UdonBehaviour>();
        }
    }
}
#endif
