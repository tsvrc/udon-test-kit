#if VRC_ENABLE_PLAYER_PERSISTENCE
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using VRC.SDK3.ClientSim;
using VRC.SDK3.ClientSim.Persistence;
using VRC.Udon;
using Object = UnityEngine.Object;

namespace Tsvrc.UdonTestKit.Tests.Helpers
{
    // A way into the queue ClientSim sends serializations from, which has no public API: a dictionary from the
    // player storage each request is for to the behaviours that asked.
    internal static class SerializationQueue
    {
        // Long enough for several sends, which ClientSim makes every 50 ms.
        public const float SendsSeconds = 0.3f;

        // Whether a request of the behaviour waits to be sent. Reading the queue creates ClientSim's sender when
        // there is none, as a serialization would.
        public static bool Contains(UdonBehaviour behaviour)
        {
            return Queue().Values.Cast<IList>().Any(behaviours => behaviours.Contains(behaviour));
        }

        // The storages requests wait for; a destroyed one equals null only through Unity's == and !=.
        public static ClientSimPlayerObjectStorage[] Storages()
        {
            return Queue().Keys.Cast<ClientSimPlayerObjectStorage>().ToArray();
        }

        public static bool HasDestroyedStorage()
        {
            return Storages().Any(storage => storage == null);
        }

        // The storages in UdonBehaviour.RequestSerializationHook.
        public static Object[] HookedStorages()
        {
            return UdonBehaviour.RequestSerializationHook?.GetInvocationList()
                .Select(hook => hook.Target)
                .OfType<ClientSimPlayerObjectStorage>()
                .Cast<Object>()
                .ToArray() ?? new Object[0];
        }

        private static IDictionary Queue()
        {
            FieldInfo queue = typeof(ClientSimPersistenceEventSending).GetField("_RequestedObjects", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(queue, Is.Not.Null, "ClientSimPersistenceEventSending._RequestedObjects not found. Has ClientSim changed?");
            return (IDictionary)queue.GetValue(ClientSimPersistenceEventSending.Instance);
        }
    }
}
#endif
