using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The bodies that no zombie is wearing. They are shared by all of them and made one by one between
/// hordes, so nobody has to be read and put together in the middle of a fight.
/// </summary>
public sealed class ZombieBodies : MonoBehaviour
{
    private static ZombieBodies current;
    private readonly Dictionary<string, Stack<Animation>> spare = new Dictionary<string, Stack<Animation>>();
    private readonly Dictionary<string, int> wanted = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => current = null;

    private static ZombieBodies Current
    {
        get
        {
            if (current == null) current = new GameObject("Zombie Bodies").AddComponent<ZombieBodies>();
            return current;
        }
    }

    public static bool HasSpare(string look) => Current.spare.TryGetValue(look, out Stack<Animation> bodies) && bodies.Count > 0;

    /// <summary>Dresses a zombie, with a body that was waiting or with a new one.</summary>
    public static Animation Take(string look, Transform wearer)
    {
        Animation body = null;
        if (Current.spare.TryGetValue(look, out Stack<Animation> bodies))
            while (body == null && bodies.Count > 0) body = bodies.Pop();
        if (body == null) return CharacterModelView.Create(look, wearer);
        Transform pivot = body.transform.parent;
        pivot.SetParent(wearer, false);
        pivot.gameObject.SetActive(true);
        return body;
    }

    public static void Return(string look, Animation body)
    {
        if (body == null) return;
        body.Stop();
        Transform pivot = body.transform.parent;
        pivot.gameObject.SetActive(false);
        pivot.SetParent(Current.transform, false);
        if (!Current.spare.TryGetValue(look, out Stack<Animation> bodies)) Current.spare[look] = bodies = new Stack<Animation>();
        bodies.Push(body);
    }

    /// <summary>Asks for the bodies of the next horde. They are made with <see cref="MakeOne"/>.</summary>
    public static void Order(IEnumerable<string> looks)
    {
        Current.wanted.Clear();
        foreach (string look in looks) Current.wanted[look] = Current.wanted.TryGetValue(look, out int count) ? count + 1 : 1;
    }

    /// <returns>False when everything that was asked for is ready.</returns>
    public static bool MakeOne()
    {
        foreach (KeyValuePair<string, int> order in Current.wanted)
        {
            int ready = Current.spare.TryGetValue(order.Key, out Stack<Animation> bodies) ? bodies.Count : 0;
            if (ready >= order.Value) continue;
            Return(order.Key, CharacterModelView.Create(order.Key, Current.transform));
            return true;
        }
        return false;
    }
}
