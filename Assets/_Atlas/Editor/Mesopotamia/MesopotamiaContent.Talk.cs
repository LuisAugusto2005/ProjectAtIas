using Atlas.Dialogue;
using Atlas.EditorTools.Content;
using ChKind = Atlas.EditorTools.Content.DialogueAuthoring.ChKind;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Mesopotamia's face of the shared authoring helpers (<see cref="DialogueAuthoring"/>): same names and
    /// signatures the talk files already use, with this level's mission items. See DialogueAuthoring for how a
    /// Talk, its openers and its options work.
    /// </summary>
    internal static partial class MesopotamiaContent
    {
        /// <summary>Every item the player carries for a mission (KeyItem.missionItem).</summary>
        private static readonly string[] MissionItems =
            { "item.bitumen", "item.clay", "item.bucket", "item.eanna_ember", "item.water_jar" };

        internal sealed class Ch : DialogueAuthoring.Ch { }

        internal sealed class Talk : DialogueAuthoring.Talk
        {
            public Talk() : base(MissionItems) { }
        }

        private static Ch C(string text, string target, string[] nodes = null, string[] flags = null,
            string[] items = null, string[] sets = null, string[] reaches = null, string[] removes = null,
            string[] grants = null, bool dim = false, string opens = null, ChKind kind = ChKind.Progress) =>
            Wrap(DialogueAuthoring.C(text, target, nodes, flags, items, sets, reaches, removes, grants, dim, opens, kind));

        private static Ch Info(string text, string target, string lore = null, string[] nodes = null) =>
            Wrap(DialogueAuthoring.Info(text, target, lore, nodes));

        private static Ch Bye(string text = "Até logo.") => Wrap(DialogueAuthoring.Bye(text));

        private static string[] A(params string[] values) => values;

        private static Ch Wrap(DialogueAuthoring.Ch c) => new Ch { Choice = c.Choice, Key = c.Key, Kind = c.Kind };

        internal static DialogueChoice[] TalkOpeners(string file) => TalkFor(file).Openers();

        /// <summary>Copies a Talk onto its asset: speaker, nodes, openers and the farewell.</summary>
        internal static void Apply(DialogueAsset asset, string file)
        {
            var entry = System.Linq.Enumerable.First(Dialogues, d => d.file == file);
            asset.speakerName = entry.speaker;
            asset.nodes = entry.nodes();
            SetField(asset, "openers", TalkOpeners(file));
            // Per asset, not per node, which is why it is a flat table here and not part of a Talk.
            asset.farewell = FarewellFor(file);
        }
    }
}
