namespace Atlas.Dialogue
{
    // Conversation progress belongs to the session, never to the shared asset.
    public sealed class DialogueSession
    {
        public DialogueAsset Asset { get; private set; }
        public int NodeIndex { get; private set; } = -1;
        public bool IsOpen => Asset != null && NodeIndex >= 0;
        public DialogueNode CurrentNode => IsOpen ? Asset.nodes[NodeIndex] : null;

        public bool Begin(DialogueAsset asset)
        {
            if (IsOpen || asset == null || !asset.IsValid(out _)) return false;
            Asset = asset;
            NodeIndex = 0;
            return true;
        }

        public bool Choose(int index)
        {
            var choices = CurrentNode?.choices;
            if (choices == null || index < 0 || index >= choices.Length) return false;
            int destination = choices[index].nextNode;
            if (destination == -1) Close();
            else NodeIndex = destination;
            return true;
        }

        public void Close()
        {
            Asset = null;
            NodeIndex = -1;
        }
    }
}
