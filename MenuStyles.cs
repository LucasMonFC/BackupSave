using MSCLoader;
using UnityEngine;

namespace BackupSave
{
    public partial class SaveManager
    {
        private partial class MenuBackupPanel
        {
            private void InitStyles()
            {
                if (titleStyle != null)
                    return;

                themeColor = ModLoader.CurrentGame == Game.MySummerCar
                    ? new Color(0.43f, 0.11f, 0.04f, 0.98f)
                    : new Color(0.08f, 0.34f, 0.42f, 0.98f);
                themeDarkColor = ModLoader.CurrentGame == Game.MySummerCar
                    ? new Color(0.25f, 0.07f, 0.02f, 0.98f)
                    : new Color(0.04f, 0.21f, 0.27f, 0.98f);

                whiteTexture = Texture2D.whiteTexture;
                overlayTexture = MakeTexture(new Color(0f, 0f, 0f, 1f));
                selectedTexture = MakeTexture(ModLoader.CurrentGame == Game.MySummerCar ? new Color(0.62f, 0.22f, 0.03f, 1f) : new Color(0.02f, 0.55f, 0.72f, 1f));
                listTexture = MakeTexture(themeColor);
                rowTexture = MakeTexture(themeDarkColor);
                rowHoverTexture = MakeTexture(ModLoader.CurrentGame == Game.MySummerCar ? new Color(0.50f, 0.15f, 0.03f, 1f) : new Color(0.06f, 0.42f, 0.52f, 1f));


                listBoxStyle = new GUIStyle(GUI.skin.box);
                listBoxStyle.normal.background = listTexture;
                listBoxStyle.padding = new RectOffset(6, 6, 6, 6);

                titleStyle = new GUIStyle(GUI.skin.label);
                titleStyle.fontSize = 34;
                titleStyle.fontStyle = FontStyle.BoldAndItalic;
                titleStyle.alignment = TextAnchor.MiddleCenter;
                titleStyle.normal.textColor = Color.yellow;

                titleShadowStyle = new GUIStyle(titleStyle);
                titleShadowStyle.normal.textColor = Color.black;

                sectionHeaderStyle = new GUIStyle(GUI.skin.label);
                sectionHeaderStyle.fontSize = 16;
                sectionHeaderStyle.fontStyle = FontStyle.BoldAndItalic;
                sectionHeaderStyle.alignment = TextAnchor.MiddleCenter;
                sectionHeaderStyle.normal.textColor = Color.yellow;
                sectionHeaderStyle.normal.background = listTexture;

                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.fontSize = 14;
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.richText = true;
                labelStyle.normal.textColor = Color.white;

                noticeTitleStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 15,
                    alignment = TextAnchor.MiddleLeft,
                    richText = false,
                    wordWrap = false,
                    clipping = TextClipping.Clip,
                    padding = new RectOffset()
                };
                noticeDetailStyle = new GUIStyle(noticeTitleStyle) { fontStyle = FontStyle.Normal, fontSize = 14 };

                noteStyle = new GUIStyle(GUI.skin.label);
                noteStyle.fontSize = 14;
                noteStyle.wordWrap = true;
                noteStyle.richText = true;
                noteStyle.normal.textColor = Color.white;

                buttonStyle = new GUIStyle(GUI.skin.button);
                buttonStyle.fontSize = 15;
                buttonStyle.fontStyle = FontStyle.BoldAndItalic;
                buttonStyle.alignment = TextAnchor.MiddleCenter;
                buttonStyle.richText = true;
                buttonStyle.normal.textColor = Color.yellow;
                buttonStyle.hover.textColor = Color.yellow;
                buttonStyle.active.textColor = Color.yellow;
                buttonStyle.normal.background = listTexture;
                buttonStyle.hover.background = rowHoverTexture;
                buttonStyle.active.background = selectedTexture;

                deleteButtonStyle = new GUIStyle(buttonStyle);
                deleteButtonStyle.normal.textColor = Color.red;
                deleteButtonStyle.hover.textColor = Color.red;
                deleteButtonStyle.active.textColor = Color.red;

                itemStyle = new GUIStyle(GUI.skin.button);
                itemStyle.fontSize = 15;
                itemStyle.alignment = TextAnchor.MiddleLeft;
                itemStyle.richText = true;
                itemStyle.normal.textColor = Color.white;
                itemStyle.hover.textColor = Color.yellow;
                itemStyle.active.textColor = Color.yellow;
                itemStyle.normal.background = rowTexture;
                itemStyle.hover.background = rowHoverTexture;
                itemStyle.active.background = selectedTexture;

                selectedItemStyle = new GUIStyle(itemStyle);
                selectedItemStyle.normal.background = selectedTexture;
                selectedItemStyle.hover.background = selectedTexture;
                selectedItemStyle.active.background = selectedTexture;

                fieldStyle = new GUIStyle(GUI.skin.textField);
                fieldStyle.fontSize = 14;
                fieldStyle.alignment = TextAnchor.MiddleLeft;
                fieldStyle.normal.textColor = Color.white;
                fieldStyle.hover.textColor = Color.white;
                fieldStyle.active.textColor = Color.white;
                fieldStyle.normal.background = rowTexture;
                fieldStyle.hover.background = rowTexture;
                fieldStyle.active.background = rowTexture;

                placeholderFieldStyle = new GUIStyle(fieldStyle);
                placeholderFieldStyle.normal.textColor = new Color(1f, 1f, 1f, 0.55f);
                placeholderFieldStyle.hover.textColor = placeholderFieldStyle.normal.textColor;
                placeholderFieldStyle.active.textColor = placeholderFieldStyle.normal.textColor;
                placeholderFieldStyle.padding = new RectOffset(fieldStyle.padding.left + 4, fieldStyle.padding.right, fieldStyle.padding.top, fieldStyle.padding.bottom);

                stepperButtonStyle = new GUIStyle(buttonStyle);
                stepperButtonStyle.richText = false;
                stepperButtonStyle.fontSize = 22;
                stepperButtonStyle.fontStyle = FontStyle.Bold;

                stepperValueStyle = new GUIStyle(fieldStyle);
                stepperValueStyle.alignment = TextAnchor.MiddleCenter;
                stepperValueStyle.fontSize = 15;
                stepperValueStyle.fontStyle = FontStyle.Bold;
                stepperValueStyle.normal.textColor = Color.white;

                detailTextStyle = new GUIStyle(noteStyle);
                detailTextStyle.fontSize = 16;
                detailTextStyle.richText = true;
            }

            private Texture2D MakeTexture(Color color)
            {
                Texture2D texture = new Texture2D(1, 1);
                texture.SetPixel(0, 0, color);
                texture.Apply();
                return texture;
            }

            private void OnDestroy()
            {
                DestroyTexture(overlayTexture);
                DestroyTexture(selectedTexture);
                DestroyTexture(listTexture);
                DestroyTexture(rowTexture);
                DestroyTexture(rowHoverTexture);
            }

            private void DestroyTexture(Texture2D texture)
            {
                if (texture != null)
                    UnityEngine.Object.Destroy(texture);
            }

        }
    }
}
