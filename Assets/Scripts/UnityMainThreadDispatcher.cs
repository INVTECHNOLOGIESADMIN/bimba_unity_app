using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Queues actions from background threads and executes them on the Unity main
/// thread during Update(). Required because Firebase Storage progress callbacks
/// fire on background threads.
///
/// Place one instance in the PreviewScene (or your bootstrapper scene) and it
/// will persist across scene loads.
/// </summary>
public class UnityMainThreadDispatcher : MonoBehaviour
{
    static readonly Queue<Action> s_Queue = new();
    static UnityMainThreadDispatcher s_Instance;

    void Awake()
    {
        if (s_Instance != null && s_Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        s_Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        lock (s_Queue)
        {
            while (s_Queue.Count > 0)
                s_Queue.Dequeue()?.Invoke();
        }
    }

    /// <summary>
    /// Schedules <paramref name="action"/> to run on the main thread.
    /// Safe to call from any thread.
    /// </summary>
    public static void Enqueue(Action action)
    {
        if (action == null) return;
        lock (s_Queue)
            s_Queue.Enqueue(action);
    }
}
