using System;
using UnityEngine;

[Serializable]
public sealed class DialogueLine
{
    [SerializeField] private string speakerKey = "speaker.protagonist";
    [SerializeField] private string textKey;
    [SerializeField] private Sprite portrait;

    public string SpeakerKey => speakerKey;
    public string TextKey => textKey;
    public Sprite Portrait => portrait;
}

[CreateAssetMenu(fileName = "Dialogue", menuName = "ECHOBOUND/Dialogue/Dialogue Data")]
public sealed class DialogueData : ScriptableObject
{
    [SerializeField] private DialogueLine[] lines = Array.Empty<DialogueLine>();

    public int LineCount => lines?.Length ?? 0;

    public DialogueLine GetLine(int index)
    {
        if (lines == null || index < 0 || index >= lines.Length)
            return null;
        return lines[index];
    }

    public bool HasContent()
    {
        if (LineCount == 0)
            return false;

        foreach (DialogueLine line in lines)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.SpeakerKey) ||
                string.IsNullOrWhiteSpace(line.TextKey))
                return false;
        }
        return true;
    }
}
