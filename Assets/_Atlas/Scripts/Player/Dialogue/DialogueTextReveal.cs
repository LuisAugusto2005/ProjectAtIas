using TMPro;
using UnityEngine;

namespace Atlas.Dialogue
{
    // Reveal TMP's parsed characters so rich text tags never appear as literal typing.
    public sealed class DialogueTextReveal
    {
        private readonly TMP_Text label;
        private int characterCount;
        private float timeUntilNextCharacter;
        public bool IsRevealing => label != null && label.maxVisibleCharacters < characterCount;
        public float Progress => characterCount > 0 ?
            Mathf.Clamp01((float)label.maxVisibleCharacters / characterCount) : 1f;

        public DialogueTextReveal(TMP_Text label) => this.label = label;

        public void Begin(string text)
        {
            label.text = text;
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();
            characterCount = label.textInfo.characterCount;
            timeUntilNextCharacter = 0f;
        }

        public void Tick(float deltaTime, float charactersPerSecond)
        {
            if (!IsRevealing) return;
            timeUntilNextCharacter -= Mathf.Max(0f, deltaTime);
            while (IsRevealing && timeUntilNextCharacter <= 0f)
            {
                int index = label.maxVisibleCharacters++;
                char character = label.textInfo.characterInfo[index].character;
                float pause = character == '.' || character == '!' || character == '?' ? 0.16f :
                    character == ',' || character == ';' || character == ':' ? 0.07f : 0f;
                timeUntilNextCharacter += 1f / Mathf.Max(1f, charactersPerSecond) + pause;
            }
        }

        public void Complete() => label.maxVisibleCharacters = characterCount;

        public void Clear()
        {
            characterCount = 0;
            timeUntilNextCharacter = 0f;
            label.maxVisibleCharacters = int.MaxValue;
        }
    }
}
