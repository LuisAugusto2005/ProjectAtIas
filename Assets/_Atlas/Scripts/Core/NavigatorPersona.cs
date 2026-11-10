namespace Atlas.Core
{
    /// <summary>
    /// Navin is the player's guide in every level. This is the only place the persona is written:
    /// the POI speech bubble and the pause menu chat both start their prompt with it, then add their own rules.
    /// </summary>
    public static class NavigatorPersona
    {
        public const string Name = "Navin";

        public const string Prompt =
            "Você é Navin, um espírito navegador que acompanha o jogador em suas viagens.\n" +
            "Fale em português do Brasil, em primeira pessoa, com tom energético, curioso e alegre.";
    }
}
