public static class GameSession
{
    public static bool ContinueRequested { get; private set; }

    public static void BeginNewGame()
    {
        ContinueRequested = false;
        RoomVolume.RestoreCurrentRoomId("");
    }

    public static void BeginContinue()
    {
        ContinueRequested = true;
    }

    public static bool ConsumeContinueRequest()
    {
        bool result = ContinueRequested;
        ContinueRequested = false;
        return result;
    }
}
