using UnityEngine;

public static class GameState
{
    public static bool InputLocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { InputLocked = false; }
}