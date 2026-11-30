namespace CircusGame.Show
{
    /// <summary>Things a player asks the server to do with E (and the host's show controls).</summary>
    public enum ShowInteraction : byte
    {
        StartShow,
        ChoosePerformer,
        ChooseJudge,
        TakeLadder,
        TakeCigarettes,
        PickUpLadder,
        GrabBeard,
        BackToLobby,
        StopShow,
    }
}
