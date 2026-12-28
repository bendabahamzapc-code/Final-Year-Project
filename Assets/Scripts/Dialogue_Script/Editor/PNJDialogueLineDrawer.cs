
using UnityEngine;
using UnityEditor;

[CustomPropertyDrawer(typeof(PNJDialogue.DialogueLine))]
public class PNJDialogueLineDrawer : PropertyDrawer
{
    private const float warningHeight = 44f;

    private int GetCharacterLimit(SerializedProperty property)
    {
        SerializedProperty limitProperty =
            property.serializedObject.FindProperty(
                "maxCharactersPerBubble"
            );

        return limitProperty != null
            ? Mathf.Max(1, limitProperty.intValue)
            : 120;
    }

    public override float GetPropertyHeight(
        SerializedProperty property,
        GUIContent label)
    {
        float lineHeight =
            EditorGUIUtility.singleLineHeight;

        float spacing =
            EditorGUIUtility.standardVerticalSpacing;

        if (!property.isExpanded)
            return lineHeight;

        SerializedProperty speakerProperty =
            property.FindPropertyRelative("speaker");

        SerializedProperty textProperty =
            property.FindPropertyRelative("text");

        SerializedProperty portraitProperty =
            property.FindPropertyRelative("portrait");

        float height = lineHeight + spacing;

        // Reserve la place du selecteur de personnage.
        height += EditorGUI.GetPropertyHeight(
            speakerProperty,
            true
        ) + spacing;

        height += EditorGUI.GetPropertyHeight(
            textProperty,
            true
        ) + spacing;

        height += lineHeight + spacing;

        height += EditorGUI.GetPropertyHeight(
            portraitProperty,
            true
        ) + spacing;

        int characterCount =
            textProperty.stringValue.Length;

        if (characterCount > GetCharacterLimit(property))
        {
            height += warningHeight + spacing;
        }

        return height;
    }

    public override void OnGUI(
        Rect position,
        SerializedProperty property,
        GUIContent label)
    {
        EditorGUI.BeginProperty(
            position,
            label,
            property
        );

        float lineHeight =
            EditorGUIUtility.singleLineHeight;

        float spacing =
            EditorGUIUtility.standardVerticalSpacing;

        Rect foldoutRect = new Rect(
            position.x,
            position.y,
            position.width,
            lineHeight
        );

        property.isExpanded = EditorGUI.Foldout(
            foldoutRect,
            property.isExpanded,
            label,
            true
        );

        if (!property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        EditorGUI.indentLevel++;

        SerializedProperty speakerProperty =
            property.FindPropertyRelative("speaker");

        SerializedProperty textProperty =
            property.FindPropertyRelative("text");

        SerializedProperty portraitProperty =
            property.FindPropertyRelative("portrait");

        int characterLimit =
            GetCharacterLimit(property);

        float y =
            position.y + lineHeight + spacing;

        // =================================================
        // DIALOGUE SPEAKER
        // =================================================

        float speakerHeight =
            EditorGUI.GetPropertyHeight(
                speakerProperty,
                true
            );

        Rect speakerRect = new Rect(
            position.x,
            y,
            position.width,
            speakerHeight
        );

        EditorGUI.PropertyField(
            speakerRect,
            speakerProperty,
            new GUIContent(
                "Speaker",
                "Choose which character speaks this dialogue."
            ),
            true
        );

        y += speakerHeight + spacing;

        // =================================================
        // DIALOGUE TEXT
        // =================================================

        float textHeight =
            EditorGUI.GetPropertyHeight(
                textProperty,
                true
            );

        Rect textRect = new Rect(
            position.x,
            y,
            position.width,
            textHeight
        );

        EditorGUI.PropertyField(
            textRect,
            textProperty,
            new GUIContent("Text"),
            true
        );

        y += textHeight + spacing;

        // =================================================
        // CHARACTER COUNTER
        // =================================================

        int characterCount =
            textProperty.stringValue.Length;

        int remainingCharacters =
            characterLimit - characterCount;

        bool limitExceeded =
            characterCount > characterLimit;

        GUIStyle counterStyle =
            new GUIStyle(EditorStyles.miniLabel);

        counterStyle.fontStyle =
            FontStyle.Bold;

        if (limitExceeded)
        {
            counterStyle.normal.textColor =
                new Color(1f, 0.3f, 0.3f);
        }

        string counterText =
            characterCount + " / " +
            characterLimit + " characters";

        if (limitExceeded)
        {
            counterText +=
                " (" + Mathf.Abs(remainingCharacters) +
                " too many)";
        }
        else
        {
            counterText +=
                " (" + remainingCharacters +
                " remaining)";
        }

        Rect counterRect = new Rect(
            position.x,
            y,
            position.width,
            lineHeight
        );

        EditorGUI.LabelField(
            EditorGUI.IndentedRect(counterRect),
            counterText,
            counterStyle
        );

        y += lineHeight + spacing;

        // =================================================
        // CHARACTER LIMIT WARNING
        // =================================================

        if (limitExceeded)
        {
            Rect warningRect = new Rect(
                position.x,
                y,
                position.width,
                warningHeight
            );

            EditorGUI.HelpBox(
                EditorGUI.IndentedRect(warningRect),
                "Character limit exceeded. Shorten this " +
                "dialogue or create another dialogue bubble.",
                MessageType.Error
            );

            y += warningHeight + spacing;
        }

        // =================================================
        // CHARACTER PORTRAIT
        // =================================================

        float portraitHeight =
            EditorGUI.GetPropertyHeight(
                portraitProperty,
                true
            );

        Rect portraitRect = new Rect(
            position.x,
            y,
            position.width,
            portraitHeight
        );

        EditorGUI.PropertyField(
            portraitRect,
            portraitProperty,
            new GUIContent("Portrait"),
            true
        );

        EditorGUI.indentLevel--;

        EditorGUI.EndProperty();
    }
}
